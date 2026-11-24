using System.Collections.Generic;
using GTA;
using GTA.Native;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Shvdn
{
    public sealed class ShvdnHudBridge : IHudBridge
    {
        public void CaptureVanillaColorsIfNeeded(HudColorPolicy policy)
        {
            if (policy == null || policy.HasSnapshot)
                return;

            var captured = new Dictionary<int, RgbaColor>();
            foreach (int id in HudColorIds.GetAllTrackedIds())
            {
                var r = new OutputArgument();
                var g = new OutputArgument();
                var b = new OutputArgument();
                var a = new OutputArgument();
                Function.Call(Hash.GET_HUD_COLOUR, id, r, g, b, a);
                captured[id] = new RgbaColor(
                    ClampByte(r.GetResult<int>()),
                    ClampByte(g.GetResult<int>()),
                    ClampByte(b.GetResult<int>()),
                    ClampByte(a.GetResult<int>()));
            }

            policy.RecordVanillaSnapshot(captured);
        }

        public void ApplyColors(IReadOnlyDictionary<int, RgbaColor> colors)
        {
            if (colors == null)
                return;

            foreach (var kv in colors)
            {
                RgbaColor c = kv.Value;
                Function.Call(Hash.REPLACE_HUD_COLOUR_WITH_RGBA, kv.Key, (int)c.R, (int)c.G, (int)c.B, (int)c.A);
            }
        }

        public void SetMainPlayerBlipColor(CharacterMode mode, CharacterSlot slot)
        {
            int blipHandle = Function.Call<int>(Hash.GET_MAIN_PLAYER_BLIP_ID);
            if (!Function.Call<bool>(Hash.DOES_BLIP_EXIST, blipHandle))
                return;

            int colorValue = mode == CharacterMode.Online
                ? (int)BlipColor.Blue
                : (int)BlipColor.White;

            Function.Call(Hash.SET_BLIP_COLOUR, blipHandle, colorValue);
        }

        private static byte ClampByte(int value) =>
            value < 0 ? (byte)0 : (value > 255 ? (byte)255 : (byte)value);
    }
}
