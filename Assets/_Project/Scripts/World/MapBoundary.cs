using UnityEngine;
using UnityEngine.Tilemaps;

namespace LastEmber.World
{
    /// <summary>
    /// Builds an invisible wall around the painted area of a Tilemap,
    /// so the player cannot walk off the map. Also exposes the map bounds for the camera.
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public class MapBoundary : MonoBehaviour
    {
        // Colliders sit at the characters' feet, so the top wall needs a bigger inset:
        // otherwise a character's body would go past the top edge of the visible map.
        [Header("Wall inset from the map edge (world units)")]
        [SerializeField, Min(0f)] private float _sidePadding = 0.5f;
        [SerializeField, Min(0f)] private float _topPadding = 2f;

        private Tilemap _tilemap;

        /// <summary>World-space rectangle covered by the tilemap.</summary>
        public Bounds WorldBounds { get; private set; }

        private void Awake()
        {
            _tilemap = GetComponent<Tilemap>();
            _tilemap.CompressBounds();

            WorldBounds = CalculateWorldBounds();
            CreateEdgeCollider();
        }

        private Bounds CalculateWorldBounds()
        {
            BoundsInt cells = _tilemap.cellBounds;
            Vector3 min = _tilemap.CellToWorld(cells.min);
            Vector3 max = _tilemap.CellToWorld(cells.max);

            var bounds = new Bounds();
            bounds.SetMinMax(min, max);
            return bounds;
        }

        private void CreateEdgeCollider()
        {
            if (!TryGetComponent(out EdgeCollider2D edge))
            {
                edge = gameObject.AddComponent<EdgeCollider2D>();
            }

            // EdgeCollider2D points are in local space of this GameObject.
            Vector3 worldMin = WorldBounds.min + new Vector3(_sidePadding, _sidePadding);
            Vector3 worldMax = WorldBounds.max - new Vector3(_sidePadding, _topPadding);
            Vector2 min = transform.InverseTransformPoint(worldMin);
            Vector2 max = transform.InverseTransformPoint(worldMax);

            edge.points = new[]
            {
                new Vector2(min.x, min.y),
                new Vector2(min.x, max.y),
                new Vector2(max.x, max.y),
                new Vector2(max.x, min.y),
                new Vector2(min.x, min.y),
            };
        }

        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(WorldBounds.center, WorldBounds.size);
        }
    }
}
