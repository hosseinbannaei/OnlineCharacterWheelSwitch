using Microsoft.VisualStudio.TestTools.UnitTesting;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Tests
{
    [TestClass]
    public class WheelSelectorTests
    {
        [TestMethod]
        public void ResolveQuadrant_MapsFourDirectionsCorrectly()
        {
            Assert.AreEqual(CharacterSlot.Michael, WheelSelector.ResolveQuadrant(0f, -0.5f, 0.25f));
            Assert.AreEqual(CharacterSlot.Franklin, WheelSelector.ResolveQuadrant(0.6f, 0.1f, 0.25f));
            Assert.AreEqual(CharacterSlot.Trevor, WheelSelector.ResolveQuadrant(-0.6f, -0.1f, 0.25f));
            Assert.AreEqual(CharacterSlot.Online, WheelSelector.ResolveQuadrant(0f, 0.5f, 0.25f));
            Assert.IsNull(WheelSelector.ResolveQuadrant(0.1f, 0.1f, 0.25f));
        }

        [TestMethod]
        public void Update_StoryMode_BottomSlotReleaseTriggersOnlineSwitch()
        {
            var selector = new WheelSelector(0.25f, 0.9f);

            // Open wheel and push downward toward 4th slot
            var openResult = selector.Update(new WheelUpdateInput(
                true, 0.0f, 0.4f, 0f, 0f,
                false, false, false, false,
                CharacterMode.Story, CharacterSlot.Michael));

            Assert.IsFalse(openResult.ShouldTriggerSwitch);
            Assert.AreEqual(CharacterSlot.Online, selector.HoveredSlot);

            // Release wheel
            var releaseResult = selector.Update(new WheelUpdateInput(
                false, 0f, 0f, 0f, 0f,
                false, false, false, false,
                CharacterMode.Story, CharacterSlot.Michael));

            Assert.IsTrue(releaseResult.ShouldTriggerSwitch);
            Assert.AreEqual(CharacterSlot.Online, releaseResult.TargetSlot);
            Assert.IsTrue(releaseResult.ConsumeInputOnly);
        }

        [TestMethod]
        public void Update_StoryMode_StorySlotReleaseDefersToVanilla()
        {
            var selector = new WheelSelector(0.25f, 0.9f);

            selector.Update(new WheelUpdateInput(
                true, 0.6f, 0f, 0f, 0f,
                false, false, false, false,
                CharacterMode.Story, CharacterSlot.Michael));

            Assert.AreEqual(CharacterSlot.Franklin, selector.HoveredSlot);

            var releaseResult = selector.Update(new WheelUpdateInput(
                false, 0f, 0f, 0f, 0f,
                false, false, false, false,
                CharacterMode.Story, CharacterSlot.Michael));

            Assert.IsFalse(releaseResult.ShouldTriggerSwitch);
        }

        [TestMethod]
        public void Update_OnlineMode_StorySlotReleaseTriggersSwitchToStory()
        {
            var selector = new WheelSelector(0.25f, 0.9f);

            selector.Update(new WheelUpdateInput(
                true, -0.5f, 0f, 0f, 0f,
                false, false, false, false,
                CharacterMode.Online, CharacterSlot.Online));

            Assert.AreEqual(CharacterSlot.Trevor, selector.HoveredSlot);

            var releaseResult = selector.Update(new WheelUpdateInput(
                false, 0f, 0f, 0f, 0f,
                false, false, false, false,
                CharacterMode.Online, CharacterSlot.Online));

            Assert.IsTrue(releaseResult.ShouldTriggerSwitch);
            Assert.AreEqual(CharacterSlot.Trevor, releaseResult.TargetSlot);
        }

        [TestMethod]
        public void Update_OnlineMode_OnlineDirectPressConsumesWithoutSwitching()
        {
            var selector = new WheelSelector();
            var result = selector.Update(new WheelUpdateInput(
                false, 0f, 0f, 0f, 0f,
                false, false, false, true,
                CharacterMode.Online, CharacterSlot.Online));

            Assert.IsFalse(result.ShouldTriggerSwitch);
            Assert.IsTrue(result.ConsumeInputOnly);
        }

        [TestMethod]
        public void Update_OnlineMode_DirectMichaelKeyTriggersSwitch()
        {
            var selector = new WheelSelector();
            var result = selector.Update(new WheelUpdateInput(
                false, 0f, 0f, 0f, 0f,
                true, false, false, false,
                CharacterMode.Online, CharacterSlot.Online));

            Assert.IsTrue(result.ShouldTriggerSwitch);
            Assert.AreEqual(CharacterSlot.Michael, result.TargetSlot);
        }
    }
}
