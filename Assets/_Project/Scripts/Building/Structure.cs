using System.Collections.Generic;
using LastEmber.Items;
using UnityEngine;

namespace LastEmber.Building
{
    /// <summary>
    /// Something the player builds on the tile grid: a fence section, a torch.
    /// One structure per cell. It is built from one item of its kind and gives the item back when taken down.
    /// </summary>
    public abstract class Structure : MonoBehaviour
    {
        private static readonly Dictionary<Vector2Int, Structure> Placed = new Dictionary<Vector2Int, Structure>();

        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down,
        };

        [Tooltip("The item it is built from and gives back when taken down.")]
        [SerializeField] private ItemData _item;

        private bool _isRegistered;

        public ItemData Item => _item;

        public Vector2Int Cell { get; private set; }

        /// <summary>True if R turns it (fences); torches look the same from every side.</summary>
        public virtual bool CanTurn => false;

        /// <summary>True: runs up-down. Only matters for structures that can turn.</summary>
        public virtual bool IsVertical => false;

        public static IEnumerable<Structure> All => Placed.Values;

        public static bool IsOccupied(Vector2Int cell) => Placed.ContainsKey(cell);

        public static bool TryGet(Vector2Int cell, out Structure structure) => Placed.TryGetValue(cell, out structure);

        public static Vector2Int CellAt(Vector2 position) =>
            new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));

        /// <summary>World position of a structure standing in the cell (its pivot is at the bottom).</summary>
        public static Vector3 PositionOf(Vector2Int cell) => new Vector3(cell.x + 0.5f, cell.y, 0f);

        /// <summary>The sprite shown under the cursor in build mode.</summary>
        public abstract Sprite PreviewSprite(bool vertical);

        /// <summary>The player's choice of direction; structures that cannot turn ignore it.</summary>
        public virtual void SetVertical(bool vertical)
        {
        }

        protected virtual void Awake()
        {
            Cell = CellAt(transform.position + Vector3.up * 0.5f);
            transform.position = PositionOf(Cell);
            Placed[Cell] = this;
            _isRegistered = true;
            HandleNeighborsChanged();
            NotifyNeighbors();
        }

        protected virtual void OnDestroy()
        {
            if (_isRegistered && Placed.TryGetValue(Cell, out Structure placed) && placed == this)
            {
                Placed.Remove(Cell);
                NotifyNeighbors();
            }
        }

        /// <summary>Called when a structure appears or disappears next to this one.</summary>
        protected virtual void HandleNeighborsChanged()
        {
        }

        protected void NotifyNeighbors()
        {
            foreach (Vector2Int direction in Directions)
            {
                if (Placed.TryGetValue(Cell + direction, out Structure neighbor) && neighbor != null)
                {
                    neighbor.HandleNeighborsChanged();
                }
            }
        }
    }
}
