using TMPro;
using UnityEngine;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// One buddy dot, drawn from primitives (engine.js drawDot:595-648). A face group
    /// (body + shine + eyes + smile) is scaled by the pop pulse; activation pips and the
    /// power-up badge sit above it. Tinted from the active <see cref="ThemeAsset"/>.
    /// </summary>
    public sealed class DotView : MonoBehaviour
    {
        const float BaseRadius = 0.34f; // cells (engine cell*0.34)

        Transform _face;
        SpriteRenderer _body, _shine, _eyeL, _eyeR, _mouth, _halo;
        SpriteRenderer[] _pips;
        Transform _badge;
        SpriteRenderer _badgeBg;
        TextMeshPro _badgeGlyph;
        ThemeAsset _theme;

        public static DotView Create(Transform parent, Art art, ThemeAsset theme, int maxPips)
        {
            var go = new GameObject("Dot");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<DotView>();
            v.Build(art, theme, maxPips);
            return v;
        }

        void Build(Art art, ThemeAsset theme, int maxPips)
        {
            _theme = theme;
            bool star = theme.dotStyle == DotStyle.Star;

            _face = new GameObject("Face").transform;
            _face.SetParent(transform, false);

            // glow-theme star gets a soft halo behind it (leaf/cyan)
            _halo = ViewUtil.Sprite(_face, "Halo", art.Circle,
                new Color(theme.leaf.r, theme.leaf.g, theme.leaf.b, 0.45f), Layers.Dots, -1);
            ViewUtil.Place(_halo, Vector2.zero, 1.5f);
            _halo.gameObject.SetActive(star);

            _body = ViewUtil.Sprite(_face, "Body", star ? art.Star : art.Circle,
                theme.dotBody, Layers.Dots, 0);
            ViewUtil.Place(_body, Vector2.zero, star ? 1.25f : 1f);

            _shine = ViewUtil.Sprite(_face, "Shine", art.Circle,
                new Color(theme.dotShine.r, theme.dotShine.g, theme.dotShine.b, 0.55f), Layers.Dots, 1);
            ViewUtil.Place(_shine, new Vector2(-0.16f, 0.16f), 0.4f);

            _eyeL = ViewUtil.Sprite(_face, "EyeL", art.Circle, theme.dotEye, Layers.Dots, 2);
            _eyeR = ViewUtil.Sprite(_face, "EyeR", art.Circle, theme.dotEye, Layers.Dots, 2);
            ViewUtil.Place(_eyeL, new Vector2(-0.16f, 0.07f), 0.19f);
            ViewUtil.Place(_eyeR, new Vector2(0.16f, 0.07f), 0.19f);

            _mouth = ViewUtil.Sprite(_face, "Mouth", art.Mouth, theme.dotEye, Layers.Dots, 2);
            ViewUtil.Place(_mouth, new Vector2(0f, -0.06f), new Vector2(0.5f, 0.42f)); // smile

            // activation pips
            _pips = new SpriteRenderer[Mathf.Max(1, maxPips)];
            for (int i = 0; i < _pips.Length; i++)
                _pips[i] = ViewUtil.Sprite(transform, "Pip" + i, art.Circle, theme.pip, Layers.Dots, 3);

            // power-up badge (hidden until armed)
            _badge = new GameObject("Badge").transform;
            _badge.SetParent(transform, false);
            _badgeBg = ViewUtil.Sprite(_badge, "BadgeBg", art.Circle, theme.lineGlow, Layers.Dots, 4);
            ViewUtil.Place(_badgeBg, Vector2.zero, 0.34f);
            _badgeGlyph = ViewUtil.WorldText(_badge, "BadgeGlyph", Layers.Dots, 5, 2.6f);
            _badgeGlyph.color = Color.white;
            _badge.localPosition = new Vector3(0.26f, 0.26f, 0f);
            _badge.gameObject.SetActive(false);
        }

        public void Render(Dot d, Field f, float time)
        {
            float pop = 1f + d.Pop * 0.25f;
            float bob = Mathf.Sin(time * 3f + d.Phase) * 0.03f;
            transform.position = f.CellToWorld(d.X, d.Y) + new Vector3(0f, bob, 0f);

            float diameter = BaseRadius * 2f;
            _face.localScale = new Vector3(diameter * pop, diameter * pop, 1f);

            // pips above the head
            float r = BaseRadius * pop;
            float topY = r + 0.18f;
            int total = d.Max;
            float gap = 0.16f;
            float startX = -gap * (total - 1) * 0.5f;
            for (int i = 0; i < _pips.Length; i++)
            {
                bool used = i < total;
                _pips[i].gameObject.SetActive(used);
                if (!used) continue;
                ViewUtil.Place(_pips[i], new Vector2(startX + i * gap, topY), 0.12f);
                _pips[i].color = i < d.Act ? _theme.pip : _theme.pipEmpty;
            }

            // power-up badge
            if (d.Pu.HasValue)
            {
                if (!_badge.gameObject.activeSelf) _badge.gameObject.SetActive(true);
                _badgeGlyph.text = PowerUpVisuals.Letter(d.Pu.Value);
                _badgeBg.color = PowerUpVisuals.Color(d.Pu.Value);
            }
            else if (_badge.gameObject.activeSelf)
            {
                _badge.gameObject.SetActive(false);
            }
        }
    }
}
