using System.Collections.Generic;
using LastEmber.Core;
using LastEmber.Saving;
using LastEmber.Skins;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LastEmber.UI
{
    /// <summary>
    /// Title screen shown over the game scene when it starts: Continue, New Game and Skins.
    /// The game behind it is paused. The whole menu is built in code (layout made for 1920x1080),
    /// so the scene only needs this component.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        private const float StageWidth = 1920f;
        private const float StageHeight = 1080f;

        [Header("Scene (found automatically if empty)")]
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private SaveManager _saveManager;

        [Header("Assets")]
        [SerializeField] private SkinLibrary _skins;
        [SerializeField] private Font _font;
        [SerializeField] private Font _boldFont;
        [SerializeField] private Sprite[] _campfireFrames;
        [Tooltip("Pine, crimson and amber trees for the background.")]
        [SerializeField] private Sprite[] _treeSprites;

        private static readonly Color Background = Hex("#15121d");
        private static readonly Color Ink = Hex("#0f0d18");
        private static readonly Color Cream = Hex("#f6e7c8");
        private static readonly Color Muted = Hex("#b9aec9");
        private static readonly Color Dim = Hex("#8f84a3");
        private static readonly Color Ember = Hex("#e8551f");
        private static readonly Color Panel = Hex("#2a2236");
        private static readonly Color Card = Hex("#1f1a2b");
        private static readonly Color CardSelected = Hex("#2e2640");
        private static readonly Color Gold = Hex("#ffd24a");
        private static readonly Color Ground = Hex("#1e1828");
        private static readonly Color TreeTint = new Color(0.32f, 0.3f, 0.38f, 1f);

        private readonly List<SkinCard> _cards = new List<SkinCard>();
        private readonly List<RectTransform> _embers = new List<RectTransform>();

        private GameObject _canvas;
        private GameObject _mainScreen;
        private GameObject _skinsScreen;
        private Button _continueButton;
        private Button _newGameButton;
        private Image _hero;
        private Image _campfire;
        private Image _skinsGlow;
        private Image _preview;
        private Image _previewSwatch;
        private Text _previewName;
        private Text _previewLine;
        private Button _equipButton;
        private Text _equipLabel;
        private Button _backButton;
        private SkinData _picked;
        private Sprite _glowSprite;

        /// <summary>True while the menu covers the game (the pause menu ignores Esc then).</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>Set before reloading the scene to start playing right away (New Game, Restart).</summary>
        public static bool SkipOnNextLoad { get; set; }

        private class SkinCard
        {
            public SkinData Skin;
            public Button Button;
            public Outline Border;
            public Text Status;
        }

        private void Awake()
        {
            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            if (_saveManager == null)
            {
                _saveManager = FindFirstObjectByType<SaveManager>();
            }

            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (_boldFont == null)
            {
                _boldFont = _font;
            }
        }

        // Runs after SaveManager.Start, so it knows whether a run was loaded.
        private void Start()
        {
            if (SkipOnNextLoad)
            {
                SkipOnNextLoad = false;
                return;
            }

            Open();
        }

        private void OnDestroy()
        {
            if (IsOpen)
            {
                IsOpen = false;
            }
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            Animate(Time.unscaledTime);

            if (_skinsScreen.activeSelf && BackPressed())
            {
                ShowMain();
            }
        }

        public void Open()
        {
            if (_gameManager == null || _gameManager.IsGameOver)
            {
                return;
            }

            if (_canvas == null)
            {
                Build();
            }

            IsOpen = true;
            _gameManager.SetPaused(true);
            _canvas.SetActive(true);
            ShowMain();
        }

        private void Close()
        {
            IsOpen = false;
            _canvas.SetActive(false);
            _gameManager.SetPaused(false);
        }

        private bool HasSave => _saveManager != null && _saveManager.HasLoadedSave;

        private void ContinueGame()
        {
            Close();
        }

        private void NewGame()
        {
            if (!HasSave)
            {
                // Nothing was loaded: the scene is already a fresh day 1.
                Close();
                return;
            }

            SaveSystem.Delete();
            SkipOnNextLoad = true;
            IsOpen = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void ShowMain()
        {
            _skinsScreen.SetActive(false);
            _mainScreen.SetActive(true);

            if (_skins != null && _skins.Equipped != null)
            {
                _hero.sprite = _skins.Equipped.Portrait;
            }

            Select(HasSave ? _continueButton : _newGameButton);
        }

        private void ShowSkins()
        {
            if (_skins == null || _skins.Skins.Count == 0)
            {
                return;
            }

            _mainScreen.SetActive(false);
            _skinsScreen.SetActive(true);
            Pick(_skins.Equipped);

            foreach (SkinCard card in _cards)
            {
                if (card.Skin == _picked)
                {
                    Select(card.Button);
                }
            }
        }

        private void Pick(SkinData skin)
        {
            _picked = skin;
            SkinData equipped = _skins.Equipped;

            _preview.sprite = skin.Portrait;
            _previewName.text = skin.DisplayName;
            _previewLine.text = skin.Description;
            _previewSwatch.color = skin.Color;
            PlaceSwatchBeforeText(_previewSwatch.rectTransform, _previewName, 30f);
            _skinsGlow.color = WithAlpha(skin.Color, 0.3f);

            bool isEquipped = skin == equipped;
            _equipLabel.text = isEquipped ? "Equipped" : "Equip";
            SetButtonColor(_equipButton, skin.Color);

            foreach (SkinCard card in _cards)
            {
                bool isPicked = card.Skin == skin;
                card.Border.effectColor = isPicked ? Gold : Ink;
                SetButtonColor(card.Button, isPicked ? CardSelected : Card);
                card.Status.text = card.Skin == equipped ? "Equipped" : (isPicked ? "Selected" : string.Empty);
            }
        }

        private void EquipPicked()
        {
            _skins.Equip(_picked);
            Pick(_picked);
        }

        private static bool BackPressed()
        {
            return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        }

        private static void Select(Selectable selectable)
        {
            if (selectable != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
            }
        }

        // ---------------------------------------------------------------- Animation

        private void Animate(float time)
        {
            if (_campfire != null && _campfireFrames != null && _campfireFrames.Length > 0)
            {
                _campfire.sprite = _campfireFrames[(int)(time * 8f) % _campfireFrames.Length];
            }

            // Sparks rising from the campfire, each on its own loop.
            for (int i = 0; i < _embers.Count; i++)
            {
                float t = Mathf.Repeat(time * (0.35f + i * 0.07f) + i * 0.37f, 1f);
                float x = 816f + Mathf.Sin(t * 6f + i * 2f) * (18f + i * 4f) + (i - 2.5f) * 10f;
                float y = 860f - t * 420f;
                _embers[i].anchoredPosition = new Vector2(x, -y);
                _embers[i].GetComponent<Image>().color = WithAlpha(_embers[i].GetComponent<Image>().color, 1f - t);
            }
        }

        // ---------------------------------------------------------------- Building

        private void Build()
        {
            _canvas = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas.transform.SetParent(transform, false);

            var canvas = _canvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200; // Above the HUD and the pause menu.

            // Expand: the 1920x1080 stage always fits; wider or taller screens show more background.
            var scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(StageWidth, StageHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Transform root = _canvas.transform;
            Stretch(CreateImage("Background", root, Background).rectTransform);
            _glowSprite = CreateGlowSprite();

            // The stage sits on the bottom edge, so the ground always touches the bottom of the screen.
            RectTransform stage = NewRect("Stage", root);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0f);
            stage.pivot = new Vector2(0.5f, 0f);
            stage.sizeDelta = new Vector2(StageWidth, StageHeight);

            _mainScreen = BuildMainScreen(stage);
            _skinsScreen = BuildSkinsScreen(stage);
        }

        private GameObject BuildMainScreen(RectTransform stage)
        {
            RectTransform screen = NewRect("Main", stage);
            Stretch(screen);

            Image glow = CreateImage("Glow", screen, WithAlpha(Ember, 0.32f));
            glow.sprite = _glowSprite;
            Place(glow.rectTransform, 691f - 800f, 1080f - 800f, 1600f, 1600f);

            float[,] stars = { { 135, 105, 6 }, { 390, 210, 6 }, { 630, 78, 9 }, { 915, 165, 6 }, { 1140, 60, 6 }, { 1815, 135, 9 }, { 1500, 230, 6 } };
            for (int i = 0; i < stars.GetLength(0); i++)
            {
                Image star = CreateImage("Star", screen, i % 2 == 0 ? Hex("#e6e0f5") : Hex("#8f88a8"));
                Place(star.rectTransform, stars[i, 0], stars[i, 1], stars[i, 2], stars[i, 2]);
            }

            if (_treeSprites != null && _treeSprites.Length >= 3)
            {
                CreateTree(screen, _treeSprites[0], -60f, 588f, 240f, 0.9f);
                CreateTree(screen, _treeSprites[1], 75f, 609f, 336f, 1.1f);
                CreateTree(screen, _treeSprites[2], 1635f, 597f, 336f, 0.85f);
                CreateTree(screen, _treeSprites[0], 1770f, 618f, 240f, 1f);
            }

            // Ground: wider than the stage, for wide screens.
            Place(CreateImage("Ground", screen, Ground).rectTransform, -2040f, 984f, 6000f, 96f);
            Place(CreateImage("GroundEdge", screen, Panel).rectTransform, -2040f, 984f, 6000f, 6f);

            _hero = CreateImage("Hero", screen, Color.white);
            _hero.preserveAspect = true;
            Place(_hero.rectTransform, 225f, 420f, 576f, 576f);

            _campfire = CreateImage("Campfire", screen, Color.white);
            _campfire.preserveAspect = true;
            Place(_campfire.rectTransform, 720f, 828f, 192f, 192f);

            Color[] sparkColors = { Hex("#ffd24a"), Hex("#ff9236"), Ember };
            for (int i = 0; i < 6; i++)
            {
                Image spark = CreateImage("Spark", screen, sparkColors[i % 3]);
                Place(spark.rectTransform, 816f, 860f, i % 2 == 0 ? 9f : 6f, i % 2 == 0 ? 9f : 6f);
                _embers.Add(spark.rectTransform);
            }

            // Menu column on the right.
            const float x = 1080f;
            const float width = 660f;

            Text title = CreateText("Title", screen, "LAST EMBER", 102, true, Cream, TextAnchor.UpperLeft);
            AddShadow(title.gameObject, Ember, 6f);
            AddShadow(title.gameObject, Ink, 12f);
            Place(title.rectTransform, x, 150f, width + 40f, 120f);

            Text subtitle = CreateText("Subtitle", screen, "Keep the fire burning until dawn.", 33, false, Muted, TextAnchor.UpperLeft);
            Place(subtitle.rectTransform, x, 276f, width, 44f);

            // Continue: shows the saved day, or is greyed out when there is nothing to continue.
            _continueButton = CreateButton("Continue", screen, Ember, x, 348f, width, 120f);
            Text continueText = CreateText("Label", _continueButton.transform, "Continue", 45, true, Hex("#fff3d6"), TextAnchor.MiddleLeft);
            Place(continueText.rectTransform, 36f, 0f, 360f, 120f);
            string dayText = HasSave ? $"Day {_saveManager.LoadedDay}" : "No saved run";
            Text dayLabel = CreateText("Day", _continueButton.transform, dayText, 27, false, Hex("#ffe2b8"), TextAnchor.MiddleRight);
            Place(dayLabel.rectTransform, 300f, 0f, 324f, 120f);
            _continueButton.onClick.AddListener(ContinueGame);
            if (!HasSave)
            {
                _continueButton.interactable = false;
                continueText.color = Dim;
                dayLabel.color = Dim;
            }

            _newGameButton = CreateButton("New Game", screen, Panel, x, 492f, width, 108f);
            Text newGameText = CreateText("Label", _newGameButton.transform, "New Game", 42, true, Cream, TextAnchor.MiddleLeft);
            Place(newGameText.rectTransform, 36f, 0f, 500f, 108f);
            _newGameButton.onClick.AddListener(NewGame);

            Button skinsButton = CreateButton("Skins", screen, Panel, x, 624f, width, 108f);
            Text skinsText = CreateText("Label", skinsButton.transform, "Skins", 42, true, Cream, TextAnchor.MiddleLeft);
            Place(skinsText.rectTransform, 36f, 0f, 300f, 108f);
            skinsButton.onClick.AddListener(ShowSkins);
            if (_skins != null)
            {
                IReadOnlyList<SkinData> skins = _skins.Skins;
                for (int i = 0; i < skins.Count; i++)
                {
                    Image swatch = CreateImage("Swatch", skinsButton.transform, skins[i].Color);
                    AddOutline(swatch.gameObject, Ink, 3f);
                    Place(swatch.rectTransform, width - 36f - (skins.Count - i) * 33f, 43.5f, 21f, 21f);
                }
            }

            string hint = HasSave ? "New Game erases the saved run and starts from Day 1." : "Esc pauses the game.";
            Place(CreateText("Hint", screen, hint, 24, false, Dim, TextAnchor.UpperLeft).rectTransform, x, 762f, width, 36f);

            return screen.gameObject;
        }

        private GameObject BuildSkinsScreen(RectTransform stage)
        {
            RectTransform screen = NewRect("Skins", stage);
            Stretch(screen);

            _skinsGlow = CreateImage("Glow", screen, Color.clear);
            _skinsGlow.sprite = _glowSprite;
            Place(_skinsGlow.rectTransform, 426f - 650f, 560f - 650f, 1300f, 1300f);

            _backButton = CreateButton("Back", screen, Panel, 96f, 60f, 180f, 84f);
            Place(CreateText("Label", _backButton.transform, "< Back", 33, true, Cream, TextAnchor.MiddleCenter).rectTransform, 0f, 0f, 180f, 84f);
            _backButton.onClick.AddListener(ShowMain);

            Text title = CreateText("Title", screen, "Choose your armor", 66, true, Cream, TextAnchor.MiddleLeft);
            AddShadow(title.gameObject, Ink, 6f);
            Place(title.rectTransform, 318f, 60f, 1000f, 84f);

            // Left: large preview of the picked skin.
            Image panel = CreateImage("Preview Panel", screen, Card);
            AddOutline(panel.gameObject, Ink, 6f);
            AddShadow(panel.gameObject, Ink, 9f);
            Place(panel.rectTransform, 96f, 186f, 660f, 750f);

            _preview = CreateImage("Preview", panel.transform, Color.white);
            _preview.preserveAspect = true;
            Place(_preview.rectTransform, 114f, 36f, 432f, 432f);

            _previewName = CreateText("Name", panel.transform, string.Empty, 48, true, Cream, TextAnchor.MiddleCenter);
            Place(_previewName.rectTransform, 0f, 489f, 660f, 60f);
            _previewSwatch = CreateImage("Swatch", panel.transform, Color.white);
            AddOutline(_previewSwatch.gameObject, Ink, 4f);
            Place(_previewSwatch.rectTransform, 0f, 504f, 30f, 30f);

            _previewLine = CreateText("Description", panel.transform, string.Empty, 27, false, Muted, TextAnchor.MiddleCenter);
            Place(_previewLine.rectTransform, 24f, 558f, 612f, 44f);

            _equipButton = CreateButton("Equip", panel.transform, Ember, 36f, 624f, 588f, 96f);
            _equipLabel = CreateText("Label", _equipButton.transform, "Equip", 39, true, Hex("#fff7e6"), TextAnchor.MiddleCenter);
            AddShadow(_equipLabel.gameObject, new Color(0f, 0f, 0f, 0.35f), 3f);
            Place(_equipLabel.rectTransform, 0f, 0f, 588f, 96f);
            _equipButton.onClick.AddListener(EquipPicked);

            // Right: one card per skin, 3 columns.
            if (_skins != null)
            {
                IReadOnlyList<SkinData> skins = _skins.Skins;
                for (int i = 0; i < skins.Count; i++)
                {
                    _cards.Add(CreateSkinCard(screen, skins[i], 828f + (i % 3) * 342f, 186f + (i / 3) * 354f));
                }
            }

            screen.gameObject.SetActive(false);
            return screen.gameObject;
        }

        private SkinCard CreateSkinCard(Transform parent, SkinData skin, float x, float y)
        {
            Button button = CreateButton(skin.DisplayName, parent, Card, x, y, 312f, 324f);
            var card = new SkinCard
            {
                Skin = skin,
                Button = button,
                Border = button.GetComponent<Outline>(),
            };

            Image sprite = CreateImage("Sprite", button.transform, Color.white);
            sprite.sprite = skin.Frames.Length > 0 ? skin.Frames[0] : skin.Portrait;
            sprite.preserveAspect = true;
            Place(sprite.rectTransform, 60f, 18f, 192f, 192f);

            Text name = CreateText("Name", button.transform, skin.DisplayName, 33, true, Cream, TextAnchor.MiddleCenter);
            Place(name.rectTransform, 0f, 216f, 312f, 45f);
            Image swatch = CreateImage("Swatch", button.transform, skin.Color);
            AddOutline(swatch.gameObject, Ink, 3f);
            Place(swatch.rectTransform, 0f, 228f, 21f, 21f);
            PlaceSwatchBeforeText(swatch.rectTransform, name, 21f);

            card.Status = CreateText("Status", button.transform, string.Empty, 21, false, Dim, TextAnchor.MiddleCenter);
            Place(card.Status.rectTransform, 0f, 264f, 312f, 33f);

            button.onClick.AddListener(() => Pick(skin));
            return card;
        }

        private void CreateTree(Transform parent, Sprite sprite, float x, float y, float width, float brightness)
        {
            Image tree = CreateImage("Tree", parent, new Color(TreeTint.r * brightness, TreeTint.g * brightness, TreeTint.b * brightness, 1f));
            tree.sprite = sprite;
            tree.preserveAspect = true;
            Place(tree.rectTransform, x, y, width, 432f);
        }

        // ---------------------------------------------------------------- UI helpers

        /// <summary>A chunky pixel button: flat color, dark border, hard drop shadow, darker bottom edge.</summary>
        private Button CreateButton(string objectName, Transform parent, Color color, float x, float y, float width, float height)
        {
            Image image = CreateImage(objectName, parent, Color.white);
            image.raycastTarget = true;
            AddOutline(image.gameObject, Ink, 6f);
            AddShadow(image.gameObject, Ink, 9f);
            Place(image.rectTransform, x, y, width, height);

            Image edge = CreateImage("Edge", image.transform, new Color(0f, 0f, 0f, 0.28f));
            edge.rectTransform.anchorMin = Vector2.zero;
            edge.rectTransform.anchorMax = new Vector2(1f, 0f);
            edge.rectTransform.pivot = new Vector2(0.5f, 0f);
            edge.rectTransform.sizeDelta = new Vector2(0f, 9f);

            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            SetButtonColor(button, color);
            return button;
        }

        // The button's tint multiplies its whole mesh, border included, so the tints stay grey
        // (a colored tint would turn a gold border dark) and the color itself goes on the Image.
        private static void SetButtonColor(Button button, Color color)
        {
            ((Image)button.targetGraphic).color = Color.Lerp(color, Color.white, 0.13f);

            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.87f, 0.87f, 0.87f, 1f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 1f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
        }

        private Text CreateText(string objectName, Transform parent, string value, int size, bool bold, Color color, TextAnchor alignment)
        {
            RectTransform rect = NewRect(objectName, parent);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = bold ? _boldFont : _font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        private static Image CreateImage(string objectName, Transform parent, Color color)
        {
            RectTransform rect = NewRect(objectName, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform NewRect(string objectName, Transform parent)
        {
            var uiObject = new GameObject(objectName, typeof(RectTransform));
            uiObject.layer = parent.gameObject.layer;
            var rect = (RectTransform)uiObject.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Positions a rect by its top-left corner, in pixels from the parent's top-left corner.</summary>
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Puts a color swatch just left of a centered text.</summary>
        private static void PlaceSwatchBeforeText(RectTransform swatch, Text text, float size)
        {
            RectTransform textRect = text.rectTransform;
            float textLeft = textRect.anchoredPosition.x + (textRect.sizeDelta.x - text.preferredWidth) / 2f;
            Vector2 position = swatch.anchoredPosition;
            position.x = textLeft - size - 15f;
            swatch.anchoredPosition = position;
        }

        private static void AddOutline(GameObject target, Color color, float width)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(width, width);
        }

        private static void AddShadow(GameObject target, Color color, float offset)
        {
            Shadow shadow = target.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = new Vector2(offset, -offset);
        }

        /// <summary>A soft white disc, tinted by the Image color, for the campfire and skin glows.</summary>
        private static Sprite CreateGlowSprite()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color32[size * size];
            float half = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                    float alpha = Mathf.Clamp01(1f - distance);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.magenta;
        }
    }
}
