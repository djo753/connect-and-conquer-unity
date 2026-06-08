using System.Collections.Generic;
using UnityEngine;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// Orchestrator (the role of the engine.js frame loop + main.js glue): polls input into
    /// sim intents, ticks the deterministic sim, reconciles pooled Dot/Threat views to sim
    /// state by Id, draws the chain, drains one-shot events into FX/HUD, and drives the HUD
    /// scalars + camera shake each frame. Holds no game rules — those all live in CC.Core.
    /// </summary>
    public sealed class GameRunner : MonoBehaviour
    {
        Simulation _sim;
        Field _field;
        Art _art;
        ThemeAsset _theme;
        GameConfig _cfg;
        Camera _cam;
        Vector3 _camBase;

        Transform _dotsRoot, _threatsRoot;
        ChainView _chain;
        Fx _fx;
        Hud _hud;
        Tray _tray;
        PointerInput _input;

        readonly Dictionary<int, DotView> _dotViews = new Dictionary<int, DotView>();
        readonly Dictionary<int, ThreatView> _threatViews = new Dictionary<int, ThreatView>();
        readonly List<int> _gc = new List<int>();

        const float ShakeScale = 0.02f; // engine shakeMag is in ~px; ~48px/cell

        // read-only accessors (handy for editor diagnostics)
        public Simulation Sim => _sim;
        public Field Field => _field;

        public void Init(Simulation sim, Field field, Art art, ThemeAsset theme, GameConfig cfg,
            Camera cam, Transform dotsRoot, Transform threatsRoot, ChainView chain, Fx fx, Hud hud,
            Tray tray, PointerInput input)
        {
            _sim = sim; _field = field; _art = art; _theme = theme; _cfg = cfg;
            _cam = cam; _camBase = cam.transform.position;
            _dotsRoot = dotsRoot; _threatsRoot = threatsRoot;
            _chain = chain; _fx = fx; _hud = hud; _tray = tray; _input = input;

            _hud.OnPlay = StartRun;
            _hud.OnReplay = StartRun;
            _hud.ShowStart();
            DriveHud();
        }

        public void StartRun()
        {
            _sim.StartRun();
            _fx.Clear();
            _hud.HideOverlays();
            SyncViews(); // rebuild for the fresh board
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _input.Poll();
            HandleInput();

            if (_sim.Running) _sim.Tick(dt);

            SyncViews();
            _chain.Render(_sim, _field, _input.World, _input.Down && _sim.Running);
            _chain.Tick(dt);
            ApplyShake();
            DrainEvents();
            DriveHud();
            _sim.ClearEvents();
        }

        void HandleInput()
        {
            if (!_sim.Running) return;
            if (_input.Pressed) { if (!_input.OverUI) _sim.PointerDown(_input.Cell); }
            else if (_input.Down) _sim.PointerMove(_input.Cell);
            if (_input.Released) _sim.PointerUp();
        }

        // ---- view reconciliation -----------------------------------------------------
        void SyncViews()
        {
            float t = Time.time;

            var dots = _sim.Dots;
            for (int i = 0; i < dots.Count; i++)
            {
                Dot d = dots[i];
                if (!_dotViews.TryGetValue(d.Id, out var v))
                {
                    v = DotView.Create(_dotsRoot, _art, _theme, _cfg.DotActivations);
                    _dotViews[d.Id] = v;
                }
                v.Render(d, _field, t);
            }
            Cull(_dotViews, dots, (d) => d.Id);

            var threats = _sim.Threats;
            for (int i = 0; i < threats.Count; i++)
            {
                Threat th = threats[i];
                if (!_threatViews.TryGetValue(th.Id, out var v))
                {
                    v = ThreatView.Create(_threatsRoot, _art, _theme);
                    _threatViews[th.Id] = v;
                }
                v.Render(th, _field, _cfg, t);
            }
            Cull(_threatViews, threats, (th) => th.Id);
        }

        void Cull(Dictionary<int, DotView> map, IReadOnlyList<Dot> live, System.Func<Dot, int> idOf)
        {
            _gc.Clear();
            foreach (var kv in map)
            {
                bool found = false;
                for (int i = 0; i < live.Count; i++) if (idOf(live[i]) == kv.Key) { found = true; break; }
                if (!found) _gc.Add(kv.Key);
            }
            foreach (int id in _gc) { Destroy(map[id].gameObject); map.Remove(id); }
        }

        void Cull(Dictionary<int, ThreatView> map, IReadOnlyList<Threat> live, System.Func<Threat, int> idOf)
        {
            _gc.Clear();
            foreach (var kv in map)
            {
                bool found = false;
                for (int i = 0; i < live.Count; i++) if (idOf(live[i]) == kv.Key) { found = true; break; }
                if (!found) _gc.Add(kv.Key);
            }
            foreach (int id in _gc) { Destroy(map[id].gameObject); map.Remove(id); }
        }

        // ---- shake / hud -------------------------------------------------------------
        void ApplyShake()
        {
            float m = _sim.ShakeMag * ShakeScale;
            if (m > 0.001f)
                _cam.transform.position = _camBase + new Vector3(Random.Range(-m, m), Random.Range(-m, m), 0f);
            else
                _cam.transform.position = _camBase;
        }

        void DriveHud()
        {
            _hud.SetTime(_sim.TimeLeft);
            _hud.SetChain(_sim.ChainNow, _sim.ChainMax, _sim.Frozen);
            _hud.SetLives(_sim.Lives);
            _hud.SetFlash(_theme.flash, _sim.FlashA);
            _hud.SetFreeze(_sim.Frozen);
            _tray.Refresh(_sim.Seeds, _sim.Powerups);
        }

        // ---- event fan-out -----------------------------------------------------------
        void DrainEvents()
        {
            var events = _sim.Events;
            for (int i = 0; i < events.Count; i++)
            {
                SimEvent e = events[i];
                Vector3 w = _field.CellToWorld(e.Pos);
                switch (e.Kind)
                {
                    case SimEventKind.ThreatKilled:
                        _fx.Burst(w, _theme.threatParticles, e.Flag ? 22 : 14, e.Flag ? 3f : 2.4f, _cfg.Juice);
                        if (e.Flag) _fx.Float(w, "+1 seed", _theme.reward, false);
                        break;
                    case SimEventKind.ThreatBurst:
                        _fx.Burst(w, _theme.threatParticles, 26, 3.2f, _cfg.Juice);
                        break;
                    case SimEventKind.DotPlanted:
                        _fx.Burst(w, _theme.plantParticles, 14, 2.4f, _cfg.Juice);
                        break;
                    case SimEventKind.DotArmed:
                        _fx.Burst(w, new[] { _theme.lineCore, _theme.reward }, 10, 2f, _cfg.Juice);
                        break;
                    case SimEventKind.DotSpent:
                        _fx.Burst(w, new[] { _theme.dotBody, _theme.dotShine, Color.white }, 12, 2.2f, _cfg.Juice);
                        _fx.Float(w, "spent", _theme.hudInkSoft, false);
                        break;
                    case SimEventKind.DotMended:
                        _fx.Burst(w, _theme.plantParticles, 10, 2f, _cfg.Juice);
                        break;
                    case SimEventKind.Healed:
                        _fx.Float(Center(0.4f), "+" + e.Count + " life", new Color(1f, 0.35f, 0.48f), true);
                        break;
                    case SimEventKind.ComboCount:
                        _fx.Float(w + Vector3.up * 0.2f, "+" + e.Count, _theme.lineCore, e.Flag);
                        break;
                    case SimEventKind.ComboWord:
                        _fx.Float(Center(0.46f), ComboWord(e.Count) + " x" + e.Count, _theme.reward, e.Flag);
                        break;
                    case SimEventKind.Ring:
                        _fx.Ring(w, e.Radius, _theme.lineCore);
                        break;
                    case SimEventKind.ChainCapGrew:
                        _fx.Float(Center(0.16f), "Chain +" + e.Count + "!", _theme.lineCore, true);
                        break;
                    case SimEventKind.PowerUpGranted:
                        _fx.Float(Center(0.2f), "Power-up! " + PowerUpVisuals.Label(e.Pu), _theme.reward, false);
                        break;
                    case SimEventKind.ChainResolved:
                        _chain.PlayAfterglow(e.Points, _field);
                        break;
                    case SimEventKind.GameEnded:
                        _hud.ShowEnd(e.Flag, e.Stats);
                        break;
                }
            }
        }

        Vector3 Center(float rowFrac) => _field.CellToWorld(_field.Cols * 0.5f, _field.Rows * rowFrac);

        static string ComboWord(int n) =>
            n >= 6 ? "UNREAL" : n >= 5 ? "MASSIVE" : n >= 4 ? "HUGE" : n >= 3 ? "NICE" : "COMBO";
    }
}
