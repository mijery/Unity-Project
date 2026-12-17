using System.Collections.Generic;
using LastEmber.Combat;
using LastEmber.Crafting;
using LastEmber.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastEmber.Player
{
    /// <summary>
    /// Sword attack: on the Attack input, hits everything in a small circle
    /// in front of the player that has a Health and is not on the player's team.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerAnimator))]
    public class PlayerAttack : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionReference _attackAction;

        [Header("Attack")]
        [SerializeField, Min(1)] private int _damage = 1;
        [SerializeField, Min(0f)] private float _cooldown = 0.35f;
        [Tooltip("How far in front of the player the hit circle is.")]
        [SerializeField, Min(0f)] private float _reach = 0.8f;
        [SerializeField, Min(0.1f)] private float _radius = 0.65f;
        [Tooltip("Hit circle height above the player's feet.")]
        [SerializeField] private float _heightOffset = 0.4f;
        [Tooltip("How far a hit pushes monsters back (in tiles). Heavy monsters fly less far.")]
        [SerializeField, Min(0f)] private float _knockback = 1.6f;

        private readonly List<Collider2D> _hits = new List<Collider2D>();
        private readonly HashSet<Health> _damaged = new HashSet<Health>();

        private PlayerMovement _movement;
        private PlayerAnimator _animator;
        private ContactFilter2D _filter;
        private float _nextAttackTime;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _animator = GetComponent<PlayerAnimator>();

            // "No filter" also includes trigger colliders (bushes and mushrooms only have triggers).
            _filter = ContactFilter2D.noFilter;

            if (_attackAction == null)
            {
                Debug.LogError("PlayerAttack: assign the Attack action in the Inspector.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_attackAction != null)
            {
                _attackAction.action.performed += HandleAttackInput;
                _attackAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (_attackAction != null)
            {
                _attackAction.action.performed -= HandleAttackInput;
                _attackAction.action.Disable();
            }
        }

        private void HandleAttackInput(InputAction.CallbackContext context)
        {
            // No swinging while a menu is open: the click belongs to the menu.
            if (Time.time < _nextAttackTime || Time.timeScale <= 0f || MainMenu.IsOpen || CraftingMenu.IsOpen
                || _movement.IsStunned)
            {
                return;
            }

            _nextAttackTime = Time.time + _cooldown;
            _animator.PlayAttack();
            HitTargets();
        }

        private void HitTargets()
        {
            Physics2D.OverlapCircle(GetHitCenter(), _radius, _filter, _hits);
            _damaged.Clear();

            foreach (Collider2D hit in _hits)
            {
                Health health = hit.GetComponentInParent<Health>();

                // One object can have several colliders: damage it only once per swing.
                if (health == null || health.Team == Team.Player || !_damaged.Add(health))
                {
                    continue;
                }

                health.TakeDamage(_damage);
                Push(health);
            }
        }

        private void Push(Health target)
        {
            var pushable = target.GetComponent<IPushable>();
            if (pushable == null || _knockback <= 0f)
            {
                return;
            }

            // Away from the player; straight ahead if the monster stands right on top of them.
            Vector2 away = (Vector2)target.transform.position - (Vector2)transform.position;
            Vector2 direction = away.sqrMagnitude > 0.01f ? away : (Vector2)_movement.FacingCardinal;
            pushable.Push(direction, _knockback);
        }

        private Vector2 GetHitCenter()
        {
            Vector2 direction = _movement != null ? _movement.FacingCardinal : Vector2.down;
            return (Vector2)transform.position + Vector2.up * _heightOffset + direction * _reach;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(GetHitCenter(), _radius);
        }
    }
}
