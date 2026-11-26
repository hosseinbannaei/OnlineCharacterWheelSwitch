using System;
using System.Diagnostics;
using System.IO;
using GTA;
using GTA.Native;
using Control = GTA.Control;

namespace OnlineCharacterWheelSwitch.Logic
{
    /// <summary>
    /// Hot-reloadable mod logic entry point.
    /// Handles 4th-slot wheel detection, first-time Yes/No alert, Ponsonbys Boutique Creator,
    /// sky-zoom Story <-> Sandbox switches, custom icon/HUD colors, and Story/Sandbox isolation.
    /// </summary>
    public sealed class WheelLogicEntry
    {
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly WheelSelector _wheelSelector = new WheelSelector(axisThreshold: 0.25f);
        private readonly HudColorPolicy _hudPolicy = new HudColorPolicy();
        private readonly string _logPath;
        private readonly BoutiqueCreator _creator;
        private readonly ShvdnSandboxBridge _bridge;
        private readonly SwitchStateMachine _stateMachine;

        private WheelSlot _lastKnownStorySlot = WheelSlot.Michael;
        private long _lastEnforceMs;

        public WheelLogicEntry(string dataDir)
        {
            Directory.CreateDirectory(dataDir);
            _logPath = Path.Combine(dataDir, "OnlineCharacterWheelSwitch.log");
            string profilePath = Path.Combine(dataDir, "SandboxCharacter.ini");

            SwitchStateMachine sm = null;
            _creator = new BoutiqueCreator(
                onSave: draft => sm?.CompleteCreatorAndEnterSandbox(draft),
                onCancel: () => sm?.CancelCreator());
            _bridge = new ShvdnSandboxBridge(_creator);
            sm = new SwitchStateMachine(_bridge, _hudPolicy, profilePath);
            _stateMachine = sm;

            _bridge.CaptureVanillaHudColors(_hudPolicy);
            Log("WheelLogicEntry initialized (Alert + Ponsonbys Boutique Creator + Sky-Switch + Isolation).");
        }

        public void OnTick()
        {
            Ped playerPed = Game.Player.Character;
            if (playerPed == null || !playerPed.Exists())
                return;

            long nowMs = _clock.ElapsedMilliseconds;

            // If Creator is open, let it own camera/menu/controls cleanly.
            if (_stateMachine.Phase == SwitchPhase.CreatorActive)
            {
                _creator.Tick();
                return;
            }

            // If Alert or Sky-Switch is active, drive the state machine and lock switch controls.
            if (_stateMachine.IsBusy)
            {
                Game.DisableControlThisFrame(Control.CharacterWheel);
                Game.DisableControlThisFrame(Control.SelectCharacterMultiplayer);
                _stateMachine.Update(nowMs);
                return;
            }

            // Never interfere with Story Mode missions or cutscenes.
            if (Game.IsMissionActive || Game.IsCutsceneActive)
            {
                _wheelSelector.Reset();
                return;
            }

            UpdateLastKnownStorySlot(playerPed);

            // Enforce Sandbox HUD colors & Story isolation periodically while in Sandbox Mode.
            if (_stateMachine.CurrentMode == CharacterMode.Sandbox)
            {
                if (nowMs - _lastEnforceMs >= 500)
                {
                    _lastEnforceMs = nowMs;
                    _bridge.ApplyHudColors(CharacterMode.Sandbox, _stateMachine.Profile, _hudPolicy);
                    _bridge.ApplyModeIsolation(CharacterMode.Sandbox);
                }

                // Prevent vanilla selector from trying to switch off an MP ped via F5/F6/F7.
                Game.DisableControlThisFrame(Control.SelectCharacterMichael);
                Game.DisableControlThisFrame(Control.SelectCharacterFranklin);
                Game.DisableControlThisFrame(Control.SelectCharacterTrevor);
            }

            bool wheelOpen = Game.IsControlPressed(Control.CharacterWheel)
                || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)Control.CharacterWheel);

            bool directFourthSlotPressed = !wheelOpen && Game.IsControlJustPressed(Control.SelectCharacterMultiplayer);
            bool directMichael = _stateMachine.CurrentMode == CharacterMode.Sandbox && IsDisabledJustPressed(Control.SelectCharacterMichael);
            bool directFranklin = _stateMachine.CurrentMode == CharacterMode.Sandbox && IsDisabledJustPressed(Control.SelectCharacterFranklin);
            bool directTrevor = _stateMachine.CurrentMode == CharacterMode.Sandbox && IsDisabledJustPressed(Control.SelectCharacterTrevor);

            float wheelX = GetControlAxisNormalized(Control.WeaponWheelLeftRight);
            float wheelY = GetControlAxisNormalized(Control.WeaponWheelUpDown);
            float lookX = GetControlAxisNormalized(Control.LookLeftRight);
            float lookY = GetControlAxisNormalized(Control.LookUpDown);

            WheelSelectionResult result = _wheelSelector.Update(new WheelUpdateInput(
                wheelOpen,
                wheelX,
                wheelY,
                lookX,
                lookY,
                directFourthSlotPressed,
                _stateMachine.CurrentMode,
                directMichael,
                directFranklin,
                directTrevor));

            if (result.ShouldSwitch)
            {
                if (result.TargetSlot == WheelSlot.FourthSlot)
                    Game.DisableControlThisFrame(Control.SelectCharacterMultiplayer);

                Log($"Switch requested -> {result.TargetSlot} ({result.Reason}).");
                _stateMachine.RequestSwitch(result.TargetSlot, _lastKnownStorySlot, nowMs);
            }
        }

        public void OnUnload()
        {
            _wheelSelector.Reset();
            _bridge.DisposeAlert();
            _stateMachine.AbortAndCleanup();
            Log("WheelLogicEntry unloaded.");
        }

        private void UpdateLastKnownStorySlot(Ped ped)
        {
            uint h = (uint)ped.Model.Hash;
            if (h == (uint)PedHash.Michael) _lastKnownStorySlot = WheelSlot.Michael;
            else if (h == (uint)PedHash.Franklin || h == (uint)PedHash.Franklin02) _lastKnownStorySlot = WheelSlot.Franklin;
            else if (h == (uint)PedHash.Trevor) _lastKnownStorySlot = WheelSlot.Trevor;
        }

        private static bool IsDisabledJustPressed(Control control) =>
            Game.IsControlJustPressed(control) ||
            Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)control);

        private static float GetControlAxisNormalized(Control control)
        {
            float value = Game.GetControlValueNormalized(control);
            return Math.Abs(value) >= 0.001f
                ? value
                : Game.GetDisabledControlValueNormalized(control);
        }

        private void Log(string message)
        {
            try
            {
                File.AppendAllText(_logPath, $"[{DateTime.Now:HH:mm:ss}] [Logic] {message}{Environment.NewLine}");
            }
            catch
            {
                // Ignore logging IO errors inside game tick.
            }
        }
    }
}
