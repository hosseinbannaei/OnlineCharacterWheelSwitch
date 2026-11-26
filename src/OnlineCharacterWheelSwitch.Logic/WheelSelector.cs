using System;

namespace OnlineCharacterWheelSwitch.Logic
{
    public readonly struct WheelUpdateInput
    {
        public bool IsWheelOpen { get; }
        public float WheelAxisX { get; }
        public float WheelAxisY { get; }
        public float FallbackLookX { get; }
        public float FallbackLookY { get; }
        public bool DirectFourthSlotPressed { get; }

        public WheelUpdateInput(
            bool isWheelOpen,
            float wheelAxisX,
            float wheelAxisY,
            float fallbackLookX,
            float fallbackLookY,
            bool directFourthSlotPressed)
        {
            IsWheelOpen = isWheelOpen;
            WheelAxisX = wheelAxisX;
            WheelAxisY = wheelAxisY;
            FallbackLookX = fallbackLookX;
            FallbackLookY = fallbackLookY;
            DirectFourthSlotPressed = directFourthSlotPressed;
        }
    }

    public readonly struct WheelSelectionResult
    {
        public bool SelectedFourthSlot { get; }
        public WheelSlot? HoveredSlot { get; }
        public string Reason { get; }

        public WheelSelectionResult(bool selectedFourthSlot, WheelSlot? hoveredSlot, string reason)
        {
            SelectedFourthSlot = selectedFourthSlot;
            HoveredSlot = hoveredSlot;
            Reason = reason;
        }

        public static WheelSelectionResult None(WheelSlot? hovered = null) =>
            new WheelSelectionResult(false, hovered, null);
    }

    /// <summary>
    /// Tracks character wheel pointer/stick movement while the wheel is open and detects
    /// when the 4th (bottom) slot is selected on wheel release or direct input.
    /// </summary>
    public sealed class WheelSelector
    {
        private readonly float _axisThreshold;
        private bool _wasWheelOpen;

        public bool IsWheelOpen { get; private set; }
        public float PointerX { get; private set; }
        public float PointerY { get; private set; }
        public WheelSlot? HoveredSlot { get; private set; }

        public WheelSelector(float axisThreshold = 0.25f)
        {
            _axisThreshold = axisThreshold;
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
            if (input.DirectFourthSlotPressed)
            {
                return new WheelSelectionResult(true, WheelSlot.FourthSlot, "direct_fourth_slot");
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

                bool hasWheelAxis = Math.Abs(input.WheelAxisX) > 0.001f || Math.Abs(input.WheelAxisY) > 0.001f;
                float dx = hasWheelAxis ? input.WheelAxisX : input.FallbackLookX;
                float dy = hasWheelAxis ? input.WheelAxisY : input.FallbackLookY;

                // Keep the pointer sticky while stationary so pausing on a slot before releasing Alt still works.
                if (Math.Abs(dx) > 0.001f || Math.Abs(dy) > 0.001f)
                {
                    PointerX = Clamp(PointerX + dx, -1.5f, 1.5f);
                    PointerY = Clamp(PointerY + dy, -1.5f, 1.5f);
                    HoveredSlot = ResolveQuadrant(PointerX, PointerY, _axisThreshold);
                }

                _wasWheelOpen = true;
                return WheelSelectionResult.None(HoveredSlot);
            }

            WheelSelectionResult releaseResult = WheelSelectionResult.None();
            if (_wasWheelOpen && HoveredSlot == WheelSlot.FourthSlot)
            {
                releaseResult = new WheelSelectionResult(true, WheelSlot.FourthSlot, "wheel_release");
            }

            _wasWheelOpen = false;
            PointerX = 0f;
            PointerY = 0f;
            HoveredSlot = null;
            return releaseResult;
        }

        public static WheelSlot? ResolveQuadrant(float x, float y, float threshold)
        {
            float absX = Math.Abs(x);
            float absY = Math.Abs(y);

            if (absX < threshold && absY < threshold)
                return null;

            // Top = Michael, Bottom = 4th Slot, Right = Franklin, Left = Trevor
            if (absY >= absX)
                return y > 0f ? WheelSlot.FourthSlot : WheelSlot.Michael;

            return x > 0f ? WheelSlot.Franklin : WheelSlot.Trevor;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
