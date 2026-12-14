using System.Collections.Generic;
using UnityEngine;

namespace LastEmber.World
{
    /// <summary>
    /// Every morning places a few supply crates in the forest around the campfire.
    /// What a crate drops depends on the day (see its LootTable).
    /// </summary>
    public class CrateSpawner : MonoBehaviour
    {
        [SerializeField] private GameObject _cratePrefab;
        [SerializeField] private Transform _center;
        [SerializeField] private MapBoundary _mapBoundary;

        [SerializeField, Min(0)] private int _cratesPerDay = 3;
        [SerializeField, Min(0f)] private float _minDistance = 6f;
        [SerializeField, Min(0f)] private float _maxDistance = 16f;
        [Tooltip("Free space needed around a crate so it does not overlap trees or rocks.")]
        [SerializeField, Min(0.1f)] private float _clearance = 0.9f;
        [SerializeField, Min(1)] private int _attemptsPerCrate = 30;

        private DayNightCycle _cycle;

        private void Start()
        {
            _cycle = DayNightCycle.Current;
            if (_cycle != null)
            {
                _cycle.DayStarted += OnDayStarted;
            }
        }

        private void OnDestroy()
        {
            if (_cycle != null)
            {
                _cycle.DayStarted -= OnDayStarted;
            }
        }

        private void OnDayStarted(int day)
        {
            for (int i = 0; i < _cratesPerDay; i++)
            {
                if (TryFindSpot(out Vector2 spot))
                {
                    SpawnCrate(spot);
                }
            }
        }

        /// <summary>Places a crate. Crates are children of this object.</summary>
        public void SpawnCrate(Vector2 position)
        {
            Instantiate(_cratePrefab, position, Quaternion.identity, transform);
        }

        /// <summary>Positions of the crates that are still standing (used by the save system).</summary>
        public List<Vector2> GetCratePositions()
        {
            var positions = new List<Vector2>(transform.childCount);
            foreach (Transform crate in transform)
            {
                positions.Add(crate.position);
            }

            return positions;
        }

        private bool TryFindSpot(out Vector2 spot)
        {
            Vector2 center = _center != null ? (Vector2)_center.position : Vector2.zero;

            for (int attempt = 0; attempt < _attemptsPerCrate; attempt++)
            {
                float distance = Random.Range(_minDistance, _maxDistance);
                spot = center + Random.insideUnitCircle.normalized * distance;

                bool insideMap = _mapBoundary == null || IsInside(spot, _mapBoundary.WorldBounds);
                if (insideMap && Physics2D.OverlapCircle(spot, _clearance) == null)
                {
                    return true;
                }
            }

            spot = default;
            return false;
        }

        private static bool IsInside(Vector2 point, Bounds bounds)
        {
            const float margin = 2f;
            return point.x > bounds.min.x + margin && point.x < bounds.max.x - margin
                && point.y > bounds.min.y + margin && point.y < bounds.max.y - margin;
        }
    }
}
