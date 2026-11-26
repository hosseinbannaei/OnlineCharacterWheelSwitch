using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using LemonUI;
using LemonUI.Menus;

namespace OnlineCharacterWheelSwitch.Logic
{
    /// <summary>
    /// LemonUI.SHVDN3 Character Creator hosted inside Ponsonbys Boutique (Rockford Hills).
    /// Allows customizing Gender, Heritage, Face Features, Hair, Beard/Eyebrows, Outfit,
    /// and Theme/Icon Color with live camera zoom and preview.
    /// </summary>
    public sealed class BoutiqueCreator
    {
        private readonly Action<SandboxCharacterProfile> _onSave;
        private readonly Action _onCancel;

        private ObjectPool _pool;
        private NativeMenu _menu;
        private Camera _cam;
        private SandboxCharacterProfile _draft;
        private bool _isFaceZoom = true;
        private bool _isActive;

        public bool IsActive => _isActive;

        public BoutiqueCreator(Action<SandboxCharacterProfile> onSave, Action onCancel)
        {
            _onSave = onSave;
            _onCancel = onCancel;
        }

        public void Enter(SandboxCharacterProfile initialProfile)
        {
            _draft = SandboxCharacterProfile.Deserialize(initialProfile.Serialize());
            _isFaceZoom = true;
            _isActive = true;

            // Ensure MP ped model is loaded and placed inside Ponsonbys Boutique
            SwapToDraftGenderModel();
            Ped ped = Game.Player.Character;
            if (ped != null && ped.Exists())
            {
                ped.Position = new Vector3(
                    SandboxCharacterProfile.BoutiqueCreatorCoords.X,
                    SandboxCharacterProfile.BoutiqueCreatorCoords.Y,
                    SandboxCharacterProfile.BoutiqueCreatorCoords.Z);
                ped.Heading = SandboxCharacterProfile.BoutiqueCreatorHeading;
                ped.IsPositionFrozen = true;
                PedAppearanceApplier.ApplyToPed(ped, _draft);
            }

            SetupCamera();
            BuildMenu();
            _menu.Visible = true;
        }

        public void Exit()
        {
            _isActive = false;
            if (_menu != null)
                _menu.Visible = false;
            _pool = null;
            _menu = null;

            if (_cam != null)
            {
                _cam.IsActive = false;
                _cam.Delete();
                _cam = null;
            }
            World.RenderingCamera = null;

            Ped ped = Game.Player.Character;
            if (ped != null && ped.Exists())
                ped.IsPositionFrozen = false;
        }

        public void Tick()
        {
            if (!_isActive || _pool == null || _menu == null)
                return;

            Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
            Game.DisableAllControlsThisFrame();

            _pool.Process();

            if (!_menu.Visible && _isActive)
            {
                // User pressed Back/Esc from top-level menu -> treat as Cancel
                _onCancel?.Invoke();
            }
        }

        private void BuildMenu()
        {
            _pool = new ObjectPool();
            _menu = new NativeMenu("SANDBOX", "Ponsonbys Boutique Creator")
            {
                CloseOnInvalidClick = false
            };
            _pool.Add(_menu);

            // 1. Gender
            var genderItem = new NativeListItem<string>("Gender", "Choose Male or Female MP model", "Male", "Female")
            {
                SelectedIndex = _draft.Gender == "F" ? 1 : 0
            };
            genderItem.ItemChanged += (_, __) =>
            {
                _draft.Gender = genderItem.SelectedIndex == 1 ? "F" : "M";
                SwapToDraftGenderModel();
                RefreshPed();
            };
            _menu.Add(genderItem);

            // 2. Heritage Mom / Dad / Mix
            var momItem = new NativeListItem<int>("Heritage: Mom", "Mother face preset (0-45)", Range(0, 45))
            {
                SelectedIndex = ClampIndex(_draft.MomIndex, 46)
            };
            momItem.ItemChanged += (_, __) => { _draft.MomIndex = momItem.SelectedItem; RefreshPed(); };
            _menu.Add(momItem);

            var dadItem = new NativeListItem<int>("Heritage: Dad", "Father face preset (0-45)", Range(0, 45))
            {
                SelectedIndex = ClampIndex(_draft.DadIndex, 46)
            };
            dadItem.ItemChanged += (_, __) => { _draft.DadIndex = dadItem.SelectedItem; RefreshPed(); };
            _menu.Add(dadItem);

            var shapeItem = new NativeListItem<int>("Face Resemblance (%)", "0% = Mom, 100% = Dad", RangeStep(0, 100, 10))
            {
                SelectedIndex = ClampIndex((int)Math.Round(_draft.ShapeMix * 10f), 11)
            };
            shapeItem.ItemChanged += (_, __) => { _draft.ShapeMix = shapeItem.SelectedItem / 100f; RefreshPed(); };
            _menu.Add(shapeItem);

            var skinItem = new NativeListItem<int>("Skin Tone Mix (%)", "0% = Mom, 100% = Dad", RangeStep(0, 100, 10))
            {
                SelectedIndex = ClampIndex((int)Math.Round(_draft.SkinMix * 10f), 11)
            };
            skinItem.ItemChanged += (_, __) => { _draft.SkinMix = skinItem.SelectedItem / 100f; RefreshPed(); };
            _menu.Add(skinItem);

            // 3. Eyes, Hair, Facial Hair, Eyebrows
            var eyeItem = new NativeListItem<int>("Eye Color", "Eye iris preset (0-31)", Range(0, 31))
            {
                SelectedIndex = ClampIndex(_draft.EyeColor, 32)
            };
            eyeItem.ItemChanged += (_, __) => { _draft.EyeColor = eyeItem.SelectedItem; RefreshPed(); };
            _menu.Add(eyeItem);

            var hairItem = new NativeListItem<int>("Hair Style", "Hairstyle drawable index (0-24)", Range(0, 24))
            {
                SelectedIndex = ClampIndex(_draft.HairStyle, 25)
            };
            hairItem.ItemChanged += (_, __) => { _draft.HairStyle = hairItem.SelectedItem; RefreshPed(); };
            _menu.Add(hairItem);

            var hairColItem = new NativeListItem<int>("Hair Color", "Hair dye index (0-63)", Range(0, 63))
            {
                SelectedIndex = ClampIndex(_draft.HairColor, 64)
            };
            hairColItem.ItemChanged += (_, __) =>
            {
                _draft.HairColor = hairColItem.SelectedItem;
                _draft.HairHighlight = hairColItem.SelectedItem;
                RefreshPed();
            };
            _menu.Add(hairColItem);

            var beardItem = new NativeListItem<int>("Facial Hair", "-1 = Clean Shaven, 0-28 = Styles", Range(-1, 28))
            {
                SelectedIndex = ClampIndex(_draft.BeardStyle + 1, 30)
            };
            beardItem.ItemChanged += (_, __) => { _draft.BeardStyle = beardItem.SelectedItem - 0; RefreshPed(); };
            _menu.Add(beardItem);

            var browItem = new NativeListItem<int>("Eyebrows", "Eyebrow style (0-33)", Range(0, 33))
            {
                SelectedIndex = ClampIndex(_draft.EyebrowStyle, 34)
            };
            browItem.ItemChanged += (_, __) => { _draft.EyebrowStyle = browItem.SelectedItem; RefreshPed(); };
            _menu.Add(browItem);

            // 4. Starter Outfit
            var outfitItem = new NativeListItem<string>("Starter Outfit", "Ponsonbys curated outfit", PedAppearanceApplier.OutfitPresetNames)
            {
                SelectedIndex = ClampIndex(_draft.OutfitPresetIndex, PedAppearanceApplier.OutfitPresetNames.Length)
            };
            outfitItem.ItemChanged += (_, __) => { _draft.OutfitPresetIndex = outfitItem.SelectedIndex; RefreshPed(); };
            _menu.Add(outfitItem);

            // 5. Icon / Theme Color Picker
            string[] colorNames = new string[SandboxCharacterProfile.ColorPresets.Length];
            for (int i = 0; i < colorNames.Length; i++)
                colorNames[i] = SandboxCharacterProfile.ColorPresets[i].Name;

            var colorItem = new NativeListItem<string>("Icon & HUD Color", "Color for your Sandbox icons & HUD accents", colorNames)
            {
                SelectedIndex = ClampIndex(_draft.ColorPresetIndex, colorNames.Length)
            };
            colorItem.ItemChanged += (_, __) =>
            {
                _draft.ColorPresetIndex = colorItem.SelectedIndex;
                UpdateBannerColor();
            };
            _menu.Add(colorItem);

            // 6. Camera Zoom Toggle
            var camItem = new NativeItem("Toggle Camera (Face / Full Body)", "Switch between close-up and full-body preview");
            camItem.Activated += (_, __) =>
            {
                _isFaceZoom = !_isFaceZoom;
                SetupCamera();
            };
            _menu.Add(camItem);

            // 7. Save & Enter Sandbox
            var saveItem = new NativeItem("~g~Save & Enter Sandbox", "Save character to SandboxCharacter.ini and begin");
            saveItem.Activated += (_, __) => _onSave?.Invoke(_draft);
            _menu.Add(saveItem);

            // 8. Cancel
            var cancelItem = new NativeItem("~r~Cancel", "Return to Story Mode without saving");
            cancelItem.Activated += (_, __) => _onCancel?.Invoke();
            _menu.Add(cancelItem);

            UpdateBannerColor();
        }

        private void UpdateBannerColor()
        {
            if (_menu == null)
                return;
            RgbaColor c = _draft.EffectiveIconColor;
            _menu.Banner.Color = Color.FromArgb(255, c.R, c.G, c.B);
        }

        private void SwapToDraftGenderModel()
        {
            Model model = new Model(_draft.Gender == "F" ? PedHash.FreemodeFemale01 : PedHash.FreemodeMale01);
            if (!model.IsLoaded)
                model.Request(1500);
            if (model.IsLoaded)
            {
                Vector3 pos = new Vector3(
                    SandboxCharacterProfile.BoutiqueCreatorCoords.X,
                    SandboxCharacterProfile.BoutiqueCreatorCoords.Y,
                    SandboxCharacterProfile.BoutiqueCreatorCoords.Z);
                Game.Player.ChangeModel(model);
                Ped ped = Game.Player.Character;
                if (ped != null && ped.Exists())
                {
                    ped.Position = pos;
                    ped.Heading = SandboxCharacterProfile.BoutiqueCreatorHeading;
                    ped.IsPositionFrozen = true;
                }
            }
        }

        private void RefreshPed()
        {
            Ped ped = Game.Player.Character;
            if (ped != null && ped.Exists())
                PedAppearanceApplier.ApplyToPed(ped, _draft);
        }

        private void SetupCamera()
        {
            Ped ped = Game.Player.Character;
            if (ped == null || !ped.Exists())
                return;

            if (_cam == null)
            {
                _cam = World.CreateCamera(GameplayCamera.Position, Vector3.Zero, 40f);
            }

            Vector3 forward = ped.ForwardVector;
            if (_isFaceZoom)
            {
                Vector3 headPos = ped.Position + new Vector3(0f, 0f, 0.62f);
                _cam.Position = headPos + forward * 0.95f + ped.RightVector * 0.15f;
                _cam.PointAt(headPos);
                _cam.FieldOfView = 35f;
            }
            else
            {
                Vector3 bodyPos = ped.Position + new Vector3(0f, 0f, 0.15f);
                _cam.Position = bodyPos + forward * 2.25f + ped.RightVector * 0.30f;
                _cam.PointAt(bodyPos);
                _cam.FieldOfView = 45f;
            }

            _cam.IsActive = true;
            World.RenderingCamera = _cam;
        }

        private static int[] Range(int min, int max)
        {
            int[] arr = new int[max - min + 1];
            for (int i = 0; i < arr.Length; i++) arr[i] = min + i;
            return arr;
        }

        private static int[] RangeStep(int min, int max, int step)
        {
            var list = new List<int>();
            for (int v = min; v <= max; v += step) list.Add(v);
            return list.ToArray();
        }

        private static int ClampIndex(int value, int count)
        {
            if (count <= 0) return 0;
            if (value < 0) return 0;
            if (value >= count) return count - 1;
            return value;
        }
    }
}
