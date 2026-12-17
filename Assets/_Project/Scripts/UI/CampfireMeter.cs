using LastEmber.World;
using UnityEngine;
using UnityEngine.UI;

namespace LastEmber.UI
{
    /// <summary>
    /// A bar at the bottom of the screen with the campfire's health, so the player sees the fire dying down.
    /// Shakes and flashes when the fire is hit. Built in code: the scene only needs this component.
    /// </summary>
    public class CampfireMeter : MonoBehaviour
    {
        [SerializeField] private Campfire _campfire;
        [SerializeField] private Font _font;
        [SerializeField] private Vector2 _barSize = new Vector2(420f, 26f);
        [SerializeField] private Color _fullColor = new Color(1f, 0.6f, 0.2f, 1f);
        [SerializeField] private Color _lowColor = new Color(0.75f, 0.16f, 0.1f, 1f);
        [SerializeField] private Color _hitColor = new Color(1f, 0.95f, 0.75f, 1f);

        private RectTransform _frame;
        private RectTransform _fill;
        private Image _fillImage;
        private Text _label;
        private float _shownStrength = 1f;
        private float _hitTime = -10f;
        private int _lastHealth = int.MaxValue;

        private void Awake()
        {
            if (_campfire == null)
            {
                _campfire = FindFirstObjectByType<Campfire>();
            }

            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (_campfire == null)
            {
                Debug.LogError("CampfireMeter: no Campfire in the scene.", this);
                enabled = false;
                return;
            }

            Build();
        }

        private void OnEnable()
        {
            if (_campfire != null)
            {
                _campfire.Health.Changed += HandleChanged;
            }
        }

        private void OnDisable()
        {
            if (_campfire != null)
            {
                _campfire.Health.Changed -= HandleChanged;
            }
        }

        private void Start()
        {
            _lastHealth = _campfire.Health.Current;
            _shownStrength = _campfire.Strength;
        }

        private void HandleChanged(int current, int max)
        {
            if (current < _lastHealth)
            {
                _hitTime = Time.unscaledTime;
            }

            _lastHealth = current;
        }

        private void Update()
        {
            float strength = _campfire.Strength;
            _shownStrength = Mathf.MoveTowards(_shownStrength, strength, Time.unscaledDeltaTime * 0.8f);
            _fill.sizeDelta = new Vector2(_barSize.x * _shownStrength, _barSize.y);

            float sinceHit = Time.unscaledTime - _hitTime;
            Color barColor = Color.Lerp(_lowColor, _fullColor, strength);
            _fillImage.color = sinceHit < 0.12f ? _hitColor : barColor;

            // A short shake on every hit.
            float shake = sinceHit < 0.25f ? Mathf.Sin(sinceHit * 90f) * 6f * (1f - sinceHit / 0.25f) : 0f;
            _frame.anchoredPosition = new Vector2(shake, 28f);

            _label.text = _campfire.Health.IsDead ? "THE FIRE IS OUT" : $"FIRE  {Mathf.CeilToInt(strength * 100f)}%";
        }

        private void Build()
        {
            var canvasObject = new GameObject("CampfireMeterCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10; // Above the world, below the pause and main menus.
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Frame: dark box with a border, anchored bottom-center (the day clock is at the top).
            _frame = NewRect("Frame", canvasObject.transform);
            _frame.anchorMin = _frame.anchorMax = new Vector2(0.5f, 0f);
            _frame.pivot = new Vector2(0.5f, 0f);
            _frame.sizeDelta = _barSize + new Vector2(12f, 12f);
            Image frameImage = _frame.gameObject.AddComponent<Image>();
            frameImage.color = new Color(0.06f, 0.05f, 0.09f, 0.9f);
            frameImage.raycastTarget = false;
            Outline border = _frame.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.16f, 0.13f, 0.21f, 1f);
            border.effectDistance = new Vector2(3f, 3f);

            _fill = NewRect("Fill", _frame);
            _fill.anchorMin = _fill.anchorMax = new Vector2(0f, 0.5f);
            _fill.pivot = new Vector2(0f, 0.5f);
            _fill.anchoredPosition = new Vector2(6f, 0f);
            _fill.sizeDelta = _barSize;
            _fillImage = _fill.gameObject.AddComponent<Image>();
            _fillImage.raycastTarget = false;

            RectTransform labelRect = NewRect("Label", _frame);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            _label = labelRect.gameObject.AddComponent<Text>();
            _label.font = _font;
            _label.fontSize = 20;
            _label.fontStyle = FontStyle.Bold;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.color = Color.white;
            _label.raycastTarget = false;
            Shadow shadow = labelRect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);
        }

        private static RectTransform NewRect(string objectName, Transform parent)
        {
            var uiObject = new GameObject(objectName, typeof(RectTransform));
            var rect = (RectTransform)uiObject.transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
