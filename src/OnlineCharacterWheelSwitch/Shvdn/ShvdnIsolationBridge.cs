using System.Collections.Generic;
using GTA;
using GTA.Native;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Shvdn
{
    public sealed class ShvdnIsolationBridge : IIsolationBridge
    {
        private readonly ShvdnPocBridge _pocBridge;
        private readonly Dictionary<int, int> _hiddenStoryBlips = new Dictionary<int, int>();

        public ShvdnIsolationBridge(ShvdnPocBridge pocBridge)
        {
            _pocBridge = pocBridge;
        }

        public void ApplyOnlineIsolation(ModConfig config)
        {
            if (config.DisableStoryMissionsInOnline)
                Function.Call(Hash.SET_MISSION_FLAG, true);

            if (config.DisableRandomEventsInOnline)
                Function.Call(Hash.SET_RANDOM_EVENT_FLAG, false);

            if (config.LockSpecialAbilityInOnline)
            {
                Function.Call(Hash.SET_ABILITY_BAR_VISIBILITY, false);
                Game.Player.IsSpecialAbilityEnabled = false;
            }

            if (config.HideStoryBlipsInOnline)
                HideStoryBlips();
        }

        public void TickOnlineEnforcement(ModConfig config, bool runPeriodicScan)
        {
            if (config.DisableRandomEventsInOnline)
                Function.Call(Hash.SUPRESS_RANDOM_EVENT_THIS_FRAME);

            if (config.LockSpecialAbilityInOnline)
                Function.Call(Hash.SET_ABILITY_BAR_VISIBILITY, false);

            if (runPeriodicScan && config.HideStoryBlipsInOnline)
                HideStoryBlips();
        }

        public void ApplyStoryIsolation(ModConfig config)
        {
            Function.Call(Hash.SET_MISSION_FLAG, false);
            Function.Call(Hash.SET_RANDOM_EVENT_FLAG, true);
            Function.Call(Hash.SET_ABILITY_BAR_VISIBILITY, true);
            Game.Player.IsSpecialAbilityEnabled = true;

            RestoreHiddenStoryBlips();
        }

        private void HideStoryBlips()
        {
            ISet<int> onlineBlips = _pocBridge.GetKnownOnlineBlipHandles();
            int playerBlipHandle = Function.Call<int>(Hash.GET_MAIN_PLAYER_BLIP_ID);

            foreach (Blip blip in World.GetAllBlips())
            {
                if (blip == null || !blip.Exists())
                    continue;

                int handle = blip.Handle;
                int display = Function.Call<int>(Hash.GET_BLIP_INFO_ID_DISPLAY, handle);
                var info = new BlipInfo(
                    handle,
                    (int)blip.Sprite,
                    display,
                    (int)blip.CategoryType,
                    handle == playerBlipHandle,
                    blip.Sprite == BlipSprite.Waypoint);

                if (BlipIsolationClassifier.ShouldHideInOnlineMode(info, onlineBlips))
                {
                    if (!_hiddenStoryBlips.ContainsKey(handle))
                        _hiddenStoryBlips[handle] = display;

                    Function.Call(Hash.SET_BLIP_DISPLAY, handle, 0);
                }
            }
        }

        private void RestoreHiddenStoryBlips()
        {
            foreach (var kv in _hiddenStoryBlips)
            {
                if (Function.Call<bool>(Hash.DOES_BLIP_EXIST, kv.Key))
                {
                    Function.Call(Hash.SET_BLIP_DISPLAY, kv.Key, kv.Value);
                }
            }
            _hiddenStoryBlips.Clear();
        }
    }
}
