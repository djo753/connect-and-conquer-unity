using UnityEngine;

namespace CC.View
{
    /// <summary>
    /// Compositing order (plan): Background &lt; Grid &lt; Threats &lt; ChainGlow &lt;
    /// ChainCore &lt; Dots &lt; Particles &lt; Floats, UGUI overlay on top. Created as real
    /// sorting layers by ProjectSetup. We set the name (authoritative when the layers
    /// exist) AND a baseline sortingOrder that encodes the same precedence, so the scene
    /// still draws correctly if someone presses Play before running Setup.
    /// </summary>
    public static class Layers
    {
        public const string Background = "Background";
        public const string Grid = "Grid";
        public const string Threats = "Threats";
        public const string ChainGlow = "ChainGlow";
        public const string ChainCore = "ChainCore";
        public const string Dots = "Dots";
        public const string Particles = "Particles";
        public const string Floats = "Floats";

        public static readonly string[] Ordered =
            { Background, Grid, Threats, ChainGlow, ChainCore, Dots, Particles, Floats };

        static int Base(string layer)
        {
            switch (layer)
            {
                case Background: return -1000;
                case Grid: return -900;
                case Threats: return 0;
                case ChainGlow: return 1000;
                case ChainCore: return 1100;
                case Dots: return 2000;
                case Particles: return 3000;
                case Floats: return 4000;
                default: return 0;
            }
        }

        /// <summary>Assign sorting layer + order (order is an offset within the layer).</summary>
        public static void Apply(Renderer r, string layer, int order = 0)
        {
            r.sortingLayerName = layer;
            r.sortingOrder = Base(layer) + order;
        }
    }
}
