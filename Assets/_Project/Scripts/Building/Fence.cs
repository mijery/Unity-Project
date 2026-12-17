using LastEmber.Combat;
using UnityEngine;

namespace LastEmber.Building
{
    /// <summary>
    /// One fence section. It blocks the player and monsters, joins its rails to the fences next to it
    /// and turns along the line it is part of: with fences only above or below it runs up-down,
    /// with fences only at the sides it runs left-right. Where that does not decide
    /// (a lone section, a corner, a crossing) it keeps the direction the player chose with R.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Fence : Structure
    {
        [Tooltip("Horizontal: post alone, rails to the left, rails to the right, rails both ways.")]
        [SerializeField] private Sprite[] _sprites = new Sprite[4];
        [Tooltip("Vertical: post alone, rails up, rails down, rails both ways.")]
        [SerializeField] private Sprite[] _verticalSprites = new Sprite[4];
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private BoxCollider2D _collider;

        [Header("Collider (pivot at the bottom of the cell)")]
        [Tooltip("Left-right section: the low wall along the bottom of the cell.")]
        [SerializeField] private Vector2 _horizontalSize = new Vector2(1f, 0.6f);
        [Tooltip("Up-down section: the narrow wall through the middle of the cell.")]
        [SerializeField] private Vector2 _verticalSize = new Vector2(0.75f, 1f);

        private Health _health;
        private bool _preferVertical;
        private bool _isVertical;

        public override bool CanTurn => true;

        public override bool IsVertical => _isVertical;

        /// <summary>
        /// The direction a fence in this cell takes: from the fences around it,
        /// or <paramref name="preferVertical"/> when they do not decide.
        /// </summary>
        public static bool ChooseVertical(Vector2Int cell, bool preferVertical)
        {
            bool atSides = IsFence(cell + Vector2Int.left) || IsFence(cell + Vector2Int.right);
            bool atEnds = IsFence(cell + Vector2Int.up) || IsFence(cell + Vector2Int.down);
            return atSides == atEnds ? preferVertical : atEnds;
        }

        public override Sprite PreviewSprite(bool vertical)
        {
            Sprite[] set = vertical ? _verticalSprites : _sprites;
            return set != null && set.Length >= 4 ? set[3] : null;
        }

        public override void SetVertical(bool vertical)
        {
            _preferVertical = vertical;
            HandleNeighborsChanged();
            NotifyNeighbors();
        }

        protected override void Awake()
        {
            _health = GetComponent<Health>();
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (_collider == null)
            {
                _collider = GetComponent<BoxCollider2D>();
            }

            base.Awake();
        }

        private void OnEnable()
        {
            _health.Died += HandleDied;
        }

        private void OnDisable()
        {
            _health.Died -= HandleDied;
        }

        protected override void HandleNeighborsChanged()
        {
            _isVertical = ChooseVertical(Cell, _preferVertical);
            RefreshCollider();
            RefreshSprite();
        }

        private static bool IsFence(Vector2Int cell) => TryGet(cell, out Structure structure) && structure is Fence;

        private void RefreshCollider()
        {
            if (_collider == null)
            {
                return;
            }

            Vector2 size = _isVertical ? _verticalSize : _horizontalSize;
            _collider.size = size;
            _collider.offset = new Vector2(0f, size.y * 0.5f);
        }

        private void RefreshSprite()
        {
            Sprite[] set = _isVertical ? _verticalSprites : _sprites;
            if (_spriteRenderer == null || set == null || set.Length < 4)
            {
                return;
            }

            // Rails reach out to any fence on the line, whichever way that one runs.
            bool first = IsFence(Cell + (_isVertical ? Vector2Int.up : Vector2Int.left));
            bool second = IsFence(Cell + (_isVertical ? Vector2Int.down : Vector2Int.right));
            int index = first || second ? (first ? 1 : 0) + (second ? 2 : 0) : 3;
            _spriteRenderer.sprite = set[index];
        }

        private void HandleDied()
        {
            Destroy(gameObject);
        }
    }
}
