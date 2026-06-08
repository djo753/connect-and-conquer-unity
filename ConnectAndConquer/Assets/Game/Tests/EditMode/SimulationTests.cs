using System.Collections.Generic;
using NUnit.Framework;
using CC.Core;

namespace CC.Tests
{
    public class SimulationTests
    {
        private static Simulation Make(GameConfig cfg, uint seed = 1)
        {
            return new Simulation(cfg, new Layout(), new DeterministicRandom(seed));
        }

        private static Vec2 Cell(int c, int r) => new Vec2(c + 0.5f, r + 0.5f);

        // ---- initial state ----------------------------------------------------
        [Test]
        public void Reset_SeedsStartingState()
        {
            var sim = Make(new GameConfig());
            Assert.AreEqual(5, sim.Lives);
            Assert.AreEqual(4, sim.Seeds);
            Assert.AreEqual(4, sim.Dots.Count, "startDots pre-planted");
            Assert.AreEqual(2, sim.ChainMax, "chainStart");
            Assert.AreEqual(3, sim.Powerups.Count, "starter hand blast/freeze/reach");
            CollectionAssert.AreEquivalent(
                new[] { PowerUpType.Blast, PowerUpType.Freeze, PowerUpType.Reach },
                new List<PowerUpType>(sim.Powerups));
        }

        // ---- chain slicing ----------------------------------------------------
        [Test]
        public void Chain_SlicesThreatsOnTheLine_NotOffIt()
        {
            var sim = Make(new GameConfig { StartDots = 0 });
            sim.PlantForTest(2, 5); // A -> (2.5, 5.5)
            sim.PlantForTest(5, 5); // B -> (5.5, 5.5)
            var onLine = sim.SpawnThreatForTest(4.0f, 5.5f, false, 9f);   // grown, on segment
            var offLine = sim.SpawnThreatForTest(4.0f, 9.0f, false, 9f);  // far away

            sim.PointerDown(Cell(2, 5));
            sim.PointerMove(Cell(5, 5)); // reaches cap (2) -> auto-fire

            Assert.IsTrue(onLine.Dead, "threat crossed by the chain dies");
            Assert.IsFalse(offLine.Dead, "threat off the line survives");
            Assert.AreEqual(0, sim.ChainNow, "chain cleared after resolve");
        }

        [Test]
        public void Chain_AutoFiresAtCap()
        {
            var sim = Make(new GameConfig { StartDots = 0 });
            sim.SetMaxChainForTest(3);
            sim.PlantForTest(1, 5);
            sim.PlantForTest(3, 5);
            sim.PlantForTest(5, 5);

            sim.PointerDown(Cell(1, 5));
            sim.PointerMove(Cell(3, 5)); // len 2 < 3
            Assert.AreEqual(2, sim.ChainNow);
            sim.PointerMove(Cell(5, 5)); // len 3 == cap -> auto-fire
            Assert.AreEqual(0, sim.ChainNow);
        }

        [Test]
        public void Chain_BuildsThenFiresOnRelease()
        {
            var sim = Make(new GameConfig { StartDots = 0 });
            sim.SetMaxChainForTest(5);
            var a = sim.PlantForTest(1, 5);
            sim.PlantForTest(3, 5);
            sim.PlantForTest(5, 5);
            sim.PlantForTest(7, 5);

            sim.PointerDown(Cell(1, 5));
            sim.PointerMove(Cell(3, 5));
            sim.PointerMove(Cell(5, 5));
            sim.PointerMove(Cell(7, 5));
            Assert.AreEqual(4, sim.ChainNow, "cap 5 lets the chain grow to 4");

            sim.PointerUp();
            Assert.AreEqual(0, sim.ChainNow, "release fires a >=2 chain");
            Assert.AreEqual(2, a.Act, "each chained dot spends one activation (3 -> 2)");
        }

        [Test]
        public void Chain_ClosingLoopResolves()
        {
            var sim = Make(new GameConfig { StartDots = 0 });
            sim.SetMaxChainForTest(5);
            sim.PlantForTest(2, 5);
            sim.PlantForTest(5, 5);
            sim.PlantForTest(5, 8);

            sim.PointerDown(Cell(2, 5));
            sim.PointerMove(Cell(5, 5));
            sim.PointerMove(Cell(5, 8));
            sim.PointerMove(Cell(2, 5)); // back onto the first dot -> loop
            Assert.AreEqual(0, sim.ChainNow, "closing a loop fires");
        }

        [Test]
        public void Chain_TooShortOnReleaseDoesNothing()
        {
            var sim = Make(new GameConfig { StartDots = 0 });
            var a = sim.PlantForTest(2, 5);
            sim.PointerDown(Cell(2, 5)); // chain length 1
            sim.PointerUp();
            Assert.AreEqual(0, sim.ChainNow);
            Assert.AreEqual(3, a.Act, "no activation spent on a 1-dot chain");
        }

        // ---- power-ups --------------------------------------------------------
        [Test]
        public void Reach_RaisesChainCapByTwoOnGrab()
        {
            var sim = Make(new GameConfig { StartDots = 0 });
            sim.PlantForTest(2, 5);
            sim.TryArm(Cell(2, 5), PowerUpType.Reach); // starter hand has Reach
            sim.PointerDown(Cell(2, 5));
            Assert.AreEqual(4, sim.ChainMax, "base 2 + reach 2");
        }

        [Test]
        public void Blast_KillsThreatsInRadiusButNotBeyond()
        {
            var sim = Make(new GameConfig { StartDots = 0 });
            sim.PlantForTest(2, 5); // A -> (2.5,5.5)
            sim.PlantForTest(5, 5); // B
            sim.TryArm(Cell(2, 5), PowerUpType.Blast); // starter hand
            var near = sim.SpawnThreatForTest(2.5f, 6.8f, false, 9f); // ~1.3 from A, off the line
            var far = sim.SpawnThreatForTest(7.0f, 12.0f, false, 9f);

            sim.PointerDown(Cell(2, 5));
            sim.PointerMove(Cell(5, 5)); // fires; blast on A

            Assert.IsTrue(near.Dead, "within blast radius 2.0");
            Assert.IsFalse(far.Dead, "outside blast radius");
        }

        [Test]
        public void Freeze_SetsFrozen()
        {
            var sim = Make(new GameConfig { StartDots = 0 });
            sim.PlantForTest(2, 5);
            sim.PlantForTest(5, 5);
            sim.TryArm(Cell(2, 5), PowerUpType.Freeze); // starter hand
            sim.PointerDown(Cell(2, 5));
            sim.PointerMove(Cell(5, 5));
            Assert.IsTrue(sim.Frozen);
        }

        [Test]
        public void Heart_RestoresALife()
        {
            var sim = Make(new GameConfig { StartDots = 0, StartLives = 3 });
            sim.PlantForTest(2, 5);
            sim.PlantForTest(5, 5);
            sim.GrantForTest(PowerUpType.Heart);
            sim.TryArm(Cell(2, 5), PowerUpType.Heart);
            sim.PointerDown(Cell(2, 5));
            sim.PointerMove(Cell(5, 5));
            Assert.AreEqual(4, sim.Lives);
        }

        [Test]
        public void Mend_RefillsTheWeakestDot()
        {
            var sim = Make(new GameConfig { StartDots = 0 });
            sim.PlantForTest(2, 5);          // A (chained)
            sim.PlantForTest(5, 5);          // B (chained, armed Mend)
            var weak = sim.PlantForTest(2, 8); // C, not chained
            weak.Act = 1;

            sim.GrantForTest(PowerUpType.Mend);
            sim.TryArm(Cell(5, 5), PowerUpType.Mend);
            sim.PointerDown(Cell(2, 5));
            sim.PointerMove(Cell(5, 5)); // fires; mend refills weakest (C)

            Assert.AreEqual(weak.Max, weak.Act, "weakest dot refilled to max");
        }

        [Test]
        public void Free_SkipsActivationSpend()
        {
            var sim = Make(new GameConfig { StartDots = 0 });
            var a = sim.PlantForTest(2, 5);
            var b = sim.PlantForTest(5, 5);
            sim.GrantForTest(PowerUpType.Free);
            sim.TryArm(Cell(2, 5), PowerUpType.Free);
            sim.PointerDown(Cell(2, 5));
            sim.PointerMove(Cell(5, 5));
            Assert.AreEqual(3, a.Act, "Free dot spends no activation");
            Assert.AreEqual(2, b.Act, "the other dot still spends one");
        }

        [Test]
        public void RewardThreat_GrantsASeedWhenSliced()
        {
            var sim = Make(new GameConfig { StartDots = 0, StartSeeds = 0 });
            sim.PlantForTest(2, 5);
            sim.PlantForTest(5, 5);
            sim.SpawnThreatForTest(4.0f, 5.5f, true, 9f); // reward, on the line
            sim.PointerDown(Cell(2, 5));
            sim.PointerMove(Cell(5, 5));
            Assert.AreEqual(1, sim.Seeds, "reward threat drops a seed");
        }

        // ---- tray carry -------------------------------------------------------
        [Test]
        public void TryPlant_ConsumesASeedAndRefusesStacking()
        {
            var sim = Make(new GameConfig { StartDots = 0, StartSeeds = 2 });
            Assert.IsTrue(sim.TryPlant(Cell(3, 6)));
            Assert.AreEqual(1, sim.Seeds);
            Assert.IsFalse(sim.TryPlant(Cell(3, 6)), "cannot stack on an occupied cell");
            Assert.AreEqual(1, sim.Seeds, "failed plant does not spend a seed");
            Assert.AreEqual(1, sim.Dots.Count);
        }

        // ---- threat lifecycle & lives ----------------------------------------
        [Test]
        public void Threat_PopsAndCostsALife()
        {
            var sim = Make(new GameConfig
            {
                StartDots = 0, StartLives = 1, GameDuration = 9999,
                SpawnInterval = 9999, RewardInterval = 9999, PowerupInterval = 9999,
                GrowTime = 1, ShakeTime = 0.5f
            });
            sim.StartRun();
            sim.SpawnThreatForTest(4f, 8f, false, 2f); // already past grow+shake -> Pop
            sim.Tick(0.05f);
            Assert.LessOrEqual(sim.Lives, 0);
            Assert.IsTrue(sim.Finished);
            Assert.IsFalse(sim.Won);
        }

        [Test]
        public void Freeze_HaltsThreatGrowth()
        {
            // With a frozen board, a young threat must not advance toward Pop.
            var sim = Make(new GameConfig
            {
                StartDots = 0, StartLives = 9, GameDuration = 9999,
                SpawnInterval = 9999, RewardInterval = 9999, PowerupInterval = 9999,
                GrowTime = 1, ShakeTime = 0.5f
            });
            sim.PlantForTest(2, 5);
            sim.PlantForTest(5, 5);
            sim.TryArm(Cell(2, 5), PowerUpType.Freeze);
            var t = sim.SpawnThreatForTest(7f, 8f, false, 0f);
            sim.StartRun(); // NOTE: resets board -> re-arm below

            // StartRun cleared everything; rebuild a frozen scenario post-start.
            sim.PlantForTest(2, 5);
            sim.PlantForTest(5, 5);
            sim.GrantForTest(PowerUpType.Freeze);
            sim.TryArm(Cell(2, 5), PowerUpType.Freeze);
            t = sim.SpawnThreatForTest(7f, 8f, false, 0f);
            sim.PointerDown(Cell(2, 5));
            sim.PointerMove(Cell(5, 5)); // fires freeze

            float ageBefore = t.Age;
            sim.Tick(0.05f);
            Assert.AreEqual(ageBefore, t.Age, 1e-6f, "frozen threats do not age");
            Assert.IsTrue(sim.Frozen);
        }

        // ---- win --------------------------------------------------------------
        [Test]
        public void Survival_WinsWhenTimerElapses()
        {
            var sim = Make(new GameConfig
            {
                StartDots = 0, GameDuration = 0.1f,
                SpawnInterval = 9999, RewardInterval = 9999, PowerupInterval = 9999
            });
            sim.StartRun();
            for (int i = 0; i < 10 && !sim.Finished; i++) sim.Tick(0.05f);
            Assert.IsTrue(sim.Finished);
            Assert.IsTrue(sim.Won);
        }

        // ---- spawn cadence ----------------------------------------------------
        [Test]
        public void SpawnInterval_AcceleratesToFloor()
        {
            var sim = Make(new GameConfig
            {
                StartDots = 0, StartLives = 99999, GameDuration = 99999,
                RewardInterval = 99999, PowerupInterval = 99999
            });
            sim.StartRun();
            // ~40s is enough for spawnEvery (2.6 * 0.93^n) to reach the 0.7 floor.
            for (int i = 0; i < 800; i++) sim.Tick(0.05f);
            Assert.LessOrEqual(sim.SpawnEveryForTest, 0.7f + 1e-3f);
            Assert.Greater(sim.SpawnEveryForTest, 0.7f - 1e-3f, "should not undershoot the floor");
        }

        // ---- determinism ------------------------------------------------------
        [Test]
        public void SameSeed_ProducesIdenticalRuns()
        {
            GameConfig Cfg() => new GameConfig { GameDuration = 30f };
            var a = Make(Cfg(), 12345);
            var b = Make(Cfg(), 12345);
            a.StartRun();
            b.StartRun();
            for (int i = 0; i < 700; i++)
            {
                a.Tick(1f / 60f);
                b.Tick(1f / 60f);
                a.ClearEvents();
                b.ClearEvents();
            }
            Assert.AreEqual(a.Lives, b.Lives);
            Assert.AreEqual(a.Seeds, b.Seeds);
            Assert.AreEqual(a.Threats.Count, b.Threats.Count);
            Assert.AreEqual(a.Dots.Count, b.Dots.Count);
            Assert.AreEqual(a.Finished, b.Finished);
            Assert.AreEqual(a.Won, b.Won);
            Assert.AreEqual(a.Elapsed, b.Elapsed, 1e-4f);
        }
    }
}
