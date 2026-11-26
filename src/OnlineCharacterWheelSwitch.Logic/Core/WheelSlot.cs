namespace OnlineCharacterWheelSwitch.Logic
{
    public enum WheelSlot
    {
        Michael = 0,
        Franklin = 1,
        Trevor = 2,
        FourthSlot = 3
    }

    public enum CharacterMode
    {
        Story = 0,
        Sandbox = 1
    }

    public readonly struct Vector3Data
    {
        public float X { get; }
        public float Y { get; }
        public float Z { get; }

        public Vector3Data(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Vector3Data Zero => new Vector3Data(0f, 0f, 0f);
    }

    public readonly struct RgbaColor
    {
        public int R { get; }
        public int G { get; }
        public int B { get; }
        public int A { get; }

        public RgbaColor(int r, int g, int b, int a = 255)
        {
            R = Clamp(r);
            G = Clamp(g);
            B = Clamp(b);
            A = Clamp(a);
        }

        public RgbaColor Darken(float factor = 0.65f) =>
            new RgbaColor((int)(R * factor), (int)(G * factor), (int)(B * factor), A);

        private static int Clamp(int v) => v < 0 ? 0 : (v > 255 ? 255 : v);

        public override string ToString() => $"{R},{G},{B},{A}";

        public static bool TryParse(string raw, out RgbaColor color)
        {
            color = default;
            if (string.IsNullOrWhiteSpace(raw))
                return false;
            var parts = raw.Split(',');
            if (parts.Length < 3)
                return false;
            if (!int.TryParse(parts[0].Trim(), out int r) ||
                !int.TryParse(parts[1].Trim(), out int g) ||
                !int.TryParse(parts[2].Trim(), out int b))
                return false;
            int a = 255;
            if (parts.Length >= 4)
                int.TryParse(parts[3].Trim(), out a);
            color = new RgbaColor(r, g, b, a);
            return true;
        }
    }
}
