using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CC.View
{
    /// <summary>
    /// View-only cosmetics fired from sim events (engine.js burst/ring/floatText). A single
    /// additive ParticleSystem does the confetti; rings and floating text are pooled. These
    /// never affect outcomes — purely juice.
    /// </summary>
    public sealed class Fx : MonoBehaviour
    {
        Art _art;
        ParticleSystem _ps;

        sealed class RingItem { public SpriteRenderer sr; public float life, max, r0, r1; }
        sealed class FloatItem { public TextMeshPro tmp; public float life, max, vy; }

        readonly List<RingItem> _rings = new List<RingItem>();
        readonly List<FloatItem> _floats = new List<FloatItem>();

        public static Fx Create(Transform parent, Art art)
        {
            var go = new GameObject("Fx");
            go.transform.SetParent(parent, false);
            var fx = go.AddComponent<Fx>();
            fx.Build(art);
            return fx;
        }

        void Build(Art art)
        {
            _art = art;
            var go = new GameObject("Particles");
            go.transform.SetParent(transform, false);
            _ps = go.AddComponent<ParticleSystem>();
            var main = _ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.8f;           // ~ -7.9 u/s^2 (engine vy += 380px/s^2)
            main.startLifetime = 0.8f;
            main.startSpeed = 0f;                  // velocities supplied per-emit
            main.maxParticles = 2000;

            var emission = _ps.emission; emission.enabled = false; // manual Emit only
            var shape = _ps.shape; shape.enabled = false;

            var r = _ps.GetComponent<ParticleSystemRenderer>();
            r.material = new Material(Shader.Find("Legacy Shaders/Particles/Additive")) { mainTexture = art.CircleTex };
            r.renderMode = ParticleSystemRenderMode.Billboard;
            Layers.Apply(r, Layers.Particles);
        }

        // ---- public fire-and-forget --------------------------------------------------
        public void Burst(Vector3 pos, Color[] palette, int n, float speed, float juice)
        {
            if (palette == null || palette.Length == 0) return;
            n = Mathf.RoundToInt(n * (0.6f + juice * 0.6f));
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float sp = Random.Range(0.4f, 1f) * speed * 1.25f; // cells/s
                ep.position = pos;
                ep.velocity = new Vector3(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp + 0.4f, 0f);
                ep.startColor = palette[Random.Range(0, palette.Length)];
                ep.startSize = Random.Range(0.06f, 0.14f);
                ep.startLifetime = Random.Range(0.5f, 1.1f);
                _ps.Emit(ep, 1);
            }
        }

        public void Ring(Vector3 pos, float radius, Color color)
        {
            var it = GetRing();
            it.sr.transform.position = pos;
            it.sr.color = color;
            it.life = 1f; it.max = 0.5f; it.r0 = radius * 0.3f; it.r1 = radius;
            it.sr.gameObject.SetActive(true);
        }

        public void Float(Vector3 pos, string text, Color color, bool big)
        {
            var it = GetFloat();
            it.tmp.transform.position = pos;
            it.tmp.text = text;
            it.tmp.color = color;
            it.tmp.fontSize = big ? 5.2f : 3.3f;
            it.life = 1f; it.max = big ? 1.3f : 0.9f; it.vy = 0.9f;
            it.tmp.gameObject.SetActive(true);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                var it = _rings[i];
                if (!it.sr.gameObject.activeSelf) continue;
                it.life -= dt / it.max;
                if (it.life <= 0f) { it.sr.gameObject.SetActive(false); continue; }
                float rr = Mathf.Lerp(it.r0, it.r1, 1f - it.life);
                it.sr.transform.localScale = Vector3.one * (rr * 2f);
                var c = it.sr.color; c.a = Mathf.Clamp01(it.life) * 0.6f; it.sr.color = c;
            }
            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var it = _floats[i];
                if (!it.tmp.gameObject.activeSelf) continue;
                it.life -= dt / it.max;
                if (it.life <= 0f) { it.tmp.gameObject.SetActive(false); continue; }
                it.tmp.transform.position += new Vector3(0f, it.vy * dt, 0f);
                var c = it.tmp.color; c.a = Mathf.Clamp01(it.life); it.tmp.color = c;
            }
        }

        public void Clear()
        {
            if (_ps != null) _ps.Clear();
            foreach (var it in _rings) it.sr.gameObject.SetActive(false);
            foreach (var it in _floats) it.tmp.gameObject.SetActive(false);
        }

        // ---- pools -------------------------------------------------------------------
        RingItem GetRing()
        {
            foreach (var it in _rings) if (!it.sr.gameObject.activeSelf) return it;
            var sr = ViewUtil.Sprite(transform, "Ring" + _rings.Count, _art.Ring, Color.white, Layers.Particles, 0);
            sr.gameObject.SetActive(false);
            var item = new RingItem { sr = sr };
            _rings.Add(item);
            return item;
        }

        FloatItem GetFloat()
        {
            foreach (var it in _floats) if (!it.tmp.gameObject.activeSelf) return it;
            var tmp = ViewUtil.WorldText(transform, "Float" + _floats.Count, Layers.Floats, 0, 3.3f);
            tmp.fontStyle = FontStyles.Bold;
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = new Color32(0, 0, 0, 64);
            tmp.gameObject.SetActive(false);
            var item = new FloatItem { tmp = tmp };
            _floats.Add(item);
            return item;
        }
    }
}
