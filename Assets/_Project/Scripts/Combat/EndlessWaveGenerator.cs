using UnityEngine;

namespace YokaiBlast.Combat
{
    public readonly struct EndlessWaveConfig
    {
        public readonly EnemyStats baseCreep;
        public readonly EnemyStats? bossStats;
        public readonly int baseCreepCount;
        public readonly int maxCreepCount;
        public readonly float baseSpawnInterval;
        public readonly float minSpawnInterval;
        public readonly float initialWaveDelay;
        public readonly float waveTransitionDelay;
        public readonly int bossEveryNWaves;

        public EndlessWaveConfig(
            EnemyStats baseCreep,
            EnemyStats? bossStats,
            int baseCreepCount = 3,
            int maxCreepCount = 10,
            float baseSpawnInterval = 2.0f,
            float minSpawnInterval = 0.75f,
            float initialWaveDelay = 0.5f,
            float waveTransitionDelay = 3.0f,
            int bossEveryNWaves = 3)
        {
            this.baseCreep = baseCreep;
            this.bossStats = bossStats;
            this.baseCreepCount = Mathf.Max(1, baseCreepCount);
            this.maxCreepCount = Mathf.Max(this.baseCreepCount, maxCreepCount);
            this.baseSpawnInterval = Mathf.Max(0.2f, baseSpawnInterval);
            this.minSpawnInterval = Mathf.Clamp(minSpawnInterval, 0.2f, this.baseSpawnInterval);
            this.initialWaveDelay = Mathf.Max(0f, initialWaveDelay);
            this.waveTransitionDelay = Mathf.Max(0f, waveTransitionDelay);
            this.bossEveryNWaves = Mathf.Max(0, bossEveryNWaves);
        }
    }

    public static class EndlessWaveGenerator
    {
        public static bool IsBossWave(EndlessWaveConfig config, int waveNumber)
        {
            return config.bossStats.HasValue
                && config.bossEveryNWaves > 0
                && waveNumber > 0
                && (waveNumber % config.bossEveryNWaves == 0);
        }

        public static WaveDefinition BuildWave(EndlessWaveConfig config, int waveNumber, out bool isBossWave)
        {
            int wave = Mathf.Max(1, waveNumber);
            isBossWave = IsBossWave(config, wave);
            float delay = wave == 1 ? config.initialWaveDelay : config.waveTransitionDelay;

            if (isBossWave)
            {
                int bossTier = (wave / config.bossEveryNWaves) - 1;
                float hpMult = 1f + (bossTier * 0.40f) + (bossTier * bossTier * 0.08f);
                float dmgMult = 1f + (bossTier * 0.22f);
                float rewardMult = 1f + (bossTier * 0.25f);
                EnemyStats scaledBoss = config.bossStats.Value.WithScale(hpMult, dmgMult, rewardMult);
                return new WaveDefinition(scaledBoss, count: 1, spawnInterval: 0.5f, delayBeforeWave: delay);
            }

            int step = wave - 1;
            float creepHpMult = 1f + (step * 0.20f) + (step * step * 0.015f);
            float creepDmgMult = 1f + (step * 0.14f);
            float creepRewardMult = 1f + (step * 0.12f);
            int count = Mathf.Clamp(config.baseCreepCount + (step / 2), 1, config.maxCreepCount);
            float spawnInterval = Mathf.Max(config.minSpawnInterval, config.baseSpawnInterval - (step * 0.08f));
            EnemyStats scaledCreep = config.baseCreep.WithScale(creepHpMult, creepDmgMult, creepRewardMult);
            return new WaveDefinition(scaledCreep, count, spawnInterval, delay);
        }
    }
}
