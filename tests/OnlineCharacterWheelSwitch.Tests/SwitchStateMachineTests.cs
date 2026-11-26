using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OnlineCharacterWheelSwitch.Logic;

namespace OnlineCharacterWheelSwitch.Tests
{
    [TestClass]
    public class SwitchStateMachineTests
    {
        private sealed class FakeSandboxBridge : ISandboxBridge
        {
            public AlertResponse NextAlertResponse = AlertResponse.None;
            public bool AscentFinished = true;
            public bool ModelLoaded = true;
            public bool SwitchInProgress = false;
            public bool CreatorEntered;
            public bool CreatorExited;
            public CharacterMode LastHudMode = CharacterMode.Story;
            public CharacterMode LastIsolationMode = CharacterMode.Story;
            public List<string> Notifications = new List<string>();
            public Vector3Data PlayerPos = new Vector3Data(10f, 20f, 30f);

            public Vector3Data GetPlayerPosition() => PlayerPos;
            public float GetPlayerHeading() => 90f;
            public int GetPlayerHealth() => 200;
            public int GetPlayerArmor() => 25;
            public void StartSwitchAscent(Vector3Data fromPos, Vector3Data toPos) { }
            public bool IsSwitchAscentFinished() => AscentFinished;
            public void BeginLoadScene(Vector3Data pos) { }
            public void StopLoadScene() { }
            public void RequestModel(WheelSlot targetSlot, string sandboxGender) { }
            public bool IsModelLoaded(WheelSlot targetSlot, string sandboxGender) => ModelLoaded;
            public bool ApplyPlayerModelAndState(WheelSlot targetSlot, SandboxCharacterProfile profile, Vector3Data pos, float heading, int health, int armor)
            {
                PlayerPos = pos;
                return true;
            }
            public void StartSwitchDescent() { }
            public bool IsSwitchInProgress() => SwitchInProgress;
            public void AbortSwitchFailsafe() { }
            public void ApplyHudColors(CharacterMode mode, SandboxCharacterProfile profile, HudColorPolicy policy) => LastHudMode = mode;
            public void ApplyModeIsolation(CharacterMode mode) => LastIsolationMode = mode;
            public AlertResponse TickFirstTimeAlert() => NextAlertResponse;
            public void EnterBoutiqueCreator(SandboxCharacterProfile profile) => CreatorEntered = true;
            public void ExitBoutiqueCreator() => CreatorExited = true;
            public void ShowNotification(string message) => Notifications.Add(message);
        }

        [TestMethod]
        public void FirstTimeSelection_ShowsAlert_ConfirmEntersCreator_SaveEntersSandbox()
        {
            string tmpPath = Path.Combine(Path.GetTempPath(), $"sandbox_test_{Path.GetRandomFileName()}.ini");
            try
            {
                var bridge = new FakeSandboxBridge();
                var policy = new HudColorPolicy();
                var sm = new SwitchStateMachine(bridge, policy, tmpPath, new SandboxCharacterProfile { Created = false });

                sm.RequestSwitch(WheelSlot.FourthSlot, WheelSlot.Michael, 100);
                Assert.AreEqual(SwitchPhase.FirstTimeAlert, sm.Phase);

                bridge.NextAlertResponse = AlertResponse.Confirm;
                sm.Update(120);
                Assert.AreEqual(SwitchPhase.CreatorActive, sm.Phase);
                Assert.IsTrue(bridge.CreatorEntered);

                var draft = new SandboxCharacterProfile { Gender = "F", ColorPresetIndex = 3 };
                sm.CompleteCreatorAndEnterSandbox(draft);

                Assert.IsTrue(bridge.CreatorExited);
                Assert.AreEqual(SwitchPhase.Idle, sm.Phase);
                Assert.AreEqual(CharacterMode.Sandbox, sm.CurrentMode);
                Assert.AreEqual(CharacterMode.Sandbox, bridge.LastHudMode);
                Assert.AreEqual(CharacterMode.Sandbox, bridge.LastIsolationMode);
                Assert.IsTrue(File.Exists(tmpPath));
            }
            finally
            {
                if (File.Exists(tmpPath)) File.Delete(tmpPath);
            }
        }

        [TestMethod]
        public void SubsequentSwitches_RunSkyZoomBetweenStoryAndSandbox()
        {
            string tmpPath = Path.Combine(Path.GetTempPath(), $"sandbox_test_{Path.GetRandomFileName()}.ini");
            try
            {
                var bridge = new FakeSandboxBridge();
                var policy = new HudColorPolicy();
                var profile = new SandboxCharacterProfile { Created = true, LastPosition = new Vector3Data(500f, 600f, 40f) };
                var sm = new SwitchStateMachine(bridge, policy, tmpPath, profile);

                sm.RequestSwitch(WheelSlot.FourthSlot, WheelSlot.Franklin, 1000);
                Assert.AreEqual(SwitchPhase.AscentWaiting, sm.Phase);

                sm.Update(1100);
                Assert.AreEqual(SwitchPhase.ApexLoading, sm.Phase);

                sm.Update(1200);
                Assert.AreEqual(SwitchPhase.DescentWaiting, sm.Phase);
                Assert.AreEqual(CharacterMode.Sandbox, sm.CurrentMode);
                Assert.AreEqual(500f, bridge.PlayerPos.X, 0.01f);

                sm.Update(1300);
                Assert.AreEqual(SwitchPhase.Idle, sm.Phase);

                // Switch back to Story Mode
                sm.RequestSwitch(WheelSlot.Franklin, WheelSlot.Franklin, 2000);
                Assert.AreEqual(SwitchPhase.AscentWaiting, sm.Phase);
                sm.Update(2100);
                sm.Update(2200);
                sm.Update(2300);

                Assert.AreEqual(SwitchPhase.Idle, sm.Phase);
                Assert.AreEqual(CharacterMode.Story, sm.CurrentMode);
                Assert.AreEqual(CharacterMode.Story, bridge.LastHudMode);
                Assert.AreEqual(CharacterMode.Story, bridge.LastIsolationMode);
            }
            finally
            {
                if (File.Exists(tmpPath)) File.Delete(tmpPath);
            }
        }
    }
}
