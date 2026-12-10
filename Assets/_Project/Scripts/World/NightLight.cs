using LastEmber.Combat;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastEmber.World
{
    /// <summary>
    /// A 2D light that shines at night (campfire, player lantern) and can flicker like a flame.
    /// If a source Health is set, the light goes out when the source dies.
    /// </summary>
    [RequireComponent(typeof(Light2D))]
    public class NightLight : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _intensity = 1f;
        [Tooltip("Share of the intensity kept during the day (0 = off in daylight).")]
        [SerializeField, Range(0f, 1f)] private float _dayFactor;

        [Header("Flicker")]
        [SerializeField, Range(0f, 0.5f)] private float _flickerAmount = 0.12f;
        [SerializeField, Min(0f)] private float _flickerSpeed = 3f;

        [Header("Optional")]
        [Tooltip("The light fades out when this Health dies (e.g. the campfire).")]
        [SerializeField] private Health _source;
        [SerializeField, Min(0.01f)] private float _fadeOutTime = 1.5f;

        private Light2D _light;
        private float _baseRadius;
        private float _noiseSeed;
        private float _alive = 1f;

        /// <summary>Lets buffs (e.g. a night-vision book) change the light at runtime.</summary>
        public float Intensity
        {
            get => _intensity;
            set => _intensity = Mathf.Max(0f, value);
        }

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _baseRadius = _light.pointLightOuterRadius;
            _noiseSeed = Random.value * 100f;
        }

        private void Update()
        {
            float night = DayNightCycle.Current != null ? DayNightCycle.Current.NightAmount : 1f;
            float daylightFactor = Mathf.Lerp(_dayFactor, 1f, night);

            float noise = Mathf.PerlinNoise(Time.time * _flickerSpeed, _noiseSeed) - 0.5f;
            float flicker = 1f + noise * 2f * _flickerAmount;

            if (_source != null && _source.IsDead)
            {
                _alive = Mathf.MoveTowards(_alive, 0f, Time.deltaTime / _fadeOutTime);
            }

            _light.intensity = _intensity * daylightFactor * flicker * _alive;
            _light.pointLightOuterRadius = _baseRadius * (1f + noise * _flickerAmount);
        }
    }
}
