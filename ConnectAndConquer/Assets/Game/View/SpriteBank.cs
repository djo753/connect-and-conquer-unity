using UnityEngine;

namespace CC.View
{
    /// <summary>
    /// References to the baked white Sprite assets (created by the editor sprite baker).
    /// Shared by the code-built world (via <see cref="Art"/>) and the UI prefabs, so a dot,
    /// a HUD heart, and a tray chip all draw from the same sprite. Tinted per-instance.
    /// </summary>
    [CreateAssetMenu(menuName = "Connect & Chain/Sprite Bank", fileName = "SpriteBank")]
    public sealed class SpriteBank : ScriptableObject
    {
        public Sprite circle;
        public Sprite ring;
        public Sprite star;
        public Sprite mouth;
        public Sprite square;
    }
}
