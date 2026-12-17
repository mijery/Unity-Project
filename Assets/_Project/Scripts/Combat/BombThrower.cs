using LastEmber.Crafting;
using LastEmber.Items;
using LastEmber.Player;
using LastEmber.UI;
using LastEmber.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastEmber.Combat
{
    /// <summary>
    /// Throws a light bomb from the inventory a few tiles ahead of the player on the Throw action (right mouse button).
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    [RequireComponent(typeof(PlayerMovement))]
    public class BombThrower : MonoBehaviour
    {
        [SerializeField] private ItemData _bombItem;
        [SerializeField] private LightBomb _bombPrefab;

        [Header("Input (optional)")]
        [Tooltip("If empty: the \"Throw\" action (right mouse button, K).")]
        [SerializeField] private InputActionReference _throwAction;

        [Header("Throw")]
        [Tooltip("How far ahead the bomb lands, in tiles.")]
        [SerializeField, Min(0.5f)] private float _distance = 3.5f;
        [SerializeField, Min(0f)] private float _cooldown = 0.6f;
        [Tooltip("Height of the hand above the player's feet.")]
        [SerializeField] private float _handHeight = 0.5f;

        private PlayerInventory _inventory;
        private PlayerMovement _movement;
        private PlayerAnimator _animator;
        private MapBoundary _map;
        private InputAction _throw;
        private float _nextThrowTime;

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _movement = GetComponent<PlayerMovement>();
            _animator = GetComponent<PlayerAnimator>();
            _map = FindAnyObjectByType<MapBoundary>();

            if (_bombItem == null || _bombPrefab == null)
            {
                Debug.LogError("BombThrower: assign the bomb item and the LightBomb prefab.", this);
                enabled = false;
                return;
            }

            _throw = _throwAction != null && _throwAction.action != null
                ? _throwAction.action
                : InputSystem.actions != null ? InputSystem.actions.FindAction("Throw") : null;
            if (_throw == null)
            {
                _throw = new InputAction("Throw", InputActionType.Button, "<Mouse>/rightButton");
            }
        }

        private void OnEnable()
        {
            if (_throw != null)
            {
                _throw.performed += HandleThrow;
                _throw.Enable();
            }
        }

        private void OnDisable()
        {
            if (_throw != null)
            {
                _throw.performed -= HandleThrow;
            }
        }

        private void HandleThrow(InputAction.CallbackContext context)
        {
            if (Time.time < _nextThrowTime || Time.timeScale <= 0f || MainMenu.IsOpen || CraftingMenu.IsOpen
                || _movement.IsStunned)
            {
                return;
            }

            if (!_inventory.Remove(_bombItem, 1))
            {
                return;
            }

            _nextThrowTime = Time.time + _cooldown;
            if (_animator != null)
            {
                _animator.PlayAttack();
            }

            Vector2 hand = (Vector2)transform.position + Vector2.up * _handHeight;
            Vector2 target = (Vector2)transform.position + _movement.FacingDirection.normalized * _distance;
            LightBomb bomb = Instantiate(_bombPrefab, hand, Quaternion.identity);
            bomb.Launch(KeepOnMap(target));
        }

        private Vector2 KeepOnMap(Vector2 point)
        {
            if (_map == null)
            {
                return point;
            }

            Bounds bounds = _map.WorldBounds;
            return new Vector2(
                Mathf.Clamp(point.x, bounds.min.x + 0.5f, bounds.max.x - 0.5f),
                Mathf.Clamp(point.y, bounds.min.y + 0.5f, bounds.max.y - 0.5f));
        }
    }
}
