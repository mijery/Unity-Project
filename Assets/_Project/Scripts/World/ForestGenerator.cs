using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace LastEmber.World
{
    /// <summary>
    /// Editor tool that paints the ground and places the forest around the campfire clearing.
    /// Usage: select the object, right-click this component's header and choose "Generate Map".
    /// The result is saved in the scene and can be edited by hand afterwards.
    /// It does nothing while the game is running.
    /// </summary>
    public class ForestGenerator : MonoBehaviour
    {
        private const int TransitionTileCount = 16;

        [Header("Map")]
        [SerializeField] private Tilemap _ground;
        [SerializeField] private Vector2Int _mapSize = new Vector2Int(64, 48);
        [SerializeField] private int _seed = 2026;

        [Header("Ground tiles")]
        [Tooltip("Plain grass variants. The first ones are used most often.")]
        [SerializeField] private TileBase[] _grassTiles;
        [SerializeField] private TileBase[] _dirtTiles;
        [Tooltip("16 grass/dirt transitions. Index = sum of dirt corners: top-left 1, top-right 2, bottom-left 4, bottom-right 8.")]
        [SerializeField] private TileBase[] _transitionTiles = new TileBase[TransitionTileCount];

        [Header("Clearing around the campfire (map center)")]
        [SerializeField, Min(1f)] private float _clearingRadius = 6f;
        [SerializeField, Min(1f)] private float _forestStartRadius = 10f;
        [SerializeField, Min(1f)] private float _forestFullDensityRadius = 18f;

        [Header("Objects")]
        [SerializeField] private Transform _objectsParent;
        [SerializeField] private GameObject[] _treePrefabs;
        [SerializeField] private GameObject[] _propPrefabs;
        [SerializeField, Min(0.5f)] private float _treeSpacing = 2.4f;
        [SerializeField, Min(0.5f)] private float _propSpacing = 1.6f;
        [SerializeField, Min(0)] private int _propCount = 70;

#if UNITY_EDITOR
        [ContextMenu("Generate Map")]
        private void GenerateMap()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("ForestGenerator: exit Play Mode first. Changes made in Play Mode are lost when it stops.", this);
                return;
            }

            if (!HasValidSettings())
            {
                return;
            }

            // Group everything into a single Undo step, so one Ctrl+Z reverts the whole generation.
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Generate Map");
            int undoGroup = Undo.GetCurrentGroup();

            var random = new System.Random(_seed);
            PaintGround(random);
            ClearObjects();
            var placed = new List<Vector2>();
            PlaceTrees(random, placed);
            PlaceProps(random, placed);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            Debug.Log($"ForestGenerator: map generated, {_objectsParent.childCount} objects placed.", this);
        }

        [ContextMenu("Clear Objects")]
        private void ClearObjects()
        {
            for (int i = _objectsParent.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(_objectsParent.GetChild(i).gameObject);
            }
        }

        private bool HasValidSettings()
        {
            bool isValid = _ground != null && _objectsParent != null
                && _grassTiles.Length > 0 && _dirtTiles.Length > 0
                && _transitionTiles.Length == TransitionTileCount;

            if (!isValid)
            {
                Debug.LogError("ForestGenerator: assign Ground, Objects Parent and all tiles (16 transitions).", this);
            }

            return isValid;
        }

        private void PaintGround(System.Random random)
        {
            Undo.RecordObject(_ground, "Generate Map");
            _ground.ClearAllTiles();

            Vector2Int min = -_mapSize / 2;
            float noiseOffset = random.Next(0, 10000);

            for (int x = min.x; x < min.x + _mapSize.x; x++)
            {
                for (int y = min.y; y < min.y + _mapSize.y; y++)
                {
                    // Each tile looks at its 4 corners: which of them are dirt.
                    int corners = (IsDirt(x, y + 1, noiseOffset) ? 1 : 0)
                        + (IsDirt(x + 1, y + 1, noiseOffset) ? 2 : 0)
                        + (IsDirt(x, y, noiseOffset) ? 4 : 0)
                        + (IsDirt(x + 1, y, noiseOffset) ? 8 : 0);

                    _ground.SetTile(new Vector3Int(x, y, 0), PickGroundTile(corners, random));
                }
            }

            _ground.CompressBounds();
        }

        // Dirt inside a slightly wobbly circle around the center, plus a few small patches in the forest.
        private bool IsDirt(int x, int y, float noiseOffset)
        {
            float wobble = (Mathf.PerlinNoise(x * 0.25f + noiseOffset, y * 0.25f) - 0.5f) * 3f;
            if (new Vector2(x, y).magnitude < _clearingRadius + wobble)
            {
                return true;
            }

            return Mathf.PerlinNoise(x * 0.12f + noiseOffset, y * 0.12f + noiseOffset) > 0.78f;
        }

        private TileBase PickGroundTile(int corners, System.Random random)
        {
            if (corners == 15)
            {
                return _dirtTiles[random.Next(_dirtTiles.Length)];
            }

            if (corners != 0)
            {
                return _transitionTiles[corners];
            }

            // Plain variants first; the decorated ones (leaves, flowers) are rarer.
            bool useDecorated = random.NextDouble() < 0.12;
            int plainCount = Mathf.Min(4, _grassTiles.Length);
            return useDecorated && _grassTiles.Length > plainCount
                ? _grassTiles[random.Next(plainCount, _grassTiles.Length)]
                : _grassTiles[random.Next(plainCount)];
        }

        private void PlaceTrees(System.Random random, List<Vector2> placed)
        {
            const int attempts = 6000;
            const float edgeBand = 3f;
            Vector2 half = (Vector2)_mapSize / 2f;

            for (int i = 0; i < attempts; i++)
            {
                Vector2 position = RandomPointInMap(random, 0.5f);
                float distanceToCenter = position.magnitude;

                if (distanceToCenter < _forestStartRadius || IsTooClose(position, placed, _treeSpacing))
                {
                    continue;
                }

                // Density grows from the clearing outwards; the map edge is always dense to hide the border.
                float density = Mathf.InverseLerp(_forestStartRadius, _forestFullDensityRadius, distanceToCenter);
                bool nearEdge = half.x - Mathf.Abs(position.x) < edgeBand || half.y - Mathf.Abs(position.y) < edgeBand;
                float chance = nearEdge ? 1f : Mathf.Lerp(0.15f, 0.6f, density);

                if (random.NextDouble() < chance)
                {
                    Spawn(_treePrefabs, position, random);
                    placed.Add(position);
                }
            }
        }

        private void PlaceProps(System.Random random, List<Vector2> placed)
        {
            int spawned = 0;

            for (int i = 0; i < _propCount * 20 && spawned < _propCount; i++)
            {
                Vector2 position = RandomPointInMap(random, 2f);

                if (position.magnitude < _clearingRadius + 1f || IsTooClose(position, placed, _propSpacing))
                {
                    continue;
                }

                Spawn(_propPrefabs, position, random);
                placed.Add(position);
                spawned++;
            }
        }

        private Vector2 RandomPointInMap(System.Random random, float margin)
        {
            Vector2 half = (Vector2)_mapSize / 2f - Vector2.one * margin;
            float x = (float)(random.NextDouble() * 2.0 - 1.0) * half.x;
            float y = (float)(random.NextDouble() * 2.0 - 1.0) * half.y;

            // Snap to the pixel grid (16 pixels per unit) so sprites stay crisp.
            return new Vector2(Mathf.Round(x * 16f) / 16f, Mathf.Round(y * 16f) / 16f);
        }

        private static bool IsTooClose(Vector2 position, List<Vector2> others, float minDistance)
        {
            float minSqr = minDistance * minDistance;

            foreach (Vector2 other in others)
            {
                if ((other - position).sqrMagnitude < minSqr)
                {
                    return true;
                }
            }

            return false;
        }

        private void Spawn(GameObject[] prefabs, Vector2 position, System.Random random)
        {
            if (prefabs.Length == 0)
            {
                return;
            }

            var prefab = prefabs[random.Next(prefabs.Length)];
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _objectsParent);
            instance.transform.position = position;
            Undo.RegisterCreatedObjectUndo(instance, "Generate Map");
        }
#endif
    }
}
