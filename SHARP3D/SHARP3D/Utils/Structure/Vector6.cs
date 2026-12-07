using System;
using System.Runtime.InteropServices;

namespace SHARP3D.Utils.Structure
{
    /// <summary>
    /// A 6-component single-precision vector (e.g. forceplate Fx, Fy, Fz, Mx, My, Mz).
    /// Fields are sequentially laid out, so AsSpan() gives zero-copy float access.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Vector6 : IEquatable<Vector6>
    {
        public float Val0;
        public float Val1;
        public float Val2;
        public float Val3;
        public float Val4;
        public float Val5;
        
        public Vector6()
        {
            Val0 = 0.0f;
            Val1 = 0.0f;
            Val2 = 0.0f;
            Val3 = 0.0f;
            Val4 = 0.0f;
            Val5 = 0.0f;
        }

        public Vector6(float val0, float val1, float val2, float val3, float val4, float val5)
        {
            this = default; // zero everything first, then set explicitly
            Val0 = val0;
            Val1 = val1;
            Val2 = val2;
            Val3 = val3;
            Val4 = val4;
            Val5 = val5;
        }

        public int Length => 6;

        /// <summary>Square-bracket access like System.Numerics.Vector3.</summary>
        public float this[int index]
        {
            readonly get => index switch
            {
                0 => Val0,
                1 => Val1,
                2 => Val2,
                3 => Val3,
                4 => Val4,
                5 => Val5,
                _ => throw new ArgumentOutOfRangeException(nameof(index))
            };
            set
            {
                switch (index)
                {
                    case 0: Val0 = value; break;
                    case 1: Val1 = value; break;
                    case 2: Val2 = value; break;
                    case 3: Val3 = value; break;
                    case 4: Val4 = value; break;
                    case 5: Val5 = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(index));
                }
            }
        }

        /// <summary>Zero-copy view of the 6 floats — enables foreach, CopyTo, Cast.</summary>
        public Span<float> AsSpan() => MemoryMarshal.CreateSpan(ref Val0, 6);

        /// <summary>Read-only, allocation-free view (works on readonly receivers).</summary>
        public ReadOnlySpan<float> AsReadOnlySpan()
            => MemoryMarshal.CreateReadOnlySpan(ref Val0, 6);

        // ---------------- Operators ----------------

        public static Vector6 operator +(Vector6 a, Vector6 b) => new(
            a.Val0 + b.Val0, a.Val1 + b.Val1, a.Val2 + b.Val2,
            a.Val3 + b.Val3, a.Val4 + b.Val4, a.Val5 + b.Val5);

        public static Vector6 operator -(Vector6 a, Vector6 b) => new(
            a.Val0 - b.Val0, a.Val1 - b.Val1, a.Val2 - b.Val2,
            a.Val3 - b.Val3, a.Val4 - b.Val4, a.Val5 - b.Val5);

        public static Vector6 operator *(Vector6 v, float s) => new(
            v.Val0 * s, v.Val1 * s, v.Val2 * s, v.Val3 * s, v.Val4 * s, v.Val5 * s);
        public static Vector6 operator *(float s, Vector6 v) => v * s;

        public static Vector6 operator /(Vector6 v, float s) => v * (1.0f / s);

        public static bool operator ==(Vector6 left, Vector6 right) =>
            left.Val0 == right.Val0 && left.Val1 == right.Val1 &&
            left.Val2 == right.Val2 && left.Val3 == right.Val3 &&
            left.Val4 == right.Val4 && left.Val5 == right.Val5;

        public static bool operator !=(Vector6 left, Vector6 right) => !(left == right);

        // ---------------- Equality ----------------

        public readonly bool Equals(Vector6 other) => this == other;

        public override readonly bool Equals(object? obj) => obj is Vector6 other && this == other;

        public override readonly int GetHashCode() =>
            HashCode.Combine(Val0,  Val1, Val2, Val3, Val4, Val5);

        public override readonly string ToString() =>
            $"({Val0}, {Val1}, {Val2}, {Val3}, {Val4}, {Val5})";
    }
}