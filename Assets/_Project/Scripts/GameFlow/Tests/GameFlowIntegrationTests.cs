using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using YokaiBlast.Combat;
using YokaiBlast.Core;
using YokaiBlast.GridPuzzle;
using YokaiBlast.Progression;

namespace YokaiBlast.GameFlow.Tests
{
    public sealed class GameFlowIntegrationTests
    {
        [Test]
        public void GameplayRunBinding_LinksPuzzleLineClearToCombatVictoryAndChapterUnlock()
        {
            string storage = string.Empty;
            ProgressionService progression = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);

            PuzzleGrid grid = new PuzzleGrid(4, 4);
            grid.TrySetCell(0, 0);
            grid.TrySetCell(1, 0);
            grid.TrySetCell(2, 0);

            PolyominoShape single = new PolyominoShape("Single_1x1", new[] { Vector2Int.zero }, Color.white);
            GridSettings gridSettings = new GridSettings(4, 4, 3, 3, 0.80f, 0.95f, true, initialBoardFillRatio: 0f);
            SmartPolyominoGenerator generator = new SmartPolyominoGenerator(new List<PolyominoShape> { single }, gridSettings, random: new System.Random(1));
            BlockQueueController queue = new BlockQueueController(grid, generator, gridSettings);

            EnemyStats kodama = new EnemyStats("Kodama", "Kodama", false, AttackType.Melee, "Headbutt", 15f, 5f, 1f, 1f, 2f, 10, 8);
            EnemyStats tengu = new EnemyStats("Tengu", "Tengu", true, AttackType.Ranged, "WindSlash", 15f, 10f, 1f, 5f, 2f, 50, 40);
            StageData chap3 = new StageData(StageId.Chapter3, "Chapter 3", new[] { new WaveDefinition(kodama, 1, 0.5f, 0f) }, tengu, 100, 80);

            TanukiCombatant tanuki = new TanukiCombatant(progression.CurrentMaxHp, progression.CurrentAttackPower, progression.MaxUltiEnergy);
            CombatSession combat = new CombatSession(
                chap3,
                tanuki,
                SkillSettings.Default,
                GameplayRunBinding.BuildSkillLevels(progression),
                random: new System.Random(2));

            using (new GameplayRunBinding(StageId.Chapter3, grid, queue, combat, progression))
            {
                queue.InitializeRound();
                combat.Tick(0.1f);

                Assert.IsTrue(queue.TryPlaceFromSlot(0, new Vector2Int(3, 0), out PlacementResult firstClear));
                Assert.AreEqual(1, firstClear.ClearedLineCount);
                Assert.AreEqual(10, progression.Gold);
                Assert.AreEqual(8, progression.Exp);

                combat.Tick(0.1f);
                Assert.IsTrue(combat.IsBossSpawned);

                grid.TrySetCell(0, 1);
                grid.TrySetCell(1, 1);
                grid.TrySetCell(2, 1);

                Assert.IsTrue(queue.TryPlaceFromSlot(1, new Vector2Int(3, 1), out _));

                // 128 total EXP -> Lv.2 (50 spent -> 78 left, +3 stat points), unlocks Chapter 4.
                Assert.AreEqual(CombatState.Victory, combat.State);
                Assert.AreEqual(10 + 50 + 100, progression.Gold);
                Assert.AreEqual(2, progression.PlayerLevel);
                Assert.AreEqual(78, progression.Exp);
                Assert.AreEqual(3, progression.StatPoints);
                Assert.IsTrue(progression.IsStageUnlocked(StageId.Chapter4));
                Assert.IsFalse(queue.IsInputAllowed);
                Assert.IsFalse(queue.CanReroll);
            }
        }

        [Test]
        public void BalanceSimulation_SixChapterCampaignScalesSmoothlyAcrossBuilds()
        {
            // Research-backed simulation (Rupp & Eckert 2024; Jeon et al. 2023):
            // Verify Full-HP, Full-ATK, and Balanced stat-point builds progress smoothly across Chap 1..6.
            EnemyStats kodama1 = new EnemyStats("Kodama", "Kodama", false, AttackType.Melee, "Headbutt", 30f, 6f, 1.4f, 1.2f, 1.6f, 5, 3);
            EnemyStats kodama2 = new EnemyStats("Kodama_T2", "Kodama+", false, AttackType.Melee, "Headbutt", 40f, 7f, 1.45f, 1.2f, 1.55f, 6, 4);
            EnemyStats tengu = new EnemyStats("Tengu", "Tengu", true, AttackType.Ranged, "WindSlash", 190f, 14f, 1.1f, 5.2f, 2.2f, 45, 30);
            EnemyStats amabie1 = new EnemyStats("Amabie", "Amabie", false, AttackType.Ranged, "WaterSplash", 48f, 8f, 1.25f, 4.5f, 2.2f, 9, 6);
            EnemyStats amabie2 = new EnemyStats("Amabie_T2", "Amabie+", false, AttackType.Ranged, "WaterSplash", 56f, 9f, 1.3f, 4.5f, 2.1f, 10, 7);
            EnemyStats umibozu = new EnemyStats("Umibozu", "Umibozu", true, AttackType.Ranged, "TentacleSlam", 320f, 17f, 0.9f, 5.8f, 2.5f, 80, 50);

            StageData[] campaign =
            {
                BuildFourWaveStage(StageId.Chapter1, "Chap 1", kodama1, null, 2, 3, 3, 4, 35, 24),
                BuildFourWaveStage(StageId.Chapter2, "Chap 2", kodama2, null, 3, 3, 4, 4, 46, 34),
                BuildFourWaveStage(StageId.Chapter3, "Chap 3", kodama2, tengu, 3, 4, 4, 4, 55, 35),
                BuildFourWaveStage(StageId.Chapter4, "Chap 4", amabie1, null, 3, 3, 4, 4, 64, 46),
                BuildFourWaveStage(StageId.Chapter5, "Chap 5", amabie2, null, 3, 4, 4, 5, 75, 58),
                BuildFourWaveStage(StageId.Chapter6, "Chap 6", amabie2, umibozu, 4, 4, 5, 5, 100, 64)
            };

            string[] buildModes = { "Balanced", "FullAtk", "FullHp" };
            for (int b = 0; b < buildModes.Length; b++)
            {
                string storage = string.Empty;
                ProgressionService prog = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);

                for (int c = 0; c < campaign.Length; c++)
                {
                    StageData stage = campaign[c];
                    Assert.IsTrue(prog.IsStageUnlocked(stage.StageId), $"{buildModes[b]} failed to unlock {stage.StageId}");

                    TanukiCombatant tanuki = new TanukiCombatant(prog.CurrentMaxHp, prog.CurrentAttackPower, prog.MaxUltiEnergy);
                    CombatSession combat = new CombatSession(
                        stage,
                        tanuki,
                        SkillSettings.Default,
                        GameplayRunBinding.BuildSkillLevels(prog),
                        random: new System.Random(100 + c));

                    combat.OnEnemyKilled += (_, g, e) => prog.AddRewards(g, e);
                    combat.OnCombatEnded += (win, g, e) =>
                    {
                        if (!win) return;
                        prog.AddRewards(g, e);
                        prog.MarkStageCleared(stage.StageId);
                    };

                    // Simulate steady human puzzle rhythm: 1 line clear every 2.0s (with 1 shard every 2nd clear).
                    float elapsed = 0f;
                    int clearIndex = 0;
                    const float step = 0.25f;
                    while (combat.State == CombatState.Active && elapsed < 160f)
                    {
                        combat.Tick(step);
                        elapsed += step;

                        if (combat.ActiveEnemies.Count > 0 && Mathf.FloorToInt(elapsed / 2.0f) > clearIndex)
                        {
                            clearIndex++;
                            int shards = (clearIndex % 2 == 0) ? 1 : 0;
                            combat.HandleLineClear(clearedLineCount: 1, clearedCellCount: 8, triggeredShardCount: shards);
                            if (tanuki.IsUltiReady) combat.TryActivateSoulReversal();
                        }
                    }

                    Assert.AreEqual(CombatState.Victory, combat.State, $"{buildModes[b]} lost on {stage.StageName} (Lv.{prog.PlayerLevel}, HP={prog.CurrentMaxHp}, ATK={prog.CurrentAttackPower})");

                    // Spend earned stat points according to build strategy and upgrade skills with Gold.
                    AllocateBuildUpgrades(prog, buildModes[b]);
                }

                // After clearing all 6 chapters once, player should smoothly reach Lv.6-7 (no runaway inflation).
                Assert.That(prog.PlayerLevel, Is.InRange(5, 8), $"{buildModes[b]} ended at unexpected Lv.{prog.PlayerLevel}");
            }
        }

        private static StageData BuildFourWaveStage(
            StageId id,
            string name,
            EnemyStats creep,
            EnemyStats? boss,
            int w1,
            int w2,
            int w3,
            int w4,
            int clearGold,
            int clearExp)
        {
            WaveDefinition[] waves =
            {
                new WaveDefinition(creep, w1, 2.1f, 0.5f),
                new WaveDefinition(creep, w2, 1.95f, 2.5f),
                new WaveDefinition(creep, w3, 1.85f, 2.5f),
                new WaveDefinition(creep, w4, 1.75f, 2.8f)
            };
            return new StageData(id, name, waves, boss, clearGold, clearExp);
        }

        private static void AllocateBuildUpgrades(ProgressionService prog, string mode)
        {
            int toggle = 0;
            while (prog.StatPoints > 0)
            {
                StatUpgradeType target = mode == "FullAtk"
                    ? StatUpgradeType.Attack
                    : (mode == "FullHp"
                        ? StatUpgradeType.Hp
                        : (toggle++ % 2 == 0 ? StatUpgradeType.Attack : StatUpgradeType.Hp));

                if (!prog.TryUpgradeStat(target)) break;
            }

            // Spend spare Gold round-robin across active skills and Ultimate.
            SkillUpgradeType[] order =
            {
                SkillUpgradeType.FireClaw,
                SkillUpgradeType.GooeyBoom,
                SkillUpgradeType.Heal,
                SkillUpgradeType.SoulReversal
            };
            for (int i = 0; i < order.Length; i++)
            {
                prog.TryUpgradeSkill(order[i]);
            }
        }
    }
}
