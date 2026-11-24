using System.Collections.Generic;

namespace OnlineCharacterWheelSwitch.Core
{
    public readonly struct BlipInfo
    {
        public int Handle { get; }
        public int SpriteId { get; }
        public int DisplayType { get; }
        public int CategoryType { get; }
        public bool IsPlayerBlip { get; }
        public bool IsWaypoint { get; }

        public BlipInfo(
            int handle,
            int spriteId,
            int displayType,
            int categoryType,
            bool isPlayerBlip,
            bool isWaypoint)
        {
            Handle = handle;
            SpriteId = spriteId;
            DisplayType = displayType;
            CategoryType = categoryType;
            IsPlayerBlip = isPlayerBlip;
            IsWaypoint = isWaypoint;
        }
    }

    /// <summary>
    /// Determines which map blips belong exclusively to Story Mode (missions, S&F,
    /// protagonist icons, SP safehouses/properties, SP personal vehicles) so they can
    /// be hidden while playing as the Online character and restored in Story Mode.
    /// </summary>
    public static class BlipIsolationClassifier
    {
        // BlipSprite integer IDs verified against ScriptHookVDotNet3.dll.
        private static readonly HashSet<int> StoryExclusiveSprites = new HashSet<int>
        {
            40,  // Safehouse
            66,  // StrangersAndFreaks
            76,  // Simeon
            77,  // Lester
            78,  // Michael
            79,  // Trevor
            80,  // TheJewelStoreJob
            84,  // Rampage
            86,  // Lamar
            88,  // Franklin
            89,  // Chinese
            96,  // BiolabHeist
            104, // ThePortOfLSHeist
            105, // TheBureauRaid
            106, // FIB
            107, // TheBigScore
            112, // Exile
            113, // TheSharmootaJob
            118, // ThePaletoScore
            120, // Solomon
            123, // Exile2
            124, // Michael2
            149, // Nigel
            197, // Yoga
            205, // Shrink
            206, // Epsilon
            207, // DevinDollarSign2
            208, // Trevor2
            209, // Trevor3
            210, // Franklin2
            211, // Franklin3
            214, // FranklinC
            267, // PropertyManagement
            269, // Altruist
            271, // OnMission
            273, // Chop
            280, // Friend
            293, // SimeonFamily
            350, // SafehouseForSale
            352, // MartinMadrazo
            355, // Devin
            363, // HeistSetup
            369, // GarageForSale
            370, // HelipadForSale
            371, // MarinaForSale
            372, // HangarForSale
            374, // Business
            375, // BusinessForSale
            381, // Barry
            382, // Dom
            383, // MaryAnn
            384, // Cletus
            385, // Josh
            386, // Minute
            387, // Omega
            388, // Tonya
            389, // Paparazzo
            400, // Abigail
            405, // Fanatic
            428, // Heist
            445, // LamarD
            465, // Random
            739, // Ron
            752  // SpaceshipPart
        };

        private static readonly HashSet<int> PersonalVehicleSprites = new HashSet<int>
        {
            225, // PersonalVehicleCar
            226  // PersonalVehicleBike
        };

        // BlipCategoryType.Property (3) / OwnedProperty (4) in SP
        private const int CategoryProperty = 3;
        private const int CategoryOwnedProperty = 4;

        public static bool ShouldHideInOnlineMode(in BlipInfo blip, ISet<int> knownOnlineBlipHandles)
        {
            if (blip.Handle == 0 || blip.DisplayType == 0)
                return false;

            if (blip.IsPlayerBlip || blip.IsWaypoint || blip.SpriteId == 8 || blip.SpriteId == 6)
                return false;

            if (knownOnlineBlipHandles != null && knownOnlineBlipHandles.Contains(blip.Handle))
                return false;

            if (StoryExclusiveSprites.Contains(blip.SpriteId))
                return true;

            if (PersonalVehicleSprites.Contains(blip.SpriteId))
                return true;

            if (blip.CategoryType == CategoryProperty || blip.CategoryType == CategoryOwnedProperty)
                return true;

            return false;
        }
    }
}
