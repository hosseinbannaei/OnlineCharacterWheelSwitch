using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace OnlineCharacterWheelSwitch.Core
{
    public sealed class PocWeaponEntry
    {
        public string WeaponName { get; }
        public int Ammo { get; }
        public int Tint { get; }
        public IReadOnlyList<string> ComponentNames { get; }

        public PocWeaponEntry(string weaponName, int ammo, int tint, IReadOnlyList<string> componentNames)
        {
            WeaponName = weaponName;
            Ammo = ammo;
            Tint = tint;
            ComponentNames = componentNames ?? Array.Empty<string>();
        }
    }

    /// <summary>
    /// Parses PlayableOnlineCharacter's Weapons.ini without calling GTA.Script.Wait,
    /// allowing instant weapon restoration during the sky-zoom apex handoff.
    /// </summary>
    public static class PocWeaponsParser
    {
        private static readonly Regex ComponentKeyRegex =
            new Regex(@"^COMPONENT(\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static List<PocWeaponEntry> ParseFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return new List<PocWeaponEntry>();

            return Parse(File.ReadAllText(path));
        }

        public static List<PocWeaponEntry> Parse(string content)
        {
            var result = new List<PocWeaponEntry>();
            if (string.IsNullOrEmpty(content))
                return result;

            string currentSection = null;
            var kv = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            void FlushSection()
            {
                if (currentSection == null)
                    return;

                if (kv.TryGetValue("HASWEAPON", out string hasRaw) &&
                    bool.TryParse(hasRaw, out bool hasWeapon) &&
                    hasWeapon &&
                    kv.TryGetValue("WEAPONNAME", out string weaponName) &&
                    !string.IsNullOrWhiteSpace(weaponName) &&
                    !string.Equals(weaponName.Trim(), "Unarmed", StringComparison.OrdinalIgnoreCase))
                {
                    int ammo = 250;
                    if (kv.TryGetValue("AMMOINWEAPON", out string ammoRaw) &&
                        int.TryParse(ammoRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedAmmo) &&
                        parsedAmmo > 0)
                    {
                        ammo = parsedAmmo;
                    }

                    int tint = 0;
                    if (kv.TryGetValue("TINT", out string tintRaw))
                        int.TryParse(tintRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out tint);

                    var components = new List<string>();
                    foreach (var entry in kv)
                    {
                        Match m = ComponentKeyRegex.Match(entry.Key);
                        if (!m.Success || string.IsNullOrWhiteSpace(entry.Value))
                            continue;

                        string hasCompKey = "HASCOMPONENT" + m.Groups[1].Value;
                        if (kv.TryGetValue(hasCompKey, out string hasCompRaw) &&
                            bool.TryParse(hasCompRaw, out bool hasComp) &&
                            hasComp)
                        {
                            components.Add(entry.Value.Trim());
                        }
                    }

                    result.Add(new PocWeaponEntry(weaponName.Trim(), ammo, tint, components));
                }

                kv.Clear();
            }

            using (var reader = new StringReader(content))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed.StartsWith(";") || trimmed.StartsWith("#"))
                        continue;

                    if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
                    {
                        FlushSection();
                        currentSection = trimmed.Substring(1, trimmed.Length - 2).Trim();
                        continue;
                    }

                    int eq = trimmed.IndexOf('=');
                    if (eq <= 0 || currentSection == null)
                        continue;

                    string key = trimmed.Substring(0, eq).Trim();
                    string val = trimmed.Substring(eq + 1).Trim();
                    kv[key] = val;
                }
            }

            FlushSection();
            return result;
        }
    }
}
