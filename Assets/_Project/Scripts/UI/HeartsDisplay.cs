using System.Collections.Generic;
using LastEmber.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace LastEmber.UI
{
    /// <summary>
    /// Shows a Health as a row of hearts: one heart per health point.
    /// Put it on a UI object with a HorizontalLayoutGroup; the hearts are created at runtime.
    /// </summary>
    public class HeartsDisplay : MonoBehaviour
    {
        [SerializeField] private Health _health;
        [SerializeField] private Sprite _fullHeart;
        [SerializeField] private Sprite _emptyHeart;
        [SerializeField] private Vector2 _heartSize = new Vector2(48f, 48f);

        private readonly List<Image> _hearts = new List<Image>();

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.Changed += Refresh;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.Changed -= Refresh;
            }
        }

        private void Start()
        {
            if (_health == null)
            {
                Debug.LogError("HeartsDisplay: assign the Health in the Inspector.", this);
                return;
            }

            Refresh(_health.Current, _health.Max);
        }

        private void Refresh(int current, int max)
        {
            while (_hearts.Count < max)
            {
                _hearts.Add(CreateHeart(_hearts.Count));
            }

            for (int i = 0; i < _hearts.Count; i++)
            {
                _hearts[i].gameObject.SetActive(i < max);
                _hearts[i].sprite = i < current ? _fullHeart : _emptyHeart;
            }
        }

        private Image CreateHeart(int index)
        {
            var heart = new GameObject($"Heart_{index}", typeof(RectTransform), typeof(Image));
            heart.transform.SetParent(transform, false);
            ((RectTransform)heart.transform).sizeDelta = _heartSize;

            var image = heart.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }
    }
}
