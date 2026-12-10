using System.Collections.Generic;
using LastEmber.Items;
using UnityEngine;
using UnityEngine.UI;

namespace LastEmber.UI
{
    /// <summary>
    /// Shows every item the player carries as an icon with a count.
    /// The slots are created in code, so new items appear without editing the UI.
    /// </summary>
    public class InventoryDisplay : MonoBehaviour
    {
        [SerializeField] private PlayerInventory _inventory;
        [SerializeField] private Vector2 _slotSize = new Vector2(56f, 56f);
        [SerializeField] private Color _slotColor = new Color(0.08f, 0.05f, 0.05f, 0.6f);
        [SerializeField, Min(8)] private int _fontSize = 22;

        private readonly List<GameObject> _slots = new List<GameObject>();
        private Font _font;

        private void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void OnEnable()
        {
            if (_inventory != null)
            {
                _inventory.Changed += Refresh;
            }
        }

        private void OnDisable()
        {
            if (_inventory != null)
            {
                _inventory.Changed -= Refresh;
            }
        }

        private void Start()
        {
            Refresh();
        }

        private void Refresh()
        {
            foreach (GameObject slot in _slots)
            {
                Destroy(slot);
            }

            _slots.Clear();

            if (_inventory == null)
            {
                return;
            }

            foreach (ItemData item in _inventory.Items)
            {
                _slots.Add(CreateSlot(item, _inventory.Count(item)));
            }
        }

        private GameObject CreateSlot(ItemData item, int count)
        {
            var slot = new GameObject(item.DisplayName, typeof(RectTransform), typeof(Image));
            slot.transform.SetParent(transform, false);
            ((RectTransform)slot.transform).sizeDelta = _slotSize;
            slot.GetComponent<Image>().color = _slotColor;

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            var iconRect = (RectTransform)icon.transform;
            iconRect.SetParent(slot.transform, false);
            iconRect.sizeDelta = _slotSize * 0.75f;
            var iconImage = icon.GetComponent<Image>();
            iconImage.sprite = item.Icon;
            iconImage.preserveAspect = true;

            var label = new GameObject("Count", typeof(RectTransform), typeof(Text), typeof(Shadow));
            var labelRect = (RectTransform)label.transform;
            labelRect.SetParent(slot.transform, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(2f, 0f);
            labelRect.offsetMax = new Vector2(-4f, 0f);
            var text = label.GetComponent<Text>();
            text.font = _font;
            text.fontSize = _fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.LowerRight;
            text.color = Color.white;
            text.text = count.ToString();

            return slot;
        }
    }
}
