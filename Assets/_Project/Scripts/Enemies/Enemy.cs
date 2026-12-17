using System.Collections;
using System.Collections.Generic;
using LastEmber.Building;
using LastEmber.Combat;
using UnityEngine;

namespace LastEmber.Enemies
{
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Enemy : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] private float _moveSpeed = 2.5f;
        [Tooltip("Goes for the player instead of the campfire when the player is this close.")]
        [SerializeField, Min(0f)] private float _aggroRadius = 4f;

        [Header("Attack")]
        [Tooltip("Starts an attack when the target is this close.")]
        [SerializeField, Min(0.1f)] private float _attackRange = 0.9f;
        [Tooltip("Size of the hit circle.")]
        [SerializeField, Min(0.1f)] private float _hitRadius = 0.6f;
        [Tooltip("Seconds between the start of the attack and the hit: time for the player to dodge.")]
        [SerializeField, Min(0f)] private float _windUp = 0.2f;
        [Tooltip("Seconds after the hit before it can move or attack again.")]
        [SerializeField, Min(0f)] private float _recovery = 0.6f;

        [Header("Damage (before tonight's multiplier)")]
        [SerializeField, Min(0)] private int _damageToPlayer = 1;
        [SerializeField, Min(0)] private int _damageToCampfire = 5;
        [Tooltip("0 = cannot break fences and walks around them. More = smashes a fence in its way.")]
        [SerializeField, Min(0)] private int _damageToFences;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [Tooltip("Optional. If its controller has a Trigger with this name, it is set when an attack starts.")]
        [SerializeField] private Animator _animator;
        [SerializeField] private string _attackTrigger = "Attack";
        [SerializeField] private Color _hurtColor = new Color(1f, 0.45f, 0.45f, 1f);
        [SerializeField, Min(0f)] private float _fadeOutTime = 0.6f;

        private Health _health;
        private Rigidbody2D _body;
        private Health _player;
        private Health _campfire;
        private Collider2D _playerCollider;
        private Collider2D _campfireCollider;
        private float _damageMultiplier = 1f;
        private bool _isAttacking;
        private bool _isGone;
        private bool _hasAttackTrigger;
        private Collider2D _ownCollider;
        private float _steerSign = 1f;
        private static readonly float[] SteerAngles = { 45f, 90f, 135f };
        private const float ProbeDistance = 0.35f;
        private Coroutine _hurtFlash;

        public bool IsAlive => !_isGone && !_health.IsDead;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _body = GetComponent<Rigidbody2D>();
            _ownCollider = GetComponent<Collider2D>();
            _steerSign = Random.value < 0.5f ? -1f : 1f;

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (_animator != null)
            {
                foreach (AnimatorControllerParameter parameter in _animator.parameters)
                {
                    if (parameter.type == AnimatorControllerParameterType.Trigger && parameter.name == _attackTrigger)
                    {
                        _hasAttackTrigger = true;
                    }
                }
            }
        }

        private void OnEnable()
        {
            _health.Changed += HandleDamaged;
            _health.Died += HandleDied;
        }

        private void OnDisable()
        {
            _health.Changed -= HandleDamaged;
            _health.Died -= HandleDied;
        }
        public void Setup(Health player, Health campfire, float damageMultiplier)
        {
            _player = player;
            _campfire = campfire;
            _damageMultiplier = damageMultiplier;
            _playerCollider = player != null ? player.GetComponentInChildren<Collider2D>() : null;
            _campfireCollider = campfire != null ? campfire.GetComponentInChildren<Collider2D>() : null;
        }

        public void Vanish()
        {
            if (IsAlive)
            {
                StartCoroutine(FadeOutAndDestroy());
            }
        }

        private void FixedUpdate()
        {
            Health target = ChooseTarget();
            if (!IsAlive || _isAttacking || target == null)
            {
                _body.linearVelocity = Vector2.zero;
                return;
            }
            Collider2D targetCollider = target == _player ? _playerCollider : _campfireCollider;
            Vector2 closest = targetCollider != null && targetCollider.enabled
                ? targetCollider.ClosestPoint(_body.position)
                : (Vector2)target.transform.position;
            Vector2 toTarget = closest - _body.position;
            if (toTarget.magnitude <= _attackRange)
            {
                _body.linearVelocity = Vector2.zero;
                Vector2 aim = toTarget.sqrMagnitude > 0.0001f
                    ? toTarget.normalized
                    : ((Vector2)target.transform.position - _body.position).normalized;
                StartCoroutine(Attack(aim));
                return;
            }

            Vector2 direction = toTarget.normalized;
            Collider2D obstacle = ObstacleAhead(direction, targetCollider);
            if (obstacle != null)
            {
                // A fence in the way: strong monsters smash it, the others look for a way around.
                if (_damageToFences > 0 && obstacle.GetComponentInParent<Fence>() != null)
                {
                    _body.linearVelocity = Vector2.zero;
                    StartCoroutine(Attack(direction));
                    return;
                }

                direction = FindWayAround(direction, targetCollider);
            }

            _body.linearVelocity = direction * _moveSpeed;
            if (_spriteRenderer != null && Mathf.Abs(direction.x) > 0.05f)
            {
                _spriteRenderer.flipX = direction.x < 0f;
            }
        }

        // The first solid thing right in front: fences, trees, rocks. Moving bodies
        // (the player, other monsters) do not count, they get out of the way.
        private Collider2D ObstacleAhead(Vector2 direction, Collider2D targetCollider)
        {
            Vector2 origin = _ownCollider != null ? (Vector2)_ownCollider.bounds.center : _body.position;
            float radius = _ownCollider != null
                ? Mathf.Min(_ownCollider.bounds.extents.x, _ownCollider.bounds.extents.y)
                : 0.2f;

            foreach (RaycastHit2D hit in Physics2D.CircleCastAll(origin, radius, direction, ProbeDistance))
            {
                Collider2D other = hit.collider;
                if (other.isTrigger || other == targetCollider || other.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (other.attachedRigidbody != null && other.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic)
                {
                    continue;
                }

                return other;
            }

            return null;
        }

        // Turns more and more to the side until the way is clear; keeps to the same side
        // so it slides along a fence instead of shaking in front of it.
        private Vector2 FindWayAround(Vector2 direction, Collider2D targetCollider)
        {
            foreach (float angle in SteerAngles)
            {
                for (int side = 0; side < 2; side++)
                {
                    float sign = side == 0 ? _steerSign : -_steerSign;
                    Vector2 candidate = Rotate(direction, angle * sign);
                    if (ObstacleAhead(candidate, targetCollider) == null)
                    {
                        _steerSign = sign;
                        return candidate;
                    }
                }
            }

            return Vector2.zero;
        }

        private static Vector2 Rotate(Vector2 vector, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
        }

        private Health ChooseTarget()
        {
            bool playerIsClose = _player != null && !_player.IsDead
                && Vector2.Distance(_player.transform.position, transform.position) <= _aggroRadius;

            if (playerIsClose)
            {
                return _player;
            }

            return _campfire != null && !_campfire.IsDead ? _campfire : null;
        }

        private IEnumerator Attack(Vector2 direction)
        {
            _isAttacking = true;
            if (_hasAttackTrigger)
            {
                _animator.SetTrigger(_attackTrigger);
            }

            yield return new WaitForSeconds(_windUp);

            if (IsAlive)
            {
                Hit((Vector2)transform.position + direction * (_attackRange * 0.6f));
            }

            yield return new WaitForSeconds(_recovery);
            _isAttacking = false;
        }

        private void Hit(Vector2 center)
        {
            // Each target once per swing, even if it has several colliders.
            var damaged = new HashSet<Health>();

            foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, _hitRadius))
            {
                Health target = hit.GetComponentInParent<Health>();
                if (target == null || target.Team != Team.Player || !damaged.Add(target))
                {
                    continue;
                }

                int damage = target == _campfire ? _damageToCampfire
                    : target.GetComponent<Fence>() != null ? _damageToFences
                    : _damageToPlayer;

                if (damage > 0)
                {
                    target.TakeDamage(Scaled(damage));
                }
            }
        }
        private int Scaled(int damage)
        {
            return damage <= 0 ? 0 : Mathf.Max(1, Mathf.FloorToInt(damage * _damageMultiplier + 0.5f));
        }

        private void HandleDamaged(int current, int max)
        {
            if (current <= 0 || _spriteRenderer == null)
            {
                return;
            }

            if (_hurtFlash != null)
            {
                StopCoroutine(_hurtFlash);
            }

            _hurtFlash = StartCoroutine(HurtFlash());
        }

        private IEnumerator HurtFlash()
        {
            _spriteRenderer.color = _hurtColor;
            yield return new WaitForSeconds(0.1f);
            _spriteRenderer.color = Color.white;
            _hurtFlash = null;
        }

        private void HandleDied()
        {
            StartCoroutine(FadeOutAndDestroy());
        }

        private IEnumerator FadeOutAndDestroy()
        {
            _isGone = true;
            _body.linearVelocity = Vector2.zero;
            foreach (Collider2D ownCollider in GetComponentsInChildren<Collider2D>())
            {
                ownCollider.enabled = false;
            }

            if (_spriteRenderer != null)
            {
                Color start = Color.white;
                for (float t = 0f; t < _fadeOutTime; t += Time.deltaTime)
                {
                    _spriteRenderer.color = new Color(start.r, start.g, start.b, 1f - t / _fadeOutTime);
                    yield return null;
                }
            }

            Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0f);
            Gizmos.DrawWireSphere(transform.position, _aggroRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _attackRange);
        }
    }
}