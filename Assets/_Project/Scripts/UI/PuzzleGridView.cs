using System.Collections.Generic;
using UnityEngine;
using YokaiBlast.Core;
using YokaiBlast.GridPuzzle;

namespace YokaiBlast.UI
{
    public sealed class PuzzleGridView : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField] private RectTransform gridContainer;
        [SerializeField] private float cellSpacing = 4f;

        [Header("Cell Palette")]
        [SerializeField] private Color emptyCellColor = new Color(0.20f, 0.24f, 0.34f, 0.98f);
        [SerializeField] private Color occupiedCellColor = new Color(0.92f, 0.56f, 0.24f, 1f);
        [SerializeField] private Color shardCellColor = new Color(0.68f, 0.36f, 0.96f, 1f);
        [SerializeField] private Color validGhostColor = new Color(0.32f, 0.88f, 0.52f, 0.65f);
        [SerializeField] private Color invalidGhostColor = new Color(0.92f, 0.28f, 0.30f, 0.65f);
        [SerializeField] private Color lineClearPreviewColor = new Color(1f, 0.85f, 0.25f, 0.92f);

        private PuzzleGrid grid;
        private JuiceConfigSO juiceConfig;
        private UnityEngine.UI.Image[,] cellImages;
        private UnityEngine.UI.Image[,] shardBadges;
        private bool isPreviewActive;

        public RectTransform GridContainer => gridContainer != null ? gridContainer : (RectTransform)transform;

        public void Initialize(PuzzleGrid puzzleGrid, JuiceConfigSO config)
        {
            grid = puzzleGrid;
            juiceConfig = config;
            BuildCellVisuals();
            RefreshBoard();
        }

        public void RefreshBoard()
        {
            if (grid == null || cellImages == null) return;
            isPreviewActive = false;

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    GridCell cell = grid.GetCell(x, y);
                    UnityEngine.UI.Image tile = cellImages[x, y];
                    UnityEngine.UI.Image badge = shardBadges[x, y];

                    if (tile != null)
                    {
                        tile.color = !cell.isOccupied
                            ? emptyCellColor
                            : (cell.hasMysteryShard ? shardCellColor : occupiedCellColor);
                    }

                    if (badge != null)
                    {
                        badge.enabled = cell.isOccupied && cell.hasMysteryShard;
                    }
                }
            }
        }

        public bool TryScreenToGridOrigin(Vector2 screenPosition, Camera uiCamera, PolyominoShape shape, out Vector2Int origin)
        {
            origin = Vector2Int.zero;
            if (grid == null || shape == null) return false;

            RectTransform container = GridContainer;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(container, screenPosition, uiCamera, out Vector2 localPoint))
            {
                return false;
            }

            Rect rect = container.rect;
            if (rect.width <= 0f || rect.height <= 0f) return false;

            float normalizedX = (localPoint.x - rect.xMin) / rect.width;
            float normalizedY = (localPoint.y - rect.yMin) / rect.height;

            // Allow a slight half-shape margin around the board edge so edge placements feel forgiving.
            if (normalizedX < -0.25f || normalizedX > 1.25f || normalizedY < -0.25f || normalizedY > 1.25f)
            {
                return false;
            }

            float centerCellX = (normalizedX * grid.Width) - (shape.Width * 0.5f);
            float centerCellY = (normalizedY * grid.Height) - (shape.Height * 0.5f);

            origin = new Vector2Int(Mathf.RoundToInt(centerCellX), Mathf.RoundToInt(centerCellY));
            return true;
        }

        public void ShowPreview(QueuedBlock block, Vector2Int origin)
        {
            if (grid == null || cellImages == null || block.IsEmpty) return;

            RefreshBoard();
            isPreviewActive = true;

            LineClearPreview preview = grid.PreviewPlacement(block, origin);
            Color ghostColor = preview.isValid ? validGhostColor : invalidGhostColor;

            if (preview.isValid)
            {
                for (int i = 0; i < preview.clearedRows.Length; i++)
                {
                    int row = preview.clearedRows[i];
                    for (int x = 0; x < grid.Width; x++)
                    {
                        cellImages[x, row].color = lineClearPreviewColor;
                    }
                }

                for (int i = 0; i < preview.clearedCols.Length; i++)
                {
                    int col = preview.clearedCols[i];
                    for (int y = 0; y < grid.Height; y++)
                    {
                        cellImages[col, y].color = lineClearPreviewColor;
                    }
                }
            }

            IReadOnlyList<Vector2Int> shapeCells = block.shape.Cells;
            for (int i = 0; i < shapeCells.Count; i++)
            {
                int targetX = origin.x + shapeCells[i].x;
                int targetY = origin.y + shapeCells[i].y;
                if (!grid.IsInBounds(targetX, targetY)) continue;

                cellImages[targetX, targetY].color = ghostColor;
            }
        }

        public void ClearPreview()
        {
            if (!isPreviewActive) return;
            RefreshBoard();
        }

        public void PlayPlacementJuice(PlacementResult result, PolyominoShape placedShape)
        {
            RefreshBoard();
            if (grid == null || cellImages == null || !result.succeeded) return;

            float placePunch = juiceConfig != null ? juiceConfig.PlacePunchScale : 1.08f;
            float popDuration = juiceConfig != null ? juiceConfig.TilePopDuration : 0.12f;

            if (placedShape != null)
            {
                IReadOnlyList<Vector2Int> cells = placedShape.Cells;
                for (int i = 0; i < cells.Count; i++)
                {
                    int x = result.origin.x + cells[i].x;
                    int y = result.origin.y + cells[i].y;
                    if (grid.IsInBounds(x, y))
                    {
                        JuiceFeedback.PlayScalePunch(this, cellImages[x, y].transform, placePunch, popDuration);
                    }
                }
            }

            for (int i = 0; i < result.clearedRows.Length; i++)
            {
                int row = result.clearedRows[i];
                for (int x = 0; x < grid.Width; x++)
                {
                    JuiceFeedback.PlayScalePunch(this, cellImages[x, row].transform, 1.22f, popDuration);
                }
            }

            for (int i = 0; i < result.clearedCols.Length; i++)
            {
                int col = result.clearedCols[i];
                for (int y = 0; y < grid.Height; y++)
                {
                    JuiceFeedback.PlayScalePunch(this, cellImages[col, y].transform, 1.22f, popDuration);
                }
            }
        }

        private void BuildCellVisuals()
        {
            RectTransform container = GridContainer;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Destroy(container.GetChild(i).gameObject);
            }

            cellImages = new UnityEngine.UI.Image[grid.Width, grid.Height];
            shardBadges = new UnityEngine.UI.Image[grid.Width, grid.Height];

            float stepX = 1f / grid.Width;
            float stepY = 1f / grid.Height;

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    GameObject cellGo = new GameObject($"Cell_{x}_{y}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    RectTransform cellRect = cellGo.GetComponent<RectTransform>();
                    cellRect.SetParent(container, false);
                    cellRect.anchorMin = new Vector2(x * stepX, y * stepY);
                    cellRect.anchorMax = new Vector2((x + 1) * stepX, (y + 1) * stepY);
                    cellRect.offsetMin = new Vector2(cellSpacing * 0.5f, cellSpacing * 0.5f);
                    cellRect.offsetMax = new Vector2(-cellSpacing * 0.5f, -cellSpacing * 0.5f);

                    UnityEngine.UI.Image tileImage = cellGo.GetComponent<UnityEngine.UI.Image>();
                    tileImage.color = emptyCellColor;
                    tileImage.raycastTarget = false;
                    cellImages[x, y] = tileImage;

                    GameObject badgeGo = new GameObject("ShardBadge", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    RectTransform badgeRect = badgeGo.GetComponent<RectTransform>();
                    badgeRect.SetParent(cellRect, false);
                    badgeRect.anchorMin = new Vector2(0.28f, 0.28f);
                    badgeRect.anchorMax = new Vector2(0.72f, 0.72f);
                    badgeRect.offsetMin = Vector2.zero;
                    badgeRect.offsetMax = Vector2.zero;
                    badgeRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

                    UnityEngine.UI.Image badgeImage = badgeGo.GetComponent<UnityEngine.UI.Image>();
                    badgeImage.color = new Color(1f, 0.94f, 0.45f, 1f);
                    badgeImage.raycastTarget = false;
                    badgeImage.enabled = false;
                    shardBadges[x, y] = badgeImage;
                }
            }
        }
    }
}
