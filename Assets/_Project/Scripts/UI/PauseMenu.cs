using LastEmber.Core;
using LastEmber.Crafting;
using LastEmber.Saving;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace LastEmber.UI
{
    /// <summary>
    /// Pause menu on the Pause action (Esc): Continue, or Save and Quit.
    /// The menu is built in code, so the scene only needs this component.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private InputActionReference _pauseAction;
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private SaveManager _saveManager;

        [Header("Look")]
        [SerializeField] private Color _backgroundColor = new Color(0f, 0f, 0f, 0.65f);
        [SerializeField] private Color _buttonColor = new Color(0.2f, 0.12f, 0.08f, 0.95f);
        [SerializeField] private Color _buttonHighlightColor = new Color(0.62f, 0.33f, 0.12f, 1f);
        [SerializeField] private Vector2 _buttonSize = new Vector2(400f, 72f);
        [SerializeField, Min(8)] private int _fontSize = 32;

        private GameObject _panel;
        private Button _continueButton;
        private Font _font;
        private InputAction _action;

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

            if (_gameManager == null)
            {
                Debug.LogError("PauseMenu: assign the GameManager in the Inspector.", this);
                enabled = false;
                return;
            }

            _action = FindPauseAction();

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildMenu();
            _panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (_action != null)
            {
                _action.performed += HandlePause;
                _action.Enable();
            }
        }

        private void OnDisable()
        {
            if (_action != null)
            {
                _action.performed -= HandlePause;
            }
        }

        private void HandlePause(InputAction.CallbackContext context)
        {
            // The main menu has its own Back; Esc must not unpause the game behind it.
            // Esc over the crafting window only closes that window.
            if (_gameManager.IsGameOver || MainMenu.IsOpen || CraftingMenu.IsOpen)
            {
                return;
            }

            if (_gameManager.IsPaused)
            {
                Resume();
            }
            else
            {
                Open();
            }
        }

        /// <summary>
        /// The assigned action; else "Pause" from the project-wide actions; else Esc / Start.
        /// </summary>
        private InputAction FindPauseAction()
        {
            if (_pauseAction != null && _pauseAction.action != null)
            {
                return _pauseAction.action;
            }

            InputAction action = InputSystem.actions != null ? InputSystem.actions.FindAction("Pause") : null;
            if (action != null)
            {
                return action;
            }

            action = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            action.AddBinding("<Gamepad>/start");
            return action;
        }

        private void Open()
        {
            _gameManager.SetPaused(true);
            _panel.SetActive(true);
            _continueButton.Select();
        }

        private void Resume()
        {
            _panel.SetActive(false);
            _gameManager.SetPaused(false);
        }

        private void SaveAndQuit()
        {
            if (_saveManager != null)
            {
                _saveManager.Save();
            }

#if UNITY_EDITOR
            EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }

        private void BuildMenu()
        {
            var canvasObject = new GameObject("PauseCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // Above the HUD.

            // Same settings as the HUD canvas, so the sizes match.
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Full-screen dark background; it also blocks clicks on the HUD.
            _panel = CreateUiObject("Panel", canvasObject.transform, typeof(Image));
            Stretch((RectTransform)_panel.transform);
            _panel.GetComponent<Image>().color = _backgroundColor;

            GameObject column = CreateUiObject("Column", _panel.transform,
                typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var layout = column.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var fitter = column.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            CreateText("Title", column.transform, "Paused", _fontSize * 2,
                new Vector2(_buttonSize.x, _fontSize * 3f));
            _continueButton = CreateButton(column.transform, "Continue", Resume);
            CreateButton(column.transform, "Save and Quit", SaveAndQuit);
            CreateText("Hint", column.transform, "The game is also saved when you close it.",
                Mathf.RoundToInt(_fontSize * 0.6f), new Vector2(_buttonSize.x * 1.5f, _fontSize * 1.5f));
        }

        private Button CreateButton(Transform parent, string label, UnityAction onClick)
        {
            GameObject buttonObject = CreateUiObject(label, parent, typeof(Image), typeof(Button));
            ((RectTransform)buttonObject.transform).sizeDelta = _buttonSize;

            // The image stays white; the button tints it, so keyboard/gamepad selection is visible.
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            ColorBlock colors = button.colors;
            colors.normalColor = _buttonColor;
            colors.highlightedColor = _buttonHighlightColor;
            colors.selectedColor = _buttonHighlightColor;
            colors.pressedColor = Color.Lerp(_buttonHighlightColor, Color.black, 0.3f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            Text text = CreateText("Label", buttonObject.transform, label, _fontSize, Vector2.zero);
            Stretch(text.rectTransform);
            return button;
        }

        private Text CreateText(string objectName, Transform parent, string value, int fontSize, Vector2 size)
        {
            GameObject textObject = CreateUiObject(objectName, parent, typeof(Text), typeof(Shadow));
            ((RectTransform)textObject.transform).sizeDelta = size;

            var text = textObject.GetComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        private static GameObject CreateUiObject(string objectName, Transform parent, params System.Type[] components)
        {
            var uiObject = new GameObject(objectName, typeof(RectTransform));
            uiObject.transform.SetParent(parent, false);
            foreach (System.Type component in components)
            {
                uiObject.AddComponent(component);
            }

            return uiObject;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

#if UNITY_EDITOR
        // Called when the component is added: finds the scene objects and the "Pause" action.
        private void Reset()
        {
            _gameManager = FindFirstObjectByType<GameManager>();
            _saveManager = FindFirstObjectByType<SaveManager>();

            foreach (string guid in AssetDatabase.FindAssets("t:InputActionAsset", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is InputActionReference reference && reference.action != null
                        && reference.action.name == "Pause")
                    {
                        _pauseAction = reference;
                        return;
                    }
                }
            }
        }
#endif
    }
}
