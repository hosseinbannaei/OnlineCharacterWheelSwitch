using System;
using System.IO;
using GTA;
using GTA.Native;
using GTA.UI;
using Control = GTA.Control;

namespace OnlineCharacterWheelSwitch.Logic
{
    /// <summary>
    /// Hot-reloadable mod logic entry point. Rebuilt and reloaded in-memory without restarting GTA V.
    /// </summary>
    public sealed class WheelLogicEntry
    {
        private readonly WheelSelector _wheelSelector = new WheelSelector(axisThreshold: 0.25f);
        private readonly string _logPath;
        private bool _loggedWheelPress;

        public WheelLogicEntry(string dataDir)
        {
            Directory.CreateDirectory(dataDir);
            _logPath = Path.Combine(dataDir, "OnlineCharacterWheelSwitch.log");
            Log("WheelLogicEntry initialized (4th-slot notification test mode).");
        }

        public void OnTick()
        {
            Ped playerPed = Game.Player.Character;
            if (playerPed == null || !playerPed.Exists())
                return;

            // Never interfere with Story Mode missions or cutscenes.
            if (Game.IsMissionActive || Game.IsCutsceneActive)
            {
                _wheelSelector.Reset();
                _loggedWheelPress = false;
                return;
            }

            bool wheelOpen = Game.IsControlPressed(Control.CharacterWheel)
                || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)Control.CharacterWheel);

            if (wheelOpen && !_loggedWheelPress)
            {
                _loggedWheelPress = true;
                bool hudWheel = Function.Call<bool>(Hash.HUD_SHOWING_CHARACTER_SWITCH_SELECTION);
                bool ctrlEnabled = Game.IsControlEnabled(Control.CharacterWheel);
                bool mpEnabled = Game.IsControlEnabled(Control.SelectCharacterMultiplayer);
                Log($"Alt/Wheel pressed | hudWheel={hudWheel}, ctrlEnabled={ctrlEnabled}, mpEnabled={mpEnabled}, ped={playerPed.Model.Hash}");
            }
            else if (!wheelOpen)
            {
                _loggedWheelPress = false;
            }

            // Only suppress SelectCharacterMultiplayer while the wheel is on the 4th slot (or when wheel is open)
            // so we never interfere with normal wheel opening.
            if (_wheelSelector.HoveredSlot == WheelSlot.FourthSlot)
            {
                Game.DisableControlThisFrame(Control.SelectCharacterMultiplayer);
            }

            bool directFourthSlotPressed =
                Game.IsControlJustPressed(Control.SelectCharacterMultiplayer) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.SelectCharacterMultiplayer);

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
                directFourthSlotPressed));

            if (result.SelectedFourthSlot)
            {
                Game.DisableControlThisFrame(Control.SelectCharacterMultiplayer);
                Notification.PostTicker("we got the 4th slot", true, true);
                Log($"Triggered 4th slot notification ({result.Reason}).");
            }
        }

        public void OnUnload()
        {
            _wheelSelector.Reset();
            Log("WheelLogicEntry unloaded.");
        }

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
