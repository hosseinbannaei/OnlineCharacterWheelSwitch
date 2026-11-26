using System.Collections.Generic;

namespace OnlineCharacterWheelSwitch.Logic
{
    public enum BlipCategory
    {
        KeepVisible = 0,
        StoryModeOnly = 1
    }

    /// <summary>
    /// Classifies map blips so Story Mode missions, Strangers & Freaks, protagonists, and safehouses
    /// are hidden while playing as the Sandbox Character, and restored when switching back to Story Mode.
    /// </summary>
    public static class BlipIsolationClassifier
    {
        // Story-specific sprites: Michael(49), Franklin(50), Trevor(51)? Actually in GTA V:
        // 66 = Strangers & Freaks ('?'), 40 = Safehouse, 108/109/110/111/112 = Story/Heist/Protagonist markers,
        // 106/107 = Lester/Mission, 77/78/79/80 = Story missions/letters
        private static readonly HashSet<int> StorySprites = new HashSet<int>
        {
            40,  // Safehouse
            66,  // Strangers & Freaks '?'
            77,  // Michael/Story mission letter
            78,  // Franklin/Story mission letter
            79,  // Trevor/Story mission letter
            80,  // Heist / Story letter
            88,  // Random event / Story
            106, // Lester
            107, // Story mission
            108, // Story mission
            109, // Story mission
            110, // Story mission
            112, // Story mission
            120, // Story mission
            143, // Character switch / Story
            354, // Epsilon / S&F
            355, // S&F
            357, // S&F
        };

        // Story protagonist blip colors (Michael blue=3, Franklin green=2, Trevor orange=17, S&F green/question)
        private static readonly HashSet<int> StoryColors = new HashSet<int>
        {
            2,   // Franklin Green
            3,   // Michael Blue
            17,  // Trevor Orange
            46,  // Story Gold
            47,  // Story Light Orange
        };

        // Always keep shops, waypoints, player, police, etc. visible
        private static readonly HashSet<int> AlwaysKeepSprites = new HashSet<int>
        {
            1,   // Standard / Player
            8,   // Waypoint
            52,  // Convenience Store
            71,  // Barber
            72,  // Los Santos Customs
            73,  // Clothes Store (Ponsonbys / Suburban / Binco)
            75,  // Tattoo
            110, // Wait: Ammu-Nation is 110! Remove 110 from StorySprites and keep in AlwaysKeep!
            313, // Ammu-Nation
        };

        public static BlipCategory Classify(int sprite, int color)
        {
            if (sprite == 110 || sprite == 313 || sprite == 71 || sprite == 72 || sprite == 73 || sprite == 75 || sprite == 52 || sprite == 1 || sprite == 8)
                return BlipCategory.KeepVisible;

            if (StorySprites.Contains(sprite))
                return BlipCategory.StoryModeOnly;

            // Generic mission circle/marker sprites (e.g. 162/304/etc.) colored for M/F/T
            if (StoryColors.Contains(color) && sprite != 225 && sprite != 326)
                return BlipCategory.StoryModeOnly;

            return BlipCategory.KeepVisible;
        }
    }
}
