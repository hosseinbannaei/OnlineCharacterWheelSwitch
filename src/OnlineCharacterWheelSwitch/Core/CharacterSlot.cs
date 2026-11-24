using System;
using System.Collections.Generic;
using System.Globalization;

namespace OnlineCharacterWheelSwitch.Core
{
    public enum CharacterSlot
    {
        Michael = 0,
        Franklin = 1,
        Trevor = 2,
        Online = 3
    }

    public enum CharacterMode
    {
        Story = 0,
        Online = 1
    }

    public readonly struct Vector3Data : IEquatable<Vector3Data>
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

        public bool IsNearZero(float epsilon = 0.01f) =>
            Math.Abs(X) < epsilon && Math.Abs(Y) < epsilon && Math.Abs(Z) < epsilon;

        public float DistanceTo(Vector3Data other)
        {
            float dx = X - other.X;
            float dy = Y - other.Y;
            float dz = Z - other.Z;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public bool Equals(Vector3Data other) =>
            X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);

        public override bool Equals(object obj) => obj is Vector3Data other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = X.GetHashCode();
                hash = (hash * 397) ^ Y.GetHashCode();
                hash = (hash * 397) ^ Z.GetHashCode();
                return hash;
            }
        }

        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "{0:0.###},{1:0.###},{2:0.###}", X, Y, Z);

        public static bool TryParse(string value, out Vector3Data result)
        {
            result = Zero;
            if (string.IsNullOrWhiteSpace(value))
                return false;

            // Supports both "x,y,z" and POC's "X:1.0 Y:2.0 Z:3.0" format.
            string normalized = value.Trim();
            if (normalized.IndexOf("X:", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var tokens = normalized.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                float x = 0f, y = 0f, z = 0f;
                bool hasX = false, hasY = false, hasZ = false;
                foreach (var token in tokens)
                {
                    if (token.StartsWith("X:", StringComparison.OrdinalIgnoreCase))
                        hasX = float.TryParse(token.Substring(2), NumberStyles.Float, CultureInfo.InvariantCulture, out x);
                    else if (token.StartsWith("Y:", StringComparison.OrdinalIgnoreCase))
                        hasY = float.TryParse(token.Substring(2), NumberStyles.Float, CultureInfo.InvariantCulture, out y);
                    else if (token.StartsWith("Z:", StringComparison.OrdinalIgnoreCase))
                        hasZ = float.TryParse(token.Substring(2), NumberStyles.Float, CultureInfo.InvariantCulture, out z);
                }

                if (hasX && hasY && hasZ)
                {
                    result = new Vector3Data(x, y, z);
                    return true;
                }
                return false;
            }

            var parts = normalized.Split(',');
            if (parts.Length != 3)
                return false;

            if (float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float px) &&
                float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float py) &&
                float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float pz))
            {
                result = new Vector3Data(px, py, pz);
                return true;
            }

            return false;
        }
    }

    public readonly struct RgbaColor : IEquatable<RgbaColor>
    {
        public byte R { get; }
        public byte G { get; }
        public byte B { get; }
        public byte A { get; }

        public RgbaColor(byte r, byte g, byte b, byte a = 255)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public static RgbaColor OnlineBlueDefault => new RgbaColor(0, 147, 255, 255);

        public RgbaColor ScaleRgb(float factor)
        {
            byte Scale(byte c)
            {
                int val = (int)Math.Round(c * factor);
                if (val < 0) return 0;
                if (val > 255) return 255;
                return (byte)val;
            }

            return new RgbaColor(Scale(R), Scale(G), Scale(B), A);
        }

        public bool Equals(RgbaColor other) => R == other.R && G == other.G && B == other.B && A == other.A;

        public override bool Equals(object obj) => obj is RgbaColor other && Equals(other);

        public override int GetHashCode() => (R << 24) | (G << 16) | (B << 8) | A;

        public override string ToString() => $"{R},{G},{B},{A}";

        public static bool TryParsePocRgb(string raw, out RgbaColor color, byte alpha = 255)
        {
            color = OnlineBlueDefault;
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            int r = 0, g = 147, b = 255;
            bool hasR = false, hasG = false, hasB = false;
            var parts = raw.Split(new[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                if (part.StartsWith("R:", StringComparison.OrdinalIgnoreCase))
                    hasR = int.TryParse(part.Substring(2), NumberStyles.Integer, CultureInfo.InvariantCulture, out r);
                else if (part.StartsWith("G:", StringComparison.OrdinalIgnoreCase))
                    hasG = int.TryParse(part.Substring(2), NumberStyles.Integer, CultureInfo.InvariantCulture, out g);
                else if (part.StartsWith("B:", StringComparison.OrdinalIgnoreCase))
                    hasB = int.TryParse(part.Substring(2), NumberStyles.Integer, CultureInfo.InvariantCulture, out b);
            }

            if (!(hasR && hasG && hasB))
                return false;

            color = new RgbaColor(ClampByte(r), ClampByte(g), ClampByte(b), alpha);
            return true;
        }

        private static byte ClampByte(int value) =>
            value < 0 ? (byte)0 : (value > 255 ? (byte)255 : (byte)value);
    }

    public sealed class WeaponSnapshot
    {
        public uint Hash { get; }
        public int Ammo { get; }
        public int Tint { get; }
        public IReadOnlyList<uint> Components { get; }

        public WeaponSnapshot(uint hash, int ammo, int tint, IReadOnlyList<uint> components = null)
        {
            Hash = hash;
            Ammo = ammo;
            Tint = tint;
            Components = components ?? Array.Empty<uint>();
        }
    }

    public sealed class CharacterState
    {
        public CharacterSlot Slot { get; }
        public Vector3Data Position { get; set; }
        public float Heading { get; set; }
        public int Health { get; set; } = 200;
        public int MaxHealth { get; set; } = 200;
        public int Armor { get; set; }
        public int WantedLevel { get; set; }
        public int VehicleHandle { get; set; }
        public int VehicleModelHash { get; set; }
        public int VehicleSeat { get; set; } = -1;
        public uint SelectedWeaponHash { get; set; }
        public List<WeaponSnapshot> Weapons { get; } = new List<WeaponSnapshot>();
        public bool HasSavedState { get; set; }

        public CharacterState(CharacterSlot slot)
        {
            Slot = slot;
        }
    }
}
