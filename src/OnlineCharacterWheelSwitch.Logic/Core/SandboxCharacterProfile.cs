using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace OnlineCharacterWheelSwitch.Logic
{
    public readonly struct IconColorPreset
    {
        public string Name { get; }
        public RgbaColor Color { get; }

        public IconColorPreset(string name, RgbaColor color)
        {
            Name = name;
            Color = color;
        }
    }

    /// <summary>
    /// Persistent profile for the standalone Sandbox Character (completely separate from GTA Online).
    /// </summary>
    public sealed class SandboxCharacterProfile
    {
        public static readonly IconColorPreset[] ColorPresets = new[]
        {
            new IconColorPreset("Classic Online Blue", new RgbaColor(0, 147, 255, 255)),
            new IconColorPreset("Electric Cyan", new RgbaColor(0, 212, 255, 255)),
            new IconColorPreset("Neon Purple", new RgbaColor(168, 85, 247, 255)),
            new IconColorPreset("Crimson Red", new RgbaColor(239, 68, 68, 255)),
            new IconColorPreset("Emerald Green", new RgbaColor(16, 185, 129, 255)),
            new IconColorPreset("Sunset Gold", new RgbaColor(245, 158, 11, 255)),
            new IconColorPreset("Hot Pink", new RgbaColor(236, 72, 153, 255)),
            new IconColorPreset("Pure White", new RgbaColor(240, 240, 240, 255)),
        };

        // Ponsonbys Rockford Hills interior & front sidewalk
        public static readonly Vector3Data BoutiqueCreatorCoords = new Vector3Data(-709.80f, -153.20f, 37.415f);
        public const float BoutiqueCreatorHeading = 120.0f;
        public static readonly Vector3Data DefaultSandboxSpawn = new Vector3Data(-716.40f, -157.80f, 36.98f);
        public const float DefaultSandboxHeading = 120.0f;

        public bool Created { get; set; }
        public string Gender { get; set; } = "M"; // "M" or "F"
        public int MomIndex { get; set; } = 21;
        public int DadIndex { get; set; } = 0;
        public float ShapeMix { get; set; } = 0.5f;
        public float SkinMix { get; set; } = 0.5f;
        public int EyeColor { get; set; } = 2;
        public int HairStyle { get; set; } = 4;
        public int HairColor { get; set; } = 1;
        public int HairHighlight { get; set; } = 1;
        public int BeardStyle { get; set; } = -1; // -1 = none
        public int EyebrowStyle { get; set; } = 1;
        public float NoseWidth { get; set; } = 0.0f;
        public float NoseLength { get; set; } = 0.0f;
        public float JawWidth { get; set; } = 0.0f;
        public float ChinLength { get; set; } = 0.0f;
        public float CheekboneWidth { get; set; } = 0.0f;
        public float LipThickness { get; set; } = 0.0f;
        public int OutfitPresetIndex { get; set; } = 0;
        public int ColorPresetIndex { get; set; } = 0;
        public RgbaColor CustomIconColor { get; set; } = new RgbaColor(0, 147, 255, 255);
        public Vector3Data LastPosition { get; set; } = DefaultSandboxSpawn;
        public float LastHeading { get; set; } = DefaultSandboxHeading;
        public int Health { get; set; } = 200;
        public int Armor { get; set; } = 0;

        public RgbaColor EffectiveIconColor =>
            ColorPresetIndex >= 0 && ColorPresetIndex < ColorPresets.Length
                ? ColorPresets[ColorPresetIndex].Color
                : CustomIconColor;

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.AppendLine("[Profile]");
            sb.AppendLine($"Created={Created}");
            sb.AppendLine($"Gender={Gender}");
            sb.AppendLine($"ColorPresetIndex={ColorPresetIndex}");
            sb.AppendLine($"CustomIconColor={EffectiveIconColor}");
            sb.AppendLine($"OutfitPresetIndex={OutfitPresetIndex}");
            sb.AppendLine();
            sb.AppendLine("[Appearance]");
            sb.AppendLine($"MomIndex={MomIndex}");
            sb.AppendLine($"DadIndex={DadIndex}");
            sb.AppendLine($"ShapeMix={ShapeMix.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"SkinMix={SkinMix.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"EyeColor={EyeColor}");
            sb.AppendLine($"HairStyle={HairStyle}");
            sb.AppendLine($"HairColor={HairColor}");
            sb.AppendLine($"HairHighlight={HairHighlight}");
            sb.AppendLine($"BeardStyle={BeardStyle}");
            sb.AppendLine($"EyebrowStyle={EyebrowStyle}");
            sb.AppendLine($"NoseWidth={NoseWidth.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"NoseLength={NoseLength.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"JawWidth={JawWidth.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"ChinLength={ChinLength.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"CheekboneWidth={CheekboneWidth.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"LipThickness={LipThickness.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.AppendLine();
            sb.AppendLine("[WorldState]");
            sb.AppendLine($"LastX={LastPosition.X.ToString("0.000", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"LastY={LastPosition.Y.ToString("0.000", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"LastZ={LastPosition.Z.ToString("0.000", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"LastHeading={LastHeading.ToString("0.00", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"Health={Health}");
            sb.AppendLine($"Armor={Armor}");
            return sb.ToString();
        }

        public static SandboxCharacterProfile Deserialize(string text)
        {
            var p = new SandboxCharacterProfile();
            if (string.IsNullOrWhiteSpace(text))
                return p;

            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string rawLine in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();
                if (line.StartsWith("[") || line.StartsWith(";") || line.StartsWith("#"))
                    continue;
                int eq = line.IndexOf('=');
                if (eq <= 0)
                    continue;
                dict[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }

            p.Created = GetBool(dict, "Created", false);
            string g = GetStr(dict, "Gender", "M");
            p.Gender = string.Equals(g, "F", StringComparison.OrdinalIgnoreCase) ? "F" : "M";
            p.ColorPresetIndex = GetInt(dict, "ColorPresetIndex", 0);
            if (dict.TryGetValue("CustomIconColor", out string rawColor) && RgbaColor.TryParse(rawColor, out var parsedColor))
                p.CustomIconColor = parsedColor;
            p.OutfitPresetIndex = GetInt(dict, "OutfitPresetIndex", 0);

            p.MomIndex = GetInt(dict, "MomIndex", 21);
            p.DadIndex = GetInt(dict, "DadIndex", 0);
            p.ShapeMix = GetFloat(dict, "ShapeMix", 0.5f);
            p.SkinMix = GetFloat(dict, "SkinMix", 0.5f);
            p.EyeColor = GetInt(dict, "EyeColor", 2);
            p.HairStyle = GetInt(dict, "HairStyle", 4);
            p.HairColor = GetInt(dict, "HairColor", 1);
            p.HairHighlight = GetInt(dict, "HairHighlight", 1);
            p.BeardStyle = GetInt(dict, "BeardStyle", -1);
            p.EyebrowStyle = GetInt(dict, "EyebrowStyle", 1);
            p.NoseWidth = GetFloat(dict, "NoseWidth", 0f);
            p.NoseLength = GetFloat(dict, "NoseLength", 0f);
            p.JawWidth = GetFloat(dict, "JawWidth", 0f);
            p.ChinLength = GetFloat(dict, "ChinLength", 0f);
            p.CheekboneWidth = GetFloat(dict, "CheekboneWidth", 0f);
            p.LipThickness = GetFloat(dict, "LipThickness", 0f);

            float x = GetFloat(dict, "LastX", DefaultSandboxSpawn.X);
            float y = GetFloat(dict, "LastY", DefaultSandboxSpawn.Y);
            float z = GetFloat(dict, "LastZ", DefaultSandboxSpawn.Z);
            p.LastPosition = new Vector3Data(x, y, z);
            p.LastHeading = GetFloat(dict, "LastHeading", DefaultSandboxHeading);
            p.Health = GetInt(dict, "Health", 200);
            p.Armor = GetInt(dict, "Armor", 0);
            return p;
        }

        public static SandboxCharacterProfile LoadFromFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return new SandboxCharacterProfile();
            return Deserialize(File.ReadAllText(path, Encoding.UTF8));
        }

        public void SaveToFile(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, Serialize(), Encoding.UTF8);
        }

        private static string GetStr(Dictionary<string, string> d, string k, string def) =>
            d.TryGetValue(k, out string v) ? v : def;

        private static bool GetBool(Dictionary<string, string> d, string k, bool def) =>
            d.TryGetValue(k, out string v) && bool.TryParse(v, out bool b) ? b : def;

        private static int GetInt(Dictionary<string, string> d, string k, int def) =>
            d.TryGetValue(k, out string v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i) ? i : def;

        private static float GetFloat(Dictionary<string, string> d, string k, float def) =>
            d.TryGetValue(k, out string v) && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : def;
    }
}
