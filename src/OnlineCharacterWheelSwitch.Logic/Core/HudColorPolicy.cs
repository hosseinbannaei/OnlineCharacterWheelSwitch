using System.Collections.Generic;

namespace OnlineCharacterWheelSwitch.Logic
{
    /// <summary>
    /// Computes HUD color overrides so the user's chosen Sandbox icon/accent color
    /// only applies in Sandbox Mode, and vanilla Story Mode colors are restored on switch-back.
    /// </summary>
    public sealed class HudColorPolicy
    {
        public static readonly int[] ManagedHudColorIds =
        {
            143, // HudColor.Michael
            144, // HudColor.Franklin
            145, // HudColor.Trevor
            153, // HudColor.MichaelDark
            154, // HudColor.FranklinDark
            155, // HudColor.TrevorDark
            116, // HudColor.Freemode
            117  // HudColor.FreemodeDark
        };

        private readonly Dictionary<int, RgbaColor> _vanillaSnapshot = new Dictionary<int, RgbaColor>();

        public bool HasVanillaSnapshot => _vanillaSnapshot.Count > 0;

        public void CaptureVanillaSnapshot(IReadOnlyDictionary<int, RgbaColor> currentColors)
        {
            if (HasVanillaSnapshot || currentColors == null)
                return;

            foreach (int id in ManagedHudColorIds)
            {
                if (currentColors.TryGetValue(id, out var c))
                    _vanillaSnapshot[id] = c;
            }
        }

        public IReadOnlyDictionary<int, RgbaColor> ComputeColorsForMode(CharacterMode mode, RgbaColor sandboxColor)
        {
            if (mode == CharacterMode.Story)
            {
                return new Dictionary<int, RgbaColor>(_vanillaSnapshot);
            }

            RgbaColor dark = sandboxColor.Darken(0.65f);
            return new Dictionary<int, RgbaColor>
            {
                { 143, sandboxColor },
                { 144, sandboxColor },
                { 145, sandboxColor },
                { 153, dark },
                { 154, dark },
                { 155, dark },
                { 116, sandboxColor },
                { 117, dark },
            };
        }
    }
}
