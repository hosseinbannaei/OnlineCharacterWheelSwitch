namespace OnlineCharacterWheelSwitch.Logic
{
    public enum SwitchPhase
    {
        Idle = 0,
        FirstTimeAlert = 1,
        CreatorActive = 2,
        AscentWaiting = 3,
        ApexLoading = 4,
        DescentWaiting = 5
    }

    public enum AlertResponse
    {
        None = 0,
        Confirm = 1,
        Cancel = 2
    }

    public interface ISandboxBridge
    {
        Vector3Data GetPlayerPosition();
        float GetPlayerHeading();
        int GetPlayerHealth();
        int GetPlayerArmor();
        void StartSwitchAscent(Vector3Data fromPos, Vector3Data toPos);
        bool IsSwitchAscentFinished();
        void BeginLoadScene(Vector3Data pos);
        void StopLoadScene();
        void RequestModel(WheelSlot targetSlot, string sandboxGender);
        bool IsModelLoaded(WheelSlot targetSlot, string sandboxGender);
        bool ApplyPlayerModelAndState(WheelSlot targetSlot, SandboxCharacterProfile profile, Vector3Data pos, float heading, int health, int armor);
        void StartSwitchDescent();
        bool IsSwitchInProgress();
        void AbortSwitchFailsafe();
        void ApplyHudColors(CharacterMode mode, SandboxCharacterProfile profile, HudColorPolicy policy);
        void ApplyModeIsolation(CharacterMode mode);
        AlertResponse TickFirstTimeAlert();
        void EnterBoutiqueCreator(SandboxCharacterProfile profile);
        void ExitBoutiqueCreator();
        void ShowNotification(string message);
    }

    /// <summary>
    /// Non-blocking state machine managing:
    /// 1) First-time Yes/No alert -> Ponsonbys Boutique Creator -> Sandbox Mode
    /// 2) Immersive sky-zoom Story <-> Sandbox switches with timeout failsafes
    /// </summary>
    public sealed class SwitchStateMachine
    {
        private readonly ISandboxBridge _bridge;
        private readonly HudColorPolicy _hudPolicy;
        private readonly string _profilePath;

        private long _phaseStartedMs;
        private WheelSlot _pendingTargetSlot;
        private Vector3Data _storySavedPos = new Vector3Data(-812f, 179f, 72f);
        private float _storySavedHeading;
        private int _storySavedHealth = 200;
        private int _storySavedArmor;

        public SwitchPhase Phase { get; private set; } = SwitchPhase.Idle;
        public CharacterMode CurrentMode { get; private set; } = CharacterMode.Story;
        public WheelSlot LastStorySlot { get; private set; } = WheelSlot.Michael;
        public SandboxCharacterProfile Profile { get; private set; }

        public bool IsBusy => Phase != SwitchPhase.Idle;

        public SwitchStateMachine(ISandboxBridge bridge, HudColorPolicy hudPolicy, string profilePath, SandboxCharacterProfile initialProfile = null)
        {
            _bridge = bridge;
            _hudPolicy = hudPolicy;
            _profilePath = profilePath;
            Profile = initialProfile ?? SandboxCharacterProfile.LoadFromFile(profilePath);
        }

        public void RequestSwitch(WheelSlot targetSlot, WheelSlot currentStorySlot, long nowMs)
        {
            if (IsBusy)
                return;

            if (CurrentMode == CharacterMode.Story && targetSlot == WheelSlot.FourthSlot)
            {
                LastStorySlot = currentStorySlot == WheelSlot.FourthSlot ? WheelSlot.Michael : currentStorySlot;
                CaptureStorySnapshot();

                if (!Profile.Created)
                {
                    Phase = SwitchPhase.FirstTimeAlert;
                    _phaseStartedMs = nowMs;
                    return;
                }

                BeginSkySwitch(WheelSlot.FourthSlot, Profile.LastPosition, nowMs);
            }
            else if (CurrentMode == CharacterMode.Sandbox && targetSlot != WheelSlot.FourthSlot)
            {
                CaptureSandboxSnapshot();
                BeginSkySwitch(targetSlot, _storySavedPos, nowMs);
            }
        }

        public void CompleteCreatorAndEnterSandbox(SandboxCharacterProfile updatedProfile)
        {
            updatedProfile.Created = true;
            updatedProfile.LastPosition = SandboxCharacterProfile.DefaultSandboxSpawn;
            updatedProfile.LastHeading = SandboxCharacterProfile.DefaultSandboxHeading;
            Profile = updatedProfile;
            Profile.SaveToFile(_profilePath);

            _bridge.ExitBoutiqueCreator();
            _bridge.ApplyPlayerModelAndState(
                WheelSlot.FourthSlot,
                Profile,
                Profile.LastPosition,
                Profile.LastHeading,
                Profile.Health,
                Profile.Armor);

            CurrentMode = CharacterMode.Sandbox;
            _bridge.ApplyHudColors(CharacterMode.Sandbox, Profile, _hudPolicy);
            _bridge.ApplyModeIsolation(CharacterMode.Sandbox);
            Phase = SwitchPhase.Idle;
            _bridge.ShowNotification("Entered Sandbox Mode!");
        }

        public void CancelCreator()
        {
            _bridge.ExitBoutiqueCreator();
            _bridge.ApplyPlayerModelAndState(
                LastStorySlot,
                Profile,
                _storySavedPos,
                _storySavedHeading,
                _storySavedHealth,
                _storySavedArmor);

            CurrentMode = CharacterMode.Story;
            _bridge.ApplyHudColors(CharacterMode.Story, Profile, _hudPolicy);
            _bridge.ApplyModeIsolation(CharacterMode.Story);
            Phase = SwitchPhase.Idle;
        }

        public void Update(long nowMs)
        {
            switch (Phase)
            {
                case SwitchPhase.FirstTimeAlert:
                    AlertResponse resp = _bridge.TickFirstTimeAlert();
                    if (resp == AlertResponse.Confirm)
                    {
                        Phase = SwitchPhase.CreatorActive;
                        _phaseStartedMs = nowMs;
                        _bridge.EnterBoutiqueCreator(Profile);
                    }
                    else if (resp == AlertResponse.Cancel)
                    {
                        Phase = SwitchPhase.Idle;
                    }
                    break;

                case SwitchPhase.AscentWaiting:
                    if (_bridge.IsSwitchAscentFinished() || nowMs - _phaseStartedMs > 6000)
                    {
                        Vector3Data targetPos = _pendingTargetSlot == WheelSlot.FourthSlot
                            ? Profile.LastPosition
                            : _storySavedPos;
                        _bridge.BeginLoadScene(targetPos);
                        _bridge.RequestModel(_pendingTargetSlot, Profile.Gender);
                        Phase = SwitchPhase.ApexLoading;
                        _phaseStartedMs = nowMs;
                    }
                    break;

                case SwitchPhase.ApexLoading:
                    bool loaded = _bridge.IsModelLoaded(_pendingTargetSlot, Profile.Gender);
                    if (loaded || nowMs - _phaseStartedMs > 5000)
                    {
                        bool toSandbox = _pendingTargetSlot == WheelSlot.FourthSlot;
                        Vector3Data pos = toSandbox ? Profile.LastPosition : _storySavedPos;
                        float heading = toSandbox ? Profile.LastHeading : _storySavedHeading;
                        int health = toSandbox ? Profile.Health : _storySavedHealth;
                        int armor = toSandbox ? Profile.Armor : _storySavedArmor;

                        _bridge.ApplyPlayerModelAndState(_pendingTargetSlot, Profile, pos, heading, health, armor);
                        _bridge.StopLoadScene();

                        CurrentMode = toSandbox ? CharacterMode.Sandbox : CharacterMode.Story;
                        _bridge.ApplyHudColors(CurrentMode, Profile, _hudPolicy);
                        _bridge.ApplyModeIsolation(CurrentMode);

                        _bridge.StartSwitchDescent();
                        Phase = SwitchPhase.DescentWaiting;
                        _phaseStartedMs = nowMs;
                    }
                    break;

                case SwitchPhase.DescentWaiting:
                    if (!_bridge.IsSwitchInProgress() || nowMs - _phaseStartedMs > 8000)
                    {
                        if (nowMs - _phaseStartedMs > 8000)
                            _bridge.AbortSwitchFailsafe();
                        Phase = SwitchPhase.Idle;
                    }
                    break;
            }
        }

        public void AbortAndCleanup()
        {
            if (Phase == SwitchPhase.CreatorActive)
                _bridge.ExitBoutiqueCreator();
            if (CurrentMode == CharacterMode.Sandbox)
            {
                CaptureSandboxSnapshot();
                _bridge.ApplyHudColors(CharacterMode.Story, Profile, _hudPolicy);
                _bridge.ApplyModeIsolation(CharacterMode.Story);
            }
            _bridge.StopLoadScene();
            _bridge.AbortSwitchFailsafe();
            Phase = SwitchPhase.Idle;
        }

        private void BeginSkySwitch(WheelSlot targetSlot, Vector3Data targetPos, long nowMs)
        {
            _pendingTargetSlot = targetSlot;
            Vector3Data fromPos = _bridge.GetPlayerPosition();
            _bridge.StartSwitchAscent(fromPos, targetPos);
            Phase = SwitchPhase.AscentWaiting;
            _phaseStartedMs = nowMs;
        }

        private void CaptureStorySnapshot()
        {
            _storySavedPos = _bridge.GetPlayerPosition();
            _storySavedHeading = _bridge.GetPlayerHeading();
            _storySavedHealth = _bridge.GetPlayerHealth();
            _storySavedArmor = _bridge.GetPlayerArmor();
        }

        private void CaptureSandboxSnapshot()
        {
            Profile.LastPosition = _bridge.GetPlayerPosition();
            Profile.LastHeading = _bridge.GetPlayerHeading();
            Profile.Health = _bridge.GetPlayerHealth();
            Profile.Armor = _bridge.GetPlayerArmor();
            Profile.SaveToFile(_profilePath);
        }
    }
}
