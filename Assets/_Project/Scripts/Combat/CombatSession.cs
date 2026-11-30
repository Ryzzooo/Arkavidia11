using System;
using System.Collections.Generic;
using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.Combat
{
    public enum CombatState
    {
        Active,
        Victory,
        Defeat
    }

    public readonly struct SkillTriggerInfo
    {
        public readonly SkillType skillType;
        public readonly EnemyUnit primaryTarget;
        public readonly float amount;
        public readonly int affectedCount;

        public SkillTriggerInfo(SkillType skillType, EnemyUnit primaryTarget, float amount, int affectedCount)
        {
            this.skillType = skillType;
            this.primaryTarget = primaryTarget;
            this.amount = amount;
            this.affectedCount = affectedCount;
        }
    }

    public sealed class CombatSession
    {
        private static readonly SkillType[] MysterySkillPool =
        {
            SkillType.FireClaw,
            SkillType.GooeyBoom,
            SkillType.Heal
        };

        private readonly StageData stage;
        private readonly TanukiCombatant tanuki;
        private readonly SkillSettings skillSettings;
        private readonly SkillLevels skillLevels;
        private readonly float tanukiX;
        private readonly float enemySpawnX;
        private readonly System.Random random;
        private readonly List<EnemyUnit> activeEnemies = new List<EnemyUnit>();

        private CombatState state = CombatState.Active;
        private int nextEnemyRuntimeId = 1;
        private int currentWaveIndex;
        private int spawnedInCurrentWave;
        private float waveTimer;
        private bool waveDelayPassed;
        private bool bossSpawned;
        private EnemyUnit activeBoss;
        private AlliedShadow activeShadow;

        public StageData Stage => stage;
        public TanukiCombatant Tanuki => tanuki;
        public IReadOnlyList<EnemyUnit> ActiveEnemies => activeEnemies;
        public EnemyUnit ActiveBoss => activeBoss;
        public AlliedShadow ActiveShadow => activeShadow;
        public CombatState State => state;
        public int CurrentWaveIndex => currentWaveIndex;
        public int TotalWaves => stage.Waves.Count;
        public int DisplayWaveNumber => stage.Waves.Count > 0 ? Mathf.Min(currentWaveIndex + 1, stage.Waves.Count) : 0;
        public bool IsBossSpawned => bossSpawned;

        public event Action<EnemyUnit> OnEnemySpawned;
        public event Action<EnemyUnit> OnBossSpawned;
        public event Action<EnemyUnit, int, int> OnEnemyKilled;
        public event Action<EnemyUnit, float, int> OnBasicAttackExecuted;
        public event Action<SkillTriggerInfo> OnSkillTriggered;
        public event Action<AlliedShadow> OnSoulReversalActivated;
        public event Action<AlliedShadow, EnemyUnit, float> OnShadowAttacked;
        public event Action<AlliedShadow> OnSoulReversalEnded;
        public event Action<bool, int, int> OnCombatEnded;

        public CombatSession(
            StageData stage,
            TanukiCombatant tanuki,
            SkillSettings skillSettings,
            SkillLevels skillLevels,
            float tanukiX = 0f,
            float enemySpawnX = 10f,
            System.Random random = null)
        {
            this.stage = stage ?? throw new ArgumentNullException(nameof(stage));
            this.tanuki = tanuki ?? throw new ArgumentNullException(nameof(tanuki));
            this.skillSettings = skillSettings;
            this.skillLevels = skillLevels;
            this.tanukiX = tanukiX;
            this.enemySpawnX = enemySpawnX;
            this.random = random ?? new System.Random();
        }

        public void Tick(float deltaTime)
        {
            if (state != CombatState.Active || deltaTime <= 0f) return;

            tanuki.Tick(deltaTime);
            TickWaveSpawner(deltaTime);

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                activeEnemies[i].Tick(deltaTime, tanukiX, tanuki);
            }

            CleanupDeadEnemies();

            if (activeShadow != null)
            {
                EnemyUnit shadowTarget = FindFrontEnemy();
                activeShadow.Tick(deltaTime, shadowTarget);
                CleanupDeadEnemies();

                if (activeShadow != null && !activeShadow.IsActive)
                {
                    activeShadow = null;
                }
            }

            EvaluateCombatOutcome();
        }

        public void HandleLineClear(int clearedLineCount, int clearedCellCount, int triggeredShardCount)
        {
            if (state != CombatState.Active) return;

            if (clearedCellCount > 0)
            {
                tanuki.AddUltiEnergy(clearedCellCount);
            }

            if (clearedLineCount > 0)
            {
                EnemyUnit target = FindFrontEnemy();
                if (target != null)
                {
                    float damage = tanuki.AttackPower * clearedLineCount;
                    target.TakeDamage(damage);
                    OnBasicAttackExecuted?.Invoke(target, damage, clearedLineCount);
                    CleanupDeadEnemies();
                }
            }

            for (int i = 0; i < triggeredShardCount; i++)
            {
                if (state != CombatState.Active) break;
                SkillType chosenSkill = MysterySkillPool[random.Next(0, MysterySkillPool.Length)];
                ExecuteSkill(chosenSkill);
            }

            EvaluateCombatOutcome();
        }

        public void ExecuteSkill(SkillType skillType)
        {
            if (state != CombatState.Active) return;

            switch (skillType)
            {
                case SkillType.FireClaw:
                    ExecuteFireClaw();
                    break;
                case SkillType.GooeyBoom:
                    ExecuteGooeyBoom();
                    break;
                case SkillType.Heal:
                    ExecuteHeal();
                    break;
            }

            CleanupDeadEnemies();
            EvaluateCombatOutcome();
        }

        public bool TryActivateSoulReversal()
        {
            if (state != CombatState.Active || !tanuki.IsUltiReady || activeShadow != null)
            {
                return false;
            }

            EnemyUnit sourceEnemy = FindEnemyToCopy();
            if (sourceEnemy == null || !tanuki.TryConsumeUlti())
            {
                return false;
            }

            float baseDamage = Mathf.Max(sourceEnemy.Stats.attackDamage, tanuki.AttackPower);
            float boostedDamage = baseDamage * skillSettings.GetSoulReversalMultiplier(skillLevels.soulReversalLevel);

            AlliedShadow shadow = new AlliedShadow(
                sourceEnemy.Stats.enemyId,
                sourceEnemy.Stats.displayName,
                boostedDamage,
                skillSettings.soulReversalAttackCount,
                skillSettings.soulReversalAttackInterval);

            shadow.OnAttackExecuted += (s, target, damage) => OnShadowAttacked?.Invoke(s, target, damage);
            shadow.OnExpired += s => OnSoulReversalEnded?.Invoke(s);

            activeShadow = shadow;
            OnSoulReversalActivated?.Invoke(activeShadow);
            return true;
        }

        public EnemyUnit FindFrontEnemy()
        {
            EnemyUnit closest = null;
            float bestX = float.MaxValue;

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyUnit enemy = activeEnemies[i];
                if (!enemy.IsAlive) continue;

                if (enemy.PositionX < bestX)
                {
                    bestX = enemy.PositionX;
                    closest = enemy;
                }
            }

            return closest;
        }

        private void ExecuteFireClaw()
        {
            EnemyUnit target = FindFrontEnemy();
            if (target == null) return;

            float damage = tanuki.AttackPower * skillSettings.GetFireClawMultiplier(skillLevels.fireClawLevel);
            target.TakeDamage(damage);

            if (target.IsAlive)
            {
                target.StatusEffects.ApplyBurn(
                    skillSettings.burnDamagePerTick,
                    skillSettings.burnTickInterval,
                    skillSettings.burnDuration);
            }

            OnSkillTriggered?.Invoke(new SkillTriggerInfo(SkillType.FireClaw, target, damage, 1));
        }

        private void ExecuteGooeyBoom()
        {
            EnemyUnit centerTarget = FindFrontEnemy();
            if (centerTarget == null) return;

            float centerX = centerTarget.PositionX;
            float damage = tanuki.AttackPower * skillSettings.GetGooeyBoomMultiplier(skillLevels.gooeyBoomLevel);
            int affected = 0;

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyUnit enemy = activeEnemies[i];
                if (!enemy.IsAlive) continue;
                if (Mathf.Abs(enemy.PositionX - centerX) > skillSettings.gooeyBoomAoeRadius) continue;

                enemy.TakeDamage(damage);
                if (enemy.IsAlive)
                {
                    enemy.StatusEffects.ApplySlow(skillSettings.slowPercent, skillSettings.slowDuration);
                }

                affected++;
            }

            OnSkillTriggered?.Invoke(new SkillTriggerInfo(SkillType.GooeyBoom, centerTarget, damage, affected));
        }

        private void ExecuteHeal()
        {
            float healAmount = skillSettings.GetHealAmount(skillLevels.healLevel);
            float actualHealed = tanuki.Heal(healAmount);
            OnSkillTriggered?.Invoke(new SkillTriggerInfo(SkillType.Heal, null, actualHealed, 1));
        }

        private void TickWaveSpawner(float deltaTime)
        {
            if (currentWaveIndex < stage.Waves.Count)
            {
                WaveDefinition wave = stage.Waves[currentWaveIndex];
                waveTimer += deltaTime;

                if (!waveDelayPassed)
                {
                    if (waveTimer < wave.delayBeforeWave) return;
                    waveTimer -= wave.delayBeforeWave;
                    waveDelayPassed = true;
                    SpawnEnemy(wave.enemyStats);
                    spawnedInCurrentWave++;
                }

                while (spawnedInCurrentWave < wave.count && waveTimer >= wave.spawnInterval)
                {
                    waveTimer -= wave.spawnInterval;
                    SpawnEnemy(wave.enemyStats);
                    spawnedInCurrentWave++;
                }

                if (spawnedInCurrentWave >= wave.count)
                {
                    currentWaveIndex++;
                    spawnedInCurrentWave = 0;
                    waveDelayPassed = false;
                    waveTimer = 0f;
                }

                return;
            }

            if (stage.HasBoss && !bossSpawned && activeEnemies.Count == 0)
            {
                bossSpawned = true;
                activeBoss = SpawnEnemy(stage.BossStats);
                OnBossSpawned?.Invoke(activeBoss);
            }
        }

        private EnemyUnit SpawnEnemy(EnemyStats stats)
        {
            EnemyUnit enemy = new EnemyUnit(nextEnemyRuntimeId++, stats, enemySpawnX);
            activeEnemies.Add(enemy);
            OnEnemySpawned?.Invoke(enemy);
            return enemy;
        }

        private EnemyUnit FindEnemyToCopy()
        {
            if (activeBoss != null && activeBoss.IsAlive) return activeBoss;

            EnemyUnit strongest = null;
            float highestAttack = -1f;

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyUnit enemy = activeEnemies[i];
                if (!enemy.IsAlive) continue;

                if (enemy.Stats.attackDamage > highestAttack)
                {
                    highestAttack = enemy.Stats.attackDamage;
                    strongest = enemy;
                }
            }

            return strongest;
        }

        private void CleanupDeadEnemies()
        {
            for (int i = activeEnemies.Count - 1; i >= 0; i--)
            {
                EnemyUnit enemy = activeEnemies[i];
                if (enemy.IsAlive) continue;

                activeEnemies.RemoveAt(i);
                OnEnemyKilled?.Invoke(enemy, enemy.Stats.goldReward, enemy.Stats.expReward);
            }
        }

        private void EvaluateCombatOutcome()
        {
            if (state != CombatState.Active) return;

            if (!tanuki.IsAlive)
            {
                state = CombatState.Defeat;
                OnCombatEnded?.Invoke(false, 0, 0);
                return;
            }

            bool allWavesDone = currentWaveIndex >= stage.Waves.Count;
            bool bossDone = !stage.HasBoss || (bossSpawned && (activeBoss == null || !activeBoss.IsAlive));
            if (allWavesDone && activeEnemies.Count == 0 && bossDone)
            {
                state = CombatState.Victory;
                OnCombatEnded?.Invoke(true, stage.ClearGoldReward, stage.ClearExpReward);
            }
        }
    }
}
