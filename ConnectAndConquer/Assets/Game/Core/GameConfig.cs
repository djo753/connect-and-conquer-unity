namespace CC.Core
{
    /// <summary>
    /// Plain tunable config, the engine.js `cfg` object (engine.js:39-57) merged with
    /// main.js CONFIG/TWEAK_DEFAULTS (main.js:89-107). All distances are in CELL UNITS
    /// (1 cell == 1 world unit in the View), so radii that were `cell * k` in the
    /// canvas become just `k` here.
    /// </summary>
    public sealed class GameConfig
    {
        public float GameDuration = 300f;   // seconds to survive => win
        public int StartLives = 5;
        public int StartSeeds = 4;
        public int StartDots = 4;
        public int DotActivations = 3;

        public float SpawnInterval = 2.6f;  // seconds between threat spawns (start)
        public float SpawnFloor = 0.7f;     // fastest spawn interval
        public float SpawnSpeedup = 0.93f;  // interval *= this each spawn
        public float GrowTime = 9f;         // seconds small -> max
        public float ShakeTime = 2f;        // seconds shaking before explode
        public float RewardInterval = 18f;  // seconds between reward threats
        public float PowerupInterval = 22f; // seconds between free power-up grants

        public int ChainStart = 2;
        public float ChainGrowthInterval = 20f;
        public int ChainGrowthAmount = 1;

        public float Juice = 1f;            // 0..1.4 multiplier for fx magnitudes

        /// <summary>
        /// Chain hit padding in cell units. engine.js used `threatRadius + 6` pixels;
        /// with a typical phone cell of ~48px that's ~0.13 cells.
        /// </summary>
        public float KillPad = 0.13f;

        public GameConfig Clone()
        {
            return new GameConfig
            {
                GameDuration = GameDuration,
                StartLives = StartLives,
                StartSeeds = StartSeeds,
                StartDots = StartDots,
                DotActivations = DotActivations,
                SpawnInterval = SpawnInterval,
                SpawnFloor = SpawnFloor,
                SpawnSpeedup = SpawnSpeedup,
                GrowTime = GrowTime,
                ShakeTime = ShakeTime,
                RewardInterval = RewardInterval,
                PowerupInterval = PowerupInterval,
                ChainStart = ChainStart,
                ChainGrowthInterval = ChainGrowthInterval,
                ChainGrowthAmount = ChainGrowthAmount,
                Juice = Juice,
                KillPad = KillPad
            };
        }
    }
}
