using UnityEngine;

namespace CC.View
{
    /// <summary>
    /// Runtime art handle for the code-built world: the baked white sprites (from a
    /// <see cref="SpriteBank"/>, shared with the UI prefabs) plus the URP-safe line/particle
    /// materials, created once and tinted per-instance. Per-theme background/grid are built
    /// straight from <see cref="ArtGen"/> by Bootstrap (not edited in prefabs).
    /// </summary>
    public sealed class Art
    {
        public readonly Sprite Circle, Ring, Star, Mouth, Square;
        public readonly Texture2D CircleTex;
        public readonly Material LineAlpha;  // Sprites/Default — bright core line (URP-safe)
        public readonly Material Additive;   // additive — glow line / sparks (URP-safe)

        public Art(SpriteBank bank)
        {
            Circle = bank != null ? bank.circle : ArtGen.FromTex(ArtGen.CircleTex());
            Ring = bank != null ? bank.ring : ArtGen.FromTex(ArtGen.RingTex());
            Star = bank != null ? bank.star : ArtGen.FromTex(ArtGen.StarTex());
            Mouth = bank != null ? bank.mouth : ArtGen.FromTex(ArtGen.MouthTex());
            Square = bank != null ? bank.square : ArtGen.FromTex(ArtGen.WhiteTex());

            CircleTex = Circle != null ? Circle.texture : ArtGen.CircleTex();

            LineAlpha = new Material(Shader.Find("Sprites/Default"));
            Additive = new Material(Shader.Find("Legacy Shaders/Particles/Additive"))
            {
                mainTexture = Square != null ? Square.texture : ArtGen.WhiteTex()
            };
        }
    }
}
