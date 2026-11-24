using System.Collections.Generic;

namespace OnlineCharacterWheelSwitch.Core
{
    public interface IClock
    {
        long NowMs { get; }
    }

    public interface ILogger
    {
        void Log(LogLevel level, string message);
    }

    public interface IGameBridge
    {
        CharacterSlot DetectCurrentPedSlot();
        CharacterState CaptureCurrentPlayerState(CharacterSlot slot);
        void ClearWantedLevel();
        void StartSwitchAscent(Vector3Data fromPosition, Vector3Data toPosition);
        bool IsSwitchAscentFinished();
        void BeginLoadScene(Vector3Data position);
        void StopLoadScene();
        void RequestModelForSlot(CharacterSlot targetSlot, string onlineGender);
        bool IsModelLoadedForSlot(CharacterSlot targetSlot, string onlineGender);
        bool ApplyPlayerModelForSlot(CharacterSlot targetSlot, string onlineGender);
        void RestorePlayerState(CharacterState state, bool restoreWeapons);
        void StartSwitchDescent();
        bool IsPlayerSwitchInProgress();
        void StopPlayerSwitchFailsafe();
        void EnsurePlayerControlEnabled();
    }

    public interface IPocBridge
    {
        bool IsAvailable { get; }
        string GetPreferredGender();
        RgbaColor? GetConfiguredHudColor();
        bool TryGetSavedOnlineLocation(out Vector3Data position, out float heading);
        void SaveOnlineLocation(Vector3Data position, float heading);
        void ActivateOnlineMode();
        void DeactivateOnlineMode(ModConfig config);
        void EnsureTrueMpModelHash();
        IReadOnlyList<WeaponSnapshot> LoadFallbackOnlineWeapons(string gender);
    }

    public interface IHudBridge
    {
        void CaptureVanillaColorsIfNeeded(HudColorPolicy policy);
        void ApplyColors(IReadOnlyDictionary<int, RgbaColor> colors);
        void SetMainPlayerBlipColor(CharacterMode mode, CharacterSlot slot);
    }

    public interface IIsolationBridge
    {
        void ApplyOnlineIsolation(ModConfig config);
        void ApplyStoryIsolation(ModConfig config);
    }

    public interface IStateStore
    {
        CharacterState GetOrCreate(CharacterSlot slot);
        void SaveState(CharacterState state);
        void PersistToDisk();
    }
}
