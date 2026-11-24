using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Tests
{
    [TestClass]
    public class SwitchStateMachineTests
    {
        private sealed class FakeClock : IClock
        {
            public long NowMs { get; set; } = 10000;
        }

        private sealed class FakeLogger : ILogger
        {
            public List<string> Messages { get; } = new List<string>();
            public void Log(LogLevel level, string message) => Messages.Add($"[{level}] {message}");
        }

        private sealed class FakeGameBridge : IGameBridge
        {
            public CharacterSlot CurrentSlot { get; set; } = CharacterSlot.Michael;
            public Vector3Data Position { get; set; } = new Vector3Data(-800f, 175f, 72f);
            public bool AscentFinished { get; set; }
            public bool ModelLoaded { get; set; } = true;
            public bool SwitchInProgress { get; set; }
            public bool LoadSceneActive { get; private set; }
            public bool FailsafeStopped { get; private set; }
            public bool ControlEnabled { get; private set; }
            public CharacterState LastRestoredState { get; private set; }

            public CharacterSlot DetectCurrentPedSlot() => CurrentSlot;

            public CharacterState CaptureCurrentPlayerState(CharacterSlot slot) =>
                new CharacterState(slot) { Position = Position, Heading = 90f, Health = 200, MaxHealth = 200, HasSavedState = true };

            public void ClearWantedLevel() { }

            public void StartSwitchAscent(Vector3Data fromPosition, Vector3Data toPosition) => SwitchInProgress = true;
            public bool IsSwitchAscentFinished() => AscentFinished;
            public void BeginLoadScene(Vector3Data position) => LoadSceneActive = true;
            public void StopLoadScene() => LoadSceneActive = false;
            public void RequestModelForSlot(CharacterSlot targetSlot, string onlineGender) { }
            public bool IsModelLoadedForSlot(CharacterSlot targetSlot, string onlineGender) => ModelLoaded;

            public bool ApplyPlayerModelForSlot(CharacterSlot targetSlot, string onlineGender)
            {
                CurrentSlot = targetSlot;
                return true;
            }

            public void RestorePlayerState(CharacterState state, bool restoreWeapons)
            {
                LastRestoredState = state;
                Position = state.Position;
            }

            public void StartSwitchDescent() { }
            public bool IsPlayerSwitchInProgress() => SwitchInProgress;
            public void StopPlayerSwitchFailsafe()
            {
                FailsafeStopped = true;
                SwitchInProgress = false;
            }

            public void EnsurePlayerControlEnabled() => ControlEnabled = true;
        }

        private sealed class FakePocBridge : IPocBridge
        {
            public bool IsAvailable => true;
            public bool OnlineActive { get; private set; }
            public bool SavedLocationCalled { get; private set; }
            public Vector3Data SavedPocPos { get; set; } = new Vector3Data(-360f, -91f, 45f);

            public string GetPreferredGender() => "F";
            public RgbaColor? GetConfiguredHudColor() => new RgbaColor(0, 147, 255, 255);

            public bool TryGetSavedOnlineLocation(out Vector3Data position, out float heading)
            {
                position = SavedPocPos;
                heading = 180f;
                return true;
            }

            public void SaveOnlineLocation(Vector3Data position, float heading)
            {
                SavedLocationCalled = true;
                SavedPocPos = position;
            }

            public void ActivateOnlineMode() => OnlineActive = true;
            public void DeactivateOnlineMode(ModConfig config) => OnlineActive = false;
            public void EnsureTrueMpModelHash() { }
            public IReadOnlyList<WeaponSnapshot> LoadFallbackOnlineWeapons(string gender) =>
                new[] { new WeaponSnapshot(0x83BF0278u, 500, 1) };
        }

        private sealed class FakeHudBridge : IHudBridge
        {
            public IReadOnlyDictionary<int, RgbaColor> LastAppliedColors { get; private set; }
            public CharacterMode LastBlipMode { get; private set; }

            public void CaptureVanillaColorsIfNeeded(HudColorPolicy policy)
            {
                policy.RecordVanillaSnapshot(new Dictionary<int, RgbaColor>
                {
                    { HudColorIds.Michael, new RgbaColor(101, 180, 212, 255) },
                    { HudColorIds.Franklin, new RgbaColor(171, 237, 171, 255) },
                    { HudColorIds.Trevor, new RgbaColor(255, 163, 87, 255) }
                });
            }

            public void ApplyColors(IReadOnlyDictionary<int, RgbaColor> colors) => LastAppliedColors = colors;
            public void SetMainPlayerBlipColor(CharacterMode mode, CharacterSlot slot) => LastBlipMode = mode;
        }

        private sealed class FakeIsolationBridge : IIsolationBridge
        {
            public int OnlineIsolationCount { get; private set; }
            public int StoryIsolationCount { get; private set; }
            public void ApplyOnlineIsolation(ModConfig config) => OnlineIsolationCount++;
            public void ApplyStoryIsolation(ModConfig config) => StoryIsolationCount++;
        }

        private sealed class MemoryStateStore : IStateStore
        {
            private readonly Dictionary<CharacterSlot, CharacterState> _map = new Dictionary<CharacterSlot, CharacterState>();
            public bool Persisted { get; private set; }
            public CharacterState GetOrCreate(CharacterSlot slot)
            {
                if (!_map.TryGetValue(slot, out var s))
                {
                    s = new CharacterState(slot);
                    _map[slot] = s;
                }
                return s;
            }

            public void SaveState(CharacterState state) => _map[state.Slot] = state;
            public void PersistToDisk() => Persisted = true;
        }

        [TestMethod]
        public void Switch_StoryToOnlineAndBackToStory_IsolatesModesAndRestoresState()
        {
            var clock = new FakeClock();
            var game = new FakeGameBridge();
            var poc = new FakePocBridge();
            var hud = new FakeHudBridge();
            var iso = new FakeIsolationBridge();
            var policy = new HudColorPolicy();
            var store = new MemoryStateStore();
            var cfg = new ModConfig { SwitchCooldownMs = 500 };

            var sm = new SwitchStateMachine(game, poc, hud, iso, policy, store, clock, new FakeLogger());
            sm.SyncInitialState(CharacterSlot.Michael, cfg);

            Assert.AreEqual(CharacterMode.Story, sm.CurrentMode);
            Assert.IsFalse(poc.OnlineActive);

            // Begin switch Michael -> Online
            Assert.IsTrue(sm.TryBeginSwitch(CharacterSlot.Online, cfg));
            Assert.AreEqual(SwitchPhase.AscentWaiting, sm.Phase);

            game.AscentFinished = true;
            sm.Update(cfg);
            Assert.AreEqual(SwitchPhase.ApexLoading, sm.Phase);

            sm.Update(cfg); // ApexLoading -> DescentWaiting
            Assert.AreEqual(SwitchPhase.DescentWaiting, sm.Phase);
            Assert.AreEqual(CharacterMode.Online, sm.CurrentMode);
            Assert.IsTrue(poc.OnlineActive);
            Assert.AreEqual(1, iso.OnlineIsolationCount);
            Assert.AreEqual(new RgbaColor(0, 147, 255, 255), hud.LastAppliedColors[HudColorIds.Michael]);

            game.SwitchInProgress = false;
            sm.Update(cfg); // Descent complete
            Assert.AreEqual(SwitchPhase.Idle, sm.Phase);
            Assert.IsTrue(store.Persisted);

            // Move Online ped and switch back to Franklin (unvisited slot -> fallback safehouse spawn)
            game.Position = new Vector3Data(500f, 600f, 35f);
            clock.NowMs += 2000;
            game.AscentFinished = true;

            Assert.IsTrue(sm.TryBeginSwitch(CharacterSlot.Franklin, cfg));
            Assert.IsTrue(poc.SavedLocationCalled);
            sm.Update(cfg);
            sm.Update(cfg);
            game.SwitchInProgress = false;
            sm.Update(cfg);

            Assert.AreEqual(CharacterMode.Story, sm.CurrentMode);
            Assert.AreEqual(CharacterSlot.Franklin, sm.ActiveSlot);
            Assert.IsFalse(poc.OnlineActive);
            Assert.AreEqual(new RgbaColor(171, 237, 171, 255), hud.LastAppliedColors[HudColorIds.Franklin]);
            Assert.IsFalse(game.LastRestoredState.Position.IsNearZero());
        }

        [TestMethod]
        public void Switch_ModelLoadTimeout_RecoversSafelyWithoutGettingStuck()
        {
            var clock = new FakeClock();
            var game = new FakeGameBridge { ModelLoaded = false, AscentFinished = true };
            var poc = new FakePocBridge();
            var hud = new FakeHudBridge();
            var iso = new FakeIsolationBridge();
            var policy = new HudColorPolicy();
            var store = new MemoryStateStore();
            var cfg = new ModConfig { ModelLoadTimeoutMs = 2000 };

            var sm = new SwitchStateMachine(game, poc, hud, iso, policy, store, clock, new FakeLogger());
            sm.SyncInitialState(CharacterSlot.Michael, cfg);

            Assert.IsTrue(sm.TryBeginSwitch(CharacterSlot.Online, cfg));
            sm.Update(cfg); // Ascent -> ApexLoading
            Assert.AreEqual(SwitchPhase.ApexLoading, sm.Phase);

            clock.NowMs += 2500;
            sm.Update(cfg); // Exceeded ModelLoadTimeoutMs

            Assert.AreEqual(SwitchPhase.Idle, sm.Phase);
            Assert.IsTrue(game.FailsafeStopped);
            Assert.IsTrue(game.ControlEnabled);
            Assert.IsFalse(game.LoadSceneActive);
            Assert.AreEqual(CharacterMode.Story, sm.CurrentMode);
        }

        [TestMethod]
        public void AbortAndCleanup_RestoresStoryModeAndStopsMidflightSwitch()
        {
            var clock = new FakeClock();
            var game = new FakeGameBridge();
            var poc = new FakePocBridge();
            var hud = new FakeHudBridge();
            var iso = new FakeIsolationBridge();
            var policy = new HudColorPolicy();
            var store = new MemoryStateStore();
            var cfg = new ModConfig();

            var sm = new SwitchStateMachine(game, poc, hud, iso, policy, store, clock, new FakeLogger());
            sm.SyncInitialState(CharacterSlot.Online, cfg);
            Assert.AreEqual(CharacterMode.Online, sm.CurrentMode);

            sm.AbortAndCleanup(cfg);

            Assert.AreEqual(SwitchPhase.Idle, sm.Phase);
            Assert.IsFalse(poc.OnlineActive);
            Assert.AreEqual(new RgbaColor(101, 180, 212, 255), hud.LastAppliedColors[HudColorIds.Michael]);
        }
    }
}
