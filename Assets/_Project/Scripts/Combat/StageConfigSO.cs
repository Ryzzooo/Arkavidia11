using System;
using System.Collections.Generic;
using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.Combat
{
    [Serializable]
    public struct WaveConfigEntry
    {
        public EnemyConfigSO enemyConfig;
        [Min(1)] public int count;
        [Min(0.1f)] public float spawnInterval;
        [Min(0f)] public float delayBeforeWave;
    }

    public readonly struct WaveDefinition
    {
        public readonly EnemyStats enemyStats;
        public readonly int count;
        public readonly float spawnInterval;
        public readonly float delayBeforeWave;

        public WaveDefinition(EnemyStats enemyStats, int count, float spawnInterval, float delayBeforeWave)
        {
            this.enemyStats = enemyStats;
            this.count = Mathf.Max(1, count);
            this.spawnInterval = Mathf.Max(0.1f, spawnInterval);
            this.delayBeforeWave = Mathf.Max(0f, delayBeforeWave);
        }
    }

    public sealed class StageData
    {
        public StageId StageId { get; }
        public string StageName { get; }
        public IReadOnlyList<WaveDefinition> Waves { get; }
        public EnemyStats BossStats { get; }
        public int ClearGoldReward { get; }
        public int ClearExpReward { get; }

        public StageData(
            StageId stageId,
            string stageName,
            IReadOnlyList<WaveDefinition> waves,
            EnemyStats bossStats,
            int clearGoldReward,
            int clearExpReward)
        {
            StageId = stageId;
            StageName = string.IsNullOrWhiteSpace(stageName) ? stageId.ToString() : stageName;
            Waves = waves ?? Array.Empty<WaveDefinition>();
            BossStats = bossStats;
            ClearGoldReward = Mathf.Max(0, clearGoldReward);
            ClearExpReward = Mathf.Max(0, clearExpReward);
        }
    }

    [CreateAssetMenu(fileName = "StageConfig", menuName = "YokaiBlast/Combat/Stage Config")]
    public sealed class StageConfigSO : ScriptableObject
    {
        [SerializeField] private StageId stageId = StageId.Forest;
        [SerializeField] private string stageName = "Forest";
        [SerializeField] private WaveConfigEntry[] waves;
        [SerializeField] private EnemyConfigSO bossConfig;
        [SerializeField, Min(0)] private int clearGoldReward = 100;
        [SerializeField, Min(0)] private int clearExpReward = 80;

        public StageId StageId => stageId;
        public string StageName => string.IsNullOrWhiteSpace(stageName) ? name : stageName;

        public StageData ToStageData()
        {
            List<WaveDefinition> waveList = new List<WaveDefinition>();
            if (waves != null)
            {
                for (int i = 0; i < waves.Length; i++)
                {
                    if (waves[i].enemyConfig == null) continue;
                    waveList.Add(new WaveDefinition(
                        waves[i].enemyConfig.ToStats(),
                        waves[i].count,
                        waves[i].spawnInterval,
                        waves[i].delayBeforeWave));
                }
            }

            EnemyStats boss = bossConfig != null
                ? bossConfig.ToStats()
                : new EnemyStats("DefaultBoss", "Boss", true, AttackType.Ranged, "BossStrike", 180f, 18f, 1f, 5f, 2f, 60, 50);

            return new StageData(stageId, StageName, waveList, boss, clearGoldReward, clearExpReward);
        }
    }
}
