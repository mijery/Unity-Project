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

        private Health _health;

        // Lazy lookup: other objects may ask for it before this object's Awake has run.
        public Health Health => _health != null ? _health : _health = GetComponent<Health>();

        private void OnEnable()
        {
            Health.Died += Extinguish;
        }

        private void OnDisable()
        {
            Health.Died -= Extinguish;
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
