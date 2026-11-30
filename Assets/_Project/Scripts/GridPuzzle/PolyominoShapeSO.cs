using UnityEngine;

namespace YokaiBlast.GridPuzzle
{
    [CreateAssetMenu(fileName = "PolyominoShape", menuName = "YokaiBlast/Puzzle/Polyomino Shape")]
    public sealed class PolyominoShapeSO : ScriptableObject
    {
        [SerializeField] private string shapeId = "Block_1x1";
        [SerializeField] private Color blockColor = new Color(0.95f, 0.55f, 0.25f, 1f);
        [SerializeField] private Vector2Int[] cells = { Vector2Int.zero };

        public string ShapeId => string.IsNullOrWhiteSpace(shapeId) ? name : shapeId;
        public Color BlockColor => blockColor;

        public PolyominoShape ToShape()
        {
            Vector2Int[] sourceCells = cells != null && cells.Length > 0
                ? cells
                : new[] { Vector2Int.zero };

            return new PolyominoShape(ShapeId, sourceCells, blockColor);
        }

        private void OnValidate()
        {
            if (cells == null || cells.Length == 0)
            {
                cells = new[] { Vector2Int.zero };
            }
        }
    }
}
