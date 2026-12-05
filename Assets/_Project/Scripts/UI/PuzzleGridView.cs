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

        [Header("Board & Block Visual")]
        [SerializeField] private UnityEngine.UI.Image boardImage;
        [SerializeField] private Sprite boardSprite;
        [SerializeField] private Sprite blockTileSheet;
        [SerializeField, Min(1)] private int blockTileVariants = 5;
        [SerializeField] private Sprite gooeyBoomShardSprite;

        private static readonly Color DefaultShardBadgeColor = new Color(1f, 0.94f, 0.45f, 1f);

        [Header("Cell Palette")]
        [SerializeField] private Color emptyCellColor = new Color(0.20f, 0.24f, 0.34f, 0.98f);
        [SerializeField] private Color occupiedCellColor = new Color(0.8235f, 0.6588f, 0.549f, 1f);
        [SerializeField] private Color shardCellColor = new Color(0.68f, 0.36f, 0.96f, 1f);
        [SerializeField] private Color validGhostColor = new Color(0.32f, 0.88f, 0.52f, 0.65f);
        [SerializeField] private Color invalidGhostColor = new Color(0.92f, 0.28f, 0.30f, 0.65f);
        [SerializeField] private Color lineClearPreviewColor = new Color(1f, 0.85f, 0.25f, 0.92f);

        private PuzzleGrid grid;
        private JuiceConfigSO juiceConfig;
        private UnityEngine.UI.Image[,] cellImages;
        private UnityEngine.UI.Image[,] shardBadges;
        private Color[,] cellColors;
        private int[,] cellVariants;
        private Sprite[] slicedTiles;
        private Sprite slicedSource;
        private int slicedCount;
        private bool isPreviewActive;

        public RectTransform GridContainer => gridContainer != null ? gridContainer : (RectTransform)transform;
        private bool HasBoardSprite => boardSprite != null && boardImage != null;
        // Keep empty tiles transparent when a board sprite draws the grid underneath.
        private Color EmptyCellDisplayColor => HasBoardSprite ? Color.clear : emptyCellColor;

        private void Awake()
        {
            ApplyBoardVisual();
        }

        private void OnValidate()
        {
            ApplyBoardVisual();
        }

        private void OnDestroy()
        {
            if (grid != null) grid.OnPendingLinesResolved -= HandlePendingLinesResolved;
            ClearSlicedTiles();
        }

        public void Initialize(PuzzleGrid puzzleGrid, JuiceConfigSO config)
        {
            if (grid != null) grid.OnPendingLinesResolved -= HandlePendingLinesResolved;
            grid = puzzleGrid;
            if (grid != null) grid.OnPendingLinesResolved += HandlePendingLinesResolved;
            juiceConfig = config;
            ApplyBoardVisual();
            BuildCellVisuals();
            RefreshBoard();
        }

        /// <summary>
        /// Assigns or clears the board background sprite at runtime (e.g. per-stage board skin).
        /// </summary>
        public void SetBoardSprite(Sprite sprite)
        {
            boardSprite = sprite;
            ApplyBoardVisual(clearWhenNull: true);
            RefreshBoard();
        }

        /// <summary>
        /// Returns one tile variant from the horizontal block strip (reusable for 1x1, 1x5, or any 1xN sheet).
        /// </summary>
        public Sprite GetBlockTileSprite(int variantIndex)
        {
            Sprite[] tiles = ResolveBlockTiles();
            if (tiles == null || tiles.Length == 0) return null;
            return tiles[((variantIndex % tiles.Length) + tiles.Length) % tiles.Length];
        }

        public Sprite GetSkillShardSprite(SkillType skill)
        {
            return skill == SkillType.GooeyBoom ? gooeyBoomShardSprite : null;
        }

        public static void ApplyShardBadgeVisual(UnityEngine.UI.Image image, Sprite icon, Color fallbackColor)
        {
            if (image == null) return;

            if (icon != null)
            {
                image.sprite = icon;
                image.color = Color.white;
                image.preserveAspect = true;
                image.rectTransform.localRotation = Quaternion.identity;
            }
            else
            {
                image.sprite = null;
                image.color = fallbackColor;
                image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
        }

        /// <summary>
        /// Picks a random tile variant index from the configured block strip.
        /// </summary>
        public int PickRandomTileVariant()
        {
            Sprite[] tiles = ResolveBlockTiles();
            return tiles != null && tiles.Length > 1 ? Random.Range(0, tiles.Length) : 0;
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

                    if (!cell.isOccupied)
                    {
                        if (cellColors != null) cellColors[x, y] = Color.clear;
                        if (cellVariants != null) cellVariants[x, y] = -1;
                    }
                    else if (cellVariants != null && cellVariants[x, y] < 0)
                    {
                        cellVariants[x, y] = PickRandomTileVariant();
                    }

                    if (tile != null)
                    {
                        tile.sprite = cell.isOccupied && cellVariants != null
                            ? GetBlockTileSprite(cellVariants[x, y])
                            : null;
                        Color placedColor = cellColors != null && cellColors[x, y].a > 0f ? cellColors[x, y] : occupiedCellColor;
                        tile.color = !cell.isOccupied
                            ? EmptyCellDisplayColor
                            : (cell.hasMysteryShard ? shardCellColor : placedColor);
                    }

                    if (badge != null)
                    {
                        bool showShard = cell.isOccupied && cell.hasMysteryShard;
                        badge.enabled = showShard;
                        if (showShard)
                        {
                            Sprite icon = GetSkillShardSprite(cell.shardSkill);
                            ApplyShardBadgeVisual(badge, icon, DefaultShardBadgeColor);
                            float min = icon != null ? 0.14f : 0.28f;
                            float max = icon != null ? 0.86f : 0.72f;
                            badge.rectTransform.anchorMin = new Vector2(min, min);
                            badge.rectTransform.anchorMax = new Vector2(max, max);
                        }
                    }
                }
            }
            HighlightPendingLines();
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

            origin = new Vector2Int(Mathf.FloorToInt(centerCellX + 0.5f), Mathf.FloorToInt(centerCellY + 0.5f));
            return true;
        }

        public bool HasAnyPlacement(IReadOnlyList<QueuedBlock> blocks)
        {
            if (grid == null || blocks == null) return true;

            bool anyBlock = false;
            for (int i = 0; i < blocks.Count; i++)
            {
                QueuedBlock block = blocks[i];
                if (block.IsEmpty) continue;
                anyBlock = true;

                int maxX = grid.Width - block.shape.Width;
                int maxY = grid.Height - block.shape.Height;
                for (int y = 0; y <= maxY; y++)
                {
                    for (int x = 0; x <= maxX; x++)
                    {
                        if (grid.PreviewPlacement(block, new Vector2Int(x, y)).isValid) return true;
                    }
                }
            }

            return !anyBlock;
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

                UnityEngine.UI.Image tile = cellImages[targetX, targetY];
                tile.sprite = GetBlockTileSprite(i);
                tile.color = ghostColor;
            }
        }

        public void ClearPreview()
        {
            if (!isPreviewActive) return;
            RefreshBoard();
        }

        public void PlayPlacementJuice(PlacementResult result, PolyominoShape placedShape)
        {
            if (grid != null && cellColors != null && result.succeeded && placedShape != null)
            {
                IReadOnlyList<Vector2Int> cells = placedShape.Cells;
                for (int i = 0; i < cells.Count; i++)
                {
                    int x = result.origin.x + cells[i].x;
                    int y = result.origin.y + cells[i].y;
                    if (grid.IsOccupied(x, y)) cellColors[x, y] = placedShape.BlockColor;
                }
            }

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
            cellColors = new Color[grid.Width, grid.Height];
            cellVariants = new int[grid.Width, grid.Height];

            float stepX = 1f / grid.Width;
            float stepY = 1f / grid.Height;

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    cellVariants[x, y] = -1;
                    GameObject cellGo = new GameObject($"Cell_{x}_{y}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    RectTransform cellRect = cellGo.GetComponent<RectTransform>();
                    cellRect.SetParent(container, false);
                    cellRect.anchorMin = new Vector2(x * stepX, y * stepY);
                    cellRect.anchorMax = new Vector2((x + 1) * stepX, (y + 1) * stepY);
                    cellRect.offsetMin = new Vector2(cellSpacing * 0.5f, cellSpacing * 0.5f);
                    cellRect.offsetMax = new Vector2(-cellSpacing * 0.5f, -cellSpacing * 0.5f);

                    UnityEngine.UI.Image tileImage = cellGo.GetComponent<UnityEngine.UI.Image>();
                    tileImage.color = EmptyCellDisplayColor;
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
                    badgeImage.color = DefaultShardBadgeColor;
                    badgeImage.raycastTarget = false;
                    badgeImage.enabled = false;
                    shardBadges[x, y] = badgeImage;
                }
            }
        }

        private void ApplyBoardVisual(bool clearWhenNull = false)
        {
            if (boardImage == null) boardImage = GetComponent<UnityEngine.UI.Image>();
            if (boardImage == null) return;

            if (boardSprite != null)
            {
                if (boardImage.sprite != boardSprite) boardImage.sprite = boardSprite;
                if (boardImage.color != Color.white) boardImage.color = Color.white;
                if (boardImage.type != UnityEngine.UI.Image.Type.Simple) boardImage.type = UnityEngine.UI.Image.Type.Simple;
            }
            else if (clearWhenNull)
            {
                boardImage.sprite = null;
            }
        }

        private Sprite[] ResolveBlockTiles()
        {
            if (blockTileSheet == null || blockTileSheet.texture == null) return null;

            int count = Mathf.Max(1, blockTileVariants);
            if (slicedTiles != null && slicedSource == blockTileSheet && slicedCount == count) return slicedTiles;

            ClearSlicedTiles();
            slicedSource = blockTileSheet;
            slicedCount = count;

            if (count == 1)
            {
                slicedTiles = new[] { blockTileSheet };
                return slicedTiles;
            }

            Rect rect = blockTileSheet.rect;
            if (rect.width < count) return null;

            float cellW = rect.width / count;
            slicedTiles = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                float x0 = Mathf.Round(rect.x + (i * cellW));
                float x1 = i == count - 1 ? rect.xMax : Mathf.Round(rect.x + ((i + 1) * cellW));
                slicedTiles[i] = Sprite.Create(
                    blockTileSheet.texture,
                    Rect.MinMaxRect(x0, rect.y, x1, rect.yMax),
                    new Vector2(0.5f, 0.5f),
                    blockTileSheet.pixelsPerUnit);
            }

            return slicedTiles;
        }

        private void ClearSlicedTiles()
        {
            if (slicedTiles != null)
            {
                for (int i = 0; i < slicedTiles.Length; i++)
                {
                    if (slicedTiles[i] != null && slicedTiles[i] != slicedSource) Destroy(slicedTiles[i]);
                }
            }

            slicedTiles = null;
            slicedSource = null;
            slicedCount = 0;
        }

        private void HandlePendingLinesResolved(PlacementResult result)
        {
            PlayPlacementJuice(result, null);
        }

        private void HighlightPendingLines()
        {
            if (grid == null || !grid.HasPendingLines) return;

            for (int y = 0; y < grid.Height; y++)
            {
                if (grid.GetRowEmptyCount(y) != 0) continue;
                for (int x = 0; x < grid.Width; x++) cellImages[x, y].color = lineClearPreviewColor;
            }

            for (int x = 0; x < grid.Width; x++)
            {
                if (grid.GetColEmptyCount(x) != 0) continue;
                for (int y = 0; y < grid.Height; y++) cellImages[x, y].color = lineClearPreviewColor;
            }
        }
    }
}
