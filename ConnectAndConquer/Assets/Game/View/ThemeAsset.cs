using UnityEngine;

namespace CC.View
{
    /// <summary>Buddy silhouette per world (themes.js dotStyle).</summary>
    public enum DotStyle { Sprout, Pearl, Star }

    /// <summary>
    /// One palette/world, the C# twin of a window.THEMES entry (themes.js:4-60).
    /// The simulation is colorless; every color/label/glyph lives here so the View
    /// can recolor and redraw each element. Created as assets by
    /// <c>CC.View.Editor.ProjectSetup</c> (Bloom/Tide/Glow) and assigned to Bootstrap.
    /// Clean-primitives note: sprout-leaf / pearl-shine accents are dropped — the
    /// palette and DotStyle carry the theme; the star silhouette is the one we keep.
    /// </summary>
    [CreateAssetMenu(menuName = "Connect & Chain/Theme", fileName = "Theme")]
    public sealed class ThemeAsset : ScriptableObject
    {
        public string key = "bloom";
        public string label = "Bloom · garden";
        public DotStyle dotStyle = DotStyle.Sprout;
        public bool starfield;
        public bool dark;

        [Header("Background / grid")]
        public Color bgTop = Color.white;
        public Color bgBot = Color.white;
        public Color grid = new Color(1, 1, 1, 0.4f);

        [Header("Dots")]
        public Color dotBody = Color.green;
        public Color dotBodyDark = Color.green;
        public Color dotShine = Color.white;
        public Color dotEye = Color.black;
        public Color leaf = Color.green;     // sprout leaves / star halo tint

        [Header("Threats")]
        public Color threatBody = Color.magenta;
        public Color threatBodyDark = Color.magenta;
        public Color threatEye = Color.black;

        [Header("Reward")]
        public Color reward = Color.yellow;
        public Color rewardDark = Color.yellow;
        public Color rewardCore = Color.white;

        [Header("Chain line")]
        public Color lineGlow = Color.green;
        public Color lineCore = Color.white;

        [Header("Pips / flash")]
        public Color pip = Color.yellow;
        public Color pipEmpty = new Color(1, 1, 1, 0.45f);
        public Color flash = new Color(1, 1, 1, 0.55f);

        [Header("Particles")]
        public Color[] threatParticles = { Color.magenta, Color.white };
        public Color[] plantParticles = { Color.green, Color.white };

        [Header("HUD chrome")]
        public Color hudInk = Color.white;
        public Color hudInkSoft = new Color(1, 1, 1, 0.6f);
        public Color panelBg = new Color(1, 1, 1, 0.82f);
        public Color panelBorder = new Color(0, 0, 0, 0.18f);
    }
}
