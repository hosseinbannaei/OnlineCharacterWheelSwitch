using System;
using System.IO;
using GTA;
using GTA.Native;
using GTA.UI;
using OnlineCharacterWheelSwitch.Core;
using Control = GTA.Control;

namespace OnlineCharacterWheelSwitch.Shvdn
{
    /// <summary>
    /// Minimal SHVDN3 Enhanced script: intercepts the 4th character wheel slot
    /// and pushes a feed notification ("we got the 4th slot") instead of triggering GTA Online.
    /// </summary>
    public sealed class OnlineSlotWheelScript : Script
    {
        private readonly WheelSelector _wheelSelector = new WheelSelector(axisThreshold: 0.25f);
        private readonly string _logPath;

        public OnlineSlotWheelScript()
        {
            string scriptsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scripts");
            if (!Directory.Exists(scriptsDir))
                scriptsDir = BaseDirectory;

            string dataDir = Path.Combine(scriptsDir, "OnlineCharacterWheelSwitch");
            Directory.CreateDirectory(dataDir);
            _logPath = Path.Combine(dataDir, "OnlineCharacterWheelSwitch.log");

            Interval = 0;
            Tick += OnTick;
            Aborted += OnAborted;

            Log("OnlineSlotWheelScript loaded (4th-slot notification test mode).");
        }

        private void OnTick(object sender, EventArgs e)
        {
            try
            {
                Ped playerPed = Game.Player.Character;
                if (playerPed == null || !playerPed.Exists())
                    return;

                // Never interfere with Story Mode missions or cutscenes (e.g. mission-forced switches).
                if (Game.IsMissionActive || Game.IsCutsceneActive)
                {
                    _wheelSelector.Reset();
                    return;
                }

                // Suppress vanilla 4th-slot GTA Online trigger in free-roam.
                Game.DisableControlThisFrame(Control.SelectCharacterMultiplayer);

                bool directFourthSlotPressed =
                    Game.IsControlJustPressed(Control.SelectCharacterMultiplayer) ||
                    Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.SelectCharacterMultiplayer);

                bool wheelOpen = Game.IsControlPressed(Control.CharacterWheel)
                    || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)Control.CharacterWheel);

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
                    Notification.PostTicker("we got the 4th slot", true, true);
                    Log($"Triggered 4th slot notification ({result.Reason}).");
                }
            }
            catch (Exception ex)
            {
                Log($"OnTick error: {ex.Message}");
            }
        }

        private void OnAborted(object sender, EventArgs e)
        {
            _wheelSelector.Reset();
            Log("OnlineSlotWheelScript aborted.");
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
                File.AppendAllText(_logPath, $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
            }
            catch
            {
                // Ignore logging IO errors inside game tick.
            }
        }
    }
}
