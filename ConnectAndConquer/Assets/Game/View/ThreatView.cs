using UnityEngine;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// One threat blob (engine.js drawThreat:548-593). Grows (breathe), then shakes with a
    /// danger glow, then pops. Reward threats are gold with a smile + spinning sparkle ring.
    /// Death plays a scale-up + fade while the sim keeps it around (Threat.Popping).
    /// </summary>
    public sealed class ThreatView : MonoBehaviour
    {
        Transform _face;
        SpriteRenderer _glow, _body, _eyeWL, _eyeWR, _pupL, _pupR, _mouth, _spark;
        ThemeAsset _theme;
        readonly SpriteRenderer[] _all = new SpriteRenderer[8];

        public static ThreatView Create(Transform parent, Art art, ThemeAsset theme)
        {
            var go = new GameObject("Threat");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<ThreatView>();
            v.Build(art, theme);
            return v;
        }

        void Build(Art art, ThemeAsset theme)
        {
            _theme = theme;
            _face = new GameObject("Face").transform;
            _face.SetParent(transform, false);

            _glow = ViewUtil.Sprite(_face, "Glow", art.Circle, theme.threatBody, Layers.Threats, -1);
            ViewUtil.Place(_glow, Vector2.zero, 1.5f);

            _spark = ViewUtil.Sprite(_face, "Spark", art.Ring, theme.rewardDark, Layers.Threats, -1);
            ViewUtil.Place(_spark, Vector2.zero, 1.5f);

            _body = ViewUtil.Sprite(_face, "Body", art.Circle, theme.threatBody, Layers.Threats, 0);
            ViewUtil.Place(_body, Vector2.zero, 1f);

            _eyeWL = ViewUtil.Sprite(_face, "EyeWL", art.Circle, Color.white, Layers.Threats, 1);
            _eyeWR = ViewUtil.Sprite(_face, "EyeWR", art.Circle, Color.white, Layers.Threats, 1);
            ViewUtil.Place(_eyeWL, new Vector2(-0.17f, 0.05f), 0.26f);
            ViewUtil.Place(_eyeWR, new Vector2(0.17f, 0.05f), 0.26f);

            _pupL = ViewUtil.Sprite(_face, "PupL", art.Circle, theme.threatEye, Layers.Threats, 2);
            _pupR = ViewUtil.Sprite(_face, "PupR", art.Circle, theme.threatEye, Layers.Threats, 2);
            ViewUtil.Place(_pupL, new Vector2(-0.17f, 0.02f), 0.14f);
            ViewUtil.Place(_pupR, new Vector2(0.17f, 0.02f), 0.14f);

            _mouth = ViewUtil.Sprite(_face, "Mouth", art.Mouth, theme.threatEye, Layers.Threats, 2);
            ViewUtil.Place(_mouth, new Vector2(0f, -0.12f), new Vector2(0.45f, 0.36f));

            _all[0] = _glow; _all[1] = _body; _all[2] = _eyeWL; _all[3] = _eyeWR;
            _all[4] = _pupL; _all[5] = _pupR; _all[6] = _mouth; _all[7] = _spark;
        }

        public void Render(Threat t, Field f, GameConfig cfg, float time)
        {
            float r = t.Radius(cfg);
            ThreatPhase phase = t.PhaseAt(cfg);
            bool danger = phase == ThreatPhase.Shake;

            float jx = 0f, jy = 0f;
            if (danger)
            {
                float s = t.Age - cfg.GrowTime;
                jx = Mathf.Sin(time * 50f) * (0.04f + s * 0.02f);
                jy = Mathf.Cos(time * 43f) * (0.04f + s * 0.02f);
            }
            float breathe = phase == ThreatPhase.Grow ? 1f + Mathf.Sin(time * 4f + t.Wobble) * 0.04f : 1f;

            float alpha = 1f;
            float scaleMul = breathe;
            if (t.Dead)
            {
                float k = 1f - t.Popping;        // 0 -> 1 as it dies
                scaleMul = 1f + k * 0.8f;
                alpha = Mathf.Clamp01(t.Popping);
            }

            transform.position = f.CellToWorld(t.X + jx, t.Y + jy);
            float diameter = r * 2f * scaleMul;
            _face.localScale = new Vector3(diameter, diameter, 1f);

            Color body = t.Reward ? _theme.reward
                       : danger ? _theme.threatBodyDark : _theme.threatBody;
            _body.color = WithA(body, alpha);

            // glow on during the shake warning (and faint always on reward)
            float glowA = (danger ? 0.5f : (t.Reward ? 0.25f : 0f)) * alpha;
            _glow.color = WithA(t.Reward ? _theme.reward : _theme.threatBody, glowA);

            // reward sparkle ring (spins); hidden on normal threats
            _spark.gameObject.SetActive(t.Reward);
            if (t.Reward)
            {
                _spark.color = WithA(_theme.rewardDark, alpha);
                _spark.transform.localRotation = Quaternion.Euler(0, 0, time * 40f);
            }

            // happy reward face vs frown; frown = the smile sprite flipped on Y
            _mouth.color = WithA(t.Reward ? _theme.rewardCore : _theme.threatEye, alpha);
            _mouth.transform.localScale = new Vector3(0.45f, t.Reward ? 0.36f : -0.36f, 1f);

            Color eye = t.Reward ? _theme.rewardCore : _theme.threatEye;
            _eyeWL.color = _eyeWR.color = WithA(Color.white, alpha);
            _pupL.color = _pupR.color = WithA(eye, alpha);
        }

        static Color WithA(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
    }
}
