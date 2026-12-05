using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace YokaiBlast.GridPuzzle.Tests
{
    public sealed class GridPuzzleTests
    {
        private static PolyominoShape CreateSingleCell()
        {
            return new PolyominoShape("Single_1x1", new[] { Vector2Int.zero }, Color.white);
        }

        private static PolyominoShape CreateHorizontalBar(int length)
        {
            Vector2Int[] cells = new Vector2Int[length];
            for (int i = 0; i < length; i++) cells[i] = new Vector2Int(i, 0);
            return new PolyominoShape($"Bar_{length}x1", cells, Color.cyan);
        }

        private static PolyominoShape CreateSquare2x2()
        {
            return new PolyominoShape("Square_2x2", new[]
            {
                new Vector2Int(0, 0),
                new Vector2Int(1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(1, 1)
            }, Color.yellow);
        }

        [Test]
        public void PolyominoShape_NormalizesNegativeOffsetsAndRemovesDuplicates()
        {
            PolyominoShape shape = new PolyominoShape("Shifted", new[]
            {
                new Vector2Int(-2, 3),
                new Vector2Int(-1, 3),
                new Vector2Int(-2, 3)
            }, Color.red);

            Assert.AreEqual(2, shape.Cells.Count);
            Assert.AreEqual(2, shape.Width);
            Assert.AreEqual(1, shape.Height);
            Assert.AreEqual(new Vector2Int(0, 0), shape.Cells[0]);
            Assert.AreEqual(new Vector2Int(1, 0), shape.Cells[1]);
        }

        [Test]
        public void PuzzleGrid_SimultaneousRowAndColClear_CountsIntersectionAndShardOnce()
        {
            PuzzleGrid grid = new PuzzleGrid(4, 4);
            // Fill row 0 except (3,0), and col 3 except (3,0) with one pre-existing shard at (0,0).
            grid.TrySetCell(0, 0, hasMysteryShard: true);
            grid.TrySetCell(1, 0);
            grid.TrySetCell(2, 0);
            grid.TrySetCell(3, 1);
            grid.TrySetCell(3, 2);
            grid.TrySetCell(3, 3);

            QueuedBlock block = new QueuedBlock(CreateSingleCell(), mysteryShardCellIndex: 0);

            LineClearPreview preview = grid.PreviewPlacement(block, new Vector2Int(3, 0));
            Assert.IsTrue(preview.isValid);
            Assert.AreEqual(2, preview.ClearedLineCount);
            Assert.AreEqual(7, preview.clearedCellCount);
            Assert.AreEqual(2, preview.triggeredShardCount);
            // Preview must not mutate grid state.
            Assert.IsFalse(grid.IsOccupied(3, 0));

            PlacementResult result = grid.TryPlace(block, new Vector2Int(3, 0));
            Assert.IsTrue(result.succeeded);
            Assert.AreEqual(2, result.ClearedLineCount);
            Assert.AreEqual(7, result.clearedCellCount);
            Assert.AreEqual(2, result.triggeredShardCount);
            Assert.AreEqual(16, grid.GetTotalEmptyCount());
        }

        [Test]
        public void SmartPolyominoGenerator_RespectsNormal80AndGacha95ClearRates()
        {
            // Only the 1x1 block can complete row 0 (1 empty slot left); 2x2 is valid elsewhere but cannot clear a line.
            PuzzleGrid grid = new PuzzleGrid(4, 4);
            grid.TrySetCell(0, 0);
            grid.TrySetCell(1, 0);
            grid.TrySetCell(2, 0);

            List<PolyominoShape> pool = new List<PolyominoShape>
            {
                CreateSingleCell(),
                CreateSquare2x2()
            };

            SmartPolyominoGenerator generator = new SmartPolyominoGenerator(
                pool,
                GridSettings.Default,
                new BoardOccupancyAnalyzer(),
                new System.Random(12345));

            const int sampleCount = 1000;
            int normalClears = 0;
            int gachaClears = 0;

            for (int i = 0; i < sampleCount; i++)
            {
                QueuedBlock normalBlock = generator.GenerateBlock(grid, isGacha: false);
                Assert.IsTrue(normalBlock.HasMysteryShard);
                if (normalBlock.shape.ShapeId == "Single_1x1") normalClears++;

                QueuedBlock gachaBlock = generator.GenerateBlock(grid, isGacha: true);
                Assert.IsTrue(gachaBlock.HasMysteryShard);
                if (gachaBlock.shape.ShapeId == "Single_1x1") gachaClears++;
            }

            float normalRate = normalClears / (float)sampleCount;
            float gachaRate = gachaClears / (float)sampleCount;

            Assert.That(normalRate, Is.InRange(0.75f, 0.85f), $"Expected ~0.80 normal rate, got {normalRate:F3}");
            Assert.That(gachaRate, Is.InRange(0.92f, 0.98f), $"Expected ~0.95 gacha rate, got {gachaRate:F3}");
            Assert.Greater(gachaRate, normalRate);
        }

        [Test]
        public void SmartPolyominoGenerator_FallsBackToValidShapeWhenNoClearExists()
        {
            // Fill almost the entire 4x4 board leaving only a single 1x1 pocket at (3,3), not enough to clear any line?
            // Leave (0,0) and (3,3) empty on row 0 and row 3 so only Single_1x1 fits and nothing clears a line.
            PuzzleGrid grid = new PuzzleGrid(4, 4);
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    if ((x == 0 && y == 0) || (x == 2 && y == 0) || (x == 0 && y == 2) || (x == 2 && y == 2)) continue;
                    grid.TrySetCell(x, y);
                }
            }

            List<PolyominoShape> pool = new List<PolyominoShape>
            {
                CreateSingleCell(),
                CreateSquare2x2(),
                CreateHorizontalBar(3)
            };

            SmartPolyominoGenerator generator = new SmartPolyominoGenerator(
                pool,
                GridSettings.Default,
                new BoardOccupancyAnalyzer(),
                new System.Random(7));

            QueuedBlock generated = generator.GenerateBlock(grid, isGacha: false);
            Assert.AreEqual("Single_1x1", generated.shape.ShapeId);
            Assert.IsTrue(grid.HasAnyValidPlacement(generated.shape));
        }

        [Test]
        public void BlockQueueController_EnforcesMaxThreeRerollsAndInputLock()
        {
            PuzzleGrid grid = new PuzzleGrid(8, 8);
            List<PolyominoShape> pool = new List<PolyominoShape>
            {
                CreateSingleCell(),
                CreateHorizontalBar(2),
                CreateSquare2x2()
            };

            GridSettings settings = GridSettings.Default;
            SmartPolyominoGenerator generator = new SmartPolyominoGenerator(pool, settings, random: new System.Random(99));
            BlockQueueController controller = new BlockQueueController(grid, generator, settings);

            int rerollEvents = 0;
            controller.OnRerolled += _ => rerollEvents++;
            controller.InitializeRound();

            Assert.AreEqual(3, controller.RemainingRerolls);
            Assert.IsTrue(controller.CanReroll);

            // Disabling input must block reroll and placement.
            controller.SetInputAllowed(false);
            Assert.IsFalse(controller.CanReroll);
            Assert.IsFalse(controller.TryReroll());
            Assert.IsFalse(controller.TryPlaceFromSlot(0, Vector2Int.zero, out _));

            // Re-enable input and consume all 3 rerolls.
            controller.SetInputAllowed(true);
            Assert.IsTrue(controller.TryReroll());
            Assert.IsTrue(controller.TryReroll());
            Assert.IsTrue(controller.TryReroll());
            Assert.AreEqual(0, controller.RemainingRerolls);
            Assert.AreEqual(3, rerollEvents);
            Assert.IsFalse(controller.CanReroll);
            Assert.IsFalse(controller.TryReroll());

            // Placing all 3 slots must auto-refill the queue.
            Assert.IsTrue(controller.TryPlaceFromSlot(0, new Vector2Int(0, 0), out _));
            Assert.IsTrue(controller.TryPlaceFromSlot(1, new Vector2Int(0, 3), out _));
            Assert.IsTrue(controller.TryPlaceFromSlot(2, new Vector2Int(4, 0), out _));
            Assert.IsFalse(controller.Slots[0].IsEmpty);
            Assert.IsFalse(controller.Slots[1].IsEmpty);
            Assert.IsFalse(controller.Slots[2].IsEmpty);
        }

        [Test]
        public void SmartPolyominoGenerator_SeedsInitialBoardLikeBlockBlastWithoutPreCompletedLines()
        {
            PuzzleGrid grid = new PuzzleGrid(8, 8);
            List<PolyominoShape> pool = new List<PolyominoShape>
            {
                CreateSingleCell(),
                CreateHorizontalBar(2),
                CreateHorizontalBar(3),
                CreateSquare2x2()
            };

            GridSettings settings = new GridSettings(8, 8, 3, 3, 0.80f, 0.95f, true, initialBoardFillRatio: 0.25f, initialMysteryShardCount: 2);
            SmartPolyominoGenerator generator = new SmartPolyominoGenerator(pool, settings, random: new System.Random(2026));
            BlockQueueController controller = new BlockQueueController(grid, generator, settings);

            controller.InitializeRound(seedInitialBoard: true);

            int occupied = (grid.Width * grid.Height) - grid.GetTotalEmptyCount();
            Assert.That(occupied, Is.InRange(12, 24), $"Expected ~16 pre-seeded cells, got {occupied}");

            // No row or column may start already full.
            for (int y = 0; y < grid.Height; y++) Assert.GreaterOrEqual(grid.GetRowEmptyCount(y), 1);
            for (int x = 0; x < grid.Width; x++) Assert.GreaterOrEqual(grid.GetColEmptyCount(x), 1);

            int shardCount = 0;
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (grid.GetCell(x, y).hasMysteryShard) shardCount++;
                }
            }

            Assert.AreEqual(2, shardCount);
            Assert.IsTrue(controller.HasAnyPlayableMove());
        }

        [Test]
        public void TutorialRound_SeedsTopRowGapEnforcesSingleTargetPlacementAndResumesNormalQueue()
        {
            PuzzleGrid grid = new PuzzleGrid(8, 8);
            List<PolyominoShape> pool = new List<PolyominoShape>
            {
                CreateSingleCell(),
                CreateHorizontalBar(2),
                CreateHorizontalBar(3),
                CreateSquare2x2()
            };

            GridSettings settings = new GridSettings(8, 8, 3, 3, 0.80f, 0.95f, true, initialBoardFillRatio: 0.25f, initialMysteryShardCount: 2);
            SmartPolyominoGenerator generator = new SmartPolyominoGenerator(pool, settings, random: new System.Random(1234));
            BlockQueueController controller = new BlockQueueController(grid, generator, settings);

            controller.InitializeTutorialRound(out Vector2Int targetCell);

            // Top row must have exactly 1 empty cell (targetCell), and no line may start already full.
            Assert.AreEqual(grid.Height - 1, targetCell.y);
            Assert.AreEqual(1, grid.GetRowEmptyCount(targetCell.y));
            Assert.IsFalse(grid.IsOccupied(targetCell.x, targetCell.y));
            for (int y = 0; y < grid.Height; y++) Assert.GreaterOrEqual(grid.GetRowEmptyCount(y), 1);
            for (int x = 0; x < grid.Width; x++) Assert.GreaterOrEqual(grid.GetColEmptyCount(x), 1);

            // Queue starts empty & locked while waiting for the first enemy to enter.
            Assert.IsFalse(controller.IsInputAllowed);
            Assert.IsFalse(controller.CanReroll);
            Assert.IsTrue(controller.Slots[0].IsEmpty && controller.Slots[1].IsEmpty && controller.Slots[2].IsEmpty);

            // Reveal single tutorial block and lock placement strictly to targetCell.
            grid.RequiredPlacementOrigin = targetCell;
            controller.RevealTutorialBlock(1, new QueuedBlock(CreateSingleCell(), mysteryShardCellIndex: -1));

            Assert.IsTrue(controller.IsInputAllowed);
            Assert.IsFalse(controller.CanReroll);
            Assert.IsTrue(controller.Slots[0].IsEmpty);
            Assert.IsFalse(controller.Slots[1].IsEmpty);
            Assert.IsTrue(controller.Slots[2].IsEmpty);

            // Any empty cell other than targetCell must be rejected.
            Vector2Int wrongCell = new Vector2Int(0, 0);
            for (int y = 0; y < grid.Height - 1; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (!grid.IsOccupied(x, y)) { wrongCell = new Vector2Int(x, y); break; }
                }
            }
            Assert.IsFalse(grid.PreviewPlacement(controller.Slots[1], wrongCell).isValid);
            Assert.IsFalse(controller.TryPlaceFromSlot(1, wrongCell, out _));

            // Dropping on targetCell clears the top row, unlocks placement & reroll, and refills 3 normal blocks.
            Assert.IsTrue(grid.PreviewPlacement(controller.Slots[1], targetCell).isValid);
            Assert.IsTrue(controller.TryPlaceFromSlot(1, targetCell, out PlacementResult placed));
            Assert.IsTrue(placed.succeeded);
            Assert.GreaterOrEqual(placed.ClearedLineCount, 1);
            Assert.IsNull(grid.RequiredPlacementOrigin);
            Assert.IsTrue(controller.CanReroll);
            Assert.IsFalse(controller.Slots[0].IsEmpty);
            Assert.IsFalse(controller.Slots[1].IsEmpty);
            Assert.IsFalse(controller.Slots[2].IsEmpty);
        }

        [Test]
        public void PolyominoShape_AppendUniqueRotations_GeneratesDistinctOrientationsWithoutDuplicates()
        {
            PolyominoShape[] baseShapes =
            {
                CreateSingleCell(),
                CreateHorizontalBar(2),
                CreateHorizontalBar(3),
                CreateSquare2x2(),
                new PolyominoShape("L3", new[] { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 0) }, Color.white),
                new PolyominoShape("T4", new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(1, 1) }, Color.white),
                new PolyominoShape("S4", new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(2, 1) }, Color.white),
                new PolyominoShape("Z4", new[] { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(2, 0) }, Color.white)
            };

            List<PolyominoShape> pool = new List<PolyominoShape>();
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < baseShapes.Length; i++)
            {
                baseShapes[i].AppendUniqueRotations(pool, seen);
            }

            // 1 (Dot) + 2 (I2) + 2 (I3) + 1 (O2) + 4 (L3) + 4 (T4) + 2 (S4) + 2 (Z4) = 18 unique shapes.
            Assert.AreEqual(18, pool.Count);

            // Re-adding an already-rotated duplicate must not inflate the pool.
            baseShapes[1].Rotate90("Dup_I2").AppendUniqueRotations(pool, seen);
            Assert.AreEqual(18, pool.Count);
        }
    }
}
