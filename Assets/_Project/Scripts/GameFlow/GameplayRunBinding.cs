using System;
using YokaiBlast.Combat;
using YokaiBlast.Core;
using YokaiBlast.GridPuzzle;
using YokaiBlast.Progression;

namespace YokaiBlast.GameFlow
{
    public sealed class GameplayRunBinding : IDisposable
    {
        private readonly PuzzleGrid puzzleGrid;
        private readonly BlockQueueController queueController;
        private readonly CombatSession combatSession;
        private readonly ProgressionService progression;
        private readonly StageId stageId;

        private bool isDisposed;

        public GameplayRunBinding(
            StageId stageId,
            PuzzleGrid puzzleGrid,
            BlockQueueController queueController,
            CombatSession combatSession,
            ProgressionService progression)
        {
            this.stageId = stageId;
            this.puzzleGrid = puzzleGrid;
            this.queueController = queueController;
            this.combatSession = combatSession;
            this.progression = progression;

            puzzleGrid.OnLinesCleared += HandleLinesCleared;
            combatSession.OnEnemyKilled += HandleEnemyKilled;
            combatSession.OnCombatEnded += HandleCombatEnded;
        }

        public static SkillLevels BuildSkillLevels(ProgressionService progressionService)
        {
            if (progressionService == null) return SkillLevels.Default;

            return new SkillLevels(
                progressionService.GetSkillLevel(SkillUpgradeType.FireClaw),
                progressionService.GetSkillLevel(SkillUpgradeType.GooeyBoom),
                progressionService.GetSkillLevel(SkillUpgradeType.Heal),
                progressionService.GetSkillLevel(SkillUpgradeType.SoulReversal));
        }

        public void Dispose()
        {
            if (isDisposed) return;
            isDisposed = true;

            puzzleGrid.OnLinesCleared -= HandleLinesCleared;
            combatSession.OnEnemyKilled -= HandleEnemyKilled;
            combatSession.OnCombatEnded -= HandleCombatEnded;
        }

        private void HandleLinesCleared(PlacementResult result)
        {
            combatSession.HandleLineClear(result.ClearedLineCount, result.clearedCellCount, result.triggeredShardCount);
        }

        private void HandleEnemyKilled(EnemyUnit enemy, int gold, int exp)
        {
            progression.AddRewards(gold, exp);
        }

        private void HandleCombatEnded(bool isVictory, int clearGold, int clearExp)
        {
            queueController.SetInputAllowed(false);

            if (stageId.IsEndless())
            {
                progression.TryRecordEndlessWave(stageId, combatSession.DisplayWaveNumber);
                return;
            }

            if (!isVictory) return;

            progression.AddRewards(clearGold, clearExp);
            progression.MarkStageCleared(stageId);
        }
    }
}
