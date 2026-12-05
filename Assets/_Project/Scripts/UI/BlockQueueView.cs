using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using YokaiBlast.Core;
using YokaiBlast.GridPuzzle;

namespace YokaiBlast.UI
{
    public sealed class BlockQueueView : MonoBehaviour
    {
        [SerializeField] private DraggableBlockSlot[] slotViews;
        [SerializeField] private UnityEngine.UI.Button rerollButton;
        [SerializeField] private TMP_Text rerollButtonLabel;

        private BlockQueueController queueController;
        private PuzzleGridView gridView;
        private JuiceConfigSO juiceConfig;
        private UnityEngine.UI.Image rerollGlowRing;
        private bool isStuck;

        public event Action OnBlockPicked;
        public event Action<PlacementResult, PolyominoShape> OnBlockPlaced;
        public event Action OnBlockDragEnded;

        public RectTransform GetSlotRect(int slotIndex)
        {
            if (slotViews == null || slotIndex < 0 || slotIndex >= slotViews.Length || slotViews[slotIndex] == null) return null;
            return slotViews[slotIndex].transform as RectTransform;
        }

        private static readonly Color RerollGlowColor = new Color(1f, 0.84f, 0.24f, 1f);

        private void Update()
        {
            UpdateRerollGlow();
        }

        private void HandleStuckStateChanged(bool stuck)
        {
            isStuck = stuck;
        }

        private void EnsureRerollGlow()
        {
            if (rerollGlowRing != null || rerollButton == null || rerollButton.transform.parent == null) return;

            UnityEngine.UI.Image source = rerollButton.targetGraphic as UnityEngine.UI.Image;
            RectTransform btnRect = rerollButton.GetComponent<RectTransform>();

            GameObject go = new GameObject("RerollGlowOutline", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(rerollButton.transform.parent, false);
            rect.SetSiblingIndex(rerollButton.transform.GetSiblingIndex()); // di belakang tombol
            rect.anchorMin = btnRect.anchorMin;
            rect.anchorMax = btnRect.anchorMax;
            rect.pivot = btnRect.pivot;
            rect.anchoredPosition = btnRect.anchoredPosition;
            rect.sizeDelta = btnRect.sizeDelta + new Vector2(24f, 24f);

            rerollGlowRing = go.GetComponent<UnityEngine.UI.Image>();
            if (source != null)
            {
                rerollGlowRing.sprite = source.sprite;
                rerollGlowRing.type = source.type;
            }
            rerollGlowRing.raycastTarget = false;
            rerollGlowRing.enabled = false;
        }

        private void UpdateRerollGlow()
        {
            EnsureRerollGlow();
            if (rerollGlowRing == null) return;

            if (!isStuck)
            {
                if (rerollGlowRing.enabled)
                {
                    rerollGlowRing.enabled = false;
                    rerollButton.transform.localScale = Vector3.one;
                }
                return;
            }

            rerollGlowRing.enabled = true;
            float pulse = 0.5f + (0.5f * Mathf.Sin(Time.unscaledTime * 5f));
            Color glow = RerollGlowColor;
            glow.a = Mathf.Lerp(0.65f, 1f, pulse);
            rerollGlowRing.color = glow;

            Vector3 scale = Vector3.one * Mathf.Lerp(1f, 1.06f, pulse);
            rerollButton.transform.localScale = scale;
            rerollGlowRing.rectTransform.localScale = scale * Mathf.Lerp(1f, 1.04f, pulse);
        }

        public void ConfigureReferences(DraggableBlockSlot[] slots, UnityEngine.UI.Button rerollBtn, TMP_Text rerollLabel)
        {
            slotViews = slots;
            rerollButton = rerollBtn;
            rerollButtonLabel = rerollLabel;
        }

        public void Bind(BlockQueueController controller, PuzzleGridView targetGridView, JuiceConfigSO config)
        {
            Unbind();

            queueController = controller;
            gridView = targetGridView;
            juiceConfig = config;

            if (slotViews != null)
            {
                for (int i = 0; i < slotViews.Length; i++)
                {
                    if (slotViews[i] == null) continue;
                    slotViews[i].Configure(i, gridView, juiceConfig);
                    slotViews[i].OnDragStarted += HandleDragStarted;
                    slotViews[i].OnDropRequested += HandleDropRequested;
                    slotViews[i].OnDragEnded += HandleDragEnded;
                }
            }

            if (rerollButton != null)
            {
                rerollButton.onClick.RemoveListener(HandleRerollClicked);
                rerollButton.onClick.AddListener(HandleRerollClicked);
            }

            if (queueController != null)
            {
                queueController.OnQueueChanged += HandleQueueChanged;
                queueController.OnRerollCountChanged += HandleRerollCountChanged;
                queueController.OnRerollAvailabilityChanged += HandleRerollAvailabilityChanged;
                queueController.OnRerolled += HandleRerolled;
                queueController.OnStuckStateChanged += HandleStuckStateChanged;

                HandleQueueChanged(queueController.Slots);
                HandleRerollCountChanged(queueController.RemainingRerolls, queueController.MaxRerolls);
                HandleRerollAvailabilityChanged(queueController.CanReroll);
                isStuck = false;
            }
        }

        public void Unbind()
        {
            if (slotViews != null)
            {
                for (int i = 0; i < slotViews.Length; i++)
                {
                    if (slotViews[i] == null) continue;
                    slotViews[i].OnDragStarted -= HandleDragStarted;
                    slotViews[i].OnDropRequested -= HandleDropRequested;
                    slotViews[i].OnDragEnded -= HandleDragEnded;
                }
            }

            if (queueController != null)
            {
                queueController.OnQueueChanged -= HandleQueueChanged;
                queueController.OnRerollCountChanged -= HandleRerollCountChanged;
                queueController.OnRerollAvailabilityChanged -= HandleRerollAvailabilityChanged;
                queueController.OnRerolled -= HandleRerolled;
                queueController.OnStuckStateChanged -= HandleStuckStateChanged;
                queueController = null;
            }
            isStuck = false;
            if (rerollGlowRing != null) rerollGlowRing.enabled = false;
            if (rerollButton != null) rerollButton.transform.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void HandleDragStarted(int slotIndex)
        {
            OnBlockPicked?.Invoke();
        }

        private void HandleDragEnded(int slotIndex)
        {
            OnBlockDragEnded?.Invoke();
        }

        private void HandleDropRequested(int slotIndex, Vector2Int origin)
        {
            if (queueController == null || slotIndex < 0 || slotIndex >= queueController.Slots.Count) return;

            PolyominoShape placedShape = queueController.Slots[slotIndex].shape;
            if (queueController.TryPlaceFromSlot(slotIndex, origin, out PlacementResult result))
            {
                if (gridView != null)
                {
                    gridView.PlayPlacementJuice(result, placedShape);
                }

                OnBlockPlaced?.Invoke(result, placedShape);
            }
        }

        private void HandleRerollClicked()
        {
            queueController?.TryReroll();
        }

        private void HandleQueueChanged(IReadOnlyList<QueuedBlock> slots)
        {
            if (slotViews == null || slots == null) return;

            for (int i = 0; i < slotViews.Length; i++)
            {
                if (slotViews[i] == null) continue;
                QueuedBlock block = i < slots.Count ? slots[i] : default;
                bool becamePopulated = slotViews[i].IsEmpty && !block.IsEmpty;
                slotViews[i].SetBlock(block, playPop: becamePopulated);
            }
        }

        private void HandleRerolled(int remaining)
        {
            if (slotViews == null || queueController == null) return;

            for (int i = 0; i < slotViews.Length && i < queueController.Slots.Count; i++)
            {
                if (slotViews[i] != null)
                {
                    slotViews[i].SetBlock(queueController.Slots[i], playPop: true);
                }
            }

            if (rerollButton != null)
            {
                JuiceFeedback.PlayScalePunch(this, rerollButton.transform, 1.12f, 0.14f);
            }
        }

        private void HandleRerollCountChanged(int remaining, int max)
        {
            if (rerollButtonLabel != null)
            {
                rerollButtonLabel.text = $"Reroll ({remaining}/{max})";
            }
        }

        private void HandleRerollAvailabilityChanged(bool canReroll)
        {
            if (rerollButton != null)
            {
                rerollButton.interactable = canReroll;
            }
        }
    }
}
