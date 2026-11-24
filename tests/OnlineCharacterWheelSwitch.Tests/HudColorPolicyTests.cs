using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Tests
{
    [TestClass]
    public class HudColorPolicyTests
    {
        [TestMethod]
        public void Policy_PreservesVanillaSnapshotAndAppliesOnlineBlueOnlyInOnlineMode()
        {
            var policy = new HudColorPolicy();
            var vanilla = new Dictionary<int, RgbaColor>
            {
                { HudColorIds.Michael, new RgbaColor(101, 180, 212, 255) },
                { HudColorIds.Franklin, new RgbaColor(171, 237, 171, 255) },
                { HudColorIds.Trevor, new RgbaColor(255, 163, 87, 255) },
                { HudColorIds.MichaelDark, new RgbaColor(50, 90, 106, 255) },
                { HudColorIds.FranklinDark, new RgbaColor(85, 118, 85, 255) },
                { HudColorIds.TrevorDark, new RgbaColor(127, 81, 43, 255) },
                { HudColorIds.Freemode, new RgbaColor(45, 110, 185, 255) },
                { HudColorIds.FreemodeDark, new RgbaColor(20, 55, 92, 255) },
                { HudColorIds.PauseSingleplayer, new RgbaColor(240, 200, 80, 255) }
            };

            policy.RecordVanillaSnapshot(vanilla);
            // Second record call must not overwrite original vanilla snapshot.
            policy.RecordVanillaSnapshot(new Dictionary<int, RgbaColor>
            {
                { HudColorIds.Michael, new RgbaColor(0, 147, 255, 255) }
            });

            var onlineBlue = new RgbaColor(0, 147, 255, 255);
            var onlineMap = policy.ComputeColorsForMode(CharacterMode.Online, onlineBlue, true);

            Assert.AreEqual(onlineBlue, onlineMap[HudColorIds.Michael]);
            Assert.AreEqual(onlineBlue, onlineMap[HudColorIds.Franklin]);
            Assert.AreEqual(onlineBlue, onlineMap[HudColorIds.Trevor]);
            Assert.AreEqual(onlineBlue, onlineMap[HudColorIds.PauseSingleplayer]);
            Assert.AreEqual(onlineBlue.ScaleRgb(0.55f), onlineMap[HudColorIds.MichaelDark]);
            Assert.AreEqual(onlineBlue.ScaleRgb(0.55f), onlineMap[HudColorIds.FreemodeDark]);

            var storyMap = policy.ComputeColorsForMode(CharacterMode.Story, onlineBlue, true);
            Assert.AreEqual(vanilla[HudColorIds.Michael], storyMap[HudColorIds.Michael]);
            Assert.AreEqual(vanilla[HudColorIds.Franklin], storyMap[HudColorIds.Franklin]);
            Assert.AreEqual(vanilla[HudColorIds.Trevor], storyMap[HudColorIds.Trevor]);
            Assert.AreEqual(vanilla[HudColorIds.PauseSingleplayer], storyMap[HudColorIds.PauseSingleplayer]);
        }

        [TestMethod]
        public void Policy_RespectsDisabledPauseAccentInOnlineMode()
        {
            var policy = new HudColorPolicy();
            var vanillaPause = new RgbaColor(240, 200, 80, 255);
            policy.RecordVanillaSnapshot(new Dictionary<int, RgbaColor>
            {
                { HudColorIds.PauseSingleplayer, vanillaPause }
            });

            var onlineMap = policy.ComputeColorsForMode(CharacterMode.Online, RgbaColor.OnlineBlueDefault, false);
            Assert.AreEqual(vanillaPause, onlineMap[HudColorIds.PauseSingleplayer]);
            Assert.AreEqual(RgbaColor.OnlineBlueDefault, onlineMap[HudColorIds.Michael]);
        }

        [TestMethod]
        public void RgbaColor_ParsesPocFormat()
        {
            Assert.IsTrue(RgbaColor.TryParsePocRgb("R:0 G:147 B:255", out RgbaColor color));
            Assert.AreEqual(new RgbaColor(0, 147, 255, 255), color);
        }
    }
}
