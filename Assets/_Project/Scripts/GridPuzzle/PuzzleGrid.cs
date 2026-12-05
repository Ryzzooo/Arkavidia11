using System;
using System.Collections.Generic;
using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.GridPuzzle
{
    public sealed class PuzzleGrid
    {
        private readonly GridCell[,] cells;
        private readonly int[] rowOccupiedCounts;
        private readonly int[] colOccupiedCounts;

        public int Width { get; }
        public int Height { get; }
        public Func<bool> CanClearLines { get; set; }
        public bool HasPendingLines { get; private set; }

        public event Action<PlacementResult> OnBlockPlaced;
        public event Action<PlacementResult> OnLinesCleared;
        public event Action<PlacementResult> OnPendingLinesResolved;

        private Vector2Int lastPlacedOrigin;

        public PuzzleGrid(int width = 8, int height = 8)
        {
            if (width < 2 || height < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Grid dimensions must be at least 2x2.");
            }

            Width = width;
            Height = height;
            cells = new GridCell[width, height];
            rowOccupiedCounts = new int[height];
            colOccupiedCounts = new int[width];
        }

        public bool IsInBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

        public bool IsOccupied(int x, int y) => IsInBounds(x, y) && cells[x, y].isOccupied;

        public GridCell GetCell(int x, int y) => IsInBounds(x, y) ? cells[x, y] : default;

        public int GetRowEmptyCount(int y) => y >= 0 && y < Height ? Width - rowOccupiedCounts[y] : 0;

        public int GetColEmptyCount(int x) => x >= 0 && x < Width ? Height - colOccupiedCounts[x] : 0;

        public int GetTotalEmptyCount()
        {
            int occupied = 0;
            for (int y = 0; y < Height; y++)
            {
                occupied += rowOccupiedCounts[y];
            }

            return (Width * Height) - occupied;
        }

        public bool TrySetCell(int x, int y, bool hasMysteryShard = false, SkillType shardSkill = SkillType.GooeyBoom)
        {
            if (!IsInBounds(x, y) || cells[x, y].isOccupied) return false;

            cells[x, y] = new GridCell(true, hasMysteryShard, shardSkill);
            rowOccupiedCounts[y]++;
            colOccupiedCounts[x]++;
            return true;
        }

        public bool TrySetMysteryShard(int x, int y, SkillType shardSkill = SkillType.GooeyBoom)
        {
            if (!IsInBounds(x, y) || !cells[x, y].isOccupied || cells[x, y].hasMysteryShard) return false;

            cells[x, y] = new GridCell(true, true, shardSkill);
            return true;
        }

        public void ClearAll()
        {
            Array.Clear(cells, 0, cells.Length);
            Array.Clear(rowOccupiedCounts, 0, rowOccupiedCounts.Length);
            Array.Clear(colOccupiedCounts, 0, colOccupiedCounts.Length);
            HasPendingLines = false;
        }

        public bool CanPlace(PolyominoShape shape, Vector2Int origin)
        {
            if (shape == null) return false;

            IReadOnlyList<Vector2Int> shapeCells = shape.Cells;
            for (int i = 0; i < shapeCells.Count; i++)
            {
                int targetX = origin.x + shapeCells[i].x;
                int targetY = origin.y + shapeCells[i].y;
                if (!IsInBounds(targetX, targetY) || cells[targetX, targetY].isOccupied)
                {
                    return false;
                }
            }

            return true;
        }

        public bool HasAnyValidPlacement(PolyominoShape shape)
        {
            if (shape == null || shape.Width > Width || shape.Height > Height) return false;

            int maxOriginX = Width - shape.Width;
            int maxOriginY = Height - shape.Height;
            for (int y = 0; y <= maxOriginY; y++)
            {
                for (int x = 0; x <= maxOriginX; x++)
                {
                    if (CanPlace(shape, new Vector2Int(x, y))) return true;
                }
            }

            return false;
        }

        public LineClearPreview PreviewPlacement(QueuedBlock block, Vector2Int origin)
        {
            if (block.IsEmpty || !CanPlace(block.shape, origin))
            {
                return LineClearPreview.Invalid;
            }

            int[] addedPerRow = new int[Height];
            int[] addedPerCol = new int[Width];
            IReadOnlyList<Vector2Int> shapeCells = block.shape.Cells;

            for (int i = 0; i < shapeCells.Count; i++)
            {
                addedPerRow[origin.y + shapeCells[i].y]++;
                addedPerCol[origin.x + shapeCells[i].x]++;
            }

            List<int> fullRows = new List<int>();
            List<int> fullCols = new List<int>();

            for (int y = 0; y < Height; y++)
            {
                if (addedPerRow[y] > 0 && rowOccupiedCounts[y] + addedPerRow[y] == Width)
                {
                    fullRows.Add(y);
                }
            }

            for (int x = 0; x < Width; x++)
            {
                if (addedPerCol[x] > 0 && colOccupiedCounts[x] + addedPerCol[x] == Height)
                {
                    fullCols.Add(x);
                }
            }

            int clearedCellCount = (fullRows.Count * Width) + (fullCols.Count * Height) - (fullRows.Count * fullCols.Count);
            int triggeredShardCount = CountPreviewShards(block, origin, fullRows, fullCols);

            return new LineClearPreview(true, fullRows.ToArray(), fullCols.ToArray(), clearedCellCount, triggeredShardCount);
        }

        public PlacementResult TryPlace(QueuedBlock block, Vector2Int origin)
        {
            if (block.IsEmpty || !CanPlace(block.shape, origin))
            {
                return PlacementResult.Failed;
            }

            IReadOnlyList<Vector2Int> shapeCells = block.shape.Cells;
            for (int i = 0; i < shapeCells.Count; i++)
            {
                int targetX = origin.x + shapeCells[i].x;
                int targetY = origin.y + shapeCells[i].y;
                cells[targetX, targetY] = new GridCell(true, block.IsMysteryShardCell(i), block.shardSkill);
                rowOccupiedCounts[targetY]++;
                colOccupiedCounts[targetX]++;
            }

            List<int> fullRows = new List<int>();
            List<int> fullCols = new List<int>();
            CollectFullLines(fullRows, fullCols);

            bool hasLines = fullRows.Count > 0 || fullCols.Count > 0;
            if (hasLines && CanClearLines != null && !CanClearLines())
            {
                // Tidak ada musuh: block tetap di grid, baris penuh ditahan.
                HasPendingLines = true;
                lastPlacedOrigin = origin;
                PlacementResult deferred = new PlacementResult(true, origin, Array.Empty<int>(), Array.Empty<int>(), 0, 0);
                OnBlockPlaced?.Invoke(deferred);
                return deferred;
            }

            HasPendingLines = false;
            List<SkillType> triggeredSkills = new List<SkillType>();
            ClearLines(fullRows, fullCols, out int clearedCellCount, triggeredSkills);

            PlacementResult result = new PlacementResult(
                true,
                origin,
                fullRows.ToArray(),
                fullCols.ToArray(),
                clearedCellCount,
                triggeredSkills.Count,
                triggeredSkills.ToArray());

            OnBlockPlaced?.Invoke(result);
            if (result.ClearedLineCount > 0)
            {
                OnLinesCleared?.Invoke(result);
            }

            return result;
        }

        public bool ResolvePendingLines()
        {
            if (!HasPendingLines) return false;
            HasPendingLines = false;

            List<int> fullRows = new List<int>();
            List<int> fullCols = new List<int>();
            CollectFullLines(fullRows, fullCols);
            if (fullRows.Count == 0 && fullCols.Count == 0) return false;

            List<SkillType> triggeredSkills = new List<SkillType>();
            ClearLines(fullRows, fullCols, out int clearedCellCount, triggeredSkills);

            PlacementResult result = new PlacementResult(
                true,
                lastPlacedOrigin,
                fullRows.ToArray(),
                fullCols.ToArray(),
                clearedCellCount,
                triggeredSkills.Count,
                triggeredSkills.ToArray());

            OnPendingLinesResolved?.Invoke(result);   // view refresh
            OnLinesCleared?.Invoke(result);           // sfx, hitstop, dan serangan Tanuki
            return true;
        }

        private void CollectFullLines(List<int> fullRows, List<int> fullCols)
        {
            for (int y = 0; y < Height; y++)
                if (rowOccupiedCounts[y] == Width) fullRows.Add(y);

            for (int x = 0; x < Width; x++)
                if (colOccupiedCounts[x] == Height) fullCols.Add(x);
        }

        private void ClearLines(List<int> fullRows, List<int> fullCols, out int clearedCellCount, List<SkillType> triggeredSkills)
        {
            clearedCellCount = 0;

            // Semua baris penuh dideteksi dulu sebelum dihapus, jadi irisan baris/kolom dihitung sekali.
            for (int i = 0; i < fullRows.Count; i++)
                for (int x = 0; x < Width; x++)
                    ClearSingleCell(x, fullRows[i], ref clearedCellCount, triggeredSkills);

            for (int i = 0; i < fullCols.Count; i++)
                for (int y = 0; y < Height; y++)
                    ClearSingleCell(fullCols[i], y, ref clearedCellCount, triggeredSkills);
        }

        private void ClearSingleCell(int x, int y, ref int clearedCellCount, List<SkillType> triggeredSkills)
        {
            if (!cells[x, y].isOccupied) return;

            if (cells[x, y].hasMysteryShard)
            {
                triggeredSkills.Add(cells[x, y].shardSkill);
            }

            cells[x, y] = default;
            rowOccupiedCounts[y]--;
            colOccupiedCounts[x]--;
            clearedCellCount++;
        }

        private int CountPreviewShards(QueuedBlock block, Vector2Int origin, List<int> fullRows, List<int> fullCols)
        {
            if (fullRows.Count == 0 && fullCols.Count == 0) return 0;

            int shardCount = 0;

            for (int i = 0; i < fullRows.Count; i++)
            {
                int row = fullRows[i];
                for (int x = 0; x < Width; x++)
                {
                    if (cells[x, row].hasMysteryShard) shardCount++;
                }
            }

            for (int i = 0; i < fullCols.Count; i++)
            {
                int col = fullCols[i];
                for (int y = 0; y < Height; y++)
                {
                    if (fullRows.Contains(y)) continue;
                    if (cells[col, y].hasMysteryShard) shardCount++;
                }
            }

            if (block.HasMysteryShard)
            {
                Vector2Int shardPos = origin + block.shape.Cells[block.mysteryShardCellIndex];
                if (fullRows.Contains(shardPos.y) || fullCols.Contains(shardPos.x))
                {
                    shardCount++;
                }
            }

            return shardCount;
        }
    }
}
