using System.Collections;
using System.Collections.Generic;
using LastEmber.Building;
using LastEmber.Combat;
using UnityEngine;

namespace LastEmber.Enemies
{
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Enemy : MonoBehaviour, IPushable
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

        [Header("Knockback")]
        [Tooltip("Share of a hit's push this monster takes: 1 = full, 0.5 = half as far (heavy), 0 = cannot be pushed.")]
        [SerializeField, Range(0f, 1f)] private float _knockbackTaken = 1f;
        [Tooltip("Seconds the push lasts.")]
        [SerializeField, Min(0.05f)] private float _knockbackTime = 0.15f;
        [Tooltip("Seconds it stands dazed after the push before walking on.")]
        [SerializeField, Min(0f)] private float _knockbackDaze = 0.25f;

        [Header("Heavy attack (bosses)")]
        [Tooltip("Every Nth attack is a slow ground slam that hits all around and stuns the player. 0 = never.")]
        [SerializeField, Min(0)] private int _heavyEvery;
        [Tooltip("Seconds of the slam's wind-up: the warning circle grows, time to run out of it.")]
        [SerializeField, Min(0.1f)] private float _heavyWindUp = 1f;
        [SerializeField, Min(0.1f)] private float _heavyRadius = 1.8f;
        [SerializeField, Min(0)] private int _heavyDamageToPlayer = 2;
        [SerializeField, Min(0)] private int _heavyDamageToCampfire = 10;
        [SerializeField, Min(0f)] private float _stunTime = 1.5f;
        [SerializeField, Min(0f)] private float _heavyRecovery = 1f;
        [Tooltip("Optional. A circle on the ground showing where the slam will land.")]
        [SerializeField] private SpriteRenderer _slamWarning;
        [SerializeField] private Color _chargeColor = new Color(1f, 0.85f, 0.3f, 1f);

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
        private Coroutine _attack;
        private Color _baseColor = Color.white;
        private int _attackCount;
        private Vector2 _pushVelocity;
        private float _pushedUntil;
        private float _dazedUntil;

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

            if (_spriteRenderer != null)
            {
                _baseColor = _spriteRenderer.color;
            }

            if (_slamWarning != null)
            {
                _slamWarning.enabled = false;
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

        /// <summary>A hit throws the monster back and breaks off the swing it was making.</summary>
        public void Push(Vector2 direction, float distance)
        {
            float scaled = distance * _knockbackTaken;
            if (!IsAlive || scaled <= 0f || direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            if (_attack != null)
            {
                StopCoroutine(_attack);
                _attack = null;
                _isAttacking = false;
                EndCharge();
            }

            _pushVelocity = direction.normalized * (scaled / _knockbackTime);
            _pushedUntil = Time.time + _knockbackTime;
            _dazedUntil = _pushedUntil + _knockbackDaze;
        }

        private void FixedUpdate()
        {
            if (IsAlive && Time.time < _dazedUntil)
            {
                // Flying back, then standing dazed for a moment.
                _body.linearVelocity = Time.time < _pushedUntil ? _pushVelocity : Vector2.zero;
                return;
            }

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
                _attack = StartCoroutine(Attack(aim));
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
                    _attack = StartCoroutine(Attack(direction));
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
            _attackCount++;
            if (_heavyEvery > 0 && _attackCount % _heavyEvery == 0)
            {
                yield return HeavyAttack();
                yield break;
            }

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
            _attack = null;
        }

        // The slam: a long, clearly shown wind-up, then a hit all around that stuns the player.
        private IEnumerator HeavyAttack()
        {
            _isAttacking = true;
            if (_hasAttackTrigger)
            {
                _animator.SetTrigger(_attackTrigger);
            }

            for (float t = 0f; t < _heavyWindUp; t += Time.deltaTime)
            {
                if (!IsAlive)
                {
                    // Killed during the wind-up: the fade-out takes over the sprite.
                    if (_slamWarning != null)
                    {
                        _slamWarning.enabled = false;
                    }

                    yield break;
                }

                float k = t / _heavyWindUp;
                ShowCharge(k);
                yield return null;
            }

            EndCharge();
            if (IsAlive)
            {
                Slam();
            }

            yield return new WaitForSeconds(_heavyRecovery);
            _isAttacking = false;
            _attack = null;
        }

        private void ShowCharge(float progress)
        {
            if (_spriteRenderer != null)
            {
                // Blinks faster and faster as the slam comes.
                float blink = Mathf.PingPong(progress * progress * 12f, 1f);
                _spriteRenderer.color = Color.Lerp(_baseColor, _chargeColor, blink);
            }

            if (_slamWarning != null)
            {
                _slamWarning.enabled = true;
                float parentScale = Mathf.Max(0.01f, transform.lossyScale.x);
                _slamWarning.transform.localScale = Vector3.one * (_heavyRadius * 2f * Mathf.Lerp(0.3f, 1f, progress) / parentScale);
                Color color = _slamWarning.color;
                color.a = Mathf.Lerp(0.15f, 0.55f, progress);
                _slamWarning.color = color;
            }
        }

        private void EndCharge()
        {
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _baseColor;
            }

            if (_slamWarning != null)
            {
                _slamWarning.enabled = false;
            }
        }

        private void Slam()
        {
            var damaged = new HashSet<Health>();
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, _heavyRadius))
            {
                Health target = hit.GetComponentInParent<Health>();
                if (target == null || target.Team != Team.Player || !damaged.Add(target))
                {
                    continue;
                }

                int damage = target == _campfire ? _heavyDamageToCampfire
                    : target.GetComponent<Fence>() != null ? Mathf.Max(_damageToFences, _heavyDamageToPlayer)
                    : _heavyDamageToPlayer;
                if (damage > 0)
                {
                    target.TakeDamage(Scaled(damage));
                }

                var stunnable = target.GetComponent<IStunnable>();
                if (stunnable != null && _stunTime > 0f)
                {
                    stunnable.Stun(_stunTime);
                }
            }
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
            // No red blink during the slam's wind-up: the charge blinking must stay readable.
            if (current <= 0 || _spriteRenderer == null || (_slamWarning != null && _slamWarning.enabled))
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
            _spriteRenderer.color = _baseColor;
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
                Color start = _baseColor;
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
            if (_heavyEvery > 0)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(transform.position, _heavyRadius);
            }
        }
    }
}