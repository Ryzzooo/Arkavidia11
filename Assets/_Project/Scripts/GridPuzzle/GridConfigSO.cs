using System.Collections.Generic;
using UnityEngine;

namespace YokaiBlast.GridPuzzle
{
    public readonly struct GridSettings
    {
        public readonly int width;
        public readonly int height;
        public readonly int queueSize;
        public readonly int maxRerolls;
        public readonly float normalLineClearChance;
        public readonly float gachaLineClearChance;
        public readonly bool guaranteeMysteryShardPerBlock;
        public readonly float initialBoardFillRatio;
        public readonly int initialMysteryShardCount;

        public static GridSettings Default => new GridSettings(8, 8, 3, 3, 0.80f, 0.95f, true, 0.25f, 2);

        public GridSettings(
            int width,
            int height,
            int queueSize,
            int maxRerolls,
            float normalLineClearChance,
            float gachaLineClearChance,
            bool guaranteeMysteryShardPerBlock,
            float initialBoardFillRatio = 0.25f,
            int initialMysteryShardCount = 2)
        {
            this.width = Mathf.Max(2, width);
            this.height = Mathf.Max(2, height);
            this.queueSize = Mathf.Max(1, queueSize);
            this.maxRerolls = Mathf.Max(0, maxRerolls);
            this.normalLineClearChance = Mathf.Clamp01(normalLineClearChance);
            this.gachaLineClearChance = Mathf.Clamp01(gachaLineClearChance);
            this.guaranteeMysteryShardPerBlock = guaranteeMysteryShardPerBlock;
            this.initialBoardFillRatio = Mathf.Clamp(initialBoardFillRatio, 0f, 0.50f);
            this.initialMysteryShardCount = Mathf.Max(0, initialMysteryShardCount);
        }
    }

    [CreateAssetMenu(fileName = "GridConfig", menuName = "YokaiBlast/Config/Grid Config")]
    public sealed class GridConfigSO : ScriptableObject
    {
        [Header("Board & Queue")]
        [SerializeField, Min(2)] private int width = 8;
        [SerializeField, Min(2)] private int height = 8;
        [SerializeField, Min(1)] private int queueSize = 3;
        [SerializeField, Min(0)] private int maxRerolls = 3;

        [Header("Initial Board (Block Blast Style)")]
        [SerializeField, Range(0f, 0.50f)] private float initialBoardFillRatio = 0.25f;
        [SerializeField, Range(0, 6)] private int initialMysteryShardCount = 2;

        [Header("Smart Block Generator")]
        [SerializeField, Range(0f, 1f)] private float normalLineClearChance = 0.80f;
        [SerializeField, Range(0f, 1f)] private float gachaLineClearChance = 0.95f;
        [SerializeField] private bool guaranteeMysteryShardPerBlock = true;
        [SerializeField] private bool autoGenerateRotations = true;
        [SerializeField] private PolyominoShapeSO[] shapePool;

        public GridSettings ToSettings()
        {
            return new GridSettings(
                width,
                height,
                queueSize,
                maxRerolls,
                normalLineClearChance,
                gachaLineClearChance,
                guaranteeMysteryShardPerBlock,
                initialBoardFillRatio,
                initialMysteryShardCount);
        }

        public List<PolyominoShape> BuildShapePool()
        {
            List<PolyominoShape> result = new List<PolyominoShape>();
            if (shapePool == null) return result;

            HashSet<string> seen = autoGenerateRotations ? new HashSet<string>() : null;
            for (int i = 0; i < shapePool.Length; i++)
            {
                if (shapePool[i] == null) continue;

                PolyominoShape baseShape = shapePool[i].ToShape();
                if (autoGenerateRotations)
                {
                    baseShape.AppendUniqueRotations(result, seen);
                }
                else
                {
                    result.Add(baseShape);
                }
            }

            return result;
        }
    }
}
