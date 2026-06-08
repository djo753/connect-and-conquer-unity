using UnityEngine;
using CC.Core;

namespace CC.View
{
    /// <summary>
    /// Inspector-editable wrapper around the pure <see cref="GameConfig"/>. Mirrors the
    /// single source of truth in main.js (CONFIG + TWEAK_DEFAULTS, main.js:89-107). The
    /// in-game Tweaks panel is out of scope this pass; tuning happens by editing this
    /// asset instead. Call <see cref="ToConfig"/> to hand the sim a plain config.
    /// </summary>
    [CreateAssetMenu(menuName = "Connect & Chain/Game Config", fileName = "GameConfig")]
    public sealed class GameConfigAsset : ScriptableObject
    {
        [Header("Run")]
        public float gameDuration = 300f;
        public int startLives = 5;
        public int startSeeds = 4;
        public int startDots = 4;
        public int dotActivations = 3;

        [Header("Threats")]
        public float spawnInterval = 2.6f;
        public float spawnFloor = 0.7f;
        public float spawnSpeedup = 0.93f;
        public float growTime = 9f;
        public float shakeTime = 2f;
        public float rewardInterval = 18f;
        public float powerupInterval = 22f;

        [Header("Chaining")]
        public int chainStart = 2;
        public float chainGrowthInterval = 20f;
        public int chainGrowthAmount = 1;

        [Header("Feel")]
        [Range(0f, 1.4f)] public float juice = 1f;
        [Tooltip("Chain hit padding in cell units (engine.js used threatRadius + ~6px).")]
        public float killPad = 0.13f;

        public string startTheme = "bloom";

        public GameConfig ToConfig()
        {
            return new GameConfig
            {
                GameDuration = gameDuration,
                StartLives = startLives,
                StartSeeds = startSeeds,
                StartDots = startDots,
                DotActivations = dotActivations,
                SpawnInterval = spawnInterval,
                SpawnFloor = spawnFloor,
                SpawnSpeedup = spawnSpeedup,
                GrowTime = growTime,
                ShakeTime = shakeTime,
                RewardInterval = rewardInterval,
                PowerupInterval = powerupInterval,
                ChainStart = chainStart,
                ChainGrowthInterval = chainGrowthInterval,
                ChainGrowthAmount = chainGrowthAmount,
                Juice = juice,
                KillPad = killPad
            };
        }
    }
}
