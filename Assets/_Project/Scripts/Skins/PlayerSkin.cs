using System.Collections.Generic;
using UnityEngine;

namespace LastEmber.Skins
{
    /// <summary>
    /// Shows the player in the equipped skin. The Animator keeps playing the original clips;
    /// after it sets a frame, this script swaps it for the same frame of the equipped skin.
    /// So a new skin needs no new animations, only a recolored sheet sliced the same way.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerSkin : MonoBehaviour
    {
        [SerializeField] private SkinLibrary _library;

        private readonly Dictionary<Sprite, Sprite> _swap = new Dictionary<Sprite, Sprite>();
        private SpriteRenderer _renderer;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();

            if (_library == null)
            {
                Debug.LogError("PlayerSkin: assign the Skin Library in the Inspector.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            SkinLibrary.EquippedChanged += Apply;
            Apply(_library.Equipped);
        }

        private void OnDisable()
        {
            SkinLibrary.EquippedChanged -= Apply;
        }

        // Runs after the Animator has set this frame's sprite.
        private void LateUpdate()
        {
            SwapCurrentSprite();
        }

        private void Apply(SkinData target)
        {
            _swap.Clear();
            if (target == null)
            {
                return;
            }

            // Map the frames of every skin (not only the original) to the target,
            // so switching works even if the renderer shows another skin right now.
            foreach (SkinData skin in _library.Skins)
            {
                int count = Mathf.Min(skin.Frames.Length, target.Frames.Length);
                for (int i = 0; i < count; i++)
                {
                    Sprite from = skin.Frames[i];
                    Sprite to = target.Frames[i];
                    if (from != null && to != null && from != to)
                    {
                        _swap[from] = to;
                    }
                }
            }

            SwapCurrentSprite();
        }

        private void SwapCurrentSprite()
        {
            Sprite current = _renderer.sprite;
            if (current != null && _swap.TryGetValue(current, out Sprite replacement))
            {
                _renderer.sprite = replacement;
            }
        }
    }
}
