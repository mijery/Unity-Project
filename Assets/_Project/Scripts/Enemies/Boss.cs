using System;
using LastEmber.Combat;
using LastEmber.Items;
using UnityEngine;

namespace LastEmber.Enemies
{
    /// <summary>
    /// Marks a monster as the boss: the health bar at the top of the screen follows it,
    /// and when it dies it drops the reward (the key that wins the game).
    /// Fighting is done by the Enemy component next to it (normal hits and the stunning slam).
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public class Boss : MonoBehaviour
    {
        [SerializeField] private string _displayName = "Shadow Lord";

        [Header("Reward")]
        [SerializeField] private ItemData _reward;
        [SerializeField] private ItemPickup _pickupPrefab;

        private Health _health;

        /// <summary>Called when a boss enters the fight (the health bar listens to it).</summary>
        public static event Action<Boss> Appeared;

        /// <summary>The boss that is alive now, or null.</summary>
        public static Boss Current { get; private set; }

        public string DisplayName => _displayName;

        public Health Health => _health;

        private void Awake()
        {
            _health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            _health.Died += HandleDied;
        }

        private void OnDisable()
        {
            _health.Died -= HandleDied;
        }

        private void Start()
        {
            Current = this;
            Appeared?.Invoke(this);
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        private void HandleDied()
        {
            if (_reward != null && _pickupPrefab != null)
            {
                Vector2 position = transform.position;
                ItemPickup.Spawn(_pickupPrefab, _reward, position, position + Vector2.down * 0.6f);
            }
        }
    }
}
