using System;
using System.Collections;
using System.Collections.Generic;
using LastEmber.Combat;
using LastEmber.Items;
using LastEmber.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LastEmber.Enemies
{
    public class NightSpawner : MonoBehaviour
    {
        [Serializable]
        private class NightWave
        {
            [Min(0)] public int Runners;
            [Min(0)] public int Brutes;
            [Tooltip("Damage of every monster tonight is multiplied by this (1 = base damage).")]
            [Min(0.1f)] public float DamageMultiplier = 1f;

            public NightWave()
            {
            }

            public NightWave(int runners, int brutes, float damageMultiplier)
            {
                Runners = runners;
                Brutes = brutes;
                DamageMultiplier = damageMultiplier;
            }
        }

        [Header("Monsters")]
        [SerializeField] private Enemy _runnerPrefab;
        [SerializeField] private Enemy _brutePrefab;

        [Header("Boss")]
        [Tooltip("Comes on the boss night on top of the usual monsters. Stays after dawn until it is beaten.")]
        [SerializeField] private Enemy _bossPrefab;
        [SerializeField, Min(1)] private int _bossNight = 3;
        [Tooltip("Seconds after nightfall before the boss appears.")]
        [SerializeField, Min(0f)] private float _bossDelay = 6f;

        [Header("Nights (element 0 = night 1)")]
        [SerializeField] private List<NightWave> _nights = new List<NightWave>
        {
            new NightWave(4, 0, 1f),
            new NightWave(5, 1, 1f),
            new NightWave(6, 2, 1.25f),
            new NightWave(6, 3, 1.5f),
            new NightWave(7, 5, 2f),
        };

        [Header("Where and when")]
        [Tooltip("Monsters run towards this. Found automatically if empty.")]
        [SerializeField] private Campfire _campfire;
        [Tooltip("Keeps spawn points inside the map. Found automatically if empty.")]
        [SerializeField] private MapBoundary _map;
        [SerializeField, Min(1f)] private float _minDistance = 8f;
        [SerializeField, Min(1f)] private float _maxDistance = 12f;
        [Tooltip("All of tonight's monsters appear within this many seconds after nightfall.")]
        [SerializeField, Min(0f)] private float _spawnWindow = 30f;

        private readonly List<Enemy> _alive = new List<Enemy>();
        private Health _playerHealth;
        private int _lastNightSpawned;
        private DayPhase _lastPhase = DayPhase.Day;
        private bool _bossSpawned;

        private void Start()
        {
            if (_campfire == null)
            {
                _campfire = FindFirstObjectByType<Campfire>();
            }

            if (_map == null)
            {
                _map = FindFirstObjectByType<MapBoundary>();
            }

            if (PlayerInventory.Current != null)
            {
                _playerHealth = PlayerInventory.Current.GetComponent<Health>();
            }

            if (_runnerPrefab == null || _campfire == null)
            {
                Debug.LogError("NightSpawner: assign the Runner prefab and the Campfire.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            DayNightCycle cycle = DayNightCycle.Current;
            if (cycle == null)
            {
                return;
            }

            if (cycle.Phase == DayPhase.Night && _lastNightSpawned != cycle.Day)
            {
                _lastNightSpawned = cycle.Day;
                StartCoroutine(SpawnNight(cycle.Day));
                if (cycle.Day == _bossNight && _bossPrefab != null && !_bossSpawned)
                {
                    _bossSpawned = true;
                    Invoke(nameof(SpawnBoss), _bossDelay);
                }
            }

            if (cycle.Phase == DayPhase.Day && _lastPhase == DayPhase.Night)
            {
                StopAllCoroutines();
                ClearMonsters();
            }

            _lastPhase = cycle.Phase;
        }

        private IEnumerator SpawnNight(int night)
        {
            NightWave wave = _nights[Mathf.Clamp(night - 1, 0, _nights.Count - 1)];
            var queue = new List<Enemy>();
            for (int i = 0; i < wave.Runners; i++)
            {
                queue.Add(_runnerPrefab);
            }

            for (int i = 0; i < wave.Brutes && _brutePrefab != null; i++)
            {
                queue.Add(_brutePrefab);
            }

            Shuffle(queue);
            Debug.Log($"NightSpawner: night {night}: {wave.Runners} runners, {wave.Brutes} brutes, damage x{wave.DamageMultiplier}.");

            float delay = queue.Count > 1 ? _spawnWindow / (queue.Count - 1) : 0f;
            foreach (Enemy prefab in queue)
            {
                Spawn(prefab, wave.DamageMultiplier);
                yield return new WaitForSeconds(delay);
            }
        }

        // Not in the list of tonight's monsters: dawn does not make the boss vanish.
        private void SpawnBoss()
        {
            NightWave wave = _nights[Mathf.Clamp(_bossNight - 1, 0, _nights.Count - 1)];
            Enemy boss = Instantiate(_bossPrefab, FindSpawnPoint(), Quaternion.identity, transform);
            boss.Setup(_playerHealth, _campfire.Health, wave.DamageMultiplier);
            Debug.Log("NightSpawner: the boss has come.");
        }

        private void Spawn(Enemy prefab, float damageMultiplier)
        {
            Vector2 position = FindSpawnPoint();
            Enemy enemy = Instantiate(prefab, position, Quaternion.identity, transform);
            enemy.Setup(_playerHealth, _campfire.Health, damageMultiplier);
            _alive.Add(enemy);
        }

        private Vector2 FindSpawnPoint()
        {
            Vector2 center = _campfire.transform.position;
            Vector2 point = center;

            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(_minDistance, _maxDistance);
                point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

                if (_map != null)
                {
                    Bounds bounds = _map.WorldBounds;
                    point.x = Mathf.Clamp(point.x, bounds.min.x + 1f, bounds.max.x - 1f);
                    point.y = Mathf.Clamp(point.y, bounds.min.y + 1f, bounds.max.y - 2f);
                }

                Collider2D blocker = Physics2D.OverlapCircle(point, 0.5f);
                if (blocker == null || blocker.isTrigger)
                {
                    return point;
                }
            }

            return point;
        }

        private void ClearMonsters()
        {
            foreach (Enemy enemy in _alive)
            {
                if (enemy != null)
                {
                    enemy.Vanish();
                }
            }

            _alive.Clear();
        }

        private static void Shuffle(List<Enemy> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = _campfire != null ? _campfire.transform.position : transform.position;
            Gizmos.color = new Color(0.6f, 0.4f, 1f);
            Gizmos.DrawWireSphere(center, _minDistance);
            Gizmos.DrawWireSphere(center, _maxDistance);
        }
    }
}