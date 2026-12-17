using System.Collections.Generic;
using LastEmber.Items;
using LastEmber.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastEmber.Crafting
{
    /// <summary>
    /// Small crafting window on the Craft action (I). Lists the recipes with their cost
    /// (what the player has / what it takes); a recipe is crafted by clicking its button.
    /// The game keeps running behind it. I or Esc closes it.
    /// The window is built in code, so the scene only needs this component.
    /// </summary>
    public class CraftingMenu : MonoBehaviour
    {
        private const float Width = 760f;
        private const float RowHeight = 116f;
        private const float RowGap = 10f;
        private const float HeaderHeight = 92f;
        private const float FooterHeight = 58f;
        private const float Padding = 24f;

        private static readonly Color Shade = new Color(0f, 0f, 0f, 0.35f);
        private static readonly Color Window = new Color32(0x15, 0x12, 0x1d, 0xf2);
        private static readonly Color Card = new Color32(0x1f, 0x1a, 0x2b, 0xff);
        private static readonly Color Slot = new Color32(0x2a, 0x22, 0x36, 0xff);
        private static readonly Color Cream = new Color32(0xf6, 0xe7, 0xc8, 0xff);
        private static readonly Color Muted = new Color32(0xb9, 0xae, 0xc9, 0xff);
        private static readonly Color Dim = new Color32(0x8f, 0x84, 0xa3, 0xff);
        private static readonly Color Ember = new Color32(0xe8, 0x55, 0x1f, 0xff);
        private static readonly Color Enough = new Color32(0x9f, 0xe0, 0x7a, 0xff);
        private static readonly Color Missing = new Color32(0xff, 0x6b, 0x5a, 0xff);

        [SerializeField] private PlayerInventory _inventory;
        [SerializeField] private List<CraftingRecipe> _recipes = new List<CraftingRecipe>();

        [Header("Input (optional)")]
        [Tooltip("Opens and closes the menu. If empty: the \"Craft\" action (I), else the I key.")]
        [SerializeField] private InputActionReference _toggleAction;

        [Header("Look")]
        [SerializeField] private Font _font;
        [SerializeField] private Font _boldFont;

        private readonly List<Row> _rows = new List<Row>();
        private InputAction _toggle;
        private GameObject _canvas;

        /// <summary>True while the window is open: attacks, building and throwing wait.</summary>
        public static bool IsOpen { get; private set; }

        private class Row
        {
            public CraftingRecipe Recipe;
            public Button Button;
            public Image ButtonImage;
            public Text ButtonLabel;
            public Text Owned;
            public readonly List<Text> Costs = new List<Text>();
        }

        private void Awake()
        {
            if (_inventory == null)
            {
                _inventory = FindAnyObjectByType<PlayerInventory>();
            }

            _font = _font != null ? _font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _boldFont = _boldFont != null ? _boldFont : _font;

            _toggle = _toggleAction != null && _toggleAction.action != null
                ? _toggleAction.action
                : InputSystem.actions != null ? InputSystem.actions.FindAction("Craft") : null;
            if (_toggle == null)
            {
                _toggle = new InputAction("Craft", InputActionType.Button, "<Keyboard>/i");
            }

            Build();
            SetOpen(false);
        }

        private void OnEnable()
        {
            _toggle.performed += HandleToggle;
            _toggle.Enable();
            if (_inventory != null)
            {
                _inventory.Changed += Refresh;
            }
        }

        private void OnDisable()
        {
            _toggle.performed -= HandleToggle;
            if (_inventory != null)
            {
                _inventory.Changed -= Refresh;
            }

            IsOpen = false;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            // Pause, Game Over or the title screen take over the screen: step aside.
            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (escape || Time.timeScale <= 0f || MainMenu.IsOpen)
            {
                SetOpen(false);
            }
        }

        private void HandleToggle(InputAction.CallbackContext context)
        {
            if (!IsOpen && (Time.timeScale <= 0f || MainMenu.IsOpen))
            {
                return;
            }

            SetOpen(!IsOpen);
        }

        private void SetOpen(bool open)
        {
            IsOpen = open;
            _canvas.SetActive(open);
            if (open)
            {
                Refresh();
            }
        }

        private void Craft(CraftingRecipe recipe)
        {
            // The inventory's Changed event refreshes the rows.
            recipe.TryCraft(_inventory);
        }

        private void Refresh()
        {
            if (!IsOpen || _inventory == null)
            {
                return;
            }

            foreach (Row row in _rows)
            {
                IReadOnlyList<CraftingRecipe.Ingredient> ingredients = row.Recipe.Ingredients;
                for (int i = 0; i < row.Costs.Count; i++)
                {
                    int have = _inventory.Count(ingredients[i].Item);
                    row.Costs[i].text = $"{have}/{ingredients[i].Amount}";
                    row.Costs[i].color = have >= ingredients[i].Amount ? Enough : Missing;
                }

                bool canCraft = row.Recipe.CanCraft(_inventory);
                row.Button.interactable = canCraft;
                row.ButtonImage.color = canCraft ? Ember : Slot;
                row.ButtonLabel.color = canCraft ? Cream : Dim;
                row.Owned.text = $"have {_inventory.Count(row.Recipe.Result)}";
            }
        }

        [ContextMenu("Debug: Give Materials For Every Recipe")]
        private void GiveMaterials()
        {
            foreach (CraftingRecipe recipe in _recipes)
            {
                foreach (CraftingRecipe.Ingredient ingredient in recipe.Ingredients)
                {
                    _inventory.Add(ingredient.Item, ingredient.Amount * 3);
                }
            }
        }

        // ---------- Building the window ----------

        private void Build()
        {
            _canvas = new GameObject("CraftingCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas.transform.SetParent(transform, false);
            var canvas = _canvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image shade = CreateImage("Shade", _canvas.transform, Shade);
            Stretch(shade.rectTransform);
            shade.raycastTarget = false;

            int count = _recipes.Count;
            float height = HeaderHeight + count * RowHeight + Mathf.Max(0, count - 1) * RowGap + FooterHeight;
            Image window = CreateImage("Window", _canvas.transform, Window);
            RectTransform windowRect = window.rectTransform;
            windowRect.anchorMin = windowRect.anchorMax = windowRect.pivot = new Vector2(0.5f, 0.5f);
            windowRect.sizeDelta = new Vector2(Width, height);

            Place(CreateImage("Accent", windowRect, Ember).rectTransform, 0f, 0f, Width, 6f);
            Place(CreateText("Title", windowRect, "CRAFTING", 44, true, Cream, TextAnchor.MiddleLeft).rectTransform,
                Padding, 14f, 400f, 64f);
            Place(CreateText("Close", windowRect, "I / Esc  close", 22, false, Dim, TextAnchor.MiddleRight).rectTransform,
                Width - Padding - 300f, 14f, 300f, 64f);

            for (int i = 0; i < count; i++)
            {
                if (_recipes[i] != null && _recipes[i].Result != null)
                {
                    _rows.Add(CreateRow(windowRect, _recipes[i], HeaderHeight + i * (RowHeight + RowGap)));
                }
            }

            Place(CreateText("Hint", windowRect, "B  build fences and torches        RMB  throw a bomb", 22, false, Dim,
                TextAnchor.MiddleCenter).rectTransform, Padding, height - FooterHeight, Width - Padding * 2f, FooterHeight);
        }

        private Row CreateRow(RectTransform window, CraftingRecipe recipe, float y)
        {
            var row = new Row { Recipe = recipe };
            float rowWidth = Width - Padding * 2f;
            RectTransform card = CreateImage(recipe.name, window, Card).rectTransform;
            Place(card, Padding, y, rowWidth, RowHeight);

            Place(CreateImage("IconSlot", card, Slot).rectTransform, 14f, 14f, 88f, 88f);
            Image icon = CreateImage("Icon", card, Color.white);
            icon.sprite = recipe.Result.Icon;
            icon.preserveAspect = true;
            Place(icon.rectTransform, 22f, 22f, 72f, 72f);

            string name = recipe.ResultAmount > 1
                ? $"{recipe.Result.DisplayName} x{recipe.ResultAmount}"
                : recipe.Result.DisplayName;
            Place(CreateText("Name", card, name.ToUpper(), 30, true, Cream, TextAnchor.MiddleLeft).rectTransform,
                120f, 8f, 300f, 38f);
            row.Owned = CreateText("Owned", card, string.Empty, 20, false, Dim, TextAnchor.MiddleLeft);
            Place(row.Owned.rectTransform, 430f, 10f, 120f, 36f);
            Place(CreateText("Description", card, recipe.Description, 20, false, Muted, TextAnchor.MiddleLeft).rectTransform,
                120f, 44f, 440f, 28f);

            float x = 120f;
            foreach (CraftingRecipe.Ingredient ingredient in recipe.Ingredients)
            {
                Image costIcon = CreateImage("CostIcon", card, Color.white);
                costIcon.sprite = ingredient.Item != null ? ingredient.Item.Icon : null;
                costIcon.preserveAspect = true;
                Place(costIcon.rectTransform, x, 76f, 28f, 28f);
                Text cost = CreateText("Cost", card, string.Empty, 22, true, Enough, TextAnchor.MiddleLeft);
                Place(cost.rectTransform, x + 32f, 74f, 72f, 32f);
                row.Costs.Add(cost);
                x += 108f;
            }

            row.ButtonImage = CreateImage("Craft", card, Ember);
            Place(row.ButtonImage.rectTransform, rowWidth - 14f - 140f, (RowHeight - 60f) * 0.5f, 140f, 60f);
            row.Button = row.ButtonImage.gameObject.AddComponent<Button>();
            row.Button.targetGraphic = row.ButtonImage;
            row.Button.onClick.AddListener(() => Craft(recipe));
            row.ButtonLabel = CreateText("Label", row.ButtonImage.transform, "CRAFT", 26, true, Cream, TextAnchor.MiddleCenter);
            Stretch(row.ButtonLabel.rectTransform);

            return row;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private Text CreateText(string name, Transform parent, string content, int size, bool bold, Color color,
            TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = bold ? _boldFont : _font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        // Top-left based placement inside the parent, in reference pixels.
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
