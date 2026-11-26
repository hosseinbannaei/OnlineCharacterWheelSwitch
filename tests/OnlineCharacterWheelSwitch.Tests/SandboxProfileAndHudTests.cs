using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OnlineCharacterWheelSwitch.Logic;

namespace OnlineCharacterWheelSwitch.Tests
{
    [TestClass]
    public class SandboxProfileAndHudTests
    {
        [TestMethod]
        public void ProfileRoundtrip_PreservesAllFieldsAndColor()
        {
            var p = new SandboxCharacterProfile
            {
                Created = true,
                Gender = "F",
                MomIndex = 31,
                DadIndex = 14,
                ShapeMix = 0.7f,
                SkinMix = 0.3f,
                EyeColor = 5,
                HairStyle = 12,
                HairColor = 9,
                BeardStyle = -1,
                EyebrowStyle = 4,
                OutfitPresetIndex = 2,
                ColorPresetIndex = 2, // Neon Purple
                LastPosition = new Vector3Data(100.5f, -200.25f, 30.75f),
                LastHeading = 180.5f,
                Health = 185,
                Armor = 50
            };

            var loaded = SandboxCharacterProfile.Deserialize(p.Serialize());

            Assert.IsTrue(loaded.Created);
            Assert.AreEqual("F", loaded.Gender);
            Assert.AreEqual(31, loaded.MomIndex);
            Assert.AreEqual(14, loaded.DadIndex);
            Assert.AreEqual(0.7f, loaded.ShapeMix, 0.01f);
            Assert.AreEqual(2, loaded.ColorPresetIndex);
            Assert.AreEqual(168, loaded.EffectiveIconColor.R);
            Assert.AreEqual(85, loaded.EffectiveIconColor.G);
            Assert.AreEqual(247, loaded.EffectiveIconColor.B);
            Assert.AreEqual(100.5f, loaded.LastPosition.X, 0.01f);
            Assert.AreEqual(185, loaded.Health);
            Assert.AreEqual(50, loaded.Armor);
        }

        [TestMethod]
        public void HudColorPolicy_AppliesCustomColorOnlyInSandbox_AndRestoresVanillaInStory()
        {
            var policy = new HudColorPolicy();
            var vanilla = new Dictionary<int, RgbaColor>();
            foreach (int id in HudColorPolicy.ManagedHudColorIds)
                vanilla[id] = new RgbaColor(id, 10, 20, 255);

            policy.CaptureVanillaSnapshot(vanilla);

            var custom = new RgbaColor(168, 85, 247, 255);
            var sandboxColors = policy.ComputeColorsForMode(CharacterMode.Sandbox, custom);
            Assert.AreEqual(168, sandboxColors[143].R);
            Assert.AreEqual(85, sandboxColors[116].G);

            var restored = policy.ComputeColorsForMode(CharacterMode.Story, custom);
            Assert.AreEqual(143, restored[143].R);
            Assert.AreEqual(10, restored[143].G);
        }

        [TestMethod]
        public void BlipIsolationClassifier_HidesStoryMissions_AndKeepsShopsAndWaypoints()
        {
            Assert.AreEqual(BlipCategory.StoryModeOnly, BlipIsolationClassifier.Classify(66, 2));   // S&F '?'
            Assert.AreEqual(BlipCategory.StoryModeOnly, BlipIsolationClassifier.Classify(40, 3));   // Safehouse
            Assert.AreEqual(BlipCategory.KeepVisible, BlipIsolationClassifier.Classify(73, 0));     // Clothes store
            Assert.AreEqual(BlipCategory.KeepVisible, BlipIsolationClassifier.Classify(110, 0));    // Ammu-Nation
            Assert.AreEqual(BlipCategory.KeepVisible, BlipIsolationClassifier.Classify(8, 0));      // Waypoint
        }
    }
}
