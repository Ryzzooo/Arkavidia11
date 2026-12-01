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
        public bool HasBoss { get; }
        public EnemyStats BossStats { get; }
        public float BossDelayBeforeSpawn { get; }
        public int ClearGoldReward { get; }
        public int ClearExpReward { get; }

        public StageData(
            StageId stageId,
            string stageName,
            IReadOnlyList<WaveDefinition> waves,
            EnemyStats? bossStats,
            int clearGoldReward,
            int clearExpReward,
            float bossDelayBeforeSpawn = 0f)
        {
            StageId = stageId;
            StageName = string.IsNullOrWhiteSpace(stageName) ? stageId.ToString() : stageName;
            Waves = waves ?? Array.Empty<WaveDefinition>();
            HasBoss = bossStats.HasValue;
            BossStats = bossStats ?? default;
            BossDelayBeforeSpawn = Mathf.Max(0f, bossDelayBeforeSpawn);
            ClearGoldReward = Mathf.Max(0, clearGoldReward);
            ClearExpReward = Mathf.Max(0, clearExpReward);
        }
    }

    [CreateAssetMenu(fileName = "StageConfig", menuName = "YokaiBlast/Combat/Stage Config")]
    public sealed class StageConfigSO : ScriptableObject
    {
        [SerializeField] private StageId stageId = StageId.Chapter1;
        [SerializeField] private string stageName = "Chapter 1: Forest Outskirts";
        [SerializeField] private WaveConfigEntry[] waves;
        [SerializeField] private EnemyConfigSO bossConfig;
        [SerializeField, Min(0f)] private float bossDelayBeforeSpawn = 3f;
        [SerializeField, Min(0)] private int clearGoldReward = 35;
        [SerializeField, Min(0)] private int clearExpReward = 24;

        public StageId StageId => stageId;
        public string StageName => string.IsNullOrWhiteSpace(stageName) ? name : stageName;
        public bool HasBoss => bossConfig != null;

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

            EnemyStats? boss = bossConfig != null ? (EnemyStats?)bossConfig.ToStats() : null;
            return new StageData(stageId, StageName, waveList, boss, clearGoldReward, clearExpReward, bossDelayBeforeSpawn);
        }
    }
}
