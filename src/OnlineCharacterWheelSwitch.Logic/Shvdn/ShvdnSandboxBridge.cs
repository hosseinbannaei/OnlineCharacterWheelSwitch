using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using Control = GTA.Control;

namespace OnlineCharacterWheelSwitch.Logic
{
    /// <summary>
    /// SHVDN3 Enhanced native adapter for sky-zoom switches, custom HUD colors,
    /// Story/Sandbox blip & mission isolation, and the first-time Rockstar Yes/No alert.
    /// </summary>
    public sealed class ShvdnSandboxBridge : ISandboxBridge
    {
        private readonly BoutiqueCreator _creator;
        private readonly List<int> _hiddenStoryBlips = new List<int>();
        private Scaleform _alertScaleform;

        public ShvdnSandboxBridge(BoutiqueCreator creator)
        {
            _creator = creator;
        }

        public Vector3Data GetPlayerPosition()
        {
            Ped ped = Game.Player.Character;
            if (ped == null || !ped.Exists())
                return Vector3Data.Zero;
            Vector3 p = ped.Position;
            return new Vector3Data(p.X, p.Y, p.Z);
        }

        public float GetPlayerHeading() =>
            Game.Player.Character?.Heading ?? 0f;

        public int GetPlayerHealth() =>
            Game.Player.Character?.Health ?? 200;

        public int GetPlayerArmor() =>
            Game.Player.Character?.Armor ?? 0;

        public void StartSwitchAscent(Vector3Data fromPos, Vector3Data toPos)
        {
            int switchType = Function.Call<int>(
                Hash.GET_IDEAL_PLAYER_SWITCH_TYPE,
                fromPos.X, fromPos.Y, fromPos.Z,
                toPos.X, toPos.Y, toPos.Z);
            if (switchType < 1 || switchType > 3)
                switchType = 2;

            Ped ped = Game.Player.Character;
            if (ped != null && ped.Exists())
                Function.Call(Hash.SWITCH_TO_MULTI_FIRSTPART, ped.Handle, 0, switchType);
        }

        public bool IsSwitchAscentFinished() =>
            Function.Call<bool>(Hash.IS_SWITCH_TO_MULTI_FIRSTPART_FINISHED);

        public void BeginLoadScene(Vector3Data pos)
        {
            Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, pos.X, pos.Y, pos.Z, 120f, 0);
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, pos.X, pos.Y, pos.Z);
        }

        public void StopLoadScene()
        {
            Function.Call(Hash.NEW_LOAD_SCENE_STOP);
        }

        public void RequestModel(WheelSlot targetSlot, string sandboxGender)
        {
            Model model = ResolveModel(targetSlot, sandboxGender);
            model.Request();
        }

        public bool IsModelLoaded(WheelSlot targetSlot, string sandboxGender)
        {
            Model model = ResolveModel(targetSlot, sandboxGender);
            return model.IsLoaded;
        }

        public bool ApplyPlayerModelAndState(
            WheelSlot targetSlot,
            SandboxCharacterProfile profile,
            Vector3Data pos,
            float heading,
            int health,
            int armor)
        {
            Model model = ResolveModel(targetSlot, profile.Gender);
            if (!model.IsValid)
                return false;
            if (!model.IsLoaded)
                model.Request(1500);
            if (!model.IsLoaded)
                return false;

            Game.Player.ChangeModel(model);
            Ped ped = Game.Player.Character;
            if (ped == null || !ped.Exists())
                return false;

            ped.Position = new Vector3(pos.X, pos.Y, pos.Z);
            ped.Heading = heading;
            ped.Health = health > 0 ? health : 200;
            ped.Armor = armor >= 0 ? armor : 0;

            if (targetSlot == WheelSlot.FourthSlot)
            {
                PedAppearanceApplier.ApplyToPed(ped, profile);
            }
            return true;
        }

        public void StartSwitchDescent()
        {
            Ped ped = Game.Player.Character;
            if (ped != null && ped.Exists())
                Function.Call(Hash.SWITCH_TO_MULTI_SECONDPART, ped.Handle);
        }

        public bool IsSwitchInProgress() =>
            Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);

        public void AbortSwitchFailsafe()
        {
            if (IsSwitchInProgress())
                Function.Call(Hash.STOP_PLAYER_SWITCH);
        }

        public void CaptureVanillaHudColors(HudColorPolicy policy)
        {
            if (policy.HasVanillaSnapshot)
                return;

            var snapshot = new Dictionary<int, RgbaColor>();
            foreach (int id in HudColorPolicy.ManagedHudColorIds)
            {
                var r = new OutputArgument();
                var g = new OutputArgument();
                var b = new OutputArgument();
                var a = new OutputArgument();
                Function.Call(Hash.GET_HUD_COLOUR, id, r, g, b, a);
                snapshot[id] = new RgbaColor(r.GetResult<int>(), g.GetResult<int>(), b.GetResult<int>(), a.GetResult<int>());
            }
            policy.CaptureVanillaSnapshot(snapshot);
        }

        public void ApplyHudColors(CharacterMode mode, SandboxCharacterProfile profile, HudColorPolicy policy)
        {
            CaptureVanillaHudColors(policy);
            var colors = policy.ComputeColorsForMode(mode, profile.EffectiveIconColor);
            foreach (var kv in colors)
            {
                Function.Call(Hash.REPLACE_HUD_COLOUR_WITH_RGBA, kv.Key, kv.Value.R, kv.Value.G, kv.Value.B, kv.Value.A);
            }
        }

        public void ApplyModeIsolation(CharacterMode mode)
        {
            bool isSandbox = mode == CharacterMode.Sandbox;
            Function.Call(Hash.SET_MISSION_FLAG, isSandbox);
            Function.Call(Hash.SET_RANDOM_EVENT_FLAG, !isSandbox);

            if (isSandbox)
            {
                HideStoryBlips();
            }
            else
            {
                RestoreHiddenStoryBlips();
            }
        }

        public AlertResponse TickFirstTimeAlert()
        {
            Game.DisableAllControlsThisFrame();
            Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);

            if (_alertScaleform == null)
            {
                _alertScaleform = new Scaleform("POPUP_WARNING");
                _alertScaleform.CallFunction(
                    "SHOW_POPUP_WARNING",
                    500.0,
                    "SANDBOX CHARACTER",
                    "You are switching to a separate Sandbox Character outside of Story Mode. You will need to create your own character first.",
                    "Press Enter / A to Create Character   |   Press Esc / B to Cancel",
                    true,
                    0);
            }

            _alertScaleform.Render2D();

            bool confirm =
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.FrontendAccept) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.CursorAccept);

            bool cancel =
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.FrontendCancel) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Control.CursorCancel);

            if (confirm)
            {
                DisposeAlert();
                return AlertResponse.Confirm;
            }
            if (cancel)
            {
                DisposeAlert();
                return AlertResponse.Cancel;
            }
            return AlertResponse.None;
        }

        public void EnterBoutiqueCreator(SandboxCharacterProfile profile) =>
            _creator.Enter(profile);

        public void ExitBoutiqueCreator() =>
            _creator.Exit();

        public void ShowNotification(string message) =>
            Notification.PostTicker(message, true, true);

        public void DisposeAlert()
        {
            _alertScaleform?.Dispose();
            _alertScaleform = null;
        }

        private void HideStoryBlips()
        {
            foreach (Blip blip in World.GetAllBlips())
            {
                if (blip == null || !blip.Exists())
                    continue;
                if (BlipIsolationClassifier.Classify((int)blip.Sprite, (int)blip.Color) == BlipCategory.StoryModeOnly)
                {
                    if (blip.Alpha > 0)
                    {
                        blip.Alpha = 0;
                        if (!_hiddenStoryBlips.Contains(blip.Handle))
                            _hiddenStoryBlips.Add(blip.Handle);
                    }
                }
            }
        }

        private void RestoreHiddenStoryBlips()
        {
            foreach (int handle in _hiddenStoryBlips)
            {
                if (Function.Call<bool>(Hash.DOES_BLIP_EXIST, handle))
                    Function.Call(Hash.SET_BLIP_ALPHA, handle, 255);
            }
            _hiddenStoryBlips.Clear();
        }

        private static Model ResolveModel(WheelSlot slot, string gender) => slot switch
        {
            WheelSlot.Michael => new Model(PedHash.Michael),
            WheelSlot.Franklin => new Model(PedHash.Franklin),
            WheelSlot.Trevor => new Model(PedHash.Trevor),
            _ => new Model(gender == "F" ? PedHash.FreemodeFemale01 : PedHash.FreemodeMale01)
        };
    }
}
