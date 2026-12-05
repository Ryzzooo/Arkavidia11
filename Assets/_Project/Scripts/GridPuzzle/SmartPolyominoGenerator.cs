using System;
using System.Collections.Generic;

namespace YokaiBlast.GridPuzzle
{
    public sealed class SmartPolyominoGenerator
    {
        private readonly IReadOnlyList<PolyominoShape> shapePool;
        private readonly GridSettings settings;
        private readonly BoardOccupancyAnalyzer analyzer;
        private readonly System.Random random;

        private readonly List<CandidateScore> allScores = new List<CandidateScore>();
        private readonly List<CandidateScore> clearingCandidates = new List<CandidateScore>();
        private readonly List<CandidateScore> validNonClearingCandidates = new List<CandidateScore>();
        private readonly List<CandidateScore> topFallbackCandidates = new List<CandidateScore>();

        public SmartPolyominoGenerator(
            IReadOnlyList<PolyominoShape> shapePool,
            GridSettings settings,
            BoardOccupancyAnalyzer analyzer = null,
            System.Random random = null)
        {
            if (shapePool == null || shapePool.Count == 0)
            {
                throw new ArgumentException("SmartPolyominoGenerator requires at least one PolyominoShape.", nameof(shapePool));
            }

            this.shapePool = shapePool;
            this.settings = settings;
            this.analyzer = analyzer ?? new BoardOccupancyAnalyzer();
            this.random = random ?? new System.Random();
        }

        public int SeedInitialBoard(PuzzleGrid grid)
        {
            if (grid == null || settings.initialBoardFillRatio <= 0f) return 0;

            grid.ClearAll();
            int targetCells = UnityEngine.Mathf.RoundToInt(grid.Width * grid.Height * settings.initialBoardFillRatio);
            if (targetCells <= 0) return 0;

            List<UnityEngine.Vector2Int> placedCoords = new List<UnityEngine.Vector2Int>(targetCells + 4);
            SeedPrimedLine(grid, placedCoords, targetCells);

            const int maxAttempts = 96;

            for (int attempt = 0; attempt < maxAttempts && placedCoords.Count < targetCells; attempt++)
            {
                PolyominoShape shape = shapePool[random.Next(0, shapePool.Count)];
                if (shape.Width > grid.Width || shape.Height > grid.Height) continue;

                int originX = random.Next(0, grid.Width - shape.Width + 1);
                int originY = random.Next(0, grid.Height - shape.Height + 1);
                UnityEngine.Vector2Int origin = new UnityEngine.Vector2Int(originX, originY);

                // Never pre-complete any row or column; keep at least 1 empty gap per line for Turn 1 clears.
                LineClearPreview preview = grid.PreviewPlacement(new QueuedBlock(shape), origin);
                if (!preview.isValid || preview.ClearedLineCount > 0) continue;

                IReadOnlyList<UnityEngine.Vector2Int> cells = shape.Cells;
                for (int i = 0; i < cells.Count; i++)
                {
                    int x = origin.x + cells[i].x;
                    int y = origin.y + cells[i].y;
                    if (grid.TrySetCell(x, y, hasMysteryShard: false))
                    {
                        placedCoords.Add(new UnityEngine.Vector2Int(x, y));
                    }
                }
            }

            int shardsToPlace = Math.Min(settings.initialMysteryShardCount, placedCoords.Count);
            for (int i = 0; i < shardsToPlace; i++)
            {
                int pick = random.Next(i, placedCoords.Count);
                UnityEngine.Vector2Int coord = placedCoords[pick];
                placedCoords[pick] = placedCoords[i];
                grid.TrySetMysteryShard(coord.x, coord.y);
            }

            return placedCoords.Count;
        }

        public int SeedTutorialBoard(PuzzleGrid grid, out UnityEngine.Vector2Int targetCell)
        {
            targetCell = UnityEngine.Vector2Int.zero;
            if (grid == null) return 0;

            grid.ClearAll();

            int topRow = grid.Height - 1;
            int minCol = grid.Width > 2 ? 1 : 0;
            int maxColExclusive = grid.Width > 2 ? grid.Width - 1 : grid.Width;
            int gapCol = random.Next(minCol, maxColExclusive);
            targetCell = new UnityEngine.Vector2Int(gapCol, topRow);

            List<UnityEngine.Vector2Int> lowerPlacedCoords = new List<UnityEngine.Vector2Int>();
            int placedCount = 0;

            // Fill the entire top row except the single target gap so dropping one 1x1 block guarantees a line clear.
            for (int x = 0; x < grid.Width; x++)
            {
                if (x == gapCol) continue;
                if (grid.TrySetCell(x, topRow, hasMysteryShard: false))
                {
                    placedCount++;
                }
            }

            int targetCells = UnityEngine.Mathf.Max(
                placedCount + 4,
                UnityEngine.Mathf.RoundToInt(grid.Width * grid.Height * Math.Max(0.20f, settings.initialBoardFillRatio)));

            const int maxAttempts = 96;
            for (int attempt = 0; attempt < maxAttempts && placedCount < targetCells; attempt++)
            {
                PolyominoShape shape = shapePool[random.Next(0, shapePool.Count)];
                if (shape.Width > grid.Width || shape.Height > topRow) continue;

                int originX = random.Next(0, grid.Width - shape.Width + 1);
                int originY = random.Next(0, topRow - shape.Height + 1);
                UnityEngine.Vector2Int origin = new UnityEngine.Vector2Int(originX, originY);

                LineClearPreview preview = grid.PreviewPlacement(new QueuedBlock(shape), origin);
                if (!preview.isValid || preview.ClearedLineCount > 0) continue;

                IReadOnlyList<UnityEngine.Vector2Int> cells = shape.Cells;
                for (int i = 0; i < cells.Count; i++)
                {
                    int x = origin.x + cells[i].x;
                    int y = origin.y + cells[i].y;
                    if (grid.TrySetCell(x, y, hasMysteryShard: false))
                    {
                        placedCount++;
                        lowerPlacedCoords.Add(new UnityEngine.Vector2Int(x, y));
                    }
                }
            }

            // Place initial mystery shards only on lower rows so the tutorial's first clear demonstrates a clean attack.
            int shardsToPlace = Math.Min(settings.initialMysteryShardCount, lowerPlacedCoords.Count);
            for (int i = 0; i < shardsToPlace; i++)
            {
                int pick = random.Next(i, lowerPlacedCoords.Count);
                UnityEngine.Vector2Int coord = lowerPlacedCoords[pick];
                lowerPlacedCoords[pick] = lowerPlacedCoords[i];
                grid.TrySetMysteryShard(coord.x, coord.y);
            }

            return placedCount;
        }

        public QueuedBlock GenerateBlock(PuzzleGrid grid, bool isGacha = false, ICollection<string> avoidShapeIds = null)
        {
            PolyominoShape chosenShape = PickShape(grid, isGacha, avoidShapeIds);
            int mysteryShardCellIndex = settings.guaranteeMysteryShardPerBlock
                ? random.Next(0, chosenShape.Cells.Count)
                : -1;

            return new QueuedBlock(chosenShape, mysteryShardCellIndex);
        }

        private PolyominoShape PickShape(PuzzleGrid grid, bool isGacha, ICollection<string> avoidShapeIds)
        {
            analyzer.EvaluateAll(grid, shapePool, allScores);
            clearingCandidates.Clear();
            validNonClearingCandidates.Clear();

            for (int i = 0; i < allScores.Count; i++)
            {
                CandidateScore score = allScores[i];
                if (!score.hasValidPlacement) continue;

                if (score.maxLinesCleared > 0)
                {
                    clearingCandidates.Add(score);
                }
                else
                {
                    validNonClearingCandidates.Add(score);
                }
            }

            float targetClearChance = isGacha ? settings.gachaLineClearChance : settings.normalLineClearChance;

            if (clearingCandidates.Count > 0)
            {
                bool pickClearing = validNonClearingCandidates.Count == 0 || random.NextDouble() < targetClearChance;
                if (pickClearing)
                {
                    return PickWithVariety(clearingCandidates, avoidShapeIds);
                }

                return PickBestProgressCandidate(validNonClearingCandidates, avoidShapeIds);
            }

            if (validNonClearingCandidates.Count > 0)
            {
                return PickBestProgressCandidate(validNonClearingCandidates, avoidShapeIds);
            }

            // Board is fully jammed for every shape in the pool; return the smallest shape safely.
            return PickSmallestPoolShape();
        }

        private PolyominoShape PickBestProgressCandidate(List<CandidateScore> candidates, ICollection<string> avoidShapeIds)
        {
            candidates.Sort((a, b) => b.progressScore.CompareTo(a.progressScore));
            int topCount = Math.Min(candidates.Count, Math.Max(4, (candidates.Count + 1) / 2));

            topFallbackCandidates.Clear();
            for (int i = 0; i < topCount; i++)
            {
                topFallbackCandidates.Add(candidates[i]);
            }

            return PickWithVariety(topFallbackCandidates, avoidShapeIds);
        }

        private PolyominoShape PickWithVariety(List<CandidateScore> pool, ICollection<string> avoidShapeIds)
        {
            if (avoidShapeIds != null && avoidShapeIds.Count > 0)
            {
                List<CandidateScore> distinct = new List<CandidateScore>(pool.Count);
                for (int i = 0; i < pool.Count; i++)
                {
                    if (!avoidShapeIds.Contains(pool[i].shape.ShapeId))
                    {
                        distinct.Add(pool[i]);
                    }
                }

                if (distinct.Count > 0)
                {
                    return distinct[random.Next(0, distinct.Count)].shape;
                }
            }

            return pool[random.Next(0, pool.Count)].shape;
        }

        private void SeedPrimedLine(PuzzleGrid grid, List<UnityEngine.Vector2Int> placedCoords, int targetCells)
        {
            // Leave one near-complete row or column with a 1-3 cell contiguous gap so Block-Blast Turn-1 clears happen reliably.
            bool horizontal = random.Next(0, 2) == 0;
            int lineLength = horizontal ? grid.Width : grid.Height;
            if (lineLength < 4 || targetCells < lineLength - 2) return;

            int gapSize = Math.Min(lineLength - 2, random.Next(1, 4));
            int gapStart = random.Next(0, lineLength - gapSize + 1);
            int lineIndex = random.Next(0, horizontal ? grid.Height : grid.Width);

            for (int pos = 0; pos < lineLength; pos++)
            {
                if (pos >= gapStart && pos < gapStart + gapSize) continue;
                int x = horizontal ? pos : lineIndex;
                int y = horizontal ? lineIndex : pos;
                if (grid.TrySetCell(x, y, hasMysteryShard: false))
                {
                    placedCoords.Add(new UnityEngine.Vector2Int(x, y));
                }
            }
        }

        private PolyominoShape PickSmallestPoolShape()
        {
            PolyominoShape smallest = shapePool[0];
            for (int i = 1; i < shapePool.Count; i++)
            {
                if (shapePool[i].Cells.Count < smallest.Cells.Count)
                {
                    smallest = shapePool[i];
                }
            }

            return smallest;
        }
    }
}
