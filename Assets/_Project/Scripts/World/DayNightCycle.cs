using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastEmber.World
{
    public enum DayPhase
    {
        Day,
        Night
    }

    /// <summary>
    /// Counts days and nights and darkens the world at night through the Global Light 2D.
    /// Other scripts read <see cref="Current"/> or subscribe to DayStarted / NightStarted.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [Header("Timing (seconds)")]
        [SerializeField, Min(5f)] private float _dayDuration = 90f;
        [SerializeField, Min(5f)] private float _nightDuration = 90f;
        [Tooltip("How long dusk and dawn take, at the end of each phase.")]
        [SerializeField, Min(0f)] private float _transitionDuration = 12f;

        [Header("Lighting")]
        [SerializeField] private Light2D _globalLight;
        [SerializeField] private Color _dayColor = Color.white;
        [SerializeField] private Color _nightColor = new Color(0.45f, 0.5f, 0.85f, 1f);
        [SerializeField, Min(0f)] private float _dayIntensity = 1f;
        [SerializeField, Min(0f)] private float _nightIntensity = 0.05f;

        private float _timeInPhase;
        private bool _started;

        /// <summary>The active cycle in the scene (there is only one).</summary>
        public static DayNightCycle Current { get; private set; }

        /// <summary>Called with the day number when a day begins (also for day 1).</summary>
        public event Action<int> DayStarted;

        /// <summary>Called with the night number when a night begins.</summary>
        public event Action<int> NightStarted;

        public int Day { get; private set; } = 1;
        public DayPhase Phase { get; private set; } = DayPhase.Day;
        public float PhaseTimeLeft => Mathf.Max(CurrentPhaseDuration - _timeInPhase, 0f);

        /// <summary>Seconds since the current day or night began.</summary>
        public float TimeInPhase => _timeInPhase;

        /// <summary>0 = full daylight, 1 = full night. Changes smoothly at dusk and dawn.</summary>
        public float NightAmount { get; private set; }

        private float CurrentPhaseDuration => Phase == DayPhase.Day ? _dayDuration : _nightDuration;

        private void Awake()
        {
            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        private void Update()
        {
            // Day 1 is announced on the first frame, when every listener has subscribed.
            if (!_started)
            {
                _started = true;
                DayStarted?.Invoke(Day);
            }

            _timeInPhase += Time.deltaTime;
            if (_timeInPhase >= CurrentPhaseDuration)
            {
                SwitchPhase();
            }

            NightAmount = CalculateNightAmount();
            ApplyLighting();
        }

        /// <summary>
        /// Continues a saved run: sets the day, the phase and the time in it.
        /// Call it before the first Update (the SaveManager does it in Start).
        /// DayStarted / NightStarted are not called again for the restored day,
        /// otherwise morning events (new crates) would repeat on every load.
        /// </summary>
        public void Restore(int day, DayPhase phase, float timeInPhase)
        {
            Day = Mathf.Max(1, day);
            Phase = phase;
            _timeInPhase = Mathf.Clamp(timeInPhase, 0f, CurrentPhaseDuration);
            _started = true;

            NightAmount = CalculateNightAmount();
            ApplyLighting();
        }

        private void SwitchPhase()
        {
            _timeInPhase = 0f;

            if (Phase == DayPhase.Day)
            {
                Phase = DayPhase.Night;
                NightStarted?.Invoke(Day);
            }
            else
            {
                Phase = DayPhase.Day;
                Day++;
                DayStarted?.Invoke(Day);
            }
        }

        private float CalculateNightAmount()
        {
            float duration = CurrentPhaseDuration;
            float fade = Mathf.InverseLerp(duration - _transitionDuration, duration, _timeInPhase);

            // Day: dusk at the end of the day. Night: dawn at the end of the night.
            return Phase == DayPhase.Day ? fade : 1f - fade;
        }

        private void ApplyLighting()
        {
            if (_globalLight == null)
            {
                return;
            }

            _globalLight.color = Color.Lerp(_dayColor, _nightColor, NightAmount);
            _globalLight.intensity = Mathf.Lerp(_dayIntensity, _nightIntensity, NightAmount);
        }

        // Right-click the component header in Play Mode to test without waiting.
        [ContextMenu("Debug: Skip To Dusk Or Dawn")]
        private void DebugSkipPhase()
        {
            _timeInPhase = Mathf.Max(_timeInPhase, CurrentPhaseDuration - _transitionDuration);
        }
    }
}
