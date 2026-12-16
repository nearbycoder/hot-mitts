using System;
using UnityEngine;

namespace HotMitts
{
    /// <summary>Small, fast, repeatable random numbers.</summary>
    public struct Rnd
    {
        uint s;
        public Rnd(int seed) { s = (uint)seed * 747796405u + 2891336453u; if (s == 0) s = 1; Next(); Next(); }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float Value => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Range(int a, int b) => b <= a ? a : a + (int)(Next() % (uint)(b - a));
        public bool Chance(float p) => Value < p;
        public Vector3 InBall() { for (int i = 0; i < 20; i++) { var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)); if (v.sqrMagnitude <= 1) return v; } return Vector3.zero; }
        public Vector3 OnBall() { var v = InBall(); return v.sqrMagnitude < 1e-4f ? Vector3.up : v.normalized; }
        public Quaternion Turn() => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
    }

    public static class Ease
    {
        public static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        public static float OutBack(float t, float s = 1.7f) { t = Mathf.Clamp01(t) - 1; return t * t * ((s + 1) * t + s) + 1; }
        public static float OutCubic(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
        public static float InCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static float OutElastic(float t) => t <= 0 ? 0 : t >= 1 ? 1 : Mathf.Pow(2, -9 * t) * Mathf.Sin((t * 9 - .75f) * 2.0944f) + 1;
        public static float InOut(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        /// <summary>0 → 1 → 0.</summary>
        public static float Hump(float t) => t <= 0 || t >= 1 ? 0 : Mathf.Sin(t * Mathf.PI);
        /// <summary>The share of the way to go this frame, so that movement looks the same at every frame rate.</summary>
        public static float Towards(float speed, float dt) => 1 - Mathf.Exp(-speed * dt);
    }

    /// <summary>A value on a spring. Kick it and it wobbles back.</summary>
    public struct Spring
    {
        public float X, V;
        public float Tick(float target, float stiff, float damp, float dt) { for (int n = dt > .02f ? 2 : 1, i = 0; i < n; i++) { float h = dt / n; V += ((target - X) * stiff - V * damp) * h; X += V * h; } return X; }
    }

    public struct Spring3
    {
        public Vector3 X, V;
        public Vector3 Tick(Vector3 target, float stiff, float damp, float dt) { for (int n = dt > .02f ? 2 : 1, i = 0; i < n; i++) { float h = dt / n; V += ((target - X) * stiff - V * damp) * h; X += V * h; } return X; }
    }

    public static class More
    {
        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0, v.z);
        public static Vector3 With(this Vector3 v, float? x = null, float? y = null, float? z = null) => new Vector3(x ?? v.x, y ?? v.y, z ?? v.z);
        public static Vector2 XZ(this Vector3 v) => new Vector2(v.x, v.z);
        public static Color Hex(string s) => ColorUtility.TryParseHtmlString(s[0] == '#' ? s : "#" + s, out var c) ? c : Color.magenta;
        public static Vector4 V(this Color c, float w) => new Vector4(c.r, c.g, c.b, w);
        /// <summary>The whole number, for sentences: 11,416.</summary>
        public static string Full(long n) => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        public static string Short(long n) => n < 10000 ? n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : n < 1000000 ? (n / 1000f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "k" : (n / 1e6f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "M";
        /// <summary>The right word for a number: 1 hug, 2 hugs.</summary>
        public static string Of(long n, string one, string many = null) => n == 1 ? one : many ?? one + "s";
        public static string Clock(double s) { int t = (int)Math.Max(0, s); return t >= 3600 ? $"{t / 3600}:{t / 60 % 60:00}:{t % 60:00}" : $"{t / 60}:{t % 60:00}"; }
    }

    /// <summary>Layers, in step with SetUp.cs.</summary>
    public static class On
    {
        public const int Ground = 8, Ice = 9, Loose = 10, Hero = 11, Props = 12, Helper = 13, Trigger = 14, Slim = 15;
        /// <summary>Everything that stands about. Houses and big rocks (Props) push the camera; posts, trees and machines (Slim) do not.</summary>
        public const int Things = 1 << Props | 1 << Slim, Solid = 1 << Ground | 1 << Ice | Things;
    }
}
