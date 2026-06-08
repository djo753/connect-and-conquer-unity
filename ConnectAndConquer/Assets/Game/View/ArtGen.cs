using UnityEngine;

namespace CC.View
{
    /// <summary>
    /// Pure procedural texture/sprite generation (the pixel math), shared by the runtime
    /// (particle texture, per-theme background/grid) and the editor sprite baker that writes
    /// these out as real Sprite assets. Everything is sRGB (linear:false); sprites are sized
    /// so 1 sprite == 1 world unit (ppu == texture width), so a SpriteRenderer's localScale
    /// reads as a diameter in cell units.
    /// </summary>
    public static class ArtGen
    {
        public static Sprite FromTex(Texture2D t)
        {
            var s = Sprite.Create(t, new Rect(0, 0, t.width, t.height),
                new Vector2(0.5f, 0.5f), t.width, 0, SpriteMeshType.FullRect);
            s.name = t.name;
            return s;
        }

        public static Texture2D NewTex(int size, string name)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        public static Texture2D WhiteTex(int size = 4)
        {
            var t = NewTex(size, "cc_white");
            var px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px); t.Apply();
            return t;
        }

        public static Texture2D CircleTex(int size = 128)
        {
            var t = NewTex(size, "cc_circle");
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f, rad = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / rad;
                float a = 1f - Smooth(0.92f, 1.0f, d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
            }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        public static Texture2D RingTex(int size = 128, float innerFrac = 0.62f)
        {
            var t = NewTex(size, "cc_ring");
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f, rad = size * 0.5f;
            const float e = 0.04f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / rad;
                float a = Smooth(innerFrac - e, innerFrac + e, d) * (1f - Smooth(1f - e, 1f, d));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
            }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        public static Texture2D StarTex(int size = 128)
        {
            var t = NewTex(size, "cc_star");
            var px = new Color32[size * size];
            const int pts = 5;
            float cx = (size - 1) * 0.5f, cy = (size - 1) * 0.5f;
            float outer = size * 0.48f, inner = outer * 0.42f;
            var poly = new Vector2[pts * 2];
            for (int i = 0; i < pts * 2; i++)
            {
                float r = (i % 2 == 0) ? outer : inner;
                float a = -Mathf.PI * 0.5f + i * Mathf.PI / pts;
                poly[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 2; sy++)
                for (int sx = 0; sx < 2; sx++)
                    if (InPoly(poly, x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f)) hits++;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(hits * 255 / 4));
            }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        public static Texture2D MouthTex(int size = 96)
        {
            var t = NewTex(size, "cc_mouth");
            var px = new Color32[size * size];
            float cx = 0.5f, cy = 0.95f, R = 0.6f, th = 0.16f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1), v = y / (float)(size - 1);
                float dx = u - cx, dy = v - cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float band = 1f - Smooth(th * 0.5f, th * 0.5f + 0.04f, Mathf.Abs(r - R));
                float lower = 1f - Smooth(-0.22f, -0.12f, dy);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(band * lower) * 255));
            }
            t.SetPixels32(px); t.Apply();
            return t;
        }

        /// <summary>Vertical 2-stop gradient (top row -> bottom row). Per-theme, runtime-built.</summary>
        public static Texture2D Gradient(Color top, Color bot, int h = 256)
        {
            var t = new Texture2D(1, h, TextureFormat.RGBA32, false, false)
            {
                name = "cc_bg", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var px = new Color[h];
            for (int y = 0; y < h; y++) px[y] = Color.Lerp(bot, top, y / (float)(h - 1));
            t.SetPixels(px); t.Apply();
            return t;
        }

        /// <summary>One cell border (top + left edges), tiled across the field. Per-theme.</summary>
        public static Sprite GridCell(Color line, int size = 48)
        {
            var t = NewTex(size, "cc_grid");
            var px = new Color32[size * size];
            Color32 c = line, clear = new Color(line.r, line.g, line.b, 0f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = (x == 0 || y == 0) ? c : clear;
            t.SetPixels32(px); t.Apply();
            t.wrapMode = TextureWrapMode.Repeat;
            var s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size,
                0, SpriteMeshType.FullRect);
            s.name = "cc_grid";
            return s;
        }

        // ---- helpers -----------------------------------------------------------------
        public static float Smooth(float a, float b, float x)
        {
            if (a == b) return x < a ? 0f : 1f;
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static bool InPoly(Vector2[] p, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                if (((p[i].y > y) != (p[j].y > y)) &&
                    (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x))
                    inside = !inside;
            }
            return inside;
        }
    }
}
