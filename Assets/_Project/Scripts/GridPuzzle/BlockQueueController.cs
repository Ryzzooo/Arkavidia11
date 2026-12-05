using System;
using System.Collections.Generic;
using UnityEngine;

namespace YokaiBlast.GridPuzzle
{
    public sealed class BlockQueueController
    {
        private readonly PuzzleGrid grid;
        private readonly SmartPolyominoGenerator generator;
        private readonly QueuedBlock[] slots;
        private readonly int maxRerolls;

        private int remainingRerolls;
        private bool isInputAllowed = true;
        private bool isRerollLocked;
        private bool lastStuckState;

        public IReadOnlyList<QueuedBlock> Slots => slots;
        public int RemainingRerolls => remainingRerolls;
        public int MaxRerolls => maxRerolls;
        public bool IsInputAllowed => isInputAllowed;
        public bool CanReroll => isInputAllowed && !isRerollLocked && remainingRerolls > 0 && HasAnyQueuedBlock();

        public event Action<IReadOnlyList<QueuedBlock>> OnQueueChanged;
        public event Action<int, int> OnRerollCountChanged;
        public event Action<bool> OnRerollAvailabilityChanged;
        public event Action<int> OnRerolled;
        public event Action OnNoMovesAvailable;
        public event Action<bool> OnStuckStateChanged;
        public event Action OnDeadlocked;

        public BlockQueueController(PuzzleGrid grid, SmartPolyominoGenerator generator, GridSettings settings)
        {
            this.grid = grid ?? throw new ArgumentNullException(nameof(grid));
            this.generator = generator ?? throw new ArgumentNullException(nameof(generator));
            maxRerolls = settings.maxRerolls;
            slots = new QueuedBlock[settings.queueSize];
            remainingRerolls = maxRerolls;
        }

        public void InitializeRound(bool seedInitialBoard = false)
        {
            isInputAllowed = true;
            isRerollLocked = false;
            remainingRerolls = maxRerolls;
            if (seedInitialBoard)
            {
                generator.SeedInitialBoard(grid);
            }

            FillAllSlots(isGacha: false);

            OnRerollCountChanged?.Invoke(remainingRerolls, maxRerolls);
            OnRerollAvailabilityChanged?.Invoke(CanReroll);
            OnQueueChanged?.Invoke(slots);
            CheckPlayableMoves();
        }

        public void InitializeTutorialRound(out Vector2Int targetCell)
        {
            isInputAllowed = false;
            isRerollLocked = true;
            remainingRerolls = maxRerolls;
            generator.SeedTutorialBoard(grid, out targetCell);
            Array.Clear(slots, 0, slots.Length);

            OnRerollCountChanged?.Invoke(remainingRerolls, maxRerolls);
            OnRerollAvailabilityChanged?.Invoke(CanReroll);
            OnQueueChanged?.Invoke(slots);
        }

        public void RevealTutorialBlock(int slotIndex, QueuedBlock block)
        {
            Array.Clear(slots, 0, slots.Length);
            int clampedSlot = Mathf.Clamp(slotIndex, 0, slots.Length - 1);
            slots[clampedSlot] = block;
            isInputAllowed = true;
            isRerollLocked = true;

            OnRerollAvailabilityChanged?.Invoke(CanReroll);
            OnQueueChanged?.Invoke(slots);
        }

        public void ResetRerolls()
        {
            bool previousCanReroll = CanReroll;
            remainingRerolls = maxRerolls;

            OnRerollCountChanged?.Invoke(remainingRerolls, maxRerolls);
            if (CanReroll != previousCanReroll)
            {
                OnRerollAvailabilityChanged?.Invoke(CanReroll);
            }
        }

        public void SetInputAllowed(bool allowed)
        {
            if (isInputAllowed == allowed) return;

            bool previousCanReroll = CanReroll;
            isInputAllowed = allowed;

            if (CanReroll != previousCanReroll)
            {
                OnRerollAvailabilityChanged?.Invoke(CanReroll);
            }
        }

        public void RecheckPlayableMoves()
        {
            CheckPlayableMoves();
        }

        public bool TryPlaceFromSlot(int slotIndex, Vector2Int origin, out PlacementResult result)
        {
            result = PlacementResult.Failed;
            if (!isInputAllowed || slotIndex < 0 || slotIndex >= slots.Length || slots[slotIndex].IsEmpty)
            {
                return false;
            }

            result = grid.TryPlace(slots[slotIndex], origin);
            if (!result.succeeded) return false;

            bool previousCanReroll = CanReroll;
            slots[slotIndex] = default;

            // Lift tutorial placement & reroll locks before refilling so the next batch evaluates the full board.
            if (grid.RequiredPlacementOrigin.HasValue || isRerollLocked)
            {
                grid.RequiredPlacementOrigin = null;
                isRerollLocked = false;
            }

            if (!HasAnyQueuedBlock())
            {
                FillAllSlots(isGacha: false);
            }

            OnQueueChanged?.Invoke(slots);
            if (CanReroll != previousCanReroll)
            {
                OnRerollAvailabilityChanged?.Invoke(CanReroll);
            }

            CheckPlayableMoves();
            return true;
        }

        public bool TryReroll()
        {
            if (!CanReroll) return false;

            bool previousCanReroll = CanReroll;
            remainingRerolls--;

            FillAllSlots(isGacha: true);

            OnRerolled?.Invoke(remainingRerolls);
            OnRerollCountChanged?.Invoke(remainingRerolls, maxRerolls);
            if (CanReroll != previousCanReroll)
            {
                OnRerollAvailabilityChanged?.Invoke(CanReroll);
            }

            OnQueueChanged?.Invoke(slots);
            CheckPlayableMoves();
            return true;
        }

        public bool HasAnyPlayableMove()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && grid.HasAnyValidPlacement(slots[i].shape))
                {
                    return true;
                }
            }

            return false;
        }

        private void FillAllSlots(bool isGacha)
        {
            HashSet<string> usedInBatch = new HashSet<string>();
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = generator.GenerateBlock(grid, isGacha, avoidShapeIds: usedInBatch);
                if (!slots[i].IsEmpty) usedInBatch.Add(slots[i].shape.ShapeId);
            }
        }

        private bool HasAnyQueuedBlock()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty) return true;
            }

            return false;
        }

        private void CheckPlayableMoves()
        {
            bool stuck = HasAnyQueuedBlock() && !HasAnyPlayableMove();
            if (stuck) OnNoMovesAvailable?.Invoke();

            bool shouldHint = stuck && CanReroll;
            if (shouldHint != lastStuckState)
            {
                lastStuckState = shouldHint;
                OnStuckStateChanged?.Invoke(shouldHint);
            }

            if (stuck && remainingRerolls <= 0 && !grid.HasPendingLines)
            {
                OnDeadlocked?.Invoke();
            }
        }
    }
}
