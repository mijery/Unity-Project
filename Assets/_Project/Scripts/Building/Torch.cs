using UnityEngine;

namespace LastEmber.Building
{
    /// <summary>
    /// A torch stuck in the ground: lights up the spot around it at night (its child Light with NightLight).
    /// It burns until the player takes it down in build mode.
    /// The flame is a short sprite loop played by this script, so it needs no Animator.
    /// </summary>
    public class Torch : Structure
    {
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [Tooltip("Flame frames, played in a loop.")]
        [SerializeField] private Sprite[] _frames = new Sprite[0];
        [SerializeField, Min(0.1f)] private float _framesPerSecond = 8f;

        private float _timeOffset;

        public override Sprite PreviewSprite(bool vertical)
        {
            return _frames != null && _frames.Length > 0 ? _frames[0] : null;
        }

        protected override void Awake()
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            // Torches next to each other should not flicker in step.
            _timeOffset = Random.value * 10f;
            base.Awake();
        }

        private void Update()
        {
            if (_spriteRenderer == null || _frames == null || _frames.Length == 0)
            {
                return;
            }

            int frame = Mathf.FloorToInt((Time.time + _timeOffset) * _framesPerSecond) % _frames.Length;
            _spriteRenderer.sprite = _frames[frame];
        }
    }
}
