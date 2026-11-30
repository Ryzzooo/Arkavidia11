using System;
using System.Collections.Generic;
using UnityEngine;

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
    }

    public readonly struct QueuedBlock
    {
        public readonly PolyominoShape shape;
        public readonly int mysteryShardCellIndex;

        public bool IsEmpty => shape == null;
        public bool HasMysteryShard => shape != null && mysteryShardCellIndex >= 0 && mysteryShardCellIndex < shape.Cells.Count;

        public QueuedBlock(PolyominoShape shape, int mysteryShardCellIndex = -1)
        {
            this.shape = shape;
            this.mysteryShardCellIndex = mysteryShardCellIndex;
        }

        public bool IsMysteryShardCell(int cellIndex)
        {
            return HasMysteryShard && cellIndex == mysteryShardCellIndex;
        }
    }
}
