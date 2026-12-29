using System;

namespace TenFoot
{
    /// <summary>A place on the map in metres. X east, Z north.</summary>
    public readonly struct V2 : IEquatable<V2>
    {
        public readonly float X, Z;
        public V2(float x, float z) { X = x; Z = z; }
        public static V2 operator +(V2 a, V2 b) => new(a.X + b.X, a.Z + b.Z);
        public static V2 operator -(V2 a, V2 b) => new(a.X - b.X, a.Z - b.Z);
        public static V2 operator *(V2 a, float k) => new(a.X * k, a.Z * k);
        public float Dot(V2 b) => X * b.X + Z * b.Z;
        public float Cross(V2 b) => X * b.Z - Z * b.X;
        public float Len => MathF.Sqrt(X * X + Z * Z);
        public float Len2 => X * X + Z * Z;
        public V2 Unit { get { float l = Len; return l < 1e-6f ? new V2(0, 1) : new V2(X / l, Z / l); } }
        /// <summary>To the right of this direction.</summary>
        public V2 Right => new(Z, -X);
        public static V2 Lerp(V2 a, V2 b, float t) => a + (b - a) * t;
        /// <summary>Heading in radians: 0 is north (+Z), growing clockwise (east is +PI/2). The same as Unity's yaw.</summary>
        public static V2 Dir(float yaw) => new(MathF.Sin(yaw), MathF.Cos(yaw));
        public float Yaw => MathF.Atan2(X, Z);
        public bool Equals(V2 o) => X == o.X && Z == o.Z;
        public override string ToString() => $"({X:0.0}, {Z:0.0})";
    }

    /// <summary>Deterministic numbers. The same on every machine, because the county is built on every machine.</summary>
    public static class Noise
    {
        public static uint Mix(uint h) { h ^= h >> 16; h *= 0x7feb352d; h ^= h >> 15; h *= 0x846ca68b; h ^= h >> 16; return h; }
        public static float Hash(int x, int y, int seed = 0) => (Mix((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(seed * 83492791)) & 0xFFFFFF) / 16777216f;
        /// <summary>Smooth value noise, 0..1.</summary>
        public static float Value(float x, float y, int seed = 0)
        {
            int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y); float fx = x - xi, fy = y - yi; fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed); return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }
        /// <summary>Layered noise, about 0..1.</summary>
        public static float Fbm(float x, float y, int octaves = 4, int seed = 0) { float s = 0, a = .5f, n = 0; for (int i = 0; i < octaves; i++) { s += a * Value(x, y, seed + i * 17); n += a; a *= .5f; float t = x * 1.6f + y * 1.2f; y = y * 1.6f - x * 1.2f; x = t; } return s / n; }
    }

    public static class Mth
    {
        public static float Clamp01(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
        public static float Clamp(float x, float a, float b) => x < a ? a : x > b ? b : x;
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        public static float Angle(float from, float to) { float d = (to - from) % (2 * MathF.PI); if (d > MathF.PI) d -= 2 * MathF.PI; if (d < -MathF.PI) d += 2 * MathF.PI; return d; }
        /// <summary>Moves towards a goal by a share that does not depend on the frame rate.</summary>
        public static float Damp(float a, float b, float rate, float dt) => a + (b - a) * (1 - MathF.Exp(-rate * dt));
    }
}
