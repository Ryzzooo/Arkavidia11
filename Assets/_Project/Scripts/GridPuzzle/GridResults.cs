using System;
using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.GridPuzzle
{
    public readonly struct GridCell
    {
        public readonly bool isOccupied;
        public readonly bool hasMysteryShard;
        public readonly SkillType shardSkill;

        public GridCell(bool isOccupied, bool hasMysteryShard, SkillType shardSkill = SkillType.GooeyBoom)
        {
            this.isOccupied = isOccupied;
            this.hasMysteryShard = hasMysteryShard;
            this.shardSkill = shardSkill;
        }
    }

    public readonly struct LineClearPreview
    {
        public readonly bool isValid;
        public readonly int[] clearedRows;
        public readonly int[] clearedCols;
        public readonly int clearedCellCount;
        public readonly int triggeredShardCount;

        public int ClearedLineCount => (clearedRows?.Length ?? 0) + (clearedCols?.Length ?? 0);

        public static LineClearPreview Invalid => new LineClearPreview(false, Array.Empty<int>(), Array.Empty<int>(), 0, 0);

        public LineClearPreview(bool isValid, int[] clearedRows, int[] clearedCols, int clearedCellCount, int triggeredShardCount)
        {
            this.isValid = isValid;
            this.clearedRows = clearedRows ?? Array.Empty<int>();
            this.clearedCols = clearedCols ?? Array.Empty<int>();
            this.clearedCellCount = clearedCellCount;
            this.triggeredShardCount = triggeredShardCount;
        }
    }

    public readonly struct PlacementResult
    {
        public readonly bool succeeded;
        public readonly Vector2Int origin;
        public readonly int[] clearedRows;
        public readonly int[] clearedCols;
        public readonly int clearedCellCount;
        public readonly int triggeredShardCount;
        public readonly SkillType[] triggeredSkills;

        public int ClearedLineCount => (clearedRows?.Length ?? 0) + (clearedCols?.Length ?? 0);

        public static PlacementResult Failed => new PlacementResult(false, Vector2Int.zero, Array.Empty<int>(), Array.Empty<int>(), 0, 0);

        public PlacementResult(
            bool succeeded,
            Vector2Int origin,
            int[] clearedRows,
            int[] clearedCols,
            int clearedCellCount,
            int triggeredShardCount,
            SkillType[] triggeredSkills = null)
        {
            this.succeeded = succeeded;
            this.origin = origin;
            this.clearedRows = clearedRows ?? Array.Empty<int>();
            this.clearedCols = clearedCols ?? Array.Empty<int>();
            this.clearedCellCount = clearedCellCount;
            this.triggeredShardCount = triggeredShardCount;
            this.triggeredSkills = triggeredSkills ?? Array.Empty<SkillType>();
        }
    }

    public readonly struct CandidateScore
    {
        public readonly PolyominoShape shape;
        public readonly Vector2Int bestOrigin;
        public readonly int maxLinesCleared;
        public readonly float progressScore;
        public readonly bool hasValidPlacement;

        public CandidateScore(
            PolyominoShape shape,
            Vector2Int bestOrigin,
            int maxLinesCleared,
            float progressScore,
            bool hasValidPlacement)
        {
            this.shape = shape;
            this.bestOrigin = bestOrigin;
            this.maxLinesCleared = maxLinesCleared;
            this.progressScore = progressScore;
            this.hasValidPlacement = hasValidPlacement;
        }
    }
}
