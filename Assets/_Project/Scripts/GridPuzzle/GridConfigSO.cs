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

        public static GridSettings Default => new GridSettings(8, 8, 3, 3, 0.80f, 0.95f, true);

        public GridSettings(
            int width,
            int height,
            int queueSize,
            int maxRerolls,
            float normalLineClearChance,
            float gachaLineClearChance,
            bool guaranteeMysteryShardPerBlock)
        {
            this.width = Mathf.Max(2, width);
            this.height = Mathf.Max(2, height);
            this.queueSize = Mathf.Max(1, queueSize);
            this.maxRerolls = Mathf.Max(0, maxRerolls);
            this.normalLineClearChance = Mathf.Clamp01(normalLineClearChance);
            this.gachaLineClearChance = Mathf.Clamp01(gachaLineClearChance);
            this.guaranteeMysteryShardPerBlock = guaranteeMysteryShardPerBlock;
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

        [Header("Smart Block Generator")]
        [SerializeField, Range(0f, 1f)] private float normalLineClearChance = 0.80f;
        [SerializeField, Range(0f, 1f)] private float gachaLineClearChance = 0.95f;
        [SerializeField] private bool guaranteeMysteryShardPerBlock = true;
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
                guaranteeMysteryShardPerBlock);
        }

        public List<PolyominoShape> BuildShapePool()
        {
            List<PolyominoShape> result = new List<PolyominoShape>();
            if (shapePool == null) return result;

            for (int i = 0; i < shapePool.Length; i++)
            {
                if (shapePool[i] != null)
                {
                    result.Add(shapePool[i].ToShape());
                }
            }

            return result;
        }
    }
}
