using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using YokaiBlast.Core;
using YokaiBlast.GridPuzzle;

namespace YokaiBlast.UI
{
    public sealed class DraggableBlockSlot : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private RectTransform shapeVisualRoot;
        [SerializeField] private float miniCellSize = 24f;
        [SerializeField] private float miniCellGap = 3f;
        [SerializeField] private Color shardHighlightColor = new Color(1f, 0.92f, 0.35f, 1f);
        // Canvas-space offset from pointer (keep zero for mouse; raise Y for touch if needed).
        [SerializeField] private Vector2 dragOffset = Vector2.zero;

        private int slotIndex;
        private QueuedBlock currentBlock;
        private PuzzleGridView gridView;
        private JuiceConfigSO juiceConfig;
        private Canvas rootCanvas;
        private Vector2 restAnchoredPos;
        private bool isDragging;
        private bool hasValidOrigin;
        private Vector2Int hoveredOrigin;

        public bool IsEmpty => currentBlock.IsEmpty;

        public event Action<int> OnDragStarted;
        public event Action<int, Vector2Int> OnDropRequested;
        public event Action<int> OnDragEnded;

        public void Configure(int index, PuzzleGridView targetGridView, JuiceConfigSO config)
        {
            slotIndex = index;
            gridView = targetGridView;
            juiceConfig = config;
            rootCanvas = GetComponentInParent<Canvas>();

            if (shapeVisualRoot == null)
            {
                GameObject visualGo = new GameObject("ShapeVisual", typeof(RectTransform));
                shapeVisualRoot = visualGo.GetComponent<RectTransform>();
                shapeVisualRoot.SetParent(transform, false);
                shapeVisualRoot.anchorMin = new Vector2(0.5f, 0.5f);
                shapeVisualRoot.anchorMax = new Vector2(0.5f, 0.5f);
                shapeVisualRoot.pivot = new Vector2(0.5f, 0.5f);
            }

            restAnchoredPos = shapeVisualRoot.anchoredPosition;
        }

        public void SetBlock(QueuedBlock block, bool playPop = false)
        {
            currentBlock = block;
            isDragging = false;
            RebuildShapeVisual();

            if (playPop && !block.IsEmpty && shapeVisualRoot != null)
            {
                float duration = juiceConfig != null ? juiceConfig.TilePopDuration : 0.14f;
                JuiceFeedback.PlayScalePunch(this, shapeVisualRoot, 1.15f, duration);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (currentBlock.IsEmpty || shapeVisualRoot == null) return;

            float liftScale = juiceConfig != null ? juiceConfig.DragLiftScale : 1.12f;
            shapeVisualRoot.localScale = Vector3.one * liftScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!isDragging) ResetVisualTransform();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (currentBlock.IsEmpty || shapeVisualRoot == null) return;

            isDragging = true;
            hasValidOrigin = false;
            float liftScale = juiceConfig != null ? juiceConfig.DragLiftScale : 1.12f;
            shapeVisualRoot.localScale = Vector3.one * liftScale;
            OnDragStarted?.Invoke(slotIndex);
            UpdateDragVisual(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || currentBlock.IsEmpty) return;
            UpdateDragVisual(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!isDragging) return;

            UpdateDragVisual(eventData);
            isDragging = false;
            ResetVisualTransform();
            gridView?.ClearPreview();

            if (hasValidOrigin)
            {
                OnDropRequested?.Invoke(slotIndex, hoveredOrigin);
            }

            OnDragEnded?.Invoke(slotIndex);
        }

        private void UpdateDragVisual(PointerEventData eventData)
        {
            if (shapeVisualRoot == null || !(transform is RectTransform slotRect)) return;

            Camera uiCamera = ResolveUiCamera(eventData);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(slotRect, eventData.position, uiCamera, out Vector2 localPoint))
            {
                shapeVisualRoot.localPosition = new Vector3(localPoint.x + dragOffset.x, localPoint.y + dragOffset.y, 0f);
            }

            if (gridView == null) return;

            // Project the dragged visual's world center so grid preview always matches it at any Canvas scale.
            Vector2 targetScreenPos = RectTransformUtility.WorldToScreenPoint(uiCamera, shapeVisualRoot.position);
            hasValidOrigin = gridView.TryScreenToGridOrigin(targetScreenPos, uiCamera, currentBlock.shape, out hoveredOrigin);

            if (hasValidOrigin) gridView.ShowPreview(currentBlock, hoveredOrigin);
            else gridView.ClearPreview();
        }

        private Camera ResolveUiCamera(PointerEventData eventData)
        {
            if (eventData != null && eventData.pressEventCamera != null) return eventData.pressEventCamera;
            if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
            Canvas canvas = rootCanvas != null ? rootCanvas.rootCanvas : null;
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        }

        private void ResetVisualTransform()
        {
            if (shapeVisualRoot == null) return;
            shapeVisualRoot.anchoredPosition = restAnchoredPos;
            shapeVisualRoot.localScale = Vector3.one;
        }

        private void RebuildShapeVisual()
        {
            if (shapeVisualRoot == null) return;

            for (int i = shapeVisualRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(shapeVisualRoot.GetChild(i).gameObject);
            }

            ResetVisualTransform();

            if (currentBlock.IsEmpty) return;

            PolyominoShape shape = currentBlock.shape;
            IReadOnlyList<Vector2Int> cells = shape.Cells;
            float stride = miniCellSize + miniCellGap;
            float offsetX = ((shape.Width - 1) * stride) * 0.5f;
            float offsetY = ((shape.Height - 1) * stride) * 0.5f;

            for (int i = 0; i < cells.Count; i++)
            {
                GameObject tileGo = new GameObject($"MiniCell_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                RectTransform tileRect = tileGo.GetComponent<RectTransform>();
                tileRect.SetParent(shapeVisualRoot, false);
                tileRect.sizeDelta = new Vector2(miniCellSize, miniCellSize);
                tileRect.anchoredPosition = new Vector2((cells[i].x * stride) - offsetX, (cells[i].y * stride) - offsetY);

                UnityEngine.UI.Image tileImage = tileGo.GetComponent<UnityEngine.UI.Image>();
                tileImage.sprite = gridView != null ? gridView.GetBlockTileSprite(gridView.PickRandomTileVariant()) : null;
                tileImage.color = shape.BlockColor;
                tileImage.raycastTarget = false;

                if (currentBlock.IsMysteryShardCell(i))
                {
                    GameObject shardGo = new GameObject("ShardMarker", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    RectTransform shardRect = shardGo.GetComponent<RectTransform>();
                    shardRect.SetParent(tileRect, false);
                    shardRect.sizeDelta = new Vector2(miniCellSize * 0.45f, miniCellSize * 0.45f);
                    shardRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

                    UnityEngine.UI.Image shardImage = shardGo.GetComponent<UnityEngine.UI.Image>();
                    shardImage.color = shardHighlightColor;
                    shardImage.raycastTarget = false;
                }
            }
        }
    }
}
