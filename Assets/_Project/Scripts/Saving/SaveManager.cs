using System.Collections.Generic;
using LastEmber.Building;
using LastEmber.Combat;
using LastEmber.Core;
using LastEmber.Items;
using LastEmber.World;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace LastEmber.Saving
{
    [DefaultExecutionOrder(-100)]
    public class SaveManager : MonoBehaviour
    {
        [Header("Scene")]
        [SerializeField] private GameManager _gameManager;
        [Tooltip("The player object (with Health and PlayerInventory).")]
        [SerializeField] private Transform _player;
        [SerializeField] private Campfire _campfire;
        [SerializeField] private CrateSpawner _crateSpawner;

        [Header("Assets")]
        [Tooltip("Every item that can be in the inventory. Items are saved by asset name, " +
                 "so renaming an item asset breaks it in old saves.")]
        [SerializeField] private ItemData[] _items;
        [SerializeField] private ItemPickup _pickupPrefab;

        [Header("Autosave")]
        [Tooltip("Also save at the start of every day, in case the game crashes.")]
        [SerializeField] private bool _saveEveryMorning = true;

        private readonly Dictionary<string, ItemData> _itemsByName = new Dictionary<string, ItemData>();
        private readonly Dictionary<string, Breakable> _sceneObjects = new Dictionary<string, Breakable>();

        private Health _playerHealth;
        private PlayerInventory _inventory;
        private Rigidbody2D _playerBody;
        private DayNightCycle _cycle;
        private bool _isReady;
        private bool _saveRequested;

        public bool HasLoadedSave { get; private set; }

        public int LoadedDay { get; private set; } = 1;

        public bool CanSave => _isReady && _gameManager != null && !_gameManager.IsGameOver
            && _playerHealth != null && !_playerHealth.IsDead;

        private void Awake()
        {
            FindMissingSceneReferences();

            if (_player != null)
            {
                _playerHealth = _player.GetComponent<Health>();
                _inventory = _player.GetComponent<PlayerInventory>();
                _playerBody = _player.GetComponent<Rigidbody2D>();
            }

            if (_gameManager == null || _playerHealth == null || _inventory == null)
            {
                Debug.LogError("SaveManager: assign the GameManager and the Player (with Health and PlayerInventory).", this);
                enabled = false;
                return;
            }

            if (_items == null || _items.Length == 0)
            {
                Debug.LogWarning("SaveManager: the Items list is empty, the inventory will not be restored.", this);
            }
            else
            {
                foreach (ItemData item in _items)
                {
                    if (item != null)
                    {
                        _itemsByName[item.name] = item;
                    }
                }
            }
        }

        private void OnEnable()
        {
            if (_gameManager != null)
            {
                _gameManager.GameOver += HandleGameOver;
                _gameManager.Won += SaveSystem.Delete;
            }
        }

        private void OnDisable()
        {
            if (_gameManager != null)
            {
                _gameManager.GameOver -= HandleGameOver;
                _gameManager.Won -= SaveSystem.Delete;
            }
        }

        private void Start()
        {
            CollectSceneObjects();

            if (SaveSystem.TryLoad(out SaveData data))
            {
                Apply(data);
                HasLoadedSave = true;
                LoadedDay = data.Day;
                Debug.Log($"SaveManager: loaded day {data.Day} (saved {data.SavedAt}).");
            }

            _cycle = DayNightCycle.Current;
            if (_cycle != null)
            {
                _cycle.DayStarted += HandleDayStarted;
            }

            _isReady = true;
        }

        private void OnDestroy()
        {
            if (_cycle != null)
            {
                _cycle.DayStarted -= HandleDayStarted;
            }
        }

        private void LateUpdate()
        {
            if (_saveRequested)
            {
                _saveRequested = false;
                Save();
            }
        }
        private void OnApplicationQuit()
        {
            Save();
        }
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                Save();
            }
        }

        public void Save()
        {
            if (!CanSave)
            {
                return;
            }

            SaveSystem.Write(Capture());
        }

        private void HandleDayStarted(int day)
        {
            if (_saveEveryMorning)
            {
                _saveRequested = true;
            }
        }

        private void HandleGameOver(string reason)
        {
            SaveSystem.Delete();
        }

        private SaveData Capture()
        {
            var data = new SaveData();

            if (_cycle != null)
            {
                data.Day = _cycle.Day;
                data.Phase = _cycle.Phase;
                data.TimeInPhase = _cycle.TimeInPhase;
            }

            data.PlayerPosition = _player.position;
            data.PlayerHealth = _playerHealth.Current;

            foreach (ItemData item in _inventory.Items)
            {
                data.Inventory.Add(new ItemCount { Item = item.name, Amount = _inventory.Count(item) });
            }

            if (_campfire != null)
            {
                data.CampfireHealth = _campfire.Health.Current;
            }
            foreach (KeyValuePair<string, Breakable> pair in _sceneObjects)
            {
                if (pair.Value == null)
                {
                    data.DestroyedObjects.Add(pair.Key);
                }
            }

            if (_crateSpawner != null)
            {
                data.Crates.AddRange(_crateSpawner.GetCratePositions());
            }

            foreach (ItemPickup pickup in FindObjectsByType<ItemPickup>(FindObjectsSortMode.None))
            {
                if (pickup.Item != null)
                {
                    data.Pickups.Add(new PickupState { Item = pickup.Item.name, Position = pickup.transform.position });
                }
            }

            foreach (Structure structure in Structure.All)
            {
                data.Structures.Add(new StructureState
                {
                    Item = structure.Item.name,
                    Cell = structure.Cell,
                    Vertical = structure.IsVertical,
                });
            }

            return data;
        }

        private void Apply(SaveData data)
        {
            if (DayNightCycle.Current != null)
            {
                DayNightCycle.Current.Restore(data.Day, data.Phase, data.TimeInPhase);
            }

            _player.position = data.PlayerPosition;
            if (_playerBody != null)
            {
                _playerBody.position = data.PlayerPosition;
                _playerBody.linearVelocity = Vector2.zero;
            }

            _playerHealth.Restore(data.PlayerHealth);

            foreach (ItemCount entry in data.Inventory)
            {
                if (TryGetItem(entry.Item, out ItemData item))
                {
                    _inventory.Add(item, entry.Amount);
                }
            }

            if (_campfire != null && data.CampfireHealth > 0)
            {
                _campfire.Health.Restore(data.CampfireHealth);
            }

            foreach (string id in data.DestroyedObjects)
            {
                if (_sceneObjects.TryGetValue(id, out Breakable sceneObject) && sceneObject != null)
                {
                    Destroy(sceneObject.gameObject);
                }
            }

            if (_crateSpawner != null)
            {
                foreach (Vector2 position in data.Crates)
                {
                    _crateSpawner.SpawnCrate(position);
                }
            }

            if (_pickupPrefab != null)
            {
                foreach (PickupState pickup in data.Pickups)
                {
                    if (TryGetItem(pickup.Item, out ItemData item))
                    {
                        ItemPickup.Spawn(_pickupPrefab, item, pickup.Position, pickup.Position);
                    }
                }
            }

            StructureBuilder builder = _player.GetComponent<StructureBuilder>();
            if (builder != null)
            {
                foreach (StructureState structure in data.Structures ?? new List<StructureState>())
                {
                    if (TryGetItem(structure.Item, out ItemData item))
                    {
                        builder.PlaceFree(item, structure.Cell, structure.Vertical);
                    }
                }

                foreach (Vector2Int cell in data.Fences ?? new List<Vector2Int>())
                {
                    builder.PlaceFreeFence(cell, false);
                }

                foreach (Vector2Int cell in data.VerticalFences ?? new List<Vector2Int>())
                {
                    builder.PlaceFreeFence(cell, true);
                }
            }
        }

        private bool TryGetItem(string itemName, out ItemData item)
        {
            if (_itemsByName.TryGetValue(itemName, out item))
            {
                return true;
            }

            Debug.LogWarning($"SaveManager: item \"{itemName}\" from the save is not in the Items list, skipped.", this);
            return false;
        }

        private void CollectSceneObjects()
        {
            Transform crates = _crateSpawner != null ? _crateSpawner.transform : null;

            foreach (Breakable breakable in FindObjectsByType<Breakable>(FindObjectsSortMode.None))
            {
                if (crates != null && breakable.transform.IsChildOf(crates))
                {
                    continue;
                }

                Vector2 position = breakable.transform.position;
                string id = $"{breakable.name}@{Mathf.RoundToInt(position.x * 100f)},{Mathf.RoundToInt(position.y * 100f)}";

                if (!_sceneObjects.TryAdd(id, breakable))
                {
                    Debug.LogWarning($"SaveManager: two objects \"{breakable.name}\" stand at the same spot, only one is saved.", breakable);
                }
            }
        }

        private void FindMissingSceneReferences()
        {
            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            if (_player == null)
            {
                PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
                _player = inventory != null ? inventory.transform : null;
            }

            if (_campfire == null)
            {
                _campfire = FindFirstObjectByType<Campfire>();
            }

            if (_crateSpawner == null)
            {
                _crateSpawner = FindFirstObjectByType<CrateSpawner>();
            }
        }

#if UNITY_EDITOR
        private void Reset()
        {
            FindMissingSceneReferences();
            FindAssets();
        }

        [ContextMenu("Find Items And Pickup Prefab")]
        private void FindAssets()
        {
            var items = new List<ItemData>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemData", new[] { "Assets" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                {
                    items.Add(item);
                }
            }

            _items = items.ToArray();

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                var pickup = AssetDatabase.LoadAssetAtPath<ItemPickup>(AssetDatabase.GUIDToAssetPath(guid));
                if (pickup != null)
                {
                    _pickupPrefab = pickup;
                    break;
                }
            }

            EditorUtility.SetDirty(this);
        }
        [ContextMenu("Delete Save File")]
        private void DeleteSaveFile()
        {
            SaveSystem.Delete();
            Debug.Log($"SaveManager: save deleted ({SaveSystem.FilePath}).");
        }

        [ContextMenu("Show Save File")]
        private void ShowSaveFile()
        {
            EditorUtility.RevealInFinder(SaveSystem.HasSave ? SaveSystem.FilePath : Application.persistentDataPath);
        }
#endif
    }
}
