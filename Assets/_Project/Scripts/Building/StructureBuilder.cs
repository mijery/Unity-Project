using LastEmber.Crafting;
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
    /// Build mode. B (or the right shoulder on a gamepad) turns it on and off.
    /// 1, 2... or the mouse wheel pick what to build (fence, torch). Each one costs one crafted item.
    /// R (or pressing the right stick) turns a fence where the fences around it do not decide its direction.
    /// E (Interact) builds in the cell in front of the player, or takes down what stands there
    /// and gives the item back.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class StructureBuilder : MonoBehaviour
    {
        [Header("What can be built (keys 1, 2... in this order)")]
        [SerializeField] private Structure[] _structures = new Structure[0];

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
        private MapBoundary _map;
        private InputAction _place;
        private SpriteRenderer _ghost;
        private GameObject _hint;
        private Text _hintText;
        private Transform _parent;
        private int _selected;
        private int _lastOpened = -1;

        public bool IsBuilding { get; private set; }

        /// <summary>The player's choice for fences that the fences around them do not turn.</summary>
        public bool BuildVertical { get; private set; }

        private Structure Selected => _structures[_selected];

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _movement = GetComponent<Player.PlayerMovement>();
            _map = FindAnyObjectByType<MapBoundary>();
            _parent = new GameObject("Structures").transform;

            if (_structures == null || _structures.Length == 0 || System.Array.IndexOf(_structures, null) >= 0)
            {
                Debug.LogError("StructureBuilder: fill the Structures list with the Fence and Torch prefabs.", this);
                enabled = false;
                return;
            }

            _place = _placeAction != null && _placeAction.action != null
                ? _placeAction.action
                : InputSystem.actions != null ? InputSystem.actions.FindAction("Interact") : null;
            if (_place == null)
            {
                _place = new InputAction("Place", InputActionType.Button, "<Keyboard>/e");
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
            if (!CanAct())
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

            ReadSelection();
            if (RotatePressed())
            {
                BuildVertical = !BuildVertical;
            }

            Vector2Int cell = TargetCell();
            _ghost.enabled = true;
            _ghost.transform.position = Structure.PositionOf(cell);
            _hint.SetActive(true);

            if (Structure.TryGet(cell, out Structure existing) && existing != null)
            {
                _ghost.sprite = existing.PreviewSprite(existing.IsVertical);
                _ghost.color = _removeColor;
                _hintText.text = $"E  take down the {existing.Item.DisplayName.ToLower()} (you get it back)      B  stop building";
                return;
            }

            Structure selected = Selected;
            _ghost.sprite = selected.PreviewSprite(selected.CanTurn && Fence.ChooseVertical(cell, BuildVertical));
            _ghost.color = CanBuildAt(cell) ? _canBuildColor : _cannotBuildColor;
            _hintText.text = $"{SelectionText()}      E  build{(selected.CanTurn ? "   R  turn" : string.Empty)}   B  stop";
        }

        /// <summary>Places a structure without paying for it (used when a saved game is loaded).</summary>
        public Structure PlaceFree(ItemData item, Vector2Int cell, bool vertical)
        {
            Structure prefab = System.Array.Find(_structures, structure => structure.Item == item);
            if (prefab == null || Structure.IsOccupied(cell))
            {
                return null;
            }

            Structure placed = Instantiate(prefab, Structure.PositionOf(cell), Quaternion.identity, _parent);
            placed.SetVertical(vertical);
            return placed;
        }

        /// <summary>Places a fence section without paying for it (saves made before torches existed).</summary>
        public Structure PlaceFreeFence(Vector2Int cell, bool vertical)
        {
            Structure fence = System.Array.Find(_structures, structure => structure is Fence);
            return fence != null ? PlaceFree(fence.Item, cell, vertical) : null;
        }

        private bool CanAct()
        {
            return Time.timeScale > 0f && !MainMenu.IsOpen && !CraftingMenu.IsOpen
                && (_movement == null || !_movement.IsStunned);
        }

        private void SetBuilding(bool value)
        {
            IsBuilding = value;
            if (value)
            {
                SelectNextOwned();
            }
            else
            {
                // Picked another one with 1/2 or the wheel: the circle goes on from it.
                _lastOpened = _selected;
            }

            if (_ghost != null)
            {
                _ghost.enabled = value;
            }

            if (_hint != null)
            {
                _hint.SetActive(value);
            }
        }

        // Every B that opens build mode takes the next structure you own, in a circle:
        // B fence, B close, B torch, B close, B fence... With only one kind owned it is always that one.
        private void SelectNextOwned()
        {
            for (int step = 1; step <= _structures.Length; step++)
            {
                int i = (_lastOpened + step + _structures.Length) % _structures.Length;
                if (_inventory.Count(_structures[i].Item) > 0)
                {
                    _selected = i;
                    _lastOpened = i;
                    return;
                }
            }
        }

        private void ReadSelection()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
                for (int i = 0; i < _structures.Length && i < digits.Length; i++)
                {
                    if (keyboard[digits[i]].wasPressedThisFrame)
                    {
                        _selected = i;
                    }
                }
            }

            float scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                int step = scroll > 0f ? -1 : 1;
                _selected = (_selected + step + _structures.Length) % _structures.Length;
            }
        }

        private string SelectionText()
        {
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < _structures.Length; i++)
            {
                ItemData item = _structures[i].Item;
                string entry = $"{i + 1} {item.DisplayName.ToUpper()} x{_inventory.Count(item)}";
                text.Append(i == _selected ? $"[{entry}]" : entry).Append("   ");
            }

            return text.ToString().TrimEnd();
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
            if (!IsBuilding || !CanAct())
            {
                return;
            }

            Vector2Int cell = TargetCell();

            if (Structure.TryGet(cell, out Structure existing) && existing != null)
            {
                ItemData item = existing.Item;
                Destroy(existing.gameObject);
                _inventory.Add(item, 1);
                return;
            }

            if (!CanBuildAt(cell))
            {
                return;
            }

            Structure selected = Selected;
            _inventory.Remove(selected.Item, 1);
            PlaceFree(selected.Item, cell, BuildVertical);
        }

        private Vector2Int TargetCell()
        {
            Vector2 facing = _movement != null ? _movement.FacingCardinal : Vector2.down;
            Vector2Int here = Structure.CellAt((Vector2)transform.position + Vector2.up * 0.2f);
            return here + new Vector2Int(Mathf.RoundToInt(facing.x), Mathf.RoundToInt(facing.y));
        }

        private bool CanBuildAt(Vector2Int cell)
        {
            if (_inventory.Count(Selected.Item) < 1)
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

            // The player may stand at the edge of the cell: the new section pushes them out.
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
            var ghostObject = new GameObject("Build Preview");
            _ghost = ghostObject.AddComponent<SpriteRenderer>();
            var prefabRenderer = _structures[0].GetComponent<SpriteRenderer>();
            if (prefabRenderer != null)
            {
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
            panelRect.sizeDelta = new Vector2(1040f, 44f);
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
            _font = FindAsset<Font>("PixelifySans-Bold t:Font");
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
