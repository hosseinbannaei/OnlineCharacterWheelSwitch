using System;

namespace OnlineCharacterWheelSwitch.Core
{
    public enum SwitchPhase
    {
        Idle = 0,
        AscentWaiting = 1,
        ApexLoading = 2,
        DescentWaiting = 3
    }

    public sealed class SwitchStateMachine
    {
        private readonly IGameBridge _game;
        private readonly IPocBridge _poc;
        private readonly IHudBridge _hud;
        private readonly IIsolationBridge _isolation;
        private readonly HudColorPolicy _hudPolicy;
        private readonly IStateStore _stateStore;
        private readonly IClock _clock;
        private readonly ILogger _logger;

        private CharacterSlot _fromSlot;
        private CharacterSlot _targetSlot;
        private CharacterState _targetState;
        private string _targetGender = "F";
        private long _phaseStartedAtMs;
        private bool _loadSceneActive;

        public SwitchPhase Phase { get; private set; } = SwitchPhase.Idle;
        public CharacterMode CurrentMode { get; private set; } = CharacterMode.Story;
        public CharacterSlot ActiveSlot { get; private set; } = CharacterSlot.Michael;
        public CharacterSlot LastStorySlot { get; private set; } = CharacterSlot.Michael;
        public long LastCompletedSwitchAtMs { get; private set; } = -100000;

        public bool IsSwitching => Phase != SwitchPhase.Idle;

        public SwitchStateMachine(
            IGameBridge game,
            IPocBridge poc,
            IHudBridge hud,
            IIsolationBridge isolation,
            HudColorPolicy hudPolicy,
            IStateStore stateStore,
            IClock clock,
            ILogger logger)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
            _poc = poc ?? throw new ArgumentNullException(nameof(poc));
            _hud = hud ?? throw new ArgumentNullException(nameof(hud));
            _isolation = isolation ?? throw new ArgumentNullException(nameof(isolation));
            _hudPolicy = hudPolicy ?? throw new ArgumentNullException(nameof(hudPolicy));
            _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void SyncInitialState(CharacterSlot detectedSlot, ModConfig config)
        {
            ActiveSlot = detectedSlot;
            if (detectedSlot == CharacterSlot.Online)
            {
                CurrentMode = CharacterMode.Online;
                ApplyModeRuntime(CharacterMode.Online, CharacterSlot.Online, config);
            }
            else
            {
                CurrentMode = CharacterMode.Story;
                LastStorySlot = detectedSlot;
                _hud.CaptureVanillaColorsIfNeeded(_hudPolicy);
                ApplyModeRuntime(CharacterMode.Story, detectedSlot, config);
            }
        }

        public void ObserveStorySlotChange(CharacterSlot detectedSlot)
        {
            if (IsSwitching || detectedSlot == CharacterSlot.Online)
                return;

            if (CurrentMode == CharacterMode.Story && ActiveSlot != detectedSlot)
            {
                ActiveSlot = detectedSlot;
                LastStorySlot = detectedSlot;
                _hud.SetMainPlayerBlipColor(CharacterMode.Story, detectedSlot);
            }
        }

        public bool TryBeginSwitch(CharacterSlot targetSlot, ModConfig config)
        {
            if (IsSwitching)
                return false;

            if (_clock.NowMs - LastCompletedSwitchAtMs < config.SwitchCooldownMs)
                return false;

            CharacterSlot currentDetected = _game.DetectCurrentPedSlot();
            if (currentDetected == targetSlot)
                return false;

            _fromSlot = currentDetected;
            _targetSlot = targetSlot;

            // Capture vanilla HUD colors before any Online override can run.
            if (_fromSlot != CharacterSlot.Online)
                _hud.CaptureVanillaColorsIfNeeded(_hudPolicy);

            CharacterState leavingState = _game.CaptureCurrentPlayerState(_fromSlot);
            leavingState.HasSavedState = true;
            _stateStore.SaveState(leavingState);

            if (_fromSlot == CharacterSlot.Online)
            {
                _poc.SaveOnlineLocation(leavingState.Position, leavingState.Heading);
            }
            else
            {
                LastStorySlot = _fromSlot;
            }

            if (!config.PreserveWantedLevel)
                _game.ClearWantedLevel();

            _targetState = ResolveTargetState(targetSlot, config);
            _targetGender = _poc.GetPreferredGender();

            _logger.Log(LogLevel.Info, $"Starting switch from {_fromSlot} to {_targetSlot} at {_targetState.Position}.");
            _game.StartSwitchAscent(leavingState.Position, _targetState.Position);

            Phase = SwitchPhase.AscentWaiting;
            _phaseStartedAtMs = _clock.NowMs;
            return true;
        }

        public void Update(ModConfig config)
        {
            if (Phase == SwitchPhase.Idle)
                return;

            try
            {
                long elapsed = _clock.NowMs - _phaseStartedAtMs;
                switch (Phase)
                {
                    case SwitchPhase.AscentWaiting:
                        if (_game.IsSwitchAscentFinished() || elapsed >= config.AscentTimeoutMs)
                        {
                            if (elapsed >= config.AscentTimeoutMs)
                                _logger.Log(LogLevel.Warn, "Switch ascent timed out; proceeding to apex handoff.");

                            _game.BeginLoadScene(_targetState.Position);
                            _loadSceneActive = true;
                            _game.RequestModelForSlot(_targetSlot, _targetGender);
                            Phase = SwitchPhase.ApexLoading;
                            _phaseStartedAtMs = _clock.NowMs;
                        }
                        break;

                    case SwitchPhase.ApexLoading:
                        if (_game.IsModelLoadedForSlot(_targetSlot, _targetGender))
                        {
                            ExecuteApexHandoff(config);
                            _game.StartSwitchDescent();
                            Phase = SwitchPhase.DescentWaiting;
                            _phaseStartedAtMs = _clock.NowMs;
                        }
                        else if (elapsed >= config.ModelLoadTimeoutMs)
                        {
                            _logger.Log(LogLevel.Error, $"Model load timed out for {_targetSlot}; aborting switch safely.");
                            RecoverFromFault(config);
                        }
                        break;

                    case SwitchPhase.DescentWaiting:
                        if (!_game.IsPlayerSwitchInProgress() || elapsed >= config.DescentTimeoutMs)
                        {
                            if (elapsed >= config.DescentTimeoutMs)
                            {
                                _logger.Log(LogLevel.Warn, "Switch descent timed out; forcing switch stop.");
                                _game.StopPlayerSwitchFailsafe();
                            }

                            CleanupLoadScene();
                            _game.EnsurePlayerControlEnabled();

                            if (CurrentMode == CharacterMode.Online)
                                _poc.EnsureTrueMpModelHash();

                            if (config.PersistStateAcrossSessions)
                                _stateStore.PersistToDisk();

                            LastCompletedSwitchAtMs = _clock.NowMs;
                            Phase = SwitchPhase.Idle;
                            _logger.Log(LogLevel.Info, $"Completed switch to {ActiveSlot} ({CurrentMode}).");
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.Log(LogLevel.Error, $"Switch state machine exception in phase {Phase}: {ex.Message}");
                RecoverFromFault(config);
            }
        }

        public void AbortAndCleanup(ModConfig config)
        {
            if (IsSwitching || _game.IsPlayerSwitchInProgress())
            {
                _game.StopPlayerSwitchFailsafe();
            }

            CleanupLoadScene();
            _game.EnsurePlayerControlEnabled();
            Phase = SwitchPhase.Idle;

            // Always return game world/HUD to clean Story state on script abort/unload.
            ApplyModeRuntime(CharacterMode.Story, LastStorySlot, config);
        }

        private void ExecuteApexHandoff(ModConfig config)
        {
            // Temporarily ensure POC is paused before swapping back to Story so its tick cannot interfere.
            if (_targetSlot != CharacterSlot.Online)
                _poc.DeactivateOnlineMode(config);

            bool modelApplied = _game.ApplyPlayerModelForSlot(_targetSlot, _targetGender);
            if (!modelApplied)
                throw new InvalidOperationException($"Failed to apply player model for {_targetSlot}.");

            _game.RestorePlayerState(_targetState, restoreWeapons: true);

            CharacterMode newMode = _targetSlot == CharacterSlot.Online ? CharacterMode.Online : CharacterMode.Story;
            ActiveSlot = _targetSlot;
            CurrentMode = newMode;
            if (newMode == CharacterMode.Story)
                LastStorySlot = _targetSlot;

            ApplyModeRuntime(newMode, _targetSlot, config);
            CleanupLoadScene();
        }

        private void ApplyModeRuntime(CharacterMode mode, CharacterSlot slot, ModConfig config)
        {
            if (mode == CharacterMode.Online)
            {
                _isolation.ApplyOnlineIsolation(config);
                _poc.ActivateOnlineMode();
                _poc.EnsureTrueMpModelHash();
            }
            else
            {
                _poc.DeactivateOnlineMode(config);
                _isolation.ApplyStoryIsolation(config);
            }

            RgbaColor onlineBlue = config.OnlineBlueColor;
            if (config.UsePocDataIniColor)
            {
                var pocColor = _poc.GetConfiguredHudColor();
                if (pocColor.HasValue)
                    onlineBlue = pocColor.Value;
            }

            var colors = _hudPolicy.ComputeColorsForMode(mode, onlineBlue, config.ApplyPauseMenuAccent);
            _hud.ApplyColors(colors);
            _hud.SetMainPlayerBlipColor(mode, slot);
        }

        private CharacterState ResolveTargetState(CharacterSlot targetSlot, ModConfig config)
        {
            CharacterState existing = _stateStore.GetOrCreate(targetSlot);
            if (existing.HasSavedState && !existing.Position.IsNearZero())
            {
                if (targetSlot == CharacterSlot.Online && existing.Weapons.Count == 0)
                {
                    var fallbackWeapons = _poc.LoadFallbackOnlineWeapons(_poc.GetPreferredGender());
                    if (fallbackWeapons != null && fallbackWeapons.Count > 0)
                        existing.Weapons.AddRange(fallbackWeapons);
                }
                return existing;
            }

            if (targetSlot == CharacterSlot.Online)
            {
                if (_poc.TryGetSavedOnlineLocation(out Vector3Data pocPos, out float pocHeading) && !pocPos.IsNearZero())
                {
                    existing.Position = pocPos;
                    existing.Heading = pocHeading;
                }
                else
                {
                    existing.Position = config.DefaultOnlineSpawn;
                    existing.Heading = config.DefaultOnlineHeading;
                }

                if (existing.Weapons.Count == 0)
                {
                    var fallbackWeapons = _poc.LoadFallbackOnlineWeapons(_poc.GetPreferredGender());
                    if (fallbackWeapons != null && fallbackWeapons.Count > 0)
                        existing.Weapons.AddRange(fallbackWeapons);
                }

                existing.HasSavedState = true;
            }
            else
            {
                (Vector3Data fallbackPos, float fallbackHeading) = GetDefaultStorySpawn(targetSlot);
                existing.Position = fallbackPos;
                existing.Heading = fallbackHeading;
                existing.HasSavedState = true;
            }

            return existing;
        }

        public static (Vector3Data Position, float Heading) GetDefaultStorySpawn(CharacterSlot slot)
        {
            switch (slot)
            {
                case CharacterSlot.Michael:
                    return (new Vector3Data(-813.6f, 179.5f, 72.1f), 110f);
                case CharacterSlot.Franklin:
                    return (new Vector3Data(7.1f, 536.6f, 176.0f), 155f);
                case CharacterSlot.Trevor:
                    return (new Vector3Data(1972.6f, 3819.3f, 33.4f), 295f);
                default:
                    return (new Vector3Data(-360.95f, -91.66f, 45.66f), 282.13f);
            }
        }

        private void RecoverFromFault(ModConfig config)
        {
            _game.StopPlayerSwitchFailsafe();
            CleanupLoadScene();
            _game.EnsurePlayerControlEnabled();
            Phase = SwitchPhase.Idle;
            LastCompletedSwitchAtMs = _clock.NowMs;

            CharacterSlot actual = _game.DetectCurrentPedSlot();
            CharacterMode actualMode = actual == CharacterSlot.Online ? CharacterMode.Online : CharacterMode.Story;
            ActiveSlot = actual;
            CurrentMode = actualMode;
            ApplyModeRuntime(actualMode, actual, config);
        }

        private void CleanupLoadScene()
        {
            if (_loadSceneActive)
            {
                _game.StopLoadScene();
                _loadSceneActive = false;
            }
        }
    }
}
