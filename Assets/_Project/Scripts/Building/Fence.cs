using System.Collections.Generic;
using LastEmber.Combat;
using LastEmber.Items;
using UnityEngine;

namespace LastEmber.Building
{
    [RequireComponent(typeof(Health))]
    public class Fence : MonoBehaviour
    {
        private static readonly Dictionary<Vector2Int, Fence> Placed = new Dictionary<Vector2Int, Fence>();

        [Tooltip("Horizontal: post alone, rails to the left, rails to the right, rails both ways.")]
        [SerializeField] private Sprite[] _sprites = new Sprite[4];
        [Tooltip("Vertical: post alone, rails up, rails down, rails both ways.")]
        [SerializeField] private Sprite[] _verticalSprites = new Sprite[4];
        [SerializeField] private SpriteRenderer _spriteRenderer;

        private Health _health;
        private bool _isRegistered;

        public Vector2Int Cell { get; private set; }

        public bool IsVertical { get; private set; }

        public static IEnumerable<Fence> All => Placed.Values;

        public static bool IsOccupied(Vector2Int cell) => Placed.ContainsKey(cell);

        public static bool TryGet(Vector2Int cell, out Fence fence) => Placed.TryGetValue(cell, out fence);

        public static Vector2Int CellAt(Vector2 position) =>
            new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));

        public static Vector3 PositionOf(Vector2Int cell) => new Vector3(cell.x + 0.5f, cell.y, 0f);

        public Sprite PreviewSprite(bool vertical)
        {
            Sprite[] set = vertical ? _verticalSprites : _sprites;
            return set != null && set.Length >= 4 ? set[3] : null;
        }

        public void SetVertical(bool vertical)
        {
            IsVertical = vertical;
            RefreshSprite();
            RefreshNeighbors();
        }

        private void Awake()
        {
            _health = GetComponent<Health>();
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            Register(CellAt(transform.position + Vector3.up * 0.5f));
            IgnorePlayer();
        }

        private void OnEnable()
        {
            _health.Died += HandleDied;
        }

        private void OnDisable()
        {
            _health.Died -= HandleDied;
        }

        private void OnDestroy()
        {
            if (_isRegistered && Placed.TryGetValue(Cell, out Fence fence) && fence == this)
            {
                Placed.Remove(Cell);
                RefreshNeighbors();
            }
        }

        private void Register(Vector2Int cell)
        {
            Cell = cell;
            transform.position = PositionOf(cell);
            Placed[cell] = this;
            _isRegistered = true;
            RefreshSprite();
            RefreshNeighbors();
        }
        private void IgnorePlayer()
        {
            if (PlayerInventory.Current == null)
            {
                return;
            }

            Collider2D[] own = GetComponentsInChildren<Collider2D>();
            foreach (Collider2D playerCollider in PlayerInventory.Current.GetComponentsInChildren<Collider2D>())
            {
                foreach (Collider2D fenceCollider in own)
                {
                    Physics2D.IgnoreCollision(fenceCollider, playerCollider);
                }
            }
        }

        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down,
        };

        private void RefreshNeighbors()
        {
            foreach (Vector2Int direction in Directions)
            {
                if (Placed.TryGetValue(Cell + direction, out Fence neighbor) && neighbor != null)
                {
                    neighbor.RefreshSprite();
                }
            }
        }
        private void RefreshSprite()
        {
            Sprite[] set = IsVertical ? _verticalSprites : _sprites;
            if (_spriteRenderer == null || set == null || set.Length < 4)
            {
                return;
            }

            bool first = IsOccupied(Cell + (IsVertical ? Vector2Int.up : Vector2Int.left));
            bool second = IsOccupied(Cell + (IsVertical ? Vector2Int.down : Vector2Int.right));
            int index = first || second ? (first ? 1 : 0) + (second ? 2 : 0) : 3;
            _spriteRenderer.sprite = set[index];
        }

        private void HandleDied()
        {
            Destroy(gameObject);
        }
    }
}
