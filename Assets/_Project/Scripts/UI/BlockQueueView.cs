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

        public event Action OnBlockPicked;
        public event Action<PlacementResult, PolyominoShape> OnBlockPlaced;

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

                HandleQueueChanged(queueController.Slots);
                HandleRerollCountChanged(queueController.RemainingRerolls, queueController.MaxRerolls);
                HandleRerollAvailabilityChanged(queueController.CanReroll);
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
                }
            }

            if (queueController != null)
            {
                queueController.OnQueueChanged -= HandleQueueChanged;
                queueController.OnRerollCountChanged -= HandleRerollCountChanged;
                queueController.OnRerollAvailabilityChanged -= HandleRerollAvailabilityChanged;
                queueController.OnRerolled -= HandleRerolled;
                queueController = null;
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void HandleDragStarted(int slotIndex)
        {
            OnBlockPicked?.Invoke();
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
                slotViews[i].SetBlock(block, playPop: false);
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
