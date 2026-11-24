using System;

namespace OnlineCharacterWheelSwitch.Core
{
    public readonly struct WheelUpdateInput
    {
        public bool IsWheelOpen { get; }
        public float WheelAxisX { get; }
        public float WheelAxisY { get; }
        public float FallbackLookX { get; }
        public float FallbackLookY { get; }
        public bool DirectMichaelPressed { get; }
        public bool DirectFranklinPressed { get; }
        public bool DirectTrevorPressed { get; }
        public bool DirectOnlinePressed { get; }
        public CharacterMode CurrentMode { get; }
        public CharacterSlot ActiveSlot { get; }

        public WheelUpdateInput(
            bool isWheelOpen,
            float wheelAxisX,
            float wheelAxisY,
            float fallbackLookX,
            float fallbackLookY,
            bool directMichaelPressed,
            bool directFranklinPressed,
            bool directTrevorPressed,
            bool directOnlinePressed,
            CharacterMode currentMode,
            CharacterSlot activeSlot)
        {
            IsWheelOpen = isWheelOpen;
            WheelAxisX = wheelAxisX;
            WheelAxisY = wheelAxisY;
            FallbackLookX = fallbackLookX;
            FallbackLookY = fallbackLookY;
            DirectMichaelPressed = directMichaelPressed;
            DirectFranklinPressed = directFranklinPressed;
            DirectTrevorPressed = directTrevorPressed;
            DirectOnlinePressed = directOnlinePressed;
            CurrentMode = currentMode;
            ActiveSlot = activeSlot;
        }
    }

    public readonly struct WheelSelectionResult
    {
        public bool ShouldTriggerSwitch { get; }
        public CharacterSlot TargetSlot { get; }
        public bool ConsumeInputOnly { get; }
        public string Reason { get; }

        public WheelSelectionResult(bool shouldTriggerSwitch, CharacterSlot targetSlot, bool consumeInputOnly, string reason)
        {
            ShouldTriggerSwitch = shouldTriggerSwitch;
            TargetSlot = targetSlot;
            ConsumeInputOnly = consumeInputOnly;
            Reason = reason;
        }

        public static WheelSelectionResult None => new WheelSelectionResult(false, CharacterSlot.Michael, false, null);
    }

    /// <summary>
    /// Tracks GTA character wheel pointer/stick quadrants and resolves whether
    /// a slot selection should be handled by our Online bridge or vanilla Story Mode.
    /// </summary>
    public sealed class WheelSelector
    {
        private readonly float _axisThreshold;
        private readonly float _pointerDecay;
        private bool _wasWheelOpen;

        public bool IsWheelOpen { get; private set; }
        public float PointerX { get; private set; }
        public float PointerY { get; private set; }
        public CharacterSlot? HoveredSlot { get; private set; }

        public WheelSelector(float axisThreshold = 0.25f, float pointerDecay = 0.88f)
        {
            _axisThreshold = axisThreshold;
            _pointerDecay = pointerDecay;
        }

        public void Reset()
        {
            IsWheelOpen = false;
            _wasWheelOpen = false;
            PointerX = 0f;
            PointerY = 0f;
            HoveredSlot = null;
        }

        public WheelSelectionResult Update(in WheelUpdateInput input)
        {
            // Direct quick-select keys (e.g. F5/F6/F7/F8 vanilla binds or SelectCharacterMultiplayer).
            if (input.DirectOnlinePressed)
            {
                return ResolveSlotSelection(CharacterSlot.Online, input.CurrentMode, input.ActiveSlot, "direct_online_control");
            }

            if (input.CurrentMode == CharacterMode.Online)
            {
                if (input.DirectMichaelPressed)
                    return ResolveSlotSelection(CharacterSlot.Michael, input.CurrentMode, input.ActiveSlot, "direct_michael_from_online");
                if (input.DirectFranklinPressed)
                    return ResolveSlotSelection(CharacterSlot.Franklin, input.CurrentMode, input.ActiveSlot, "direct_franklin_from_online");
                if (input.DirectTrevorPressed)
                    return ResolveSlotSelection(CharacterSlot.Trevor, input.CurrentMode, input.ActiveSlot, "direct_trevor_from_online");
            }

            IsWheelOpen = input.IsWheelOpen;

            if (input.IsWheelOpen)
            {
                if (!_wasWheelOpen)
                {
                    PointerX = 0f;
                    PointerY = 0f;
                    HoveredSlot = null;
                }

                float dx = Math.Abs(input.WheelAxisX) > 0.001f || Math.Abs(input.WheelAxisY) > 0.001f
                    ? input.WheelAxisX
                    : input.FallbackLookX;
                float dy = Math.Abs(input.WheelAxisX) > 0.001f || Math.Abs(input.WheelAxisY) > 0.001f
                    ? input.WheelAxisY
                    : input.FallbackLookY;

                PointerX = Clamp(PointerX * _pointerDecay + dx, -1.5f, 1.5f);
                PointerY = Clamp(PointerY * _pointerDecay + dy, -1.5f, 1.5f);
                HoveredSlot = ResolveQuadrant(PointerX, PointerY, _axisThreshold);
                _wasWheelOpen = true;
                return WheelSelectionResult.None;
            }

            WheelSelectionResult releaseResult = WheelSelectionResult.None;
            if (_wasWheelOpen && HoveredSlot.HasValue)
            {
                releaseResult = ResolveSlotSelection(HoveredSlot.Value, input.CurrentMode, input.ActiveSlot, "wheel_release");
            }

            _wasWheelOpen = false;
            PointerX = 0f;
            PointerY = 0f;
            HoveredSlot = null;
            return releaseResult;
        }

        public static CharacterSlot? ResolveQuadrant(float x, float y, float threshold)
        {
            float absX = Math.Abs(x);
            float absY = Math.Abs(y);

            if (absX < threshold && absY < threshold)
                return null;

            // Top = Michael, Right = Franklin, Left = Trevor, Bottom = Online (4th slot)
            if (absY >= absX)
                return y > 0f ? CharacterSlot.Online : CharacterSlot.Michael;

            return x > 0f ? CharacterSlot.Franklin : CharacterSlot.Trevor;
        }

        private static WheelSelectionResult ResolveSlotSelection(
            CharacterSlot target,
            CharacterMode currentMode,
            CharacterSlot activeSlot,
            string reason)
        {
            if (currentMode == CharacterMode.Story)
            {
                if (target == CharacterSlot.Online)
                    return new WheelSelectionResult(true, CharacterSlot.Online, true, reason);

                // Let vanilla GTA V handle M <-> F <-> T transitions natively.
                return WheelSelectionResult.None;
            }

            // Currently in Online Mode (MP ped active)
            if (target == CharacterSlot.Online || target == activeSlot)
            {
                // Already Online: consume input so GTA Online sign-in prompt never triggers.
                return new WheelSelectionResult(false, CharacterSlot.Online, true, reason + "_already_online");
            }

            // Switching from Online back to Michael / Franklin / Trevor.
            return new WheelSelectionResult(true, target, true, reason);
        }

        private static float Clamp(float value, float min, float max) =>
            value < min ? min : (value > max ? max : value);
    }
}
