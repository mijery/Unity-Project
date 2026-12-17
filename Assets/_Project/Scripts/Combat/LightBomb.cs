using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastEmber.Combat
{
    /// <summary>
    /// A thrown light bomb. It flies in an arc to the target point and bursts:
    /// every monster in the radius loses half of its full health and is thrown back.
    /// The spot keeps glowing for a few seconds, then the object removes itself.
    /// </summary>
    public class LightBomb : MonoBehaviour
    {
        [Header("Parts")]
        [Tooltip("The bomb sprite; it rises and falls while flying.")]
        [SerializeField] private SpriteRenderer _body;
        [Tooltip("Bright disc shown by the burst, then fading glow on the ground.")]
        [SerializeField] private SpriteRenderer _flash;
        [SerializeField] private Light2D _light;

        [Header("Flight")]
        [SerializeField, Min(0.05f)] private float _flightTime = 0.5f;
        [SerializeField, Min(0f)] private float _arcHeight = 1.1f;
        [SerializeField] private float _spinSpeed = -540f;

        [Header("Burst")]
        [SerializeField, Min(0.1f)] private float _radius = 1.75f;
        [Tooltip("Share of a monster's full health the burst takes away.")]
        [SerializeField, Range(0f, 1f)] private float _damageShare = 0.5f;
        [Tooltip("Most damage to one monster: keeps the bomb from taking half of a boss's health.")]
        [SerializeField, Min(1)] private int _maxDamage = 5;
        [SerializeField, Min(0f)] private float _knockback = 1.2f;

        [Header("Light")]
        [SerializeField, Min(0f)] private float _burstIntensity = 4f;
        [SerializeField, Min(0f)] private float _glowIntensity = 1.3f;
        [Tooltip("Seconds the spot keeps glowing after the burst.")]
        [SerializeField, Min(0.1f)] private float _glowTime = 5f;
        [SerializeField, Min(0.05f)] private float _flashTime = 0.35f;
        [SerializeField, Min(0.1f)] private float _flashSize = 4f;
        [SerializeField, Range(0f, 1f)] private float _glowAlpha = 0.6f;

        private readonly HashSet<Health> _hit = new HashSet<Health>();
        private float _lightRadius;

        private void Awake()
        {
            if (_light != null)
            {
                _lightRadius = _light.pointLightOuterRadius;
                _light.enabled = false;
            }

            if (_flash != null)
            {
                _flash.enabled = false;
            }
        }

        public void Launch(Vector2 target)
        {
            StartCoroutine(FlyAndBurst(target));
        }

        private IEnumerator FlyAndBurst(Vector2 target)
        {
            Vector2 start = transform.position;
            for (float t = 0f; t < _flightTime; t += Time.deltaTime)
            {
                float k = t / _flightTime;
                transform.position = Vector2.Lerp(start, target, k);
                if (_body != null)
                {
                    // A parabola over the straight line: the shadow-less way to show a throw.
                    _body.transform.localPosition = Vector3.up * (_arcHeight * 4f * k * (1f - k));
                    _body.transform.Rotate(0f, 0f, _spinSpeed * Time.deltaTime);
                }

                yield return null;
            }

            transform.position = target;
            Burst();
            yield return Glow();
            Destroy(gameObject);
        }

        private void Burst()
        {
            if (_body != null)
            {
                _body.enabled = false;
            }

            Vector2 center = transform.position;
            _hit.Clear();
            foreach (Collider2D collider in Physics2D.OverlapCircleAll(center, _radius))
            {
                Health health = collider.GetComponentInParent<Health>();
                // Each monster once, even with several colliders. The player and the fire are safe.
                if (health == null || health.Team != Team.Enemy || health.IsDead || !_hit.Add(health))
                {
                    continue;
                }

                health.TakeDamage(Mathf.Clamp(Mathf.CeilToInt(health.Max * _damageShare), 1, _maxDamage));

                var pushable = health.GetComponent<IPushable>();
                if (pushable != null)
                {
                    pushable.Push((Vector2)health.transform.position - center, _knockback);
                }
            }
        }

        private IEnumerator Glow()
        {
            if (_light != null)
            {
                _light.enabled = true;
            }

            if (_flash != null)
            {
                _flash.enabled = true;
            }

            // A short bright burst...
            for (float t = 0f; t < _flashTime; t += Time.deltaTime)
            {
                float k = t / _flashTime;
                SetFlash(Mathf.Lerp(_flashSize * 0.3f, _flashSize, k), Mathf.Lerp(1f, _glowAlpha, k));
                SetLight(Mathf.Lerp(_burstIntensity, _glowIntensity, k), Mathf.Lerp(1.3f, 1f, k));
                yield return null;
            }

            // ...then a calm glow that fades out.
            for (float t = 0f; t < _glowTime; t += Time.deltaTime)
            {
                // Stays bright for most of the time and fades out at the end.
                float k = t / _glowTime;
                float fade = 1f - k * k;
                float flicker = 1f + (Mathf.PerlinNoise(Time.time * 4f, 0.3f) - 0.5f) * 0.15f;
                SetFlash(_flashSize, _glowAlpha * fade);
                SetLight(_glowIntensity * fade * flicker, 1f);
                yield return null;
            }
        }

        private void SetFlash(float size, float alpha)
        {
            if (_flash == null)
            {
                return;
            }

            _flash.transform.localScale = Vector3.one * size;
            Color color = _flash.color;
            color.a = alpha;
            _flash.color = color;
        }

        private void SetLight(float intensity, float radiusScale)
        {
            if (_light == null)
            {
                return;
            }

            _light.intensity = intensity;
            _light.pointLightOuterRadius = _lightRadius * radiusScale;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.9f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
    }
}
