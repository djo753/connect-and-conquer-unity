using System;

namespace CC.Core
{
    /// <summary>
    /// Pure math helpers mirroring the small utilities at the top of engine.js
    /// (clamp, lerp, dist2, segDist). Kept dependency-free so the sim stays
    /// testable in plain .NET.
    /// </summary>
    public static class MathK
    {
        public const float Tau = (float)(Math.PI * 2.0);

        public static float Clamp(float v, float a, float b) => v < a ? a : (v > b ? b : v);

        public static int ClampInt(int v, int a, int b) => v < a ? a : (v > b ? b : v);

        public static float Lerp(float a, float b, float t) => a + (b - a) * t;

        public static float Dist2(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return dx * dx + dy * dy;
        }

        /// <summary>Uniform random in [a, b) from an injected source.</summary>
        public static float Rand(IRandom r, float a, float b) => a + r.NextFloat() * (b - a);

        /// <summary>Distance from point P to segment AB. Port of engine.js segDist.</summary>
        public static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float l2 = dx * dx + dy * dy;
            if (l2 == 0f) return (float)Math.Sqrt((px - ax) * (px - ax) + (py - ay) * (py - ay));
            float t = ((px - ax) * dx + (py - ay) * dy) / l2;
            t = Clamp(t, 0f, 1f);
            float qx = ax + t * dx, qy = ay + t * dy;
            return (float)Math.Sqrt((px - qx) * (px - qx) + (py - qy) * (py - qy));
        }
    }
}
