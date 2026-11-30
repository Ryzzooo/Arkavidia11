using System;
using System.Collections.Generic;
using UnityEngine;

namespace YokaiBlast.GridPuzzle
{
    public sealed class BoardOccupancyAnalyzer
    {
        private int[] rowAdded = Array.Empty<int>();
        private int[] colAdded = Array.Empty<int>();

        public CandidateScore EvaluateShape(PuzzleGrid grid, PolyominoShape shape)
        {
            if (grid == null || shape == null || shape.Width > grid.Width || shape.Height > grid.Height)
            {
                return new CandidateScore(shape, Vector2Int.zero, 0, 0f, false);
            }

            EnsureBuffers(grid.Width, grid.Height);

            int maxOriginX = grid.Width - shape.Width;
            int maxOriginY = grid.Height - shape.Height;

            bool hasValid = false;
            int bestLines = -1;
            float bestProgress = -1f;
            Vector2Int bestOrigin = Vector2Int.zero;

            for (int y = 0; y <= maxOriginY; y++)
            {
                for (int x = 0; x <= maxOriginX; x++)
                {
                    Vector2Int origin = new Vector2Int(x, y);
                    if (!grid.CanPlace(shape, origin)) continue;

                    EvaluatePlacement(grid, shape, origin, out int linesCleared, out float progressScore);
                    if (!hasValid
                        || linesCleared > bestLines
                        || (linesCleared == bestLines && progressScore > bestProgress))
                    {
                        hasValid = true;
                        bestLines = linesCleared;
                        bestProgress = progressScore;
                        bestOrigin = origin;
                    }
                }
            }

            return hasValid
                ? new CandidateScore(shape, bestOrigin, bestLines, bestProgress, true)
                : new CandidateScore(shape, Vector2Int.zero, 0, 0f, false);
        }

        public void EvaluateAll(PuzzleGrid grid, IReadOnlyList<PolyominoShape> shapePool, List<CandidateScore> results)
        {
            results.Clear();
            if (grid == null || shapePool == null) return;

            for (int i = 0; i < shapePool.Count; i++)
            {
                if (shapePool[i] != null)
                {
                    results.Add(EvaluateShape(grid, shapePool[i]));
                }
            }
        }

        private void EvaluatePlacement(
            PuzzleGrid grid,
            PolyominoShape shape,
            Vector2Int origin,
            out int linesCleared,
            out float progressScore)
        {
            IReadOnlyList<Vector2Int> shapeCells = shape.Cells;
            int minRow = origin.y;
            int maxRow = origin.y + shape.Height - 1;
            int minCol = origin.x;
            int maxCol = origin.x + shape.Width - 1;

            for (int r = minRow; r <= maxRow; r++) rowAdded[r] = 0;
            for (int c = minCol; c <= maxCol; c++) colAdded[c] = 0;

            for (int i = 0; i < shapeCells.Count; i++)
            {
                rowAdded[origin.y + shapeCells[i].y]++;
                colAdded[origin.x + shapeCells[i].x]++;
            }

            linesCleared = 0;
            progressScore = 0f;

            for (int r = minRow; r <= maxRow; r++)
            {
                if (rowAdded[r] == 0) continue;
                int remaining = grid.GetRowEmptyCount(r) - rowAdded[r];
                if (remaining == 0)
                {
                    linesCleared++;
                }
                else
                {
                    progressScore += 1f / (remaining + 1f);
                }
            }

            for (int c = minCol; c <= maxCol; c++)
            {
                if (colAdded[c] == 0) continue;
                int remaining = grid.GetColEmptyCount(c) - colAdded[c];
                if (remaining == 0)
                {
                    linesCleared++;
                }
                else
                {
                    progressScore += 1f / (remaining + 1f);
                }
            }
        }

        private void EnsureBuffers(int width, int height)
        {
            if (rowAdded.Length < height) rowAdded = new int[height];
            if (colAdded.Length < width) colAdded = new int[width];
        }
    }
}
