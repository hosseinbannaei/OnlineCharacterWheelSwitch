using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using GTA;
using GTA.Native;
using GTA.UI;
using OnlineCharacterWheelSwitch.Core;
using Control = GTA.Control;
using Font = GTA.UI.Font;

namespace OnlineCharacterWheelSwitch.Shvdn
{
    public sealed class OnlineSlotWheelScript : Script
    {
        private sealed class StopwatchClock : IClock
        {
            private readonly Stopwatch _sw = Stopwatch.StartNew();
            public long NowMs => _sw.ElapsedMilliseconds;
        }

        private readonly StopwatchClock _clock = new StopwatchClock();
        private readonly ModConfig _config;
        private readonly FileLogger _logger;
        private readonly WheelSelector _wheelSelector;
        private readonly HudColorPolicy _hudPolicy;
        private readonly DiskCharacterStateStore _stateStore;
        private readonly ShvdnGameBridge _gameBridge;
        private readonly ShvdnPocBridge _pocBridge;
        private readonly ShvdnHudBridge _hudBridge;
        private readonly ShvdnIsolationBridge _isolationBridge;
        private readonly SwitchStateMachine _stateMachine;

        private bool _initialized;
        private bool _earlyBootGuarded;
        private long _createdAtMs;
        private long _lastPeriodicEnforceMs;
        private bool _hotkeyRequested;

        public OnlineSlotWheelScript()
        {
            string scriptsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scripts");
            if (!Directory.Exists(scriptsDir))
                scriptsDir = BaseDirectory;

            string iniPath = Path.Combine(scriptsDir, "OnlineCharacterWheelSwitch.ini");
            string dataDir = Path.Combine(scriptsDir, "OnlineCharacterWheelSwitch");
            string logPath = Path.Combine(dataDir, "OnlineCharacterWheelSwitch.log");
            string statePath = Path.Combine(dataDir, "State.ini");

            _config = ModConfig.LoadOrCreate(iniPath);
            _logger = new FileLogger(logPath, () => _config.LogLevel);
            _wheelSelector = new WheelSelector(_config.AxisThreshold, _config.PointerDecay);
            _hudPolicy = new HudColorPolicy();
            _stateStore = new DiskCharacterStateStore(statePath);
            _gameBridge = new ShvdnGameBridge(_logger);
            _pocBridge = new ShvdnPocBridge(_logger, scriptsDir);
            _hudBridge = new ShvdnHudBridge();
            _isolationBridge = new ShvdnIsolationBridge(_pocBridge);
            _stateMachine = new SwitchStateMachine(
                _gameBridge,
                _pocBridge,
                _hudBridge,
                _isolationBridge,
                _hudPolicy,
                _stateStore,
                _clock,
                _logger);

            _createdAtMs = _clock.NowMs;
            Interval = 0;
            Tick += OnTick;
            KeyUp += OnKeyUp;
            Aborted += OnAborted;
        }

        private void OnKeyUp(object sender, KeyEventArgs e)
        {
            if (!_config.Enabled || !_initialized)
                return;

            if (_config.FallbackHotkey != Keys.None && e.KeyCode == _config.FallbackHotkey)
                _hotkeyRequested = true;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!_config.Enabled)
                return;

            try
            {
                // Always prevent vanilla GTA Online sign-in prompt on the 4th wheel slot.
                Game.DisableControlThisFrame(Control.SelectCharacterMultiplayer);

                Ped playerPed = Game.Player.Character;
                if (playerPed == null || !playerPed.Exists())
                    return;

                if (!_earlyBootGuarded)
                {
                    _earlyBootGuarded = true;
                    CharacterSlot initial = _gameBridge.DetectCurrentPedSlot();
                    if (initial != CharacterSlot.Online)
                    {
                        _hudBridge.CaptureVanillaColorsIfNeeded(_hudPolicy);
                        if (_config.PausePocScriptsInStory)
                            _pocBridge.DeactivateOnlineMode(_config);
                    }
                }

                if (!_initialized)
                {
                    if (_clock.NowMs - _createdAtMs < _config.StartupDelayMs)
                        return;

                    CharacterSlot startSlot = _gameBridge.DetectCurrentPedSlot();
                    _stateMachine.SyncInitialState(startSlot, _config);
                    _initialized = true;
                    _logger.Log(LogLevel.Info, $"Initialized in { _stateMachine.CurrentMode } mode ({ _stateMachine.ActiveSlot }). POC available: { _pocBridge.IsAvailable }.");
                }

                if (_stateMachine.IsSwitching)
                {
                    DisableCharacterSwitchControls();
                    _stateMachine.Update(_config);
                    return;
                }

                CharacterSlot observedSlot = _gameBridge.DetectCurrentPedSlot();
                _stateMachine.ObserveStorySlotChange(observedSlot);

                bool isOnline = _stateMachine.CurrentMode == CharacterMode.Online;
                if (isOnline)
                {
                    bool runPeriodic = _clock.NowMs - _lastPeriodicEnforceMs >= 500;
                    _isolationBridge.TickOnlineEnforcement(_config, runPeriodic);

                    if (runPeriodic)
                    {
                        _lastPeriodicEnforceMs = _clock.NowMs;
                        _pocBridge.EnsureTrueMpModelHash();
                        ReapplyOnlineColors();
                    }
                }

                bool directOnlinePressed = IsAnyControlJustPressed(Control.SelectCharacterMultiplayer);
                bool directMichaelPressed = false;
                bool directFranklinPressed = false;
                bool directTrevorPressed = false;

                if (isOnline)
                {
                    directMichaelPressed = IsAnyControlJustPressed(Control.SelectCharacterMichael);
                    directFranklinPressed = IsAnyControlJustPressed(Control.SelectCharacterFranklin);
                    directTrevorPressed = IsAnyControlJustPressed(Control.SelectCharacterTrevor);

                    // Prevent vanilla selector from trying to switch off an MP ped.
                    Game.DisableControlThisFrame(Control.SelectCharacterMichael);
                    Game.DisableControlThisFrame(Control.SelectCharacterFranklin);
                    Game.DisableControlThisFrame(Control.SelectCharacterTrevor);
                }

                bool wheelOpen = Function.Call<bool>(Hash.HUD_SHOWING_CHARACTER_SWITCH_SELECTION)
                    || Game.IsControlPressed(Control.CharacterWheel);

                float wheelX = GetControlAxisNormalized(Control.WeaponWheelLeftRight);
                float wheelY = GetControlAxisNormalized(Control.WeaponWheelUpDown);
                float lookX = GetControlAxisNormalized(Control.LookLeftRight);
                float lookY = GetControlAxisNormalized(Control.LookUpDown);

                WheelSelectionResult wheelResult = _wheelSelector.Update(new WheelUpdateInput(
                    wheelOpen,
                    wheelX,
                    wheelY,
                    lookX,
                    lookY,
                    directMichaelPressed,
                    directFranklinPressed,
                    directTrevorPressed,
                    directOnlinePressed,
                    _stateMachine.CurrentMode,
                    _stateMachine.ActiveSlot));

                if (wheelOpen && _config.ShowHoverPrompt)
                {
                    DrawOnlineWheelSlotOverlay(_wheelSelector.HoveredSlot == CharacterSlot.Online);
                }

                if (_config.DebugOverlay)
                {
                    DrawDebugOverlay();
                }

                bool triggerSwitch = wheelResult.ShouldTriggerSwitch;
                CharacterSlot targetSlot = wheelResult.TargetSlot;

                if (!triggerSwitch && _hotkeyRequested)
                {
                    _hotkeyRequested = false;
                    triggerSwitch = true;
                    targetSlot = _stateMachine.CurrentMode == CharacterMode.Online
                        ? _stateMachine.LastStorySlot
                        : CharacterSlot.Online;
                }

                if (triggerSwitch && CanSafelySwitch())
                {
                    _wheelSelector.Reset();
                    _stateMachine.TryBeginSwitch(targetSlot, _config);
                }
            }
            catch (Exception ex)
            {
                _logger.Log(LogLevel.Error, $"OnTick unhandled exception: {ex.Message}");
            }
        }

        private void OnAborted(object sender, EventArgs e)
        {
            try
            {
                _stateMachine.AbortAndCleanup(_config);
                if (_config.PersistStateAcrossSessions)
                    _stateStore.PersistToDisk();
                _logger.Log(LogLevel.Info, "Script aborted; Story Mode & vanilla HUD restored.");
            }
            catch (Exception ex)
            {
                _logger.Log(LogLevel.Error, $"OnAborted cleanup error: {ex.Message}");
            }
        }

        private bool CanSafelySwitch()
        {
            if (Game.Player.IsDead || Game.IsCutsceneActive)
                return false;

            if (_stateMachine.CurrentMode == CharacterMode.Story && Game.IsMissionActive)
                return false;

            return true;
        }

        private void ReapplyOnlineColors()
        {
            RgbaColor onlineBlue = _config.OnlineBlueColor;
            if (_config.UsePocDataIniColor)
            {
                var pocColor = _pocBridge.GetConfiguredHudColor();
                if (pocColor.HasValue)
                    onlineBlue = pocColor.Value;
            }

            var colors = _hudPolicy.ComputeColorsForMode(CharacterMode.Online, onlineBlue, _config.ApplyPauseMenuAccent);
            _hudBridge.ApplyColors(colors);
            _hudBridge.SetMainPlayerBlipColor(CharacterMode.Online, CharacterSlot.Online);
        }

        private void DrawOnlineWheelSlotOverlay(bool isOnlineHovered)
        {
            RgbaColor blue = _config.OnlineBlueColor;
            Color textColor = isOnlineHovered
                ? Color.FromArgb(255, blue.R, blue.G, blue.B)
                : Color.FromArgb(215, 225, 235, 245);

            string label = isOnlineHovered
                ? $"> {_config.OnlineSlotLabel} <"
                : _config.OnlineSlotLabel;

            var element = new TextElement(
                label,
                new PointF(640f, 595f),
                isOnlineHovered ? 0.42f : 0.34f,
                textColor,
                Font.ChaletLondon,
                Alignment.Center,
                true,
                true);
            element.Draw();
        }

        private void DrawDebugOverlay()
        {
            string info = $"Mode: {_stateMachine.CurrentMode} | Slot: {_stateMachine.ActiveSlot} | Phase: {_stateMachine.Phase} | Hovered: {_wheelSelector.HoveredSlot?.ToString() ?? "None"}";
            var element = new TextElement(
                info,
                new PointF(20f, 20f),
                0.30f,
                Color.White,
                Font.ChaletLondon,
                Alignment.Left,
                true,
                true);
            element.Draw();
        }

        private static float GetControlAxisNormalized(Control control)
        {
            float value = Game.GetControlValueNormalized(control);
            return Math.Abs(value) >= 0.001f
                ? value
                : Game.GetDisabledControlValueNormalized(control);
        }

        private static bool IsAnyControlJustPressed(Control control) =>
            Game.IsControlJustPressed(control) ||
            Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)control);

        private static void DisableCharacterSwitchControls()
        {
            Game.DisableControlThisFrame(Control.CharacterWheel);
            Game.DisableControlThisFrame(Control.SelectCharacterMichael);
            Game.DisableControlThisFrame(Control.SelectCharacterFranklin);
            Game.DisableControlThisFrame(Control.SelectCharacterTrevor);
            Game.DisableControlThisFrame(Control.SelectCharacterMultiplayer);
        }
    }
}
