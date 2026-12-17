using LastEmber.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace LastEmber.UI
{
    /// <summary>
    /// A wide red health bar at the top of the screen with the boss's name.
    /// Appears when a boss enters the fight and disappears after it dies.
    /// Built in code, so the scene only needs this component.
    /// </summary>
    public class BossHealthBar : MonoBehaviour
    {
        [SerializeField] private Font _font;
        [SerializeField] private Vector2 _barSize = new Vector2(900f, 30f);
        [SerializeField] private Color _fillColor = new Color(0.85f, 0.1f, 0.12f, 1f);
        [SerializeField] private Color _trailColor = new Color(1f, 0.85f, 0.6f, 1f);
        [Tooltip("How fast the pale trail catches up with the red fill (share of the bar per second).")]
        [SerializeField, Min(0.01f)] private float _trailSpeed = 0.5f;

        private GameObject _root;
        private RectTransform _fill;
        private RectTransform _trail;
        private Text _name;
        private Boss _boss;
        private float _shown = 1f;
        private float _trailShown = 1f;
        private float _hideAt = -1f;

        private void Awake()
        {
            Build();
            _root.SetActive(false);
        }

        private void OnEnable()
        {
            Boss.Appeared += Show;
        }

        private void OnDisable()
        {
            Boss.Appeared -= Show;
            Unsubscribe();
        }

        private void Start()
        {
            if (Boss.Current != null)
            {
                Show(Boss.Current);
            }
        }

        private void Update()
        {
            if (!_root.activeSelf)
            {
                return;
            }

            // The pale part shows the damage just taken, then shrinks to the red fill.
            _trailShown = Mathf.MoveTowards(_trailShown, _shown, _trailSpeed * Time.deltaTime);
            SetWidth(_fill, _shown);
            SetWidth(_trail, _trailShown);

            if (_hideAt > 0f && Time.time >= _hideAt)
            {
                _hideAt = -1f;
                _root.SetActive(false);
            }
        }

        private void Show(Boss boss)
        {
            Unsubscribe();
            _boss = boss;
            _boss.Health.Changed += HandleChanged;
            _boss.Health.Died += HandleDied;
            _name.text = boss.DisplayName.ToUpper();
            _shown = _trailShown = Ratio(boss.Health.Current, boss.Health.Max);
            _hideAt = -1f;
            _root.SetActive(true);
        }

        private void Unsubscribe()
        {
            if (_boss != null && _boss.Health != null)
            {
                _boss.Health.Changed -= HandleChanged;
                _boss.Health.Died -= HandleDied;
            }

            _boss = null;
        }

        private void HandleChanged(int current, int max)
        {
            _shown = Ratio(current, max);
        }

        private void HandleDied()
        {
            _shown = 0f;
            _hideAt = Time.time + 2f;
            Unsubscribe();
        }

        private static float Ratio(int current, int max) => max > 0 ? Mathf.Clamp01((float)current / max) : 0f;

        private void SetWidth(RectTransform bar, float ratio)
        {
            bar.sizeDelta = new Vector2(_barSize.x * ratio, _barSize.y);
        }

        private void Build()
        {
            _root = new GameObject("BossBarCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _root.transform.SetParent(transform, false);
            var canvas = _root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = _root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Below the day clock.
            RectTransform frame = CreateImage("Frame", _root.transform, new Color(0.05f, 0.03f, 0.05f, 0.9f));
            frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 1f);
            frame.pivot = new Vector2(0.5f, 1f);
            frame.anchoredPosition = new Vector2(0f, -96f);
            frame.sizeDelta = _barSize + new Vector2(8f, 8f);

            RectTransform back = CreateImage("Back", frame, new Color(0.25f, 0.05f, 0.06f, 1f));
            PlaceLeft(back, _barSize.x);
            _trail = CreateImage("Trail", frame, _trailColor);
            PlaceLeft(_trail, _barSize.x);
            _fill = CreateImage("Fill", frame, _fillColor);
            PlaceLeft(_fill, _barSize.x);

            var nameObject = new GameObject("Name", typeof(RectTransform), typeof(Text));
            var nameRect = (RectTransform)nameObject.transform;
            nameRect.SetParent(frame, false);
            nameRect.anchorMin = nameRect.anchorMax = new Vector2(0.5f, 1f);
            nameRect.pivot = new Vector2(0.5f, 0f);
            nameRect.anchoredPosition = new Vector2(0f, 4f);
            nameRect.sizeDelta = new Vector2(_barSize.x, 40f);
            _name = nameObject.GetComponent<Text>();
            _name.font = _font != null ? _font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _name.fontSize = 30;
            _name.alignment = TextAnchor.LowerCenter;
            _name.color = new Color(1f, 0.82f, 0.75f, 1f);
            _name.raycastTarget = false;
            var outline = nameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
        }

        private void PlaceLeft(RectTransform rect, float width)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(4f, 0f);
            rect.sizeDelta = new Vector2(width, _barSize.y);
        }

        private static RectTransform CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return (RectTransform)go.transform;
        }
    }
}
