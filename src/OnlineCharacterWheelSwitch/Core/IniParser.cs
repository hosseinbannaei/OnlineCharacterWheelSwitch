using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace OnlineCharacterWheelSwitch.Core
{
    /// <summary>
    /// Lightweight, dependency-free INI reader and writer supporting sections,
    /// invariant numeric parsing, and case-insensitive section/key lookups.
    /// </summary>
    public sealed class IniDocument
    {
        private readonly Dictionary<string, Dictionary<string, string>> _sections =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        private readonly List<string> _sectionOrder = new List<string>();

        public static IniDocument Parse(string content)
        {
            var doc = new IniDocument();
            if (string.IsNullOrEmpty(content))
                return doc;

            string currentSection = "General";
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
                        currentSection = trimmed.Substring(1, trimmed.Length - 2).Trim();
                        doc.EnsureSection(currentSection);
                        continue;
                    }

                    int eq = trimmed.IndexOf('=');
                    if (eq <= 0)
                        continue;

                    string key = trimmed.Substring(0, eq).Trim();
                    string value = StripInlineComment(trimmed.Substring(eq + 1).Trim());
                    doc.Set(currentSection, key, value);
                }
            }

            return doc;
        }

        public static IniDocument LoadFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return new IniDocument();

            return Parse(File.ReadAllText(path, Encoding.UTF8));
        }

        public void SaveFile(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(path, Serialize(), Encoding.UTF8);
        }

        public string Serialize()
        {
            var sb = new StringBuilder();
            foreach (string section in _sectionOrder)
            {
                if (!_sections.TryGetValue(section, out var kv) || kv.Count == 0)
                    continue;

                if (sb.Length > 0)
                    sb.AppendLine();

                sb.Append('[').Append(section).AppendLine("]");
                foreach (var entry in kv)
                {
                    sb.Append(entry.Key).Append(" = ").AppendLine(entry.Value);
                }
            }

            return sb.ToString();
        }

        public void Set(string section, string key, string value)
        {
            var dict = EnsureSection(section);
            dict[key] = value ?? string.Empty;
        }

        public string GetString(string section, string key, string defaultValue = "")
        {
            if (_sections.TryGetValue(section, out var dict) &&
                dict.TryGetValue(key, out var val) &&
                !string.IsNullOrWhiteSpace(val))
            {
                return val.Trim();
            }

            return defaultValue;
        }

        public bool GetBool(string section, string key, bool defaultValue)
        {
            string val = GetString(section, key, null);
            if (val == null)
                return defaultValue;

            if (bool.TryParse(val, out bool parsed))
                return parsed;
            if (val == "1") return true;
            if (val == "0") return false;
            return defaultValue;
        }

        public int GetInt(string section, string key, int defaultValue)
        {
            string val = GetString(section, key, null);
            if (val != null && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                return parsed;
            return defaultValue;
        }

        public float GetFloat(string section, string key, float defaultValue)
        {
            string val = GetString(section, key, null);
            if (val != null && float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                return parsed;
            return defaultValue;
        }

        public byte GetByte(string section, string key, byte defaultValue)
        {
            int parsed = GetInt(section, key, defaultValue);
            if (parsed < 0) return 0;
            if (parsed > 255) return 255;
            return (byte)parsed;
        }

        private Dictionary<string, string> EnsureSection(string section)
        {
            if (!_sections.TryGetValue(section, out var dict))
            {
                dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                _sections[section] = dict;
                _sectionOrder.Add(section);
            }

            return dict;
        }

        private static string StripInlineComment(string raw)
        {
            int semi = raw.IndexOf(';');
            if (semi > 0 && char.IsWhiteSpace(raw[semi - 1]))
                return raw.Substring(0, semi).Trim();
            return raw;
        }
    }
}
