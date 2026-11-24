using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Tests
{
    [TestClass]
    public class ModConfigAndStateTests
    {
        [TestMethod]
        public void ModConfig_RoundTripsViaIni()
        {
            var original = new ModConfig
            {
                Enabled = true,
                LogLevel = LogLevel.Debug,
                FallbackHotkey = Keys.F9,
                AxisThreshold = 0.33f,
                OnlineSlotLabel = "GTA Online",
                AscentTimeoutMs = 4500,
                OnlineBlueColor = new RgbaColor(10, 120, 255, 255),
                HideStoryBlipsInOnline = false
            };

            string serialized = original.ToIni().Serialize();
            ModConfig parsed = ModConfig.Parse(serialized);

            Assert.AreEqual(original.LogLevel, parsed.LogLevel);
            Assert.AreEqual(original.FallbackHotkey, parsed.FallbackHotkey);
            Assert.AreEqual(original.AxisThreshold, parsed.AxisThreshold, 0.001f);
            Assert.AreEqual(original.OnlineSlotLabel, parsed.OnlineSlotLabel);
            Assert.AreEqual(original.AscentTimeoutMs, parsed.AscentTimeoutMs);
            Assert.AreEqual(original.OnlineBlueColor, parsed.OnlineBlueColor);
            Assert.AreEqual(original.HideStoryBlipsInOnline, parsed.HideStoryBlipsInOnline);
        }

        [TestMethod]
        public void Vector3Data_ParsesCommaAndPocFormats()
        {
            Assert.IsTrue(Vector3Data.TryParse("-360.95,-91.66,45.66", out var v1));
            Assert.AreEqual(-360.95f, v1.X, 0.01f);

            Assert.IsTrue(Vector3Data.TryParse("X:-360.9517 Y:-91.65773 Z:45.66199", out var v2));
            Assert.AreEqual(-360.9517f, v2.X, 0.001f);
            Assert.AreEqual(45.66199f, v2.Z, 0.001f);
        }

        [TestMethod]
        public void CharacterStateSerializer_RoundTripsWeaponsAndPosition()
        {
            var onlineState = new CharacterState(CharacterSlot.Online)
            {
                Position = new Vector3Data(100.5f, -200.25f, 30.75f),
                Heading = 180.5f,
                Health = 195,
                MaxHealth = 200,
                Armor = 50,
                VehicleModelHash = 123456,
                VehicleSeat = -1,
                SelectedWeaponHash = 0x1B06D571,
                HasSavedState = true
            };
            onlineState.Weapons.Add(new WeaponSnapshot(0x1B06D571, 250, 2, new uint[] { 0x43A49D26, 0xD205520E }));

            var map = new Dictionary<CharacterSlot, CharacterState>
            {
                { CharacterSlot.Online, onlineState }
            };

            string iniText = CharacterStateSerializer.ToIni(map).Serialize();
            var restored = CharacterStateSerializer.FromIni(IniDocument.Parse(iniText));

            Assert.IsTrue(restored.ContainsKey(CharacterSlot.Online));
            var r = restored[CharacterSlot.Online];
            Assert.AreEqual(100.5f, r.Position.X, 0.01f);
            Assert.AreEqual(180.5f, r.Heading, 0.01f);
            Assert.AreEqual(50, r.Armor);
            Assert.AreEqual(1, r.Weapons.Count);
            Assert.AreEqual(0x1B06D571u, r.Weapons[0].Hash);
            Assert.AreEqual(2, r.Weapons[0].Components.Count);
        }

        [TestMethod]
        public void DiskCharacterStateStore_PersistsToTempFile()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), $"ocws_state_{System.Guid.NewGuid():N}.ini");
            try
            {
                var store = new DiskCharacterStateStore(tempFile);
                var st = store.GetOrCreate(CharacterSlot.Michael);
                st.Position = new Vector3Data(-810f, 180f, 72f);
                st.HasSavedState = true;
                store.SaveState(st);
                store.PersistToDisk();

                var reloaded = new DiskCharacterStateStore(tempFile);
                var loaded = reloaded.GetOrCreate(CharacterSlot.Michael);
                Assert.IsTrue(loaded.HasSavedState);
                Assert.AreEqual(-810f, loaded.Position.X, 0.01f);
            }
            finally
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
        }
    }
}
