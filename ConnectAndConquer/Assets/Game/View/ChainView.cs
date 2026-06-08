using System.Collections.Generic;
using UnityEngine;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// The chain gesture line (engine.js drawChain:515-535): a wide additive glow under a
    /// thin bright core, round node rings at each chained dot, and a one-shot afterglow
    /// that fades while widening when a chain resolves. URP-safe materials (the built-in
    /// line material renders magenta under URP).
    /// </summary>
    public sealed class ChainView : MonoBehaviour
    {
        LineRenderer _glow, _core, _after;
        readonly List<SpriteRenderer> _rings = new List<SpriteRenderer>();
        Art _art;
        ThemeAsset _theme;

        float _afterLife;
        readonly List<Vector3> _pts = new List<Vector3>();

        public static ChainView Create(Transform parent, Art art, ThemeAsset theme)
        {
            var go = new GameObject("Chain");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<ChainView>();
            v.Build(art, theme);
            return v;
        }

        void Build(Art art, ThemeAsset theme)
        {
            _art = art;
            _theme = theme;
            _glow = MakeLine("Glow", art.Additive, 0.30f, Layers.ChainGlow);
            _core = MakeLine("Core", art.LineAlpha, 0.10f, Layers.ChainCore);
            _after = MakeLine("Afterglow", art.Additive, 0.14f, Layers.ChainCore);
            _after.enabled = false;
        }

        LineRenderer MakeLine(string name, Material mat, float width, string layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.material = mat;
            lr.useWorldSpace = true;
            lr.numCapVertices = 6;
            lr.numCornerVertices = 4;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;
            lr.widthMultiplier = width;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            Layers.Apply(lr, layer);
            lr.positionCount = 0;
            return lr;
        }

        public void SetTheme(ThemeAsset theme) => _theme = theme;

        /// <summary>Draw the live chain (chained dots + the finger while dragging).</summary>
        public void Render(Simulation sim, Field f, Vector3 pointerWorld, bool pointerDown)
        {
            _pts.Clear();
            var chain = sim.Chain;
            for (int i = 0; i < chain.Count; i++)
            {
                Dot d = sim.Dots[chain[i]];
                _pts.Add(f.CellToWorld(d.X, d.Y));
            }
            if (pointerDown && chain.Count >= 1) _pts.Add(pointerWorld);

            bool show = _pts.Count >= 2;
            _glow.enabled = _core.enabled = show;
            if (show)
            {
                ApplyPoints(_glow, _pts);
                ApplyPoints(_core, _pts);
                _glow.startColor = _glow.endColor = WithA(_theme.lineGlow, 0.55f);
                _core.startColor = _core.endColor = _theme.lineCore;
            }

            // node rings on the actual chained dots only
            EnsureRings(chain.Count);
            for (int i = 0; i < _rings.Count; i++)
            {
                bool on = i < chain.Count;
                _rings[i].gameObject.SetActive(on);
                if (!on) continue;
                Dot d = sim.Dots[chain[i]];
                _rings[i].transform.position = f.CellToWorld(d.X, d.Y);
                _rings[i].transform.localScale = Vector3.one * 0.92f;
                _rings[i].color = _theme.lineCore;
            }
        }

        /// <summary>Kick off the fading/widening afterglow over the resolved polyline.</summary>
        public void PlayAfterglow(Vec2[] cellPts, Field f)
        {
            if (cellPts == null || cellPts.Length < 2) return;
            _after.positionCount = cellPts.Length;
            for (int i = 0; i < cellPts.Length; i++)
                _after.SetPosition(i, f.CellToWorld(cellPts[i]));
            _afterLife = 1f;
            _after.enabled = true;
        }

        public void Tick(float dt)
        {
            if (!_after.enabled) return;
            _afterLife -= dt * 2.2f;
            if (_afterLife <= 0f) { _after.enabled = false; return; }
            _after.widthMultiplier = 0.12f + (1f - _afterLife) * 0.52f;
            _after.startColor = _after.endColor = WithA(_theme.lineCore, Mathf.Clamp01(_afterLife) * 0.8f);
        }

        void EnsureRings(int n)
        {
            while (_rings.Count < n)
            {
                var sr = ViewUtil.Sprite(transform, "Node" + _rings.Count, _art.Ring,
                    _theme.lineCore, Layers.ChainCore, 1);
                _rings.Add(sr);
            }
        }

        void ApplyPoints(LineRenderer lr, List<Vector3> pts)
        {
            lr.positionCount = pts.Count;
            for (int i = 0; i < pts.Count; i++) lr.SetPosition(i, pts[i]);
        }

        static Color WithA(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
