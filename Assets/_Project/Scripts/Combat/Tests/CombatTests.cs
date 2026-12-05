using System.Collections.Generic;
using NUnit.Framework;
using YokaiBlast.Core;

namespace YokaiBlast.Combat.Tests
{
    public sealed class CombatTests
    {
        private static EnemyStats CreateKodama(float hp = 40f, float atk = 8f, float speed = 2f)
        {
            return new EnemyStats("Kodama", "Kodama", false, AttackType.Melee, "Headbutt", hp, atk, speed, 1f, 1.5f, 10, 8);
        }

        private static EnemyStats CreateTengu(float hp = 120f, float atk = 15f)
        {
            return new EnemyStats("Tengu", "Tengu", true, AttackType.Ranged, "WindSlash", hp, atk, 1.2f, 5f, 2f, 50, 40);
        }

        private static StageData CreateSingleWaveForestStage(int creepCount = 2, float creepHp = 40f, float bossHp = 100f)
        {
            List<WaveDefinition> waves = new List<WaveDefinition>
            {
                new WaveDefinition(CreateKodama(creepHp), creepCount, 0.5f, 0f)
            };

            return new StageData(StageId.Chapter3, "Chapter 3: Tengu Shrine", waves, CreateTengu(bossHp), 100, 80);
        }

        [Test]
        public void LineClear_DamagesFrontEnemyAndChargesUltiGauge()
        {
            TanukiCombatant tanuki = new TanukiCombatant(100f, 15f, 20f);
            CombatSession session = new CombatSession(
                CreateSingleWaveForestStage(creepCount: 2, creepHp: 60f),
                tanuki,
                SkillSettings.Default,
                SkillLevels.Default,
                random: new System.Random(1));

            session.Tick(0.1f); // spawns creep 1 at x=10
            session.Tick(0.6f); // creep 1 advances, creep 2 spawns at x=10

            EnemyUnit frontEnemy = session.FindFrontEnemy();
            Assert.IsNotNull(frontEnemy);

            session.HandleLineClear(clearedLineCount: 2, clearedCellCount: 14, triggeredShardCount: 0);

            Assert.AreEqual(30f, frontEnemy.CurrentHp, 0.01f);
            Assert.AreEqual(12f, tanuki.UltiEnergy, 0.01f);
            Assert.IsFalse(tanuki.IsUltiReady);
        }

        [Test]
        public void FireClaw_DealsBoostedDamageAndAppliesBurnDot()
        {
            TanukiCombatant tanuki = new TanukiCombatant(100f, 10f, 20f);
            SkillSettings settings = SkillSettings.Default;
            CombatSession session = new CombatSession(
                CreateSingleWaveForestStage(creepCount: 1, creepHp: 100f),
                tanuki,
                settings,
                SkillLevels.Default);

            session.Tick(0.1f);
            EnemyUnit enemy = session.FindFrontEnemy();

            session.ExecuteSkill(SkillType.FireClaw);
            float hpAfterHit = enemy.CurrentHp;
            Assert.AreEqual(100f - (10f * settings.fireClawDamageMultiplier), hpAfterHit, 0.01f);
            Assert.IsTrue(enemy.StatusEffects.HasEffect(StatusEffectType.Burn));

            // Advance 2.1s -> should apply 2 burn ticks (tickInterval = 1.0s).
            session.Tick(1.05f);
            session.Tick(1.05f);
            Assert.AreEqual(hpAfterHit - (settings.burnDamagePerTick * 2f), enemy.CurrentHp, 0.01f);
        }

        [Test]
        public void GooeyBoom_HitsAoeClusterAndAppliesSlow()
        {
            TanukiCombatant tanuki = new TanukiCombatant(100f, 10f, 20f);
            SkillSettings settings = SkillSettings.Default;
            CombatSession session = new CombatSession(
                CreateSingleWaveForestStage(creepCount: 2, creepHp: 100f),
                tanuki,
                settings,
                SkillLevels.Default);

            session.Tick(0.1f);
            session.Tick(0.5f); // 2nd enemy spawns ~1 unit behind 1st (within 2.5 AoE radius)
            Assert.AreEqual(2, session.ActiveEnemies.Count);

            float frontPosBefore = session.ActiveEnemies[0].PositionX;
            session.ExecuteSkill(SkillType.GooeyBoom);

            for (int i = 0; i < session.ActiveEnemies.Count; i++)
            {
                Assert.Less(session.ActiveEnemies[i].CurrentHp, 100f);
                Assert.IsTrue(session.ActiveEnemies[i].StatusEffects.HasEffect(StatusEffectType.Slow));
            }

            // Verify slowed enemy moves slower than base speed (2.0 * (1 - 0.45) = 1.1 units/s).
            session.Tick(1.0f);
            float distanceMoved = frontPosBefore - session.ActiveEnemies[0].PositionX;
            Assert.AreEqual(2f * (1f - settings.slowPercent), distanceMoved, 0.05f);
        }

        [Test]
        public void Heal_RestoresTanukiHpClampedToMaxHp()
        {
            TanukiCombatant tanuki = new TanukiCombatant(100f, 10f, 20f);
            CombatSession session = new CombatSession(
                CreateSingleWaveForestStage(creepCount: 1),
                tanuki,
                SkillSettings.Default,
                SkillLevels.Default);

            tanuki.TakeDamage(15f);
            Assert.AreEqual(85f, tanuki.CurrentHp, 0.01f);

            session.ExecuteSkill(SkillType.Heal);
            Assert.AreEqual(100f, tanuki.CurrentHp, 0.01f);
        }

        [Test]
        public void SoulReversal_CopiesEnemyAndStrikesExactlyThreeTimes()
        {
            TanukiCombatant tanuki = new TanukiCombatant(100f, 20f, 10f);
            SkillSettings settings = SkillSettings.Default;
            CombatSession session = new CombatSession(
                CreateSingleWaveForestStage(creepCount: 1, creepHp: 300f),
                tanuki,
                settings,
                SkillLevels.Default);

            session.Tick(0.1f);
            EnemyUnit enemy = session.FindFrontEnemy();

            // Cannot activate before Ulti Gauge is full.
            Assert.IsFalse(session.TryActivateSoulReversal());

            tanuki.AddUltiEnergy(10f);
            Assert.IsTrue(tanuki.IsUltiReady);

            int shadowAttacks = 0;
            bool shadowExpired = false;
            session.OnShadowAttacked += (_, __, ___) => shadowAttacks++;
            session.OnSoulReversalEnded += _ => shadowExpired = true;

            Assert.IsTrue(session.TryActivateSoulReversal());
            Assert.AreEqual(0f, tanuki.UltiEnergy, 0.01f);
            Assert.IsNotNull(session.ActiveShadow);
            Assert.AreEqual("Kodama", session.ActiveShadow.CopiedEnemyId);
            Assert.IsTrue(session.ActiveShadow.HasCopiedStats);
            Assert.AreEqual("Headbutt", session.ActiveShadow.CopiedStats.attackTag);
            Assert.AreEqual(AttackType.Melee, session.ActiveShadow.CopiedStats.attackType);

            // First tick triggers immediate 1st strike, then 2 more strikes at interval 0.4s.
            session.Tick(0.05f);
            session.Tick(0.41f);
            session.Tick(0.41f);
            session.Tick(0.41f);

            Assert.AreEqual(3, shadowAttacks);
            Assert.IsTrue(shadowExpired);
            Assert.IsNull(session.ActiveShadow);

            float expectedDamagePerHit = 20f * settings.soulReversalDamageMultiplier;
            Assert.AreEqual(300f - (expectedDamagePerHit * 3f), enemy.CurrentHp, 0.01f);
        }

        [Test]
        public void WaveAndBossProgression_GrantsRewardsAndResolvesVictory()
        {
            TanukiCombatant tanuki = new TanukiCombatant(100f, 50f, 50f);
            CombatSession session = new CombatSession(
                CreateSingleWaveForestStage(creepCount: 1, creepHp: 40f, bossHp: 100f),
                tanuki,
                SkillSettings.Default,
                SkillLevels.Default);

            bool bossSpawned = false;
            int totalGold = 0;
            int totalExp = 0;
            bool? victory = null;

            session.OnBossSpawned += _ => bossSpawned = true;
            session.OnEnemyKilled += (_, gold, exp) =>
            {
                totalGold += gold;
                totalExp += exp;
            };
            session.OnCombatEnded += (isVictory, clearGold, clearExp) =>
            {
                victory = isVictory;
                totalGold += clearGold;
                totalExp += clearExp;
            };

            // Spawn and kill the single Kodama creep.
            session.Tick(0.1f);
            session.HandleLineClear(1, 8, 0);
            Assert.AreEqual(0, session.ActiveEnemies.Count);

            // Next tick spawns Tengu boss.
            session.Tick(0.1f);
            Assert.IsTrue(bossSpawned);
            Assert.IsNotNull(session.ActiveBoss);
            Assert.AreEqual("Tengu", session.ActiveBoss.Stats.enemyId);

            // Kill Tengu (100 HP) with a 2-line clear (50 * 2 = 100 dmg).
            session.HandleLineClear(2, 16, 0);

            Assert.AreEqual(CombatState.Victory, session.State);
            Assert.AreEqual(true, victory);
            Assert.AreEqual(10 + 50 + 100, totalGold);
            Assert.AreEqual(8 + 40 + 80, totalExp);
        }

        [Test]
        public void NonBossChapter_ResolvesVictoryAfterFinalWaveWithoutBoss()
        {
            List<WaveDefinition> waves = new List<WaveDefinition>
            {
                new WaveDefinition(CreateKodama(30f), 1, 0.5f, 0f),
                new WaveDefinition(CreateKodama(30f), 1, 0.5f, 0f)
            };

            StageData chap1 = new StageData(StageId.Chapter1, "Chapter 1", waves, bossStats: null, 35, 24);
            TanukiCombatant tanuki = new TanukiCombatant(100f, 30f, 24f);
            CombatSession session = new CombatSession(chap1, tanuki, SkillSettings.Default, SkillLevels.Default);

            bool bossSpawned = false;
            session.OnBossSpawned += _ => bossSpawned = true;

            session.Tick(0.1f); // Wave 1 creep
            session.HandleLineClear(1, 8, 0);
            Assert.AreEqual(CombatState.Active, session.State);

            session.Tick(0.1f); // Wave 2 creep
            session.HandleLineClear(1, 8, 0);

            Assert.IsFalse(bossSpawned);
            Assert.AreEqual(CombatState.Victory, session.State);
        }

        [Test]
        public void NextWave_WaitsUntilCurrentWaveClearedAndPausesThreeSecondsBeforeSpawning()
        {
            List<WaveDefinition> waves = new List<WaveDefinition>
            {
                new WaveDefinition(CreateKodama(hp: 30f, atk: 1f, speed: 0.5f), count: 2, spawnInterval: 0.5f, delayBeforeWave: 0f),
                new WaveDefinition(CreateKodama(hp: 30f, atk: 1f, speed: 0.5f), count: 2, spawnInterval: 0.5f, delayBeforeWave: 3f)
            };

            StageData stage = new StageData(StageId.Chapter3, "Chapter 3", waves, CreateTengu(hp: 100f), 50, 30, bossDelayBeforeSpawn: 3f);
            TanukiCombatant tanuki = new TanukiCombatant(500f, 30f, 50f);
            CombatSession session = new CombatSession(stage, tanuki, SkillSettings.Default, SkillLevels.Default);

            int transitionStarts = 0;
            int transitionEnds = 0;
            bool lastIsBossNext = false;
            float lastDuration = 0f;
            session.OnWaveTransitionStarted += (_, isBoss, duration) =>
            {
                transitionStarts++;
                lastIsBossNext = isBoss;
                lastDuration = duration;
            };
            session.OnWaveTransitionEnded += () => transitionEnds++;

            // Spawn both Wave 1 enemies.
            session.Tick(0.1f);
            session.Tick(0.6f);
            Assert.AreEqual(2, session.ActiveEnemies.Count);
            Assert.AreEqual(1, session.DisplayWaveNumber);

            // Even after 10 seconds with Wave 1 still alive, Wave 2 must NOT spawn.
            for (int i = 0; i < 20; i++) session.Tick(0.5f);
            Assert.AreEqual(2, session.ActiveEnemies.Count);
            Assert.AreEqual(1, session.DisplayWaveNumber);
            Assert.IsFalse(session.IsInWaveTransition);

            // Kill both Wave 1 enemies -> 3-second explore transition starts immediately.
            session.HandleLineClear(1, 8, 0);
            session.HandleLineClear(1, 8, 0);
            Assert.AreEqual(0, session.ActiveEnemies.Count);
            Assert.IsTrue(session.IsInWaveTransition);
            Assert.AreEqual(1, transitionStarts);
            Assert.IsFalse(lastIsBossNext);
            Assert.AreEqual(3f, lastDuration, 0.01f);

            // At 1.5s (midpoint), still in transition (progress ~0.5), no Wave 2 enemies yet.
            session.Tick(1.5f);
            Assert.IsTrue(session.IsInWaveTransition);
            Assert.AreEqual(0.5f, session.WaveTransitionProgress, 0.02f);
            Assert.AreEqual(0, session.ActiveEnemies.Count);

            // Reaching 3.0s ends transition and spawns Wave 2 Enemy #1.
            session.Tick(1.55f);
            Assert.IsFalse(session.IsInWaveTransition);
            Assert.AreEqual(1, transitionEnds);
            Assert.AreEqual(1, session.ActiveEnemies.Count);
            Assert.AreEqual(2, session.DisplayWaveNumber);

            // Finish Wave 2 -> 3-second explore transition before Boss Tengu.
            session.Tick(0.6f);
            Assert.AreEqual(2, session.ActiveEnemies.Count);
            session.HandleLineClear(1, 8, 0);
            session.HandleLineClear(1, 8, 0);
            Assert.IsTrue(session.IsInWaveTransition);
            Assert.IsTrue(session.IsNextTransitionBoss);
            Assert.IsFalse(session.IsBossSpawned);

            session.Tick(2.9f);
            Assert.IsFalse(session.IsBossSpawned);

            session.Tick(0.2f);
            Assert.IsFalse(session.IsInWaveTransition);
            Assert.IsTrue(session.IsBossSpawned);
            Assert.IsNotNull(session.ActiveBoss);
        }

        [Test]
        public void EnemyStats_ClampsAndOrdersSpawnScaleRange()
        {
            EnemyStats flipped = new EnemyStats("Kodama", "Kodama", false, AttackType.Melee, "Headbutt", 30f, 5f, 1.4f, 0.2f, 1.6f, 5, 3, minSpawnScale: 1.25f, maxSpawnScale: 0f);
            Assert.AreEqual(0.1f, flipped.minSpawnScale, 0.0001f);
            Assert.AreEqual(1.25f, flipped.maxSpawnScale, 0.0001f);
        }

        [Test]
        public void EnemyAttack_ForwardsEnemyAttackTagThroughCombatSession()
        {
            TanukiCombatant tanuki = new TanukiCombatant(100f, 10f, 50f);
            List<WaveDefinition> waves = new List<WaveDefinition>
            {
                new WaveDefinition(CreateKodama(hp: 40f, atk: 8f, speed: 20f), 1, 0.5f, 0f)
            };
            StageData stage = new StageData(StageId.Chapter1, "Chapter 1", waves, bossStats: null, 10, 10);
            CombatSession session = new CombatSession(stage, tanuki, SkillSettings.Default, SkillLevels.Default, tanukiX: 0f, enemySpawnX: 1f);

            string receivedTag = null;
            float receivedDamage = 0f;
            session.OnEnemyAttacked += (_, dmg, tag) =>
            {
                receivedDamage = dmg;
                receivedTag = tag;
            };

            session.Tick(0.1f); // spawns Kodama already in attack range (stopX = 1f)
            session.Tick(1.6f); // exceeds attackCooldown (1.5s) -> strikes Tanuki

            Assert.AreEqual("Headbutt", receivedTag);
            Assert.AreEqual(8f, receivedDamage, 0.01f);
        }

        [Test]
        public void EndlessMode_ScalesCreepsEachWaveSpawnsBossEveryThreeWavesAndNeverAutoWins()
        {
            EnemyStats kodama = CreateKodama(hp: 30f, atk: 6f, speed: 2f);
            EnemyStats tengu = CreateTengu(hp: 100f, atk: 15f);
            EndlessWaveConfig endless = new EndlessWaveConfig(
                kodama,
                tengu,
                baseCreepCount: 2,
                maxCreepCount: 8,
                baseSpawnInterval: 0.4f,
                minSpawnInterval: 0.2f,
                initialWaveDelay: 0.1f,
                waveTransitionDelay: 0.5f,
                bossEveryNWaves: 3);

            StageData stage = new StageData(StageId.EndlessForest, "Endless: Forest", System.Array.Empty<WaveDefinition>(), tengu, 0, 0, 0.5f, isEndless: true, endlessConfig: endless);
            TanukiCombatant tanuki = new TanukiCombatant(5000f, 5000f, 100f);
            CombatSession session = new CombatSession(stage, tanuki, SkillSettings.Default, SkillLevels.Default);

            float wave1Hp = 0f, wave1Dmg = 0f;
            float wave2Hp = 0f, wave2Dmg = 0f;
            float wave4Hp = 0f, wave4Dmg = 0f;
            float boss1Hp = 0f, boss1Dmg = 0f;
            float boss2Hp = 0f, boss2Dmg = 0f;
            int bossSpawnCount = 0;

            session.OnBossSpawned += b =>
            {
                bossSpawnCount++;
                if (bossSpawnCount == 1) { boss1Hp = b.MaxHp; boss1Dmg = b.Stats.attackDamage; }
                else if (bossSpawnCount == 2) { boss2Hp = b.MaxHp; boss2Dmg = b.Stats.attackDamage; }
            };

            // Clear Waves 1 through 6 and record spawned stats.
            for (int guard = 0; guard < 200 && session.DisplayWaveNumber <= 6; guard++)
            {
                session.Tick(0.25f);
                if (session.ActiveEnemies.Count > 0)
                {
                    EnemyUnit front = session.FindFrontEnemy();
                    if (session.DisplayWaveNumber == 1 && wave1Hp == 0f) { wave1Hp = front.MaxHp; wave1Dmg = front.Stats.attackDamage; }
                    if (session.DisplayWaveNumber == 2 && wave2Hp == 0f) { wave2Hp = front.MaxHp; wave2Dmg = front.Stats.attackDamage; }
                    if (session.DisplayWaveNumber == 4 && wave4Hp == 0f) { wave4Hp = front.MaxHp; wave4Dmg = front.Stats.attackDamage; }
                    session.HandleLineClear(1, 8, 0);
                }
            }

            Assert.AreEqual(CombatState.Active, session.State);
            Assert.GreaterOrEqual(session.DisplayWaveNumber, 7);
            Assert.Greater(wave2Hp, wave1Hp);
            Assert.Greater(wave2Dmg, wave1Dmg);
            Assert.Greater(wave4Hp, wave2Hp);
            Assert.Greater(wave4Dmg, wave2Dmg);
            Assert.AreEqual(2, bossSpawnCount);
            Assert.Greater(boss2Hp, boss1Hp);
            Assert.Greater(boss2Dmg, boss1Dmg);
        }
    }
}
