using UnityEngine;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// View-side labels/glyphs/colors for the six power-ups. The sim is presentation-free,
    /// so this is where engine.js POWERUPS (labels) + main.js PU_COLORS / puGlyph live.
    /// Note: glyphs assume a font with these symbols; the default TMP font (LiberationSans)
    /// lacks some, so <see cref="Letter"/> gives an ASCII fallback used until a richer SDF
    /// font (Fredoka/Nunito) is imported.
    /// </summary>
    public static class PowerUpVisuals
    {
        public static string Label(PowerUpType t)
        {
            switch (t)
            {
                case PowerUpType.Blast: return "Blast";
                case PowerUpType.Reach: return "Reach";
                case PowerUpType.Freeze: return "Freeze";
                case PowerUpType.Free: return "Free";
                case PowerUpType.Mend: return "Mend";
                case PowerUpType.Heart: return "Heart";
            }
            return "?";
        }

        public static string Glyph(PowerUpType t)
        {
            switch (t)
            {
                case PowerUpType.Blast: return "✸";
                case PowerUpType.Reach: return "↦";
                case PowerUpType.Freeze: return "❋";
                case PowerUpType.Free: return "∞";
                case PowerUpType.Mend: return "✚";
                case PowerUpType.Heart: return "♥";
            }
            return "◆";
        }

        /// <summary>ASCII-safe fallback glyph (renders in any font).</summary>
        public static string Letter(PowerUpType t)
        {
            switch (t)
            {
                case PowerUpType.Blast: return "*";
                case PowerUpType.Reach: return ">";
                case PowerUpType.Freeze: return "#";
                case PowerUpType.Free: return "8";
                case PowerUpType.Mend: return "+";
                case PowerUpType.Heart: return "<3";
            }
            return "?";
        }

        public static Color Color(PowerUpType t)
        {
            switch (t)
            {
                case PowerUpType.Blast: return Hex(0xff, 0x7a, 0x3c);
                case PowerUpType.Reach: return Hex(0x3f, 0xae, 0x57);
                case PowerUpType.Freeze: return Hex(0x39, 0xb6, 0xe6);
                case PowerUpType.Free: return Hex(0xb0, 0x6b, 0xff);
                case PowerUpType.Mend: return Hex(0x46, 0xc4, 0x6a);
                case PowerUpType.Heart: return Hex(0xff, 0x5a, 0x7a);
            }
            return UnityEngine.Color.white;
        }

        static Color Hex(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);
    }
}
