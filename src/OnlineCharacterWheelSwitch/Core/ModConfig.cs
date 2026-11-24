using System;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace OnlineCharacterWheelSwitch.Core
{
    public enum LogLevel
    {
        Error = 0,
        Warn = 1,
        Info = 2,
        Debug = 3
    }

    public sealed class ModConfig
    {
        // [General]
        public bool Enabled { get; set; } = true;
        public LogLevel LogLevel { get; set; } = LogLevel.Info;
        public Keys FallbackHotkey { get; set; } = Keys.F8;
        public bool DebugOverlay { get; set; } = false;
        public int StartupDelayMs { get; set; } = 1500;

        // [Wheel]
        public float AxisThreshold { get; set; } = 0.25f;
        public float PointerDecay { get; set; } = 0.88f;
        public bool ShowHoverPrompt { get; set; } = true;
        public string OnlineSlotLabel { get; set; } = "Online Character";
        public int SwitchCooldownMs { get; set; } = 1200;

        // [Switch]
        public int AscentTimeoutMs { get; set; } = 6000;
        public int ModelLoadTimeoutMs { get; set; } = 5000;
        public int DescentTimeoutMs { get; set; } = 8000;
        public bool PreserveWantedLevel { get; set; } = false;
        public Vector3Data DefaultOnlineSpawn { get; set; } = new Vector3Data(-360.95f, -91.66f, 45.66f);
        public float DefaultOnlineHeading { get; set; } = 282.13f;
        public bool PersistStateAcrossSessions { get; set; } = true;

        // [HudColor]
        public bool UsePocDataIniColor { get; set; } = true;
        public RgbaColor OnlineBlueColor { get; set; } = RgbaColor.OnlineBlueDefault;
        public bool ApplyPauseMenuAccent { get; set; } = true;

        // [Isolation]
        public bool HideStoryBlipsInOnline { get; set; } = true;
        public bool DisableStoryMissionsInOnline { get; set; } = true;
        public bool DisableRandomEventsInOnline { get; set; } = true;
        public bool LockSpecialAbilityInOnline { get; set; } = true;
        public bool PausePocScriptsInStory { get; set; } = true;
        public bool RestoreMpRespawnInStory { get; set; } = true;

        public static ModConfig LoadOrCreate(string iniPath)
        {
            if (string.IsNullOrWhiteSpace(iniPath))
                return new ModConfig();

            if (!File.Exists(iniPath))
            {
                var defaults = new ModConfig();
                defaults.Save(iniPath);
                return defaults;
            }

            return FromIni(IniDocument.LoadFile(iniPath));
        }

        public static ModConfig Parse(string content) => FromIni(IniDocument.Parse(content));

        public static ModConfig FromIni(IniDocument doc)
        {
            var cfg = new ModConfig();

            // [General]
            cfg.Enabled = doc.GetBool("General", "Enabled", cfg.Enabled);
            cfg.LogLevel = ParseLogLevel(doc.GetString("General", "LogLevel", "Info"), cfg.LogLevel);
            cfg.FallbackHotkey = ParseKey(doc.GetString("General", "FallbackHotkey", "F8"), cfg.FallbackHotkey);
            cfg.DebugOverlay = doc.GetBool("General", "DebugOverlay", cfg.DebugOverlay);
            cfg.StartupDelayMs = Clamp(doc.GetInt("General", "StartupDelayMs", cfg.StartupDelayMs), 0, 30000);

            // [Wheel]
            cfg.AxisThreshold = ClampFloat(doc.GetFloat("Wheel", "AxisThreshold", cfg.AxisThreshold), 0.05f, 0.95f);
            cfg.PointerDecay = ClampFloat(doc.GetFloat("Wheel", "PointerDecay", cfg.PointerDecay), 0.0f, 0.99f);
            cfg.ShowHoverPrompt = doc.GetBool("Wheel", "ShowHoverPrompt", cfg.ShowHoverPrompt);
            cfg.OnlineSlotLabel = doc.GetString("Wheel", "OnlineSlotLabel", cfg.OnlineSlotLabel);
            cfg.SwitchCooldownMs = Clamp(doc.GetInt("Wheel", "SwitchCooldownMs", cfg.SwitchCooldownMs), 250, 10000);

            // [Switch]
            cfg.AscentTimeoutMs = Clamp(doc.GetInt("Switch", "AscentTimeoutMs", cfg.AscentTimeoutMs), 1000, 30000);
            cfg.ModelLoadTimeoutMs = Clamp(doc.GetInt("Switch", "ModelLoadTimeoutMs", cfg.ModelLoadTimeoutMs), 1000, 30000);
            cfg.DescentTimeoutMs = Clamp(doc.GetInt("Switch", "DescentTimeoutMs", cfg.DescentTimeoutMs), 1000, 30000);
            cfg.PreserveWantedLevel = doc.GetBool("Switch", "PreserveWantedLevel", cfg.PreserveWantedLevel);
            cfg.DefaultOnlineSpawn = new Vector3Data(
                doc.GetFloat("Switch", "DefaultOnlineSpawnX", cfg.DefaultOnlineSpawn.X),
                doc.GetFloat("Switch", "DefaultOnlineSpawnY", cfg.DefaultOnlineSpawn.Y),
                doc.GetFloat("Switch", "DefaultOnlineSpawnZ", cfg.DefaultOnlineSpawn.Z));
            cfg.DefaultOnlineHeading = doc.GetFloat("Switch", "DefaultOnlineHeading", cfg.DefaultOnlineHeading);
            cfg.PersistStateAcrossSessions = doc.GetBool("Switch", "PersistStateAcrossSessions", cfg.PersistStateAcrossSessions);

            // [HudColor]
            cfg.UsePocDataIniColor = doc.GetBool("HudColor", "UsePocDataIniColor", cfg.UsePocDataIniColor);
            cfg.OnlineBlueColor = new RgbaColor(
                doc.GetByte("HudColor", "OnlineBlueR", cfg.OnlineBlueColor.R),
                doc.GetByte("HudColor", "OnlineBlueG", cfg.OnlineBlueColor.G),
                doc.GetByte("HudColor", "OnlineBlueB", cfg.OnlineBlueColor.B),
                doc.GetByte("HudColor", "OnlineBlueA", cfg.OnlineBlueColor.A));
            cfg.ApplyPauseMenuAccent = doc.GetBool("HudColor", "ApplyPauseMenuAccent", cfg.ApplyPauseMenuAccent);

            // [Isolation]
            cfg.HideStoryBlipsInOnline = doc.GetBool("Isolation", "HideStoryBlipsInOnline", cfg.HideStoryBlipsInOnline);
            cfg.DisableStoryMissionsInOnline = doc.GetBool("Isolation", "DisableStoryMissionsInOnline", cfg.DisableStoryMissionsInOnline);
            cfg.DisableRandomEventsInOnline = doc.GetBool("Isolation", "DisableRandomEventsInOnline", cfg.DisableRandomEventsInOnline);
            cfg.LockSpecialAbilityInOnline = doc.GetBool("Isolation", "LockSpecialAbilityInOnline", cfg.LockSpecialAbilityInOnline);
            cfg.PausePocScriptsInStory = doc.GetBool("Isolation", "PausePocScriptsInStory", cfg.PausePocScriptsInStory);
            cfg.RestoreMpRespawnInStory = doc.GetBool("Isolation", "RestoreMpRespawnInStory", cfg.RestoreMpRespawnInStory);

            return cfg;
        }

        public void Save(string iniPath)
        {
            ToIni().SaveFile(iniPath);
        }

        public IniDocument ToIni()
        {
            var doc = new IniDocument();

            doc.Set("General", "Enabled", Enabled.ToString());
            doc.Set("General", "LogLevel", LogLevel.ToString());
            doc.Set("General", "FallbackHotkey", FallbackHotkey.ToString());
            doc.Set("General", "DebugOverlay", DebugOverlay.ToString());
            doc.Set("General", "StartupDelayMs", StartupDelayMs.ToString(CultureInfo.InvariantCulture));

            doc.Set("Wheel", "AxisThreshold", AxisThreshold.ToString("0.###", CultureInfo.InvariantCulture));
            doc.Set("Wheel", "PointerDecay", PointerDecay.ToString("0.###", CultureInfo.InvariantCulture));
            doc.Set("Wheel", "ShowHoverPrompt", ShowHoverPrompt.ToString());
            doc.Set("Wheel", "OnlineSlotLabel", OnlineSlotLabel);
            doc.Set("Wheel", "SwitchCooldownMs", SwitchCooldownMs.ToString(CultureInfo.InvariantCulture));

            doc.Set("Switch", "AscentTimeoutMs", AscentTimeoutMs.ToString(CultureInfo.InvariantCulture));
            doc.Set("Switch", "ModelLoadTimeoutMs", ModelLoadTimeoutMs.ToString(CultureInfo.InvariantCulture));
            doc.Set("Switch", "DescentTimeoutMs", DescentTimeoutMs.ToString(CultureInfo.InvariantCulture));
            doc.Set("Switch", "PreserveWantedLevel", PreserveWantedLevel.ToString());
            doc.Set("Switch", "DefaultOnlineSpawnX", DefaultOnlineSpawn.X.ToString("0.###", CultureInfo.InvariantCulture));
            doc.Set("Switch", "DefaultOnlineSpawnY", DefaultOnlineSpawn.Y.ToString("0.###", CultureInfo.InvariantCulture));
            doc.Set("Switch", "DefaultOnlineSpawnZ", DefaultOnlineSpawn.Z.ToString("0.###", CultureInfo.InvariantCulture));
            doc.Set("Switch", "DefaultOnlineHeading", DefaultOnlineHeading.ToString("0.###", CultureInfo.InvariantCulture));
            doc.Set("Switch", "PersistStateAcrossSessions", PersistStateAcrossSessions.ToString());

            doc.Set("HudColor", "UsePocDataIniColor", UsePocDataIniColor.ToString());
            doc.Set("HudColor", "OnlineBlueR", OnlineBlueColor.R.ToString(CultureInfo.InvariantCulture));
            doc.Set("HudColor", "OnlineBlueG", OnlineBlueColor.G.ToString(CultureInfo.InvariantCulture));
            doc.Set("HudColor", "OnlineBlueB", OnlineBlueColor.B.ToString(CultureInfo.InvariantCulture));
            doc.Set("HudColor", "OnlineBlueA", OnlineBlueColor.A.ToString(CultureInfo.InvariantCulture));
            doc.Set("HudColor", "ApplyPauseMenuAccent", ApplyPauseMenuAccent.ToString());

            doc.Set("Isolation", "HideStoryBlipsInOnline", HideStoryBlipsInOnline.ToString());
            doc.Set("Isolation", "DisableStoryMissionsInOnline", DisableStoryMissionsInOnline.ToString());
            doc.Set("Isolation", "DisableRandomEventsInOnline", DisableRandomEventsInOnline.ToString());
            doc.Set("Isolation", "LockSpecialAbilityInOnline", LockSpecialAbilityInOnline.ToString());
            doc.Set("Isolation", "PausePocScriptsInStory", PausePocScriptsInStory.ToString());
            doc.Set("Isolation", "RestoreMpRespawnInStory", RestoreMpRespawnInStory.ToString());

            return doc;
        }

        private static Keys ParseKey(string raw, Keys fallback)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return fallback;

            if (int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int code) &&
                Enum.IsDefined(typeof(Keys), code))
            {
                return (Keys)code;
            }

            return Enum.TryParse(raw.Trim(), true, out Keys parsed) ? parsed : fallback;
        }

        private static LogLevel ParseLogLevel(string raw, LogLevel fallback) =>
            Enum.TryParse(raw, true, out LogLevel parsed) ? parsed : fallback;

        private static int Clamp(int value, int min, int max) =>
            value < min ? min : (value > max ? max : value);

        private static float ClampFloat(float value, float min, float max) =>
            value < min ? min : (value > max ? max : value);
    }
}
