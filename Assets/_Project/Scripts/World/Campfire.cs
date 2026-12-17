using LastEmber.Combat;
using UnityEngine;

namespace LastEmber.World
{
    /// <summary>
    /// The campfire the player must protect. When its Health runs out, the fire goes out.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Campfire : MonoBehaviour
    {
        [Header("Visuals")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Animator _animator;
        [SerializeField] private Color _extinguishedColor = new Color(0.35f, 0.35f, 0.35f, 1f);

        [Header("Dying down")]
        [Tooltip("Flame color when almost out of health; it brightens back to white as health grows.")]
        [SerializeField] private Color _weakColor = new Color(0.55f, 0.45f, 0.45f, 1f);
        [Tooltip("Animation speed when almost out of health: the flame flickers slower as it dies.")]
        [SerializeField, Range(0.1f, 1f)] private float _weakAnimationSpeed = 0.45f;
        [SerializeField] private Color _hitColor = new Color(1f, 0.45f, 0.35f, 1f);
        [SerializeField, Min(0f)] private float _hitFlashTime = 0.12f;

        private float _flashUntil;
        private int _lastHealth = int.MaxValue;

        private Health _health;

        // Lazy lookup: other objects may ask for it before this object's Awake has run.
        public Health Health => _health != null ? _health : _health = GetComponent<Health>();

        /// <summary>0..1: how much of its health the fire has left.</summary>
        public float Strength => Health.Max > 0 ? (float)Health.Current / Health.Max : 0f;

        private void OnEnable()
        {
            Health.Died += Extinguish;
            Health.Changed += HandleHealthChanged;
        }

        private void OnDisable()
        {
            Health.Died -= Extinguish;
            Health.Changed -= HandleHealthChanged;
        }

        private void Start()
        {
            _lastHealth = Health.Current;
        }

        private void Update()
        {
            if (Health.IsDead || _spriteRenderer == null)
            {
                return;
            }

            Color steady = Color.Lerp(_weakColor, Color.white, Strength);
            _spriteRenderer.color = Time.time < _flashUntil ? _hitColor : steady;
        }

        private void HandleHealthChanged(int current, int max)
        {
            if (current < _lastHealth)
            {
                _flashUntil = Time.time + _hitFlashTime;
            }

            _lastHealth = current;

            if (_animator != null && !Health.IsDead)
            {
                _animator.speed = Mathf.Lerp(_weakAnimationSpeed, 1f, Strength);
            }
        }

        private void Extinguish()
        {
            if (_animator != null)
            {
                _animator.enabled = false;
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _extinguishedColor;
            }
        }
    }
}
