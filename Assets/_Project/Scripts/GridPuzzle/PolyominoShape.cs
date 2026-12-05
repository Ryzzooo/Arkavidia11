using System;
using System.Collections.Generic;
using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.GridPuzzle
{
    public sealed class PolyominoShape
    {
        private readonly Vector2Int[] cells;

        public string ShapeId { get; }
        public Color BlockColor { get; }
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<Vector2Int> Cells => cells;

        public PolyominoShape(string shapeId, IReadOnlyList<Vector2Int> rawCells, Color blockColor)
        {
            if (rawCells == null || rawCells.Count == 0)
            {
                throw new ArgumentException("PolyominoShape requires at least one cell.", nameof(rawCells));
            }

            ShapeId = string.IsNullOrWhiteSpace(shapeId) ? "UnnamedShape" : shapeId;
            BlockColor = blockColor;

            // Normalize offsets so the bottom-left bounding corner is always (0, 0).
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            for (int i = 0; i < rawCells.Count; i++)
            {
                if (rawCells[i].x < minX) minX = rawCells[i].x;
                if (rawCells[i].y < minY) minY = rawCells[i].y;
            }

            List<Vector2Int> uniqueCells = new List<Vector2Int>(rawCells.Count);
            int maxX = 0;
            int maxY = 0;

            for (int i = 0; i < rawCells.Count; i++)
            {
                Vector2Int shifted = new Vector2Int(rawCells[i].x - minX, rawCells[i].y - minY);
                if (uniqueCells.Contains(shifted)) continue;

                uniqueCells.Add(shifted);
                if (shifted.x > maxX) maxX = shifted.x;
                if (shifted.y > maxY) maxY = shifted.y;
            }

            cells = uniqueCells.ToArray();
            Width = maxX + 1;
            Height = maxY + 1;
        }

        /// <summary>
        /// Returns a new shape rotated 90 degrees clockwise, normalized to (0, 0).
        /// </summary>
        public PolyominoShape Rotate90(string rotatedShapeId = null)
        {
            Vector2Int[] rotated = new Vector2Int[cells.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                rotated[i] = new Vector2Int(cells[i].y, -cells[i].x);
            }

            return new PolyominoShape(rotatedShapeId ?? ShapeId, rotated, BlockColor);
        }

        /// <summary>
        /// Appends this shape and all distinct 90-degree rotations without duplicating symmetric orientations.
        /// </summary>
        public void AppendUniqueRotations(List<PolyominoShape> output, HashSet<string> seenSignatures)
        {
            if (output == null || seenSignatures == null) return;

            PolyominoShape current = this;
            for (int step = 0; step < 4; step++)
            {
                if (seenSignatures.Add(current.GetCellSignature()))
                {
                    output.Add(current);
                }

                if (step < 3)
                {
                    current = current.Rotate90($"{ShapeId}_{(step + 1) * 90}");
                }
            }
        }

        private string GetCellSignature()
        {
            Vector2Int[] sorted = new Vector2Int[cells.Length];
            Array.Copy(cells, sorted, cells.Length);
            Array.Sort(sorted, (a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));

            System.Text.StringBuilder sb = new System.Text.StringBuilder(sorted.Length * 4);
            for (int i = 0; i < sorted.Length; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(sorted[i].x).Append(',').Append(sorted[i].y);
            }

            return sb.ToString();
        }
    }

    public readonly struct QueuedBlock
    {
        public readonly PolyominoShape shape;
        public readonly int mysteryShardCellIndex;
        public readonly SkillType shardSkill;

        public bool IsEmpty => shape == null;
        public bool HasMysteryShard => shape != null && mysteryShardCellIndex >= 0 && mysteryShardCellIndex < shape.Cells.Count;

        public QueuedBlock(PolyominoShape shape, int mysteryShardCellIndex = -1, SkillType shardSkill = SkillType.GooeyBoom)
        {
            this.shape = shape;
            this.mysteryShardCellIndex = mysteryShardCellIndex;
            this.shardSkill = shardSkill;
        }

        public bool IsMysteryShardCell(int cellIndex)
        {
            return HasMysteryShard && cellIndex == mysteryShardCellIndex;
        }
    }
}
