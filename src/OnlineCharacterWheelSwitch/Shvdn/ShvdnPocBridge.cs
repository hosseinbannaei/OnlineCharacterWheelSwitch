using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GTA;
using GTA.Math;
using GTA.Native;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Shvdn
{
    /// <summary>
    /// Reflection-based integration bridge for PlayableOnlineCharacter.dll and SHVDN ScriptDomain.
    /// Avoids hard binary coupling while safely orchestrating POC scripts, outfits, weapons,
    /// blips, LemonUI menus, iFruit contacts, personal vehicle, and MP respawn behavior.
    /// </summary>
    public sealed class ShvdnPocBridge : IPocBridge
    {
        private static readonly BindingFlags AllStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly BindingFlags AllInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private readonly ILogger _logger;
        private readonly string _pocFolder;

        private Assembly _pocAssembly;
        private Type _class1Type;
        private Type _hudColorsType;
        private Type _characterMenuType;
        private Type _manageWeaponsType;
        private Type _mpRespawnType;
        private Type _pvType;
        private Type _shootingRangeType;
        private Type _gunlockerType;
        private Type _pdmType;

        private bool _resolvedTypes;

        public ShvdnPocBridge(ILogger logger, string scriptsDirectory)
        {
            _logger = logger;
            _pocFolder = Path.Combine(scriptsDirectory ?? "scripts", "PlayableOnlineCharacter");
        }

        public bool IsAvailable
        {
            get
            {
                EnsureResolved();
                return _pocAssembly != null && _class1Type != null;
            }
        }

        public string GetPreferredGender()
        {
            EnsureResolved();
            string gender = GetStaticField<string>(_class1Type, "LastGender");
            if (string.IsNullOrWhiteSpace(gender))
            {
                IniDocument mainIni = IniDocument.LoadFile(Path.Combine(_pocFolder, "Main.ini"));
                gender = mainIni.GetString("LAST_SAVED_CHARACTER", "GENDER", "F");
            }
            return string.Equals(gender, "M", StringComparison.OrdinalIgnoreCase) ? "M" : "F";
        }

        public RgbaColor? GetConfiguredHudColor()
        {
            EnsureResolved();
            if (_hudColorsType != null)
            {
                object vecObj = GetStaticField<object>(_hudColorsType, "HudColor");
                if (vecObj is Vector3 vec && (vec.X > 0 || vec.Y > 0 || vec.Z > 0))
                {
                    return new RgbaColor(ClampByte(vec.X), ClampByte(vec.Y), ClampByte(vec.Z), 255);
                }
            }

            string genderFolder = GetPreferredGender() == "M" ? "Male" : "Female";
            IniDocument dataIni = IniDocument.LoadFile(Path.Combine(_pocFolder, genderFolder, "Data.ini"));
            string colorRaw = dataIni.GetString("HUDCOLOR", "COLOR", null);
            if (RgbaColor.TryParsePocRgb(colorRaw, out RgbaColor parsed))
                return parsed;

            return null;
        }

        public bool TryGetSavedOnlineLocation(out Vector3Data position, out float heading)
        {
            EnsureResolved();
            position = Vector3Data.Zero;
            heading = 0f;

            object coordsObj = GetStaticField<object>(_class1Type, "Last_Location_Coords");
            if (coordsObj is Vector3 coords && (Math.Abs(coords.X) > 0.01f || Math.Abs(coords.Y) > 0.01f || Math.Abs(coords.Z) > 0.01f))
            {
                position = new Vector3Data(coords.X, coords.Y, coords.Z);
                heading = GetStaticField<float>(_class1Type, "Last_Location_Heading");
                return true;
            }

            IniDocument mainIni = IniDocument.LoadFile(Path.Combine(_pocFolder, "Main.ini"));
            string rawPos = mainIni.GetString("SETTINGS", "Last_Location_Coords", null);
            if (Vector3Data.TryParse(rawPos, out Vector3Data parsedPos))
            {
                position = parsedPos;
                heading = mainIni.GetFloat("SETTINGS", "Last_Location_Heading", 0f);
                return true;
            }

            return false;
        }

        public void SaveOnlineLocation(Vector3Data position, float heading)
        {
            EnsureResolved();
            if (_class1Type != null)
            {
                SetStaticField(_class1Type, "Last_Location_Coords", new Vector3(position.X, position.Y, position.Z));
                SetStaticField(_class1Type, "Last_Location_Heading", heading);

                object configObj = GetStaticField<object>(_class1Type, "Config");
                if (configObj is ScriptSettings settings)
                {
                    settings.SetValue("SETTINGS", "Last_Location_Coords", new Vector3(position.X, position.Y, position.Z));
                    settings.SetValue("SETTINGS", "Last_Location_Heading", heading);
                    settings.Save();
                }
            }
        }

        public void ActivateOnlineMode()
        {
            EnsureResolved();
            if (!IsAvailable)
                return;

            try
            {
                string gender = GetPreferredGender();
                string genderFolder = gender == "M" ? "Male" : "Female";
                string dataIniPath = Path.Combine(_pocFolder, genderFolder, "Data.ini");
                string weaponsIniPath = Path.Combine(_pocFolder, genderFolder, "Weapons.ini");

                // Initialize gender/path statics before menu & outfit setup so POC never falls back to null/Male defaults.
                SetStaticField(_class1Type, "LastGender", gender);
                SetStaticField(_class1Type, "GenderString", genderFolder);
                SetStaticField(_class1Type, "ChangeModelOnLoad", false);
                SetStaticField(_class1Type, "Change_Model_On_Hit_Manual_Key", false);
                SetStaticField(_class1Type, "Disable_Char_Switch_on_Left_Alt", false);
                SetStaticField(_class1Type, "Prevent_Change_Model", true);
                SetStaticField(_class1Type, "SetModel", true);
                SetStaticField(_class1Type, "SwappedPlayerModel", true);
                SetStaticField(_class1Type, "HasSwappedCharacterThisSession", true);
                SetStaticField(_class1Type, "SetClothes", false);
                SetStaticField(_class1Type, "SetupCharacterCustomizerBlips", true);

                if (_characterMenuType != null)
                {
                    SetStaticField(_characterMenuType, "CurrentPlayer_loadIni", genderFolder + "\\Data.ini");
                    SetStaticField(_characterMenuType, "CurrentPlayer_PresetOutfits", genderFolder + "\\Outfits\\");
                    InvokeStatic(_characterMenuType, "LoadIniFile", dataIniPath);

                    if (GetStaticField<object>(_characterMenuType, "ChangeOutfitMenu") == null)
                    {
                        InvokeStatic(_characterMenuType, "AddMenu");
                    }

                    object playerOutfits = GetStaticField<object>(_characterMenuType, "PlayerOutfits");
                    if (!(playerOutfits is ICollection outfitCollection) || outfitCollection.Count == 0)
                    {
                        InvokeStatic(_characterMenuType, "AddChangeOutfitOptions");
                    }
                }

                ResumePocScripts();

                bool setupDone = GetStaticField<bool>(_class1Type, "SetupAllMenus");
                if (!setupDone)
                {
                    InvokeStatic(_class1Type, "SetupGlobalMenus");
                    SetStaticField(_class1Type, "SetupAllMenus", true);
                }

                if (_characterMenuType != null)
                {
                    string lastOutfit = GetStaticField<string>(_characterMenuType, "LastWornOutfitId");
                    Ped playerPed = Game.Player.Character;
                    if (playerPed != null && playerPed.Exists())
                    {
                        if (!string.IsNullOrWhiteSpace(lastOutfit))
                            InvokeStatic(_characterMenuType, "ApplyPlayerOutfit", playerPed, lastOutfit);
                        else
                            InvokeStatic(_characterMenuType, "ApplyLastWornPlayerOutfit", playerPed);

                        InvokeStatic(_characterMenuType, "ApplyBlendData");
                        InvokeStatic(_characterMenuType, "ApplyTattooData");
                        InvokeStatic(_characterMenuType, "SetPlayerWalkingStyle");
                        InvokeStatic(_characterMenuType, "SetMood");
                    }
                }

                if (_manageWeaponsType != null)
                {
                    // Never invoke ManageWeapons.LoadFunction() inside apex handoff because it calls Script.Wait().
                    // Weapons are restored immediately by ShvdnGameBridge.RestorePlayerState; OnTick syncs Weapons.ini thereafter.
                    InvokeStatic(_manageWeaponsType, "LoadIniFile", weaponsIniPath);
                    SetStaticField(_manageWeaponsType, "OnLoad", false);
                    SetStaticField(_manageWeaponsType, "LoadedWeapons", true);
                }

                if (_hudColorsType != null)
                {
                    InvokeStatic(_hudColorsType, "LoadIniFile", dataIniPath);
                }

                bool enableMpRespawn = GetStaticField<bool>(_class1Type, "Enable_MP_Respawn");
                if (_mpRespawnType != null && enableMpRespawn)
                {
                    InvokeStatic(_mpRespawnType, "SetRespawnStat", false);
                }

                SetPocIFruitContactsActive(true);

                // Keep true MP ped hash active so Story Mode mission scripts ignore the Online ped.
                EnsureTrueMpModelHash();
            }
            catch (Exception ex)
            {
                _logger.Log(LogLevel.Error, $"ActivateOnlineMode error: {ex.Message}");
            }
        }

        public void DeactivateOnlineMode(ModConfig config)
        {
            EnsureResolved();
            if (!IsAvailable)
                return;

            try
            {
                if (_manageWeaponsType != null)
                {
                    // Avoid ManageWeapons.SaveFunction() (calls Script.Wait); SwitchStateMachine already captured State.ini.
                    SetStaticField(_manageWeaponsType, "OnLoad", false);
                    SetStaticField(_manageWeaponsType, "LoadedWeapons", false);
                }

                SetStaticField(_class1Type, "SetModel", false);
                SetStaticField(_class1Type, "SwappedPlayerModel", false);
                SetStaticField(_class1Type, "ChangeModelOnLoad", false);
                SetStaticField(_class1Type, "Change_Model_On_Hit_Manual_Key", false);
                SetStaticField(_class1Type, "SetupCharacterCustomizerBlips", false);

                if (config == null || config.PausePocScriptsInStory)
                    PausePocScripts();

                HideAllPocMenus();
                CleanupPocWorldArtifacts();
                SetPocIFruitContactsActive(false);

                if (_mpRespawnType != null && (config == null || config.RestoreMpRespawnInStory))
                {
                    InvokeStatic(_mpRespawnType, "SetRespawnStat", true);
                }
            }
            catch (Exception ex)
            {
                _logger.Log(LogLevel.Error, $"DeactivateOnlineMode error: {ex.Message}");
            }
        }

        public void EnsureTrueMpModelHash()
        {
            EnsureResolved();
            if (_class1Type == null)
                return;

            try
            {
                Ped ped = Game.Player.Character;
                if (ped == null || !ped.Exists())
                    return;

                uint modelHash = (uint)ped.Model.Hash;
                if (modelHash != (uint)PedHash.FreemodeMale01 && modelHash != (uint)PedHash.FreemodeFemale01)
                {
                    InvokeStatic(_class1Type, "PlayerModelSetBack");
                }
            }
            catch (Exception ex)
            {
                _logger.Log(LogLevel.Debug, $"EnsureTrueMpModelHash error: {ex.Message}");
            }
        }

        public IReadOnlyList<WeaponSnapshot> LoadFallbackOnlineWeapons(string gender)
        {
            var snapshots = new List<WeaponSnapshot>();
            string genderFolder = string.Equals(gender, "M", StringComparison.OrdinalIgnoreCase) ? "Male" : "Female";
            string weaponsIniPath = Path.Combine(_pocFolder, genderFolder, "Weapons.ini");

            foreach (PocWeaponEntry entry in PocWeaponsParser.ParseFile(weaponsIniPath))
            {
                if (!Enum.TryParse(entry.WeaponName, true, out WeaponHash wHash))
                    continue;

                var compHashes = new List<uint>();
                foreach (string compName in entry.ComponentNames)
                {
                    if (Enum.TryParse(compName, true, out WeaponComponentHash cHash))
                        compHashes.Add((uint)cHash);
                }

                snapshots.Add(new WeaponSnapshot((uint)wHash, entry.Ammo, entry.Tint, compHashes));
            }

            return snapshots;
        }

        public ISet<int> GetKnownOnlineBlipHandles()
        {
            EnsureResolved();
            var handles = new HashSet<int>();
            if (!IsAvailable)
                return handles;

            try
            {
                object customizerList = GetStaticField<object>(_class1Type, "Character_Customizer_Location_Blips");
                if (customizerList is IEnumerable blips)
                {
                    foreach (object item in blips)
                    {
                        if (item is Blip b && b.Exists())
                            handles.Add(b.Handle);
                    }
                }

                if (_shootingRangeType != null)
                {
                    object rangeBlip = GetStaticField<object>(_shootingRangeType, "GunrangeBlip");
                    if (rangeBlip is Blip b && b.Exists())
                        handles.Add(b.Handle);
                }

                if (_pvType != null)
                {
                    object savedVeh = GetStaticField<object>(_pvType, "PlayerPersistantRide");
                    if (savedVeh != null)
                    {
                        PropertyInfo blipProp = savedVeh.GetType().GetProperty("Blip", AllInstance);
                        if (blipProp?.GetValue(savedVeh) is Blip pvBlip && pvBlip.Exists())
                            handles.Add(pvBlip.Handle);
                    }
                }

                foreach (Script script in GetPocScriptInstances())
                {
                    if (_pdmType != null && _pdmType.IsInstanceOfType(script))
                    {
                        FieldInfo blipIndexField = _pdmType.GetField("BlipIndex", AllInstance);
                        if (blipIndexField != null && blipIndexField.GetValue(script) is int blipHandle && blipHandle > 0)
                            handles.Add(blipHandle);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Log(LogLevel.Debug, $"GetKnownOnlineBlipHandles error: {ex.Message}");
            }

            return handles;
        }

        private void PausePocScripts()
        {
            foreach (Script script in GetPocScriptInstances())
            {
                if (!script.IsPaused)
                    script.Pause();
            }
        }

        private void ResumePocScripts()
        {
            foreach (Script script in GetPocScriptInstances())
            {
                if (script.IsPaused)
                    script.Resume();
            }
        }

        private List<Script> GetPocScriptInstances()
        {
            var result = new List<Script>();
            if (_pocAssembly == null)
                return result;

            try
            {
                Assembly shvdnAsm = null;
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (string.Equals(asm.GetName().Name, "ScriptHookVDotNet", StringComparison.OrdinalIgnoreCase))
                    {
                        shvdnAsm = asm;
                        break;
                    }
                }

                Type domainType = shvdnAsm?.GetType("SHVDN.ScriptDomain");
                object currentDomain = domainType?.GetProperty("CurrentDomain", AllStatic)?.GetValue(null);
                if (!(domainType?.GetProperty("RunningScripts", AllInstance)?.GetValue(currentDomain) is Array runningScripts))
                    return result;

                foreach (object shvdnScript in runningScripts)
                {
                    if (shvdnScript == null)
                        continue;

                    object instance = shvdnScript.GetType().GetProperty("ScriptInstance", AllInstance)?.GetValue(shvdnScript);
                    if (instance is Script gtaScript && instance.GetType().Assembly == _pocAssembly)
                    {
                        result.Add(gtaScript);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Log(LogLevel.Debug, $"GetPocScriptInstances reflection error: {ex.Message}");
            }

            return result;
        }

        private void HideAllPocMenus()
        {
            HidePool(GetStaticField<object>(_class1Type, "Woredrobepool"));
            HidePool(GetStaticField<object>(_characterMenuType, "Woredrobepool"));
            HidePool(GetStaticField<object>(_gunlockerType, "GunmodLemonUIObjectPool"));
            HidePool(GetStaticField<object>(_pvType, "modLemonUIObjectPool"));

            foreach (Script script in GetPocScriptInstances())
            {
                if (_pdmType != null && _pdmType.IsInstanceOfType(script))
                {
                    HidePool(_pdmType.GetField("modLemonUIObjectPool", AllInstance)?.GetValue(script));
                    HidePool(_pdmType.GetField("RemoveLemonUIObjectPool", AllInstance)?.GetValue(script));
                }
            }
        }

        private static void HidePool(object poolObj)
        {
            if (poolObj == null)
                return;

            MethodInfo hideAll = poolObj.GetType().GetMethod("HideAll", BindingFlags.Public | BindingFlags.Instance);
            hideAll?.Invoke(poolObj, null);
        }

        private void CleanupPocWorldArtifacts()
        {
            if (GetStaticField<object>(_class1Type, "Character_Customizer_Location_Blips") is IList customizerBlips)
            {
                foreach (object item in customizerBlips)
                {
                    if (item is Blip b && b.Exists())
                        b.Delete();
                }
                customizerBlips.Clear();
            }

            if (_shootingRangeType != null)
            {
                if (GetStaticField<object>(_shootingRangeType, "GunrangeBlip") is Blip rangeBlip && rangeBlip.Exists())
                    rangeBlip.Delete();
            }

            if (_pvType != null)
            {
                object savedVeh = GetStaticField<object>(_pvType, "PlayerPersistantRide");
                if (savedVeh != null)
                {
                    Type svType = savedVeh.GetType();
                    if (svType.GetProperty("Blip", AllInstance)?.GetValue(savedVeh) is Blip pvBlip && pvBlip.Exists())
                        pvBlip.Delete();
                    if (svType.GetProperty("SaveVeh", AllInstance)?.GetValue(savedVeh) is Vehicle pvVeh && pvVeh.Exists())
                        pvVeh.Delete();
                    if (svType.GetProperty("Mechanic", AllInstance)?.GetValue(savedVeh) is Ped mech && mech.Exists())
                        mech.Delete();
                }
            }

            foreach (Script script in GetPocScriptInstances())
            {
                if (_pdmType != null && _pdmType.IsInstanceOfType(script))
                {
                    FieldInfo blipIdxField = _pdmType.GetField("BlipIndex", AllInstance);
                    if (blipIdxField != null && blipIdxField.GetValue(script) is int blipHandle && blipHandle > 0)
                    {
                        var pdmBlip = new Blip(blipHandle);
                        if (pdmBlip.Exists())
                            pdmBlip.Delete();
                        blipIdxField.SetValue(script, 0);
                    }
                }
            }
        }

        private void SetPocIFruitContactsActive(bool active)
        {
            if (_pvType == null)
                return;

            object ifruit = GetStaticField<object>(_pvType, "ifruit");
            if (ifruit == null)
                return;

            object contactsObj = ifruit.GetType().GetProperty("Contacts", AllInstance)?.GetValue(ifruit);
            if (!(contactsObj is IEnumerable contacts))
                return;

            foreach (object contact in contacts)
            {
                if (contact == null)
                    continue;
                PropertyInfo activeProp = contact.GetType().GetProperty("Active", AllInstance);
                if (activeProp != null && activeProp.CanWrite)
                    activeProp.SetValue(contact, active);
            }
        }

        private void EnsureResolved()
        {
            if (_resolvedTypes && _pocAssembly != null)
                return;

            _resolvedTypes = true;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (string.Equals(asm.GetName().Name, "PlayableOnlineCharacter", StringComparison.OrdinalIgnoreCase))
                {
                    _pocAssembly = asm;
                    break;
                }
            }

            if (_pocAssembly == null)
                return;

            _class1Type = _pocAssembly.GetType("PlayableOnlineCharacter.Class1");
            _hudColorsType = _pocAssembly.GetType("PlayableOnlineCharacter.HudColors");
            _characterMenuType = _pocAssembly.GetType("PlayableOnlineCharacter.CharacterMenu");
            _manageWeaponsType = _pocAssembly.GetType("PlayableOnlineCharacter.ManageWeapons");
            _mpRespawnType = _pocAssembly.GetType("PlayableOnlineCharacter.MPRespawn");
            _pvType = _pocAssembly.GetType("PlayableOnlineCharacter.ManagePersistantPersonalVehicle");
            _shootingRangeType = _pocAssembly.GetType("PlayableOnlineCharacter.ShootingRange");
            _gunlockerType = _pocAssembly.GetType("PlayableOnlineCharacter.Gunlocker");
            _pdmType = _pocAssembly.GetType("PlayableOnlineCharacter.PDM");
        }

        private static T GetStaticField<T>(Type type, string fieldName)
        {
            if (type == null)
                return default;
            FieldInfo fi = type.GetField(fieldName, AllStatic);
            if (fi == null)
                return default;
            object value = fi.GetValue(null);
            return value is T typed ? typed : default;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo fi = type?.GetField(fieldName, AllStatic);
            fi?.SetValue(null, value);
        }

        private static void InvokeStatic(Type type, string methodName, params object[] args)
        {
            if (type == null)
                return;

            MethodInfo mi = args == null || args.Length == 0
                ? type.GetMethod(methodName, AllStatic, null, Type.EmptyTypes, null)
                : FindMatchingMethod(type, methodName, args);

            mi?.Invoke(null, args);
        }

        private static MethodInfo FindMatchingMethod(Type type, string methodName, object[] args)
        {
            foreach (MethodInfo m in type.GetMethods(AllStatic))
            {
                if (m.Name != methodName)
                    continue;
                ParameterInfo[] p = m.GetParameters();
                if (p.Length != args.Length)
                    continue;

                bool match = true;
                for (int i = 0; i < p.Length; i++)
                {
                    if (args[i] != null && !p[i].ParameterType.IsInstanceOfType(args[i]))
                    {
                        match = false;
                        break;
                    }
                }
                if (match)
                    return m;
            }
            return null;
        }

        private static byte ClampByte(float value)
        {
            int rounded = (int)Math.Round(value);
            if (rounded < 0) return 0;
            if (rounded > 255) return 255;
            return (byte)rounded;
        }
    }
}
