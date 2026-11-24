using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OnlineCharacterWheelSwitch.Core
{
    public static class CharacterStateSerializer
    {
        public static IniDocument ToIni(IReadOnlyDictionary<CharacterSlot, CharacterState> states)
        {
            var doc = new IniDocument();
            if (states == null)
                return doc;

            foreach (var kv in states)
            {
                CharacterState state = kv.Value;
                if (state == null || !state.HasSavedState)
                    continue;

                string section = "Slot_" + kv.Key.ToString();
                doc.Set(section, "Position", state.Position.ToString());
                doc.Set(section, "Heading", state.Heading.ToString("0.###", CultureInfo.InvariantCulture));
                doc.Set(section, "Health", state.Health.ToString(CultureInfo.InvariantCulture));
                doc.Set(section, "MaxHealth", state.MaxHealth.ToString(CultureInfo.InvariantCulture));
                doc.Set(section, "Armor", state.Armor.ToString(CultureInfo.InvariantCulture));
                doc.Set(section, "WantedLevel", state.WantedLevel.ToString(CultureInfo.InvariantCulture));
                doc.Set(section, "VehicleModelHash", state.VehicleModelHash.ToString(CultureInfo.InvariantCulture));
                doc.Set(section, "VehicleSeat", state.VehicleSeat.ToString(CultureInfo.InvariantCulture));
                doc.Set(section, "SelectedWeaponHash", state.SelectedWeaponHash.ToString(CultureInfo.InvariantCulture));
                doc.Set(section, "Weapons", EncodeWeapons(state.Weapons));
            }

            return doc;
        }

        public static Dictionary<CharacterSlot, CharacterState> FromIni(IniDocument doc)
        {
            var map = new Dictionary<CharacterSlot, CharacterState>();
            if (doc == null)
                return map;

            foreach (CharacterSlot slot in Enum.GetValues(typeof(CharacterSlot)))
            {
                string section = "Slot_" + slot.ToString();
                string posRaw = doc.GetString(section, "Position", null);
                if (!Vector3Data.TryParse(posRaw, out Vector3Data pos))
                    continue;

                var state = new CharacterState(slot)
                {
                    Position = pos,
                    Heading = doc.GetFloat(section, "Heading", 0f),
                    Health = doc.GetInt(section, "Health", 200),
                    MaxHealth = doc.GetInt(section, "MaxHealth", 200),
                    Armor = doc.GetInt(section, "Armor", 0),
                    WantedLevel = doc.GetInt(section, "WantedLevel", 0),
                    VehicleModelHash = doc.GetInt(section, "VehicleModelHash", 0),
                    VehicleSeat = doc.GetInt(section, "VehicleSeat", -1),
                    SelectedWeaponHash = ParseUInt(doc.GetString(section, "SelectedWeaponHash", "0")),
                    HasSavedState = true
                };

                state.Weapons.AddRange(DecodeWeapons(doc.GetString(section, "Weapons", string.Empty)));
                map[slot] = state;
            }

            return map;
        }

        public static string EncodeWeapons(IReadOnlyList<WeaponSnapshot> weapons)
        {
            if (weapons == null || weapons.Count == 0)
                return string.Empty;

            var sb = new StringBuilder();
            for (int i = 0; i < weapons.Count; i++)
            {
                if (i > 0) sb.Append('|');
                var w = weapons[i];
                sb.Append(w.Hash.ToString(CultureInfo.InvariantCulture));
                sb.Append(':').Append(w.Ammo.ToString(CultureInfo.InvariantCulture));
                sb.Append(':').Append(w.Tint.ToString(CultureInfo.InvariantCulture));
                sb.Append(':');
                for (int c = 0; c < w.Components.Count; c++)
                {
                    if (c > 0) sb.Append('+');
                    sb.Append(w.Components[c].ToString(CultureInfo.InvariantCulture));
                }
            }

            return sb.ToString();
        }

        public static List<WeaponSnapshot> DecodeWeapons(string encoded)
        {
            var list = new List<WeaponSnapshot>();
            if (string.IsNullOrWhiteSpace(encoded))
                return list;

            var entries = encoded.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var entry in entries)
            {
                var fields = entry.Split(':');
                if (fields.Length < 3)
                    continue;

                if (!uint.TryParse(fields[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint hash))
                    continue;
                int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ammo);
                int.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int tint);

                var components = new List<uint>();
                if (fields.Length >= 4 && !string.IsNullOrWhiteSpace(fields[3]))
                {
                    foreach (var compToken in fields[3].Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (uint.TryParse(compToken, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint compHash))
                            components.Add(compHash);
                    }
                }

                list.Add(new WeaponSnapshot(hash, ammo, tint, components));
            }

            return list;
        }

        private static uint ParseUInt(string raw) =>
            uint.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint val) ? val : 0u;
    }
}
