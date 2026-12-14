using LastEmber.Core;
using UnityEngine;

namespace LastEmber.World
{
    public class MusicPlayer : MonoBehaviour
    {
        [Header("Tracks")]
        [SerializeField] private AudioClip _dayMusic;
        [SerializeField] private AudioClip _nightMusic;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float _volume = 0.6f;
        [Tooltip("Seconds for one track to fade out while the other fades in.")]
        [SerializeField, Min(0.1f)] private float _fadeDuration = 4f;

        [Header("Game Over (optional)")]
        [Tooltip("If set, the music fades out when the game is lost.")]
        [SerializeField] private GameManager _gameManager;

        private AudioSource _daySource;
        private AudioSource _nightSource;
        private bool _isGameOver;

        private void Awake()
        {
            _daySource = CreateSource("Day Music", _dayMusic);
            _nightSource = CreateSource("Night Music", _nightMusic);
        }

        private void OnEnable()
        {
            if (_gameManager != null)
            {
                _gameManager.GameOver += HandleGameOver;
            }
        }

        private void OnDisable()
        {
            if (_gameManager != null)
            {
                _gameManager.GameOver -= HandleGameOver;
            }
        }

        private void Start()
        {
            bool isNight = IsNight();
            AudioSource first = isNight ? _nightSource : _daySource;
            first.volume = _volume;
            Play(first);
        }

        private void Update()
        {
            bool isNight = IsNight();
            float dayTarget = _isGameOver || isNight ? 0f : _volume;
            float nightTarget = _isGameOver || !isNight ? 0f : _volume;
            float step = _volume / _fadeDuration * Time.unscaledDeltaTime;
            FadeTowards(_daySource, dayTarget, step);
            FadeTowards(_nightSource, nightTarget, step);
        }

        private static bool IsNight()
        {
            DayNightCycle cycle = DayNightCycle.Current;
            return cycle != null && cycle.Phase == DayPhase.Night;
        }

        private static void FadeTowards(AudioSource source, float target, float step)
        {
            if (source.clip == null)
            {
                return;
            }

            source.volume = Mathf.MoveTowards(source.volume, target, step);

            if (target > 0f && !source.isPlaying)
            {
                Play(source);
            }
            else if (source.volume <= 0f && source.isPlaying)
            {
                source.Stop();
            }
        }

        private static void Play(AudioSource source)
        {
            if (source.clip != null)
            {
                source.Play();
            }
        }

        private void HandleGameOver(string reason)
        {
            _isGameOver = true;
        }

        private AudioSource CreateSource(string sourceName, AudioClip clip)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);

            AudioSource source = child.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }
    }
}