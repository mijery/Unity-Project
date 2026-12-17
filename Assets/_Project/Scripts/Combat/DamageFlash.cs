using System.Collections;
using UnityEngine;

namespace LastEmber.Combat
{
    /// <summary>
    /// Tints a sprite red for a moment whenever its Health goes down (and blinks it during
    /// the invulnerability time, if the Health has one), so the player sees that a hit landed.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DamageFlash : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _flashColor = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField, Min(0f)] private float _flashTime = 0.15f;
        [Tooltip("After the flash, the sprite blinks for this long (match the Health's invulnerability time).")]
        [SerializeField, Min(0f)] private float _blinkTime = 0.5f;

        private Health _health;
        private int _lastHealth;
        private Coroutine _routine;

        private void Awake()
        {
            _health = GetComponent<Health>();
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        private void OnEnable()
        {
            _lastHealth = _health.Current;
            _health.Changed += HandleChanged;
        }

        private void OnDisable()
        {
            _health.Changed -= HandleChanged;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = Color.white;
            }
        }

        private void HandleChanged(int current, int max)
        {
            bool wasHit = current < _lastHealth;
            _lastHealth = current;

            if (wasHit && current > 0 && _spriteRenderer != null)
            {
                if (_routine != null)
                {
                    StopCoroutine(_routine);
                }

                _routine = StartCoroutine(Flash());
            }
        }

        private IEnumerator Flash()
        {
            _spriteRenderer.color = _flashColor;
            yield return new WaitForSeconds(_flashTime);
            _spriteRenderer.color = Color.white;

            for (float t = 0f; t < _blinkTime; t += 0.1f)
            {
                _spriteRenderer.color = new Color(1f, 1f, 1f, 0.35f);
                yield return new WaitForSeconds(0.05f);
                _spriteRenderer.color = Color.white;
                yield return new WaitForSeconds(0.05f);
            }

            _routine = null;
        }
    }
}
