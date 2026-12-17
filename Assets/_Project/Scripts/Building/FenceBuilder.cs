using LastEmber.Items;
using LastEmber.UI;
using LastEmber.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace LastEmber.Building
{
    /// <summary>
    /// Build mode for fences. B (or the right shoulder on a gamepad) turns it on and off,
    /// R (or pressing the right stick) turns the section between left-right and up-down.
    /// E (Interact) builds it for branches and stones, or takes down a fence that is already there
    /// and gives the materials back.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class FenceBuilder : MonoBehaviour
    {
        [Header("Cost of one fence section")]
        [SerializeField] private ItemData _branch;
        [SerializeField, Min(0)] private int _branchCost = 10;
        [SerializeField] private ItemData _stone;
        [SerializeField, Min(0)] private int _stoneCost = 2;

        [Header("Fence")]
        [SerializeField] private Fence _fencePrefab;

        [Header("Input (optional)")]
        [Tooltip("Builds or takes down. If empty: the \"Interact\" action (E, left shoulder).")]
        [SerializeField] private InputActionReference _placeAction;

        [Header("Look")]
        [SerializeField] private Font _font;
        [SerializeField] private Color _canBuildColor = new Color(0.55f, 1f, 0.55f, 0.65f);
        [SerializeField] private Color _cannotBuildColor = new Color(1f, 0.35f, 0.35f, 0.55f);
        [SerializeField] private Color _removeColor = new Color(1f, 0.85f, 0.4f, 0.75f);

        private PlayerInventory _inventory;
        private Player.PlayerMovement _movement;
        private SpriteRenderer _playerRenderer;
        private MapBoundary _map;
        private InputAction _place;
        private SpriteRenderer _ghost;
        private GameObject _hint;
        private Text _hintText;
        private Transform _fences;

        public bool IsBuilding { get; private set; }

        /// <summary>True: the next section runs up-down; false: left-right.</summary>
        public bool BuildVertical { get; private set; }

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _movement = GetComponent<Player.PlayerMovement>();
            _playerRenderer = GetComponent<SpriteRenderer>();
            _map = FindFirstObjectByType<MapBoundary>();
            _fences = new GameObject("Fences").transform;

            if (_fencePrefab == null || _branch == null || _stone == null)
            {
                Debug.LogError("FenceBuilder: assign the Fence prefab, Branch and Stone (right-click the component > Reset).", this);
                enabled = false;
                return;
            }

            _place = _placeAction != null && _placeAction.action != null
                ? _placeAction.action
                : InputSystem.actions != null ? InputSystem.actions.FindAction("Interact") : null;
            if (_place == null)
            {
                _place = new InputAction("Place Fence", InputActionType.Button, "<Keyboard>/e");
                _place.AddBinding("<Gamepad>/leftShoulder");
            }

            CreateGhost();
            CreateHint();
        }

        private void OnEnable()
        {
            if (_place != null)
            {
                _place.performed += HandlePlace;
                _place.Enable();
            }
        }

        private void OnDisable()
        {
            if (_place != null)
            {
                _place.performed -= HandlePlace;
            }

            SetBuilding(false);
        }

        private void Update()
        {
            // Menus and Game Over stop time: no building then.
            bool canAct = Time.timeScale > 0f && !MainMenu.IsOpen;
            if (!canAct)
            {
                _ghost.enabled = false;
                _hint.SetActive(false);
                return;
            }

            if (TogglePressed())
            {
                SetBuilding(!IsBuilding);
            }

            if (!IsBuilding)
            {
                return;
            }

            if (RotatePressed())
            {
                BuildVertical = !BuildVertical;
            }

            Vector2Int cell = TargetCell();
            _ghost.enabled = true;
            _ghost.transform.position = Fence.PositionOf(cell);
            _hint.SetActive(true);

            if (Fence.TryGet(cell, out Fence existing) && existing != null)
            {
                _ghost.sprite = existing.PreviewSprite(existing.IsVertical);
                _ghost.color = _removeColor;
                _hintText.text = "E  take down the fence (materials back)      B  stop building";
                return;
            }

            _ghost.sprite = _fencePrefab.PreviewSprite(BuildVertical);
            _ghost.color = CanBuildAt(cell) ? _canBuildColor : _cannotBuildColor;
            _hintText.text = $"FENCE   branches {_inventory.Count(_branch)}/{_branchCost}   stones {_inventory.Count(_stone)}/{_stoneCost}"
                + "      E  build      R  turn      B  stop";
        }

        public Fence BuildFree(Vector2Int cell, bool vertical)
        {
            if (_fencePrefab == null || Fence.IsOccupied(cell))
            {
                return null;
            }

            Fence fence = Instantiate(_fencePrefab, Fence.PositionOf(cell), Quaternion.identity, _fences);
            fence.SetVertical(vertical);
            return fence;
        }

        private void SetBuilding(bool value)
        {
            IsBuilding = value;
            if (_ghost != null)
            {
                _ghost.enabled = value;
            }

            if (_hint != null)
            {
                _hint.SetActive(value);
            }
        }

        private static bool RotatePressed()
        {
            return (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame);
        }

        private static bool TogglePressed()
        {
            return (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame);
        }

        private void HandlePlace(InputAction.CallbackContext context)
        {
            if (!IsBuilding || Time.timeScale <= 0f || MainMenu.IsOpen)
            {
                return;
            }

            Vector2Int cell = TargetCell();

            if (Fence.TryGet(cell, out Fence existing) && existing != null)
            {
                Destroy(existing.gameObject);
                _inventory.Add(_branch, _branchCost);
                _inventory.Add(_stone, _stoneCost);
                return;
            }

            if (!CanBuildAt(cell))
            {
                return;
            }

            _inventory.Remove(_branch, _branchCost);
            _inventory.Remove(_stone, _stoneCost);
            BuildFree(cell, BuildVertical);
        }
        private Vector2Int TargetCell()
        {
            Vector2 facing = _movement != null ? _movement.FacingCardinal : Vector2.down;
            Vector2Int here = Fence.CellAt((Vector2)transform.position + Vector2.up * 0.2f);
            return here + new Vector2Int(Mathf.RoundToInt(facing.x), Mathf.RoundToInt(facing.y));
        }

        private bool CanBuildAt(Vector2Int cell)
        {
            if (_inventory.Count(_branch) < _branchCost || _inventory.Count(_stone) < _stoneCost)
            {
                return false;
            }

            Vector2 center = new Vector2(cell.x + 0.5f, cell.y + 0.5f);

            if (_map != null)
            {
                Bounds bounds = _map.WorldBounds;
                if (center.x < bounds.min.x + 1f || center.x > bounds.max.x - 1f
                    || center.y < bounds.min.y + 1f || center.y > bounds.max.y - 2f)
                {
                    return false;
                }
            }
            foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, new Vector2(0.9f, 0.9f), 0f))
            {
                if (!hit.isTrigger && !hit.transform.IsChildOf(transform))
                {
                    return false;
                }
            }

            return true;
        }

        private void CreateGhost()
        {
            var ghostObject = new GameObject("Fence Preview");
            _ghost = ghostObject.AddComponent<SpriteRenderer>();
            var prefabRenderer = _fencePrefab.GetComponent<SpriteRenderer>();
            if (prefabRenderer != null)
            {
                _ghost.sprite = prefabRenderer.sprite;
                _ghost.sharedMaterial = prefabRenderer.sharedMaterial;
                _ghost.sortingLayerID = prefabRenderer.sortingLayerID;
                _ghost.sortingOrder = prefabRenderer.sortingOrder + 1;
            }

            _ghost.enabled = false;
        }

        private void CreateHint()
        {
            var canvasObject = new GameObject("Build Hint", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var panelRect = (RectTransform)panel.transform;
            panelRect.SetParent(canvasObject.transform, false);
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 88f); // Above the campfire meter.
            panelRect.sizeDelta = new Vector2(980f, 44f);
            Image image = panel.GetComponent<Image>();
            image.color = new Color(0.06f, 0.05f, 0.09f, 0.85f);
            image.raycastTarget = false;

            var label = new GameObject("Text", typeof(RectTransform), typeof(Text));
            var labelRect = (RectTransform)label.transform;
            labelRect.SetParent(panelRect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            _hintText = label.GetComponent<Text>();
            _hintText.font = _font != null ? _font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _hintText.fontSize = 22;
            _hintText.alignment = TextAnchor.MiddleCenter;
            _hintText.color = new Color(0.96f, 0.9f, 0.78f, 1f);
            _hintText.raycastTarget = false;

            _hint = canvasObject;
            _hint.SetActive(false);
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _branch = FindAsset<ItemData>("t:ItemData Branch");
            _stone = FindAsset<ItemData>("t:ItemData Stone");
            _font = FindAsset<Font>("PixelifySans-Bold t:Font");

            foreach (string guid in AssetDatabase.FindAssets("Fence t:Prefab", new[] { "Assets" }))
            {
                var fence = AssetDatabase.LoadAssetAtPath<Fence>(AssetDatabase.GUIDToAssetPath(guid));
                if (fence != null)
                {
                    _fencePrefab = fence;
                    break;
                }
            }
        }

        private static T FindAsset<T>(string filter) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets(filter, new[] { "Assets" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                {
                    return asset;
                }
            }

            return null;
        }
#endif
    }
}
