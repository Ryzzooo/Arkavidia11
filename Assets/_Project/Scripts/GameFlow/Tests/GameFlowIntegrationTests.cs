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
        public void GameplayRunBinding_LinksPuzzleLineClearToCombatVictoryAndStageUnlock()
        {
            string storage = string.Empty;
            ProgressionService progression = new ProgressionService(ProgressionSettings.Default, () => storage, json => storage = json);

            // Set up a 4x4 grid with row 0 needing 1 single block to clear.
            PuzzleGrid grid = new PuzzleGrid(4, 4);
            grid.TrySetCell(0, 0);
            grid.TrySetCell(1, 0);
            grid.TrySetCell(2, 0);

            PolyominoShape single = new PolyominoShape("Single_1x1", new[] { Vector2Int.zero }, Color.white);
            GridSettings gridSettings = new GridSettings(4, 4, 3, 3, 0.80f, 0.95f, true);
            SmartPolyominoGenerator generator = new SmartPolyominoGenerator(new List<PolyominoShape> { single }, gridSettings, random: new System.Random(1));
            BlockQueueController queue = new BlockQueueController(grid, generator, gridSettings);

            EnemyStats kodama = new EnemyStats("Kodama", "Kodama", false, AttackType.Melee, "Headbutt", 15f, 5f, 1f, 1f, 2f, 10, 8);
            EnemyStats tengu = new EnemyStats("Tengu", "Tengu", true, AttackType.Ranged, "WindSlash", 15f, 10f, 1f, 5f, 2f, 50, 40);
            StageData forestStage = new StageData(StageId.Forest, "Forest", new[] { new WaveDefinition(kodama, 1, 0.5f, 0f) }, tengu, 100, 80);

            TanukiCombatant tanuki = new TanukiCombatant(progression.CurrentMaxHp, progression.CurrentAttackPower, progression.MaxUltiEnergy);
            CombatSession combat = new CombatSession(
                forestStage,
                tanuki,
                SkillSettings.Default,
                GameplayRunBinding.BuildSkillLevels(progression),
                random: new System.Random(2));

            using (new GameplayRunBinding(StageId.Forest, grid, queue, combat, progression))
            {
                queue.InitializeRound();
                combat.Tick(0.1f); // Spawns Kodama (15 HP)

                // Placing slot 0 at (3,0) clears row 0 -> deals 15 ATK -> kills Kodama -> drops 10 Gold & 8 EXP.
                Assert.IsTrue(queue.TryPlaceFromSlot(0, new Vector2Int(3, 0), out PlacementResult firstClear));
                Assert.AreEqual(1, firstClear.ClearedLineCount);
                Assert.AreEqual(10, progression.Gold);
                Assert.AreEqual(8, progression.Exp);

                // Next tick spawns Tengu Boss (15 HP). Prep row 1 to clear in 1 placement.
                combat.Tick(0.1f);
                Assert.IsTrue(combat.IsBossSpawned);

                grid.TrySetCell(0, 1);
                grid.TrySetCell(1, 1);
                grid.TrySetCell(2, 1);

                Assert.IsTrue(queue.TryPlaceFromSlot(1, new Vector2Int(3, 1), out _));

                // Tengu dies -> Victory -> 128 total EXP levels player from Lv.1 to Lv.2 (50 EXP spent -> 78 EXP left, +3 stat points).
                Assert.AreEqual(CombatState.Victory, combat.State);
                Assert.AreEqual(10 + 50 + 100, progression.Gold);
                Assert.AreEqual(2, progression.PlayerLevel);
                Assert.AreEqual(78, progression.Exp);
                Assert.AreEqual(3, progression.StatPoints);
                Assert.IsTrue(progression.IsStageUnlocked(StageId.Sea));
                Assert.IsFalse(queue.IsInputAllowed);
                Assert.IsFalse(queue.CanReroll);
            }
        }
    }
}
