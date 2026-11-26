using Microsoft.VisualStudio.TestTools.UnitTesting;
using OnlineCharacterWheelSwitch.Logic;

namespace OnlineCharacterWheelSwitch.Tests
{
    [TestClass]
    public class WheelSelectorTests
    {
        [TestMethod]
        public void MovingMouseDownAndReleasingWheel_SelectsFourthSlot()
        {
            var selector = new WheelSelector(0.25f);

            var whileOpen = selector.Update(new WheelUpdateInput(
                isWheelOpen: true,
                wheelAxisX: 0f,
                wheelAxisY: 0f,
                fallbackLookX: 0f,
                fallbackLookY: 0.6f,
                directFourthSlotPressed: false));

            Assert.IsFalse(whileOpen.SelectedFourthSlot);
            Assert.AreEqual(WheelSlot.FourthSlot, selector.HoveredSlot);

            var onRelease = selector.Update(new WheelUpdateInput(
                isWheelOpen: false,
                wheelAxisX: 0f,
                wheelAxisY: 0f,
                fallbackLookX: 0f,
                fallbackLookY: 0f,
                directFourthSlotPressed: false));

            Assert.IsTrue(onRelease.SelectedFourthSlot);
            Assert.AreEqual("wheel_release", onRelease.Reason);
        }

        [TestMethod]
        public void PausingStationaryWhileHoldingWheel_KeepsFourthSlotSelectedUntilRelease()
        {
            var selector = new WheelSelector(0.25f);

            selector.Update(new WheelUpdateInput(true, 0f, 0f, 0f, 0.5f, false));
            for (int i = 0; i < 60; i++)
            {
                var hold = selector.Update(new WheelUpdateInput(true, 0f, 0f, 0f, 0f, false));
                Assert.IsFalse(hold.SelectedFourthSlot);
                Assert.AreEqual(WheelSlot.FourthSlot, selector.HoveredSlot);
            }

            var onRelease = selector.Update(new WheelUpdateInput(false, 0f, 0f, 0f, 0f, false));
            Assert.IsTrue(onRelease.SelectedFourthSlot);
        }

        [TestMethod]
        public void SelectingStorySlot_DoesNotTriggerFourthSlot()
        {
            var selector = new WheelSelector(0.25f);

            selector.Update(new WheelUpdateInput(true, 0f, -0.8f, 0f, 0f, false));
            Assert.AreEqual(WheelSlot.Michael, selector.HoveredSlot);

            var onRelease = selector.Update(new WheelUpdateInput(false, 0f, 0f, 0f, 0f, false));
            Assert.IsFalse(onRelease.SelectedFourthSlot);
        }

        [TestMethod]
        public void DirectFourthSlotControl_TriggersImmediately()
        {
            var selector = new WheelSelector(0.25f);

            var result = selector.Update(new WheelUpdateInput(false, 0f, 0f, 0f, 0f, true));
            Assert.IsTrue(result.SelectedFourthSlot);
            Assert.AreEqual("direct_fourth_slot", result.Reason);
        }

        [TestMethod]
        public void OpeningAndClosingWheelWithoutMovingPointer_DoesNotTrigger()
        {
            var selector = new WheelSelector(0.25f);

            selector.Update(new WheelUpdateInput(true, 0f, 0f, 0f, 0f, false));
            var onRelease = selector.Update(new WheelUpdateInput(false, 0f, 0f, 0f, 0f, false));

            Assert.IsFalse(onRelease.SelectedFourthSlot);
            Assert.IsNull(selector.HoveredSlot);
        }

        [TestMethod]
        public void InSandboxMode_SelectingTopSlot_SwitchesBackToMichael()
        {
            var selector = new WheelSelector(0.25f);

            selector.Update(new WheelUpdateInput(true, 0f, -0.8f, 0f, 0f, false, CharacterMode.Sandbox));
            var onRelease = selector.Update(new WheelUpdateInput(false, 0f, 0f, 0f, 0f, false, CharacterMode.Sandbox));

            Assert.IsTrue(onRelease.ShouldSwitch);
            Assert.AreEqual(WheelSlot.Michael, onRelease.TargetSlot);
        }
    }
}
