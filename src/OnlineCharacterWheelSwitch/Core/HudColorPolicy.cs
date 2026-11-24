using System.Collections.Generic;

namespace OnlineCharacterWheelSwitch.Core
{
    public static class HudColorIds
    {
        public const int Freemode = 116;
        public const int PauseSingleplayer = 122;
        public const int FreemodeDark = 123;

        public const int Michael = 143;
        public const int Franklin = 144;
        public const int Trevor = 145;

        public const int MichaelDark = 153;
        public const int FranklinDark = 154;
        public const int TrevorDark = 155;

        public const int ControllerMichael = 171;
        public const int ControllerFranklin = 172;
        public const int ControllerTrevor = 173;

        public static readonly int[] CharacterPrimaryIds =
        {
            Michael, Franklin, Trevor,
            ControllerMichael, ControllerFranklin, ControllerTrevor
        };

        public static readonly int[] CharacterDarkIds =
        {
            MichaelDark, FranklinDark, TrevorDark
        };

        public static readonly int[] PauseAccentPrimaryIds =
        {
            Freemode, PauseSingleplayer
        };

        public static readonly int[] PauseAccentDarkIds =
        {
            FreemodeDark
        };

        public static IReadOnlyList<int> GetAllTrackedIds() => new[]
        {
            Michael, Franklin, Trevor,
            MichaelDark, FranklinDark, TrevorDark,
            ControllerMichael, ControllerFranklin, ControllerTrevor,
            Freemode, FreemodeDark, PauseSingleplayer
        };
    }

    /// <summary>
    /// Stores vanilla HUD RGBA values captured prior to Online overrides and computes
    /// exact color maps for Online Mode (Online Blue) vs Story Mode (vanilla restore).
    /// </summary>
    public sealed class HudColorPolicy
    {
        private static readonly Dictionary<int, RgbaColor> VanillaDefaults = new Dictionary<int, RgbaColor>
        {
            { HudColorIds.Michael, new RgbaColor(101, 180, 212, 255) },
            { HudColorIds.Franklin, new RgbaColor(171, 237, 171, 255) },
            { HudColorIds.Trevor, new RgbaColor(255, 163, 87, 255) },
            { HudColorIds.MichaelDark, new RgbaColor(50, 90, 106, 255) },
            { HudColorIds.FranklinDark, new RgbaColor(85, 118, 85, 255) },
            { HudColorIds.TrevorDark, new RgbaColor(127, 81, 43, 255) },
            { HudColorIds.ControllerMichael, new RgbaColor(101, 180, 212, 255) },
            { HudColorIds.ControllerFranklin, new RgbaColor(171, 237, 171, 255) },
            { HudColorIds.ControllerTrevor, new RgbaColor(255, 163, 87, 255) },
            { HudColorIds.Freemode, new RgbaColor(45, 110, 185, 255) },
            { HudColorIds.FreemodeDark, new RgbaColor(22, 55, 92, 255) },
            { HudColorIds.PauseSingleplayer, new RgbaColor(240, 200, 80, 255) }
        };

        private readonly Dictionary<int, RgbaColor> _vanillaSnapshot = new Dictionary<int, RgbaColor>();

        public bool HasSnapshot => _vanillaSnapshot.Count > 0;

        public void RecordVanillaSnapshot(IReadOnlyDictionary<int, RgbaColor> capturedColors)
        {
            if (capturedColors == null)
                return;

            foreach (var kv in capturedColors)
            {
                if (!_vanillaSnapshot.ContainsKey(kv.Key))
                    _vanillaSnapshot[kv.Key] = kv.Value;
            }
        }

        public bool TryGetVanillaColor(int hudColorId, out RgbaColor color) =>
            _vanillaSnapshot.TryGetValue(hudColorId, out color) ||
            VanillaDefaults.TryGetValue(hudColorId, out color);

        public IReadOnlyDictionary<int, RgbaColor> ComputeColorsForMode(
            CharacterMode mode,
            RgbaColor onlineBlue,
            bool applyPauseMenuAccent)
        {
            var result = new Dictionary<int, RgbaColor>();

            if (mode == CharacterMode.Story)
            {
                foreach (var kv in VanillaDefaults)
                    result[kv.Key] = _vanillaSnapshot.TryGetValue(kv.Key, out var captured) ? captured : kv.Value;
                foreach (var kv in _vanillaSnapshot)
                    result[kv.Key] = kv.Value;
                return result;
            }

            RgbaColor darkBlue = onlineBlue.ScaleRgb(0.55f);

            foreach (int id in HudColorIds.CharacterPrimaryIds)
                result[id] = onlineBlue;

            foreach (int id in HudColorIds.CharacterDarkIds)
                result[id] = darkBlue;

            if (applyPauseMenuAccent)
            {
                foreach (int id in HudColorIds.PauseAccentPrimaryIds)
                    result[id] = onlineBlue;

                foreach (int id in HudColorIds.PauseAccentDarkIds)
                    result[id] = darkBlue;
            }
            else
            {
                // Keep pause accent vanilla if user opted out of pause menu accent coloring.
                foreach (int id in HudColorIds.PauseAccentPrimaryIds)
                {
                    if (_vanillaSnapshot.TryGetValue(id, out var vanilla))
                        result[id] = vanilla;
                }
                foreach (int id in HudColorIds.PauseAccentDarkIds)
                {
                    if (_vanillaSnapshot.TryGetValue(id, out var vanilla))
                        result[id] = vanilla;
                }
            }

            return result;
        }
    }
}
