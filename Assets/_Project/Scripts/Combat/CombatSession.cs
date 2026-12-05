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
        private readonly List<PendingAttack> pendingAttacks = new List<PendingAttack>();
        private readonly List<PendingSkill> pendingSkills = new List<PendingSkill>();

        public float BasicAttackDelay { get; set; }
        public float SoulReversalAutoDelay { get; set; } = 10f;

        private CombatState state = CombatState.Active;
        private int nextEnemyRuntimeId = 1;
        private int currentWaveIndex;
        private int spawnedInCurrentWave;
        private float waveTimer;
        private bool waveDelayPassed;
        private bool inWaveTransition;
        private float waveTransitionTimer;
        private float waveTransitionDuration;
        private float ultiReadyTimer;
        private bool isNextTransitionBoss;
        private bool bossSpawned;
        private EnemyUnit activeBoss;
        private AlliedShadow activeShadow;
        private WaveDefinition activeEndlessWave;
        private bool activeEndlessWaveReady;
        private bool activeEndlessIsBoss;

        public StageData Stage => stage;
        public bool IsEndless => stage.IsEndless;
        public TanukiCombatant Tanuki => tanuki;
        public IReadOnlyList<EnemyUnit> ActiveEnemies => activeEnemies;
        public EnemyUnit ActiveBoss => activeBoss;
        public AlliedShadow ActiveShadow => activeShadow;
        public CombatState State => state;
        public int CurrentWaveIndex => currentWaveIndex;
        public int TotalWaves => stage.IsEndless ? 0 : stage.Waves.Count;
        public bool HasLivingEnemy => FindFrontEnemy() != null;
        public int DisplayWaveNumber => stage.IsEndless
            ? currentWaveIndex + 1
            : (stage.Waves.Count > 0 ? Mathf.Min(currentWaveIndex + 1, stage.Waves.Count) : 0);
        public bool IsInWaveTransition => inWaveTransition;
        public bool IsNextTransitionBoss => isNextTransitionBoss;
        public float WaveTransitionDuration => waveTransitionDuration;
        public float WaveTransitionRemaining => inWaveTransition ? Mathf.Max(0f, waveTransitionDuration - waveTransitionTimer) : 0f;
        public float WaveTransitionProgress => inWaveTransition && waveTransitionDuration > 0f
            ? Mathf.Clamp01(waveTransitionTimer / waveTransitionDuration)
            : 0f;
        public float SoulReversalAutoRemaining =>
        SoulReversalAutoDelay > 0f && tanuki.IsUltiReady && activeShadow == null
            ? Mathf.Max(0f, SoulReversalAutoDelay - ultiReadyTimer)
            : 0f;
        public bool IsBossSpawned => bossSpawned;
        public bool DefeatedByNoMoves { get; private set; }

        public event Action<EnemyUnit> OnEnemySpawned;
        public event Action<EnemyUnit> OnBossSpawned;
        public event Action<EnemyUnit, float, string> OnEnemyAttacked;
        public event Action<EnemyUnit, int, int> OnEnemyKilled;
        public event Action<int> OnBasicAttackStarted;
        public event Action<EnemyUnit, float, int> OnBasicAttackExecuted;
        public event Action<SkillTriggerInfo> OnSkillTriggered;
        public event Action<SkillType> OnSkillStarted;
        public event Action<AlliedShadow> OnSoulReversalActivated;
        public event Action<AlliedShadow, EnemyUnit, float> OnShadowAttacked;
        public event Action<AlliedShadow> OnSoulReversalEnded;
        public event Action<int, bool, float> OnWaveTransitionStarted;
        public event Action OnWaveTransitionEnded;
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

        private struct PendingAttack
        {
            public float timer;
            public float damage;
            public int lines;
        }

        private struct PendingSkill
        {
            public float timer;
            public SkillType type;
        }

        public void Tick(float deltaTime)
        {
            if (state != CombatState.Active || deltaTime <= 0f) return;

            tanuki.Tick(deltaTime);
            TickPendingAttacks(deltaTime);
            TickAutoSoulReversal(deltaTime);
            TickPendingSkills(deltaTime);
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

        private const float UltiChargePerClearedLine = 6f;

        public void HandleLineClear(int clearedLineCount, int clearedCellCount, int triggeredShardCount)
        {
            if (state != CombatState.Active) return;

            if (clearedLineCount > 0)
            {
                tanuki.AddUltiEnergy(clearedLineCount * UltiChargePerClearedLine);
            }

            if (clearedLineCount > 0 && FindFrontEnemy() != null)
            {
                float damage = tanuki.AttackPower * clearedLineCount;
                OnBasicAttackStarted?.Invoke(clearedLineCount);

                if (BasicAttackDelay <= 0f)
                {
                    ResolveBasicAttack(damage, clearedLineCount);
                }
                else
                {
                    pendingAttacks.Add(new PendingAttack
                    {
                        timer = BasicAttackDelay,
                        damage = damage,
                        lines = clearedLineCount
                    });
                }
            }

            for (int i = 0; i < triggeredShardCount; i++)
            {
                if (state != CombatState.Active) break;
                SkillType chosenSkill = MysterySkillPool[random.Next(0, MysterySkillPool.Length)];

                OnSkillStarted?.Invoke(chosenSkill);

                if (BasicAttackDelay <= 0f)
                    ExecuteSkill(chosenSkill);
                else
                    pendingSkills.Add(new PendingSkill { timer = BasicAttackDelay, type = chosenSkill });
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

        public void ForceDefeat()
        {
            if (state != CombatState.Active) return;

            DefeatedByNoMoves = true;
            state = CombatState.Defeat;
            OnCombatEnded?.Invoke(false, 0, 0);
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
                skillSettings.soulReversalAttackInterval,
                sourceEnemy.Stats.animationSet,
                sourceEnemy.Stats);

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
            if (inWaveTransition)
            {
                waveTransitionTimer += deltaTime;
                if (waveTransitionTimer < waveTransitionDuration) return;

                CompleteWaveTransition();
                return;
            }

            AdvanceClearedWaveIfNeeded();
            if (inWaveTransition) return;

            if (stage.IsEndless)
            {
                WaveDefinition endlessWave = GetCurrentEndlessWave();
                if (spawnedInCurrentWave >= endlessWave.count) return;

                waveTimer += deltaTime;

                if (!waveDelayPassed)
                {
                    if (waveTimer < endlessWave.delayBeforeWave) return;
                    waveTimer -= endlessWave.delayBeforeWave;
                    waveDelayPassed = true;
                    SpawnCurrentEndlessUnit(endlessWave);
                    spawnedInCurrentWave++;
                }

                while (spawnedInCurrentWave < endlessWave.count && waveTimer >= endlessWave.spawnInterval)
                {
                    waveTimer -= endlessWave.spawnInterval;
                    SpawnCurrentEndlessUnit(endlessWave);
                    spawnedInCurrentWave++;
                }

                return;
            }

            if (currentWaveIndex < stage.Waves.Count)
            {
                WaveDefinition wave = stage.Waves[currentWaveIndex];
                // Wait until the entire active wave is eliminated before advancing to the next wave.
                if (spawnedInCurrentWave >= wave.count) return;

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

                return;
            }

            if (stage.HasBoss && !bossSpawned && activeEnemies.Count == 0)
            {
                bossSpawned = true;
                activeBoss = SpawnEnemy(stage.BossStats);
                OnBossSpawned?.Invoke(activeBoss);
            }
        }

        private void AdvanceClearedWaveIfNeeded()
        {
            if (state != CombatState.Active || !tanuki.IsAlive || inWaveTransition) return;

            if (stage.IsEndless)
            {
                WaveDefinition endlessWave = GetCurrentEndlessWave();
                if (spawnedInCurrentWave < endlessWave.count || activeEnemies.Count > 0) return;

                if (activeEndlessIsBoss)
                {
                    bossSpawned = false;
                    activeBoss = null;
                }

                currentWaveIndex++;
                spawnedInCurrentWave = 0;
                waveDelayPassed = false;
                waveTimer = 0f;
                activeEndlessWaveReady = false;

                WaveDefinition nextWave = GetCurrentEndlessWave();
                if (nextWave.delayBeforeWave > 0f)
                {
                    StartWaveTransition(nextWave.delayBeforeWave, isBossNext: activeEndlessIsBoss);
                }

                return;
            }

            if (currentWaveIndex >= stage.Waves.Count) return;

            WaveDefinition wave = stage.Waves[currentWaveIndex];
            if (spawnedInCurrentWave < wave.count || activeEnemies.Count > 0) return;

            currentWaveIndex++;
            spawnedInCurrentWave = 0;
            waveDelayPassed = false;
            waveTimer = 0f;

            if (currentWaveIndex < stage.Waves.Count)
            {
                float nextDelay = stage.Waves[currentWaveIndex].delayBeforeWave;
                if (nextDelay > 0f)
                {
                    StartWaveTransition(nextDelay, isBossNext: false);
                }
            }
            else if (stage.HasBoss && !bossSpawned && stage.BossDelayBeforeSpawn > 0f)
            {
                StartWaveTransition(stage.BossDelayBeforeSpawn, isBossNext: true);
            }
        }

        private void StartWaveTransition(float duration, bool isBossNext)
        {
            inWaveTransition = true;
            waveTransitionTimer = 0f;
            waveTransitionDuration = duration;
            isNextTransitionBoss = isBossNext;
            OnWaveTransitionStarted?.Invoke(DisplayWaveNumber, isBossNext, duration);
        }

        private void CompleteWaveTransition()
        {
            inWaveTransition = false;
            waveTransitionTimer = 0f;
            waveTransitionDuration = 0f;
            bool spawnBossNow = isNextTransitionBoss;
            isNextTransitionBoss = false;
            OnWaveTransitionEnded?.Invoke();

            if (stage.IsEndless)
            {
                WaveDefinition nextEndless = GetCurrentEndlessWave();
                waveDelayPassed = true;
                waveTimer = 0f;
                SpawnCurrentEndlessUnit(nextEndless);
                spawnedInCurrentWave = 1;
                return;
            }

            if (!spawnBossNow && currentWaveIndex < stage.Waves.Count)
            {
                WaveDefinition nextWave = stage.Waves[currentWaveIndex];
                waveDelayPassed = true;
                waveTimer = 0f;
                SpawnEnemy(nextWave.enemyStats);
                spawnedInCurrentWave = 1;
            }
            else if (spawnBossNow && stage.HasBoss && !bossSpawned && activeEnemies.Count == 0)
            {
                bossSpawned = true;
                activeBoss = SpawnEnemy(stage.BossStats);
                OnBossSpawned?.Invoke(activeBoss);
            }
        }

        private WaveDefinition GetCurrentEndlessWave()
        {
            if (!activeEndlessWaveReady)
            {
                activeEndlessWave = EndlessWaveGenerator.BuildWave(stage.EndlessConfig, currentWaveIndex + 1, out activeEndlessIsBoss);
                activeEndlessWaveReady = true;
            }

            return activeEndlessWave;
        }

        private void SpawnCurrentEndlessUnit(WaveDefinition wave)
        {
            EnemyUnit spawned = SpawnEnemy(wave.enemyStats);
            if (activeEndlessIsBoss)
            {
                bossSpawned = true;
                activeBoss = spawned;
                OnBossSpawned?.Invoke(activeBoss);
            }
        }

        private EnemyUnit SpawnEnemy(EnemyStats stats)
        {
            EnemyUnit enemy = new EnemyUnit(nextEnemyRuntimeId++, stats, enemySpawnX);
            enemy.OnAttacked += HandleEnemyAttacked;
            activeEnemies.Add(enemy);
            OnEnemySpawned?.Invoke(enemy);
            return enemy;
        }

        private void HandleEnemyAttacked(EnemyUnit enemy, float damage, string attackTag)
        {
            OnEnemyAttacked?.Invoke(enemy, damage, attackTag);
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
            bool anyRemoved = false;
            for (int i = activeEnemies.Count - 1; i >= 0; i--)
            {
                EnemyUnit enemy = activeEnemies[i];
                if (enemy.IsAlive) continue;

                enemy.OnAttacked -= HandleEnemyAttacked;
                activeEnemies.RemoveAt(i);
                anyRemoved = true;
                OnEnemyKilled?.Invoke(enemy, enemy.Stats.goldReward, enemy.Stats.expReward);
            }

            if (anyRemoved)
            {
                AdvanceClearedWaveIfNeeded();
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

            if (stage.IsEndless) return;

            bool allWavesDone = currentWaveIndex >= stage.Waves.Count;
            bool bossDone = !stage.HasBoss || (bossSpawned && (activeBoss == null || !activeBoss.IsAlive));
            if (allWavesDone && activeEnemies.Count == 0 && bossDone)
            {
                state = CombatState.Victory;
                OnCombatEnded?.Invoke(true, stage.ClearGoldReward, stage.ClearExpReward);
            }
        }

        private void TickPendingAttacks(float deltaTime)
        {
            for (int i = pendingAttacks.Count - 1; i >= 0; i--)
            {
                PendingAttack attack = pendingAttacks[i];
                attack.timer -= deltaTime;

                if (attack.timer > 0f)
                {
                    pendingAttacks[i] = attack;
                    continue;
                }

                pendingAttacks.RemoveAt(i);
                ResolveBasicAttack(attack.damage, attack.lines);
            }
        }

        private void TickPendingSkills(float deltaTime)
        {
            for (int i = pendingSkills.Count - 1; i >= 0; i--)
            {
                PendingSkill skill = pendingSkills[i];
                skill.timer -= deltaTime;

                if (skill.timer > 0f)
                {
                    pendingSkills[i] = skill;
                    continue;
                }

                pendingSkills.RemoveAt(i);
                ExecuteSkill(skill.type);
            }
        }

        private void ResolveBasicAttack(float damage, int lines)
        {
            EnemyUnit target = FindFrontEnemy();
            if (target == null) return;

            target.TakeDamage(damage);
            OnBasicAttackExecuted?.Invoke(target, damage, lines);
            CleanupDeadEnemies();
        }

        private void TickAutoSoulReversal(float deltaTime)
        {
            if (SoulReversalAutoDelay <= 0f || !tanuki.IsUltiReady || activeShadow != null)
            {
                ultiReadyTimer = 0f;
                return;
            }

            ultiReadyTimer = Mathf.Min(ultiReadyTimer + deltaTime, SoulReversalAutoDelay);
            if (ultiReadyTimer < SoulReversalAutoDelay) return;

            // Gagal (misal belum ada musuh untuk disalin) tidak mereset timer,
            // jadi ulti langsung aktif begitu musuh pertama muncul.
            if (TryActivateSoulReversal()) ultiReadyTimer = 0f;
        }
    }
}
