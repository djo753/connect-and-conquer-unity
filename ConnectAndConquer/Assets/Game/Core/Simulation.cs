using System;
using System.Collections.Generic;

namespace CC.Core
{
    /// <summary>
    /// The whole game simulation, a faithful engine-agnostic port of engine.js
    /// (state engine.js:65-74, update engine.js:356-411, resolve engine.js:225-309,
    /// input engine.js:185-222 / carry engine.js:334-351). No UnityEngine dependency,
    /// so it runs in plain .NET EditMode tests. The View reads exposed state every
    /// frame and drains <see cref="Events"/> for one-shot cosmetics.
    /// </summary>
    public sealed class Simulation
    {
        public GameConfig Config { get; private set; }
        public Layout Layout { get; private set; }
        private readonly IRandom _rng;

        private readonly List<Dot> _dots = new List<Dot>();
        private readonly List<Threat> _threats = new List<Threat>();
        private readonly List<int> _chain = new List<int>();
        private readonly List<PowerUpType> _powerups = new List<PowerUpType>();
        private readonly List<SimEvent> _events = new List<SimEvent>();

        private int _chainBonus;
        private bool _pointerDown;

        private int _lives, _seeds, _maxChain;
        private float _elapsed, _sinceSpawn, _spawnEvery, _sinceReward, _sincePowerup, _sinceGrowth;
        private float _freezeTimer, _timeScale, _targetScale, _slowTimer;
        private float _shakeMag, _flashA;
        private bool _running, _finished, _won;
        private int _nextId = 1;

        public Simulation(GameConfig config, Layout layout, IRandom rng)
        {
            Config = config;
            Layout = layout;
            _rng = rng;
            Reset();
        }

        // ---- read-only state for the View ------------------------------------
        public IReadOnlyList<Dot> Dots => _dots;
        public IReadOnlyList<Threat> Threats => _threats;
        public IReadOnlyList<int> Chain => _chain;
        public IReadOnlyList<PowerUpType> Powerups => _powerups;
        public IReadOnlyList<SimEvent> Events => _events;

        public int ChainBonus => _chainBonus;
        public int Lives => _lives;
        public int Seeds => _seeds;
        public int BaseMaxChain => _maxChain;
        public int ChainMax => _maxChain + _chainBonus;
        public int ChainNow => _chain.Count;
        public float Elapsed => _elapsed;
        public float TimeLeft { get { float t = Config.GameDuration - _elapsed; return t < 0f ? 0f : t; } }
        public bool Frozen => _freezeTimer > 0f;
        public float TimeScale => _timeScale;
        public float ShakeMag => _shakeMag;
        public float FlashA => _flashA;
        public bool Running => _running;
        public bool Finished => _finished;
        public bool Won => _won;

        public void ClearEvents() => _events.Clear();

        /// <summary>Reset to a fresh board and begin running (Play / Play again).</summary>
        public void StartRun()
        {
            Reset();
            _running = true;
            _finished = false;
        }

        /// <summary>Re-seed a fresh board without starting the clock. Port of reset().</summary>
        public void Reset()
        {
            _dots.Clear();
            _threats.Clear();
            _chain.Clear();
            _chainBonus = 0;
            _lives = Config.StartLives;
            _seeds = Config.StartSeeds;
            _powerups.Clear();
            // a starter hand to show the system (engine.js:79)
            _powerups.Add(PowerUpType.Blast);
            _powerups.Add(PowerUpType.Freeze);
            _powerups.Add(PowerUpType.Reach);
            _maxChain = Config.ChainStart;
            _elapsed = 0f;
            _sinceSpawn = 0f;
            _spawnEvery = Config.SpawnInterval;
            _sinceReward = 0f;
            _sincePowerup = 0f;
            _sinceGrowth = 0f;
            _freezeTimer = 0f;
            _timeScale = 1f;
            _targetScale = 1f;
            _slowTimer = 0f;
            _shakeMag = 0f;
            _flashA = 0f;
            _finished = false;
            _won = false;
            _pointerDown = false;
            _nextId = 1;
            _events.Clear();

            // seed a few starting dots (engine.js:86-93)
            var used = new HashSet<int>();
            int cols = Layout.Cols, rows = Layout.Rows;
            for (int i = 0; i < Config.StartDots; i++)
            {
                int c, r, tries = 0;
                do
                {
                    c = (int)(_rng.NextFloat() * cols);
                    r = 2 + (int)(_rng.NextFloat() * (rows - 4));
                    tries++;
                } while (used.Contains(c * 1000 + r) && tries < 40);
                used.Add(c * 1000 + r);
                Vec2 cc = CellCenter(c, r);
                PlantAt(cc.X, cc.Y, true);
            }
        }

        // ---- geometry helpers ------------------------------------------------
        private Vec2 CellCenter(int c, int r) => new Vec2(c + 0.5f, r + 0.5f);

        private void NearestCell(float x, float y, out int c, out int r)
        {
            c = MathK.ClampInt((int)Math.Floor((double)x), 0, Layout.Cols - 1);
            r = MathK.ClampInt((int)Math.Floor((double)y), 0, Layout.Rows - 1);
        }

        private int DotAt(float x, float y, float pad)
        {
            int best = -1;
            float bd = (0.5f + pad) * (0.5f + pad);
            for (int i = 0; i < _dots.Count; i++)
            {
                float d = MathK.Dist2(x, y, _dots[i].X, _dots[i].Y);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        private bool PlantAt(float x, float y, bool silent)
        {
            NearestCell(x, y, out int c, out int r);
            Vec2 cc = CellCenter(c, r);
            for (int i = 0; i < _dots.Count; i++)
                if (_dots[i].C == c && _dots[i].R == r) return false; // no stacking

            var d = new Dot
            {
                Id = _nextId++,
                C = c,
                R = r,
                X = cc.X,
                Y = cc.Y,
                Act = Config.DotActivations,
                Max = Config.DotActivations,
                Pu = null,
                Phase = _rng.NextFloat() * MathK.Tau,
                Pop = silent ? 0.6f : 1f
            };
            _dots.Add(d);
            if (!silent) Emit(new SimEvent { Kind = SimEventKind.DotPlanted, Pos = cc });
            return true;
        }

        // ---- power-ups / threats ---------------------------------------------
        private void GrantPowerup(PowerUpType? type)
        {
            PowerUpType t = type ?? PowerUps.All[(int)(_rng.NextFloat() * PowerUps.All.Length)];
            _powerups.Add(t);
            Emit(new SimEvent { Kind = SimEventKind.PowerUpGranted, Pu = t });
        }

        private void SpawnThreat(bool reward)
        {
            float x = MathK.Rand(_rng, 0.7f, Layout.Cols - 0.7f);
            float y = MathK.Rand(_rng, Layout.TopMargin + 0.6f, Layout.Rows - Layout.BotMargin - 0.4f);
            _threats.Add(new Threat
            {
                Id = _nextId++,
                X = x,
                Y = y,
                Age = 0f,
                Reward = reward,
                MinR = 0.16f,
                MaxR = reward ? 0.62f : 0.7f,
                Wobble = _rng.NextFloat() * MathK.Tau,
                Dead = false,
                Popping = 0f
            });
        }

        // ---- input intents (positions are in cell units) ---------------------
        public void PointerDown(Vec2 p)
        {
            if (_finished) return;
            _pointerDown = true;
            int i = DotAt(p.X, p.Y, 0.05f);
            if (i >= 0)
            {
                _chain.Clear();
                _chain.Add(i);
                _chainBonus = _dots[i].Pu == PowerUpType.Reach ? 2 : 0;
            }
        }

        public void PointerMove(Vec2 p)
        {
            if (!_pointerDown || _chain.Count == 0) return;
            int cap = _maxChain + _chainBonus;
            int i = DotAt(p.X, p.Y, 0f);
            if (i < 0) return;
            int last = _chain[_chain.Count - 1];
            if (i == last) return;
            int existingPos = _chain.IndexOf(i);
            if (existingPos >= 0 && existingPos <= _chain.Count - 2)
            {
                Resolve(true, i); // closed a loop back onto an earlier dot
                return;
            }
            if (existingPos == -1 && _chain.Count < cap)
            {
                _chain.Add(i);
                if (_dots[i].Pu == PowerUpType.Reach) _chainBonus += 2;
                if (_chain.Count >= _maxChain + _chainBonus) Resolve(false, -1); // hit cap
            }
        }

        public void PointerUp()
        {
            _pointerDown = false;
            if (_chain.Count >= 2) Resolve(false, -1);
            else _chain.Clear();
        }

        // ---- tray carry (drag from trays) ------------------------------------
        public bool CanCarrySeed() => _seeds > 0;
        public bool CanCarryPowerup(PowerUpType t) => _powerups.Contains(t);

        public bool OnField(Vec2 p)
        {
            return p.X >= 0f && p.X <= Layout.Cols
                && p.Y >= Layout.TopMargin * 0.6f
                && p.Y <= Layout.Rows - Layout.BotMargin * 0.4f;
        }

        /// <summary>Drop a seed to plant a dot. Costs one seed on success. (engine.js:337-338)</summary>
        public bool TryPlant(Vec2 p)
        {
            if (_finished) return false;
            if (OnField(p) && _seeds > 0 && PlantAt(p.X, p.Y, false))
            {
                _seeds--;
                return true;
            }
            return false;
        }

        /// <summary>Drop a power-up onto the nearest dot to arm it. (engine.js:339-347)</summary>
        public bool TryArm(Vec2 p, PowerUpType type)
        {
            if (_finished) return false;
            if (!_powerups.Contains(type)) return false;
            int i = DotAt(p.X, p.Y, 0.05f);
            if (i >= 0)
            {
                _dots[i].Pu = type;
                _dots[i].Pop = 1f;
                _powerups.Remove(type);
                Emit(new SimEvent { Kind = SimEventKind.DotArmed, Pos = new Vec2(_dots[i].X, _dots[i].Y) });
                return true;
            }
            return false;
        }

#if UNITY_EDITOR
        // ---- test-support (editor/tests only; stripped from player builds) ----
        internal Dot PlantForTest(int c, int r)
        {
            Vec2 cc = CellCenter(c, r);
            PlantAt(cc.X, cc.Y, true);
            return _dots[_dots.Count - 1];
        }

        internal Threat SpawnThreatForTest(float x, float y, bool reward, float age)
        {
            var t = new Threat
            {
                Id = _nextId++,
                X = x,
                Y = y,
                Age = age,
                Reward = reward,
                MinR = 0.16f,
                MaxR = reward ? 0.62f : 0.7f,
                Wobble = 0f,
                Dead = false,
                Popping = 0f
            };
            _threats.Add(t);
            return t;
        }

        internal void GrantForTest(PowerUpType t) => _powerups.Add(t);
        internal void SetMaxChainForTest(int v) => _maxChain = v;
        internal void ForceRunningForTest() { _running = true; _finished = false; }
        internal float SpawnEveryForTest => _spawnEvery;
#endif

        // ---- resolve the chain (engine.js:225-309) ---------------------------
        private void Resolve(bool isLoop, int loopBackIndex)
        {
            bool closes = isLoop && loopBackIndex >= 0;
            var pts = new Vec2[_chain.Count + (closes ? 1 : 0)];
            for (int k = 0; k < _chain.Count; k++)
            {
                Dot d = _dots[_chain[k]];
                pts[k] = new Vec2(d.X, d.Y);
            }
            if (closes)
            {
                Dot lb = _dots[loopBackIndex];
                pts[_chain.Count] = new Vec2(lb.X, lb.Y);
            }

            // collect kills along the polyline
            var killed = new HashSet<Threat>();
            for (int ti = 0; ti < _threats.Count; ti++)
            {
                Threat t = _threats[ti];
                if (t.Dead) continue;
                float r = t.Radius(Config) + Config.KillPad;
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    if (MathK.SegDist(t.X, t.Y, pts[s].X, pts[s].Y, pts[s + 1].X, pts[s + 1].Y) <= r)
                    {
                        killed.Add(t);
                        break;
                    }
                }
            }

            // fire power-ups on chained dots
            int healLife = 0, mendCount = 0;
            for (int ci = 0; ci < _chain.Count; ci++)
            {
                Dot d = _dots[_chain[ci]];
                if (d.Pu == null) continue;
                switch (d.Pu.Value)
                {
                    case PowerUpType.Blast:
                        const float R = 2.0f; // cell * 2.0
                        for (int ti = 0; ti < _threats.Count; ti++)
                        {
                            Threat t = _threats[ti];
                            if (!t.Dead && MathK.Dist2(t.X, t.Y, d.X, d.Y) <= R * R) killed.Add(t);
                        }
                        Emit(new SimEvent { Kind = SimEventKind.Ring, Pos = new Vec2(d.X, d.Y), Radius = R });
                        break;
                    case PowerUpType.Freeze:
                        _freezeTimer = Math.Max(_freezeTimer, 4f);
                        _flashA = Math.Max(_flashA, 0.3f);
                        Emit(new SimEvent { Kind = SimEventKind.FreezeStarted });
                        break;
                    case PowerUpType.Heart:
                        healLife++;
                        break;
                    case PowerUpType.Mend:
                        mendCount++;
                        break;
                    case PowerUpType.Free:
                        d.Free = true; // skip activation spend this resolve
                        break;
                }
                d.Pu = null;
            }

            if (healLife > 0)
            {
                _lives = MathK.ClampInt(_lives + healLife, 0, 9);
                Emit(new SimEvent { Kind = SimEventKind.Healed, Count = healLife });
            }
            if (mendCount > 0)
            {
                for (int m = 0; m < mendCount; m++)
                {
                    Dot weak = null;
                    for (int di = 0; di < _dots.Count; di++)
                        if (weak == null || _dots[di].Act < weak.Act) weak = _dots[di];
                    if (weak != null)
                    {
                        weak.Act = weak.Max;
                        weak.Pop = 1f;
                        Emit(new SimEvent { Kind = SimEventKind.DotMended, Pos = new Vec2(weak.X, weak.Y) });
                    }
                }
            }

            // apply kills
            int n = killed.Count;
            foreach (Threat t in killed)
            {
                t.Dead = true;
                t.Popping = 1f;
                if (t.Reward) _seeds++;
                Emit(new SimEvent { Kind = SimEventKind.ThreatKilled, Pos = new Vec2(t.X, t.Y), Flag = t.Reward });
            }

            // spend activations (unique dots; Free spends none)
            for (int ci = 0; ci < _chain.Count; ci++)
            {
                Dot d = _dots[_chain[ci]];
                if (d.Free) { d.Free = false; continue; }
                d.Act -= 1;
                d.UsedFx = 0.0001f;
            }
            // remove spent dots
            for (int k = _dots.Count - 1; k >= 0; k--)
            {
                if (_dots[k].Act <= 0)
                {
                    Emit(new SimEvent { Kind = SimEventKind.DotSpent, Pos = new Vec2(_dots[k].X, _dots[k].Y) });
                    _dots.RemoveAt(k);
                }
            }

            // feedback / juice
            bool big = _chain.Count >= 4 || n >= 3;
            if (n > 0)
            {
                Vec2 lastPt = pts[pts.Length - 1];
                Emit(new SimEvent { Kind = SimEventKind.ComboCount, Pos = lastPt, Count = n, Flag = big });
                if (n >= 2) Emit(new SimEvent { Kind = SimEventKind.ComboWord, Count = n, Flag = big });
            }
            _shakeMag = Math.Min(22f, _shakeMag + (2f + n * 1.6f + (isLoop ? 4f : 0f)) * Config.Juice);
            _flashA = Math.Max(_flashA, Math.Min(0.6f, (0.06f + n * 0.05f + (big ? 0.18f : 0f)) * Config.Juice));
            if (big)
            {
                _targetScale = 0.34f;
                _slowTimer = 0.55f;
            }
            Emit(new SimEvent { Kind = SimEventKind.ChainResolved, Points = pts });

            _chain.Clear();
            _chainBonus = 0;
        }

        // ---- lifecycle -------------------------------------------------------
        private void LoseLife()
        {
            _lives -= 1;
            _shakeMag = Math.Min(30f, _shakeMag + 16f * Math.Max(0.6f, Config.Juice));
            _flashA = Math.Max(_flashA, 0.5f);
            Emit(new SimEvent { Kind = SimEventKind.LifeLost });
            if (_lives <= 0) EndGame(false);
        }

        private void EndGame(bool win)
        {
            if (_finished) return;
            _finished = true;
            _won = win;
            _running = false;
            Emit(new SimEvent
            {
                Kind = SimEventKind.GameEnded,
                Flag = win,
                Stats = new RunStats { Elapsed = _elapsed, Lives = _lives, MaxChain = _maxChain }
            });
        }

        // ---- update (engine.js:356-411) --------------------------------------
        public void Tick(float dt)
        {
            if (!_running || _finished) return;
            if (dt > 0.05f) dt = 0.05f; // engine.js:698 frame-hitch clamp

            // slow-mo (real dt for the timer)
            if (_slowTimer > 0f) { _slowTimer -= dt; _targetScale = 0.34f; }
            else { _targetScale = 1f; }
            _timeScale += (_targetScale - _timeScale) * Math.Min(1f, dt * 10f);
            float sdt = dt * _timeScale;

            _elapsed += sdt;
            if (_elapsed >= Config.GameDuration) EndGame(true);

            // chain cap growth
            _sinceGrowth += sdt;
            if (_sinceGrowth >= Config.ChainGrowthInterval)
            {
                _sinceGrowth -= Config.ChainGrowthInterval;
                _maxChain += Config.ChainGrowthAmount;
                Emit(new SimEvent { Kind = SimEventKind.ChainCapGrew, Count = Config.ChainGrowthAmount });
            }

            // spawns
            _sinceSpawn += sdt;
            if (_sinceSpawn >= _spawnEvery)
            {
                _sinceSpawn -= _spawnEvery;
                SpawnThreat(false);
                _spawnEvery = Math.Max(Config.SpawnFloor, _spawnEvery * Config.SpawnSpeedup);
            }
            _sinceReward += sdt;
            if (_sinceReward >= Config.RewardInterval)
            {
                _sinceReward -= Config.RewardInterval;
                SpawnThreat(true);
            }
            _sincePowerup += sdt;
            if (_sincePowerup >= Config.PowerupInterval)
            {
                _sincePowerup -= Config.PowerupInterval;
                GrantPowerup(null);
            }

            // freeze (real dt)
            if (_freezeTimer > 0f) _freezeTimer = Math.Max(0f, _freezeTimer - dt);
            bool grow = _freezeTimer <= 0f;

            // threats
            for (int k = _threats.Count - 1; k >= 0; k--)
            {
                Threat t = _threats[k];
                if (t.Dead)
                {
                    t.Popping -= dt * 3.5f;
                    if (t.Popping <= 0f) _threats.RemoveAt(k);
                    continue;
                }
                if (grow) t.Age += sdt;
                if (t.PhaseAt(Config) == ThreatPhase.Pop)
                {
                    t.Dead = true;
                    t.Popping = 1f;
                    Emit(new SimEvent { Kind = SimEventKind.ThreatBurst, Pos = new Vec2(t.X, t.Y) });
                    LoseLife();
                }
            }

            // dot pop / used-fx decay
            for (int di = 0; di < _dots.Count; di++)
            {
                Dot d = _dots[di];
                if (d.Pop > 0f) d.Pop = Math.Max(0f, d.Pop - dt * 2.4f);
                if (d.UsedFx > 0f) d.UsedFx = Math.Min(1f, d.UsedFx + dt * 3f);
            }

            // shake & flash decay (real time)
            _shakeMag *= (float)Math.Pow(0.001, dt);
            if (_shakeMag < 0.2f) _shakeMag = 0f;
            _flashA *= (float)Math.Pow(0.002, dt);
        }

        private void Emit(SimEvent e) => _events.Add(e);
    }
}
