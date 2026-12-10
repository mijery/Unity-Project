using System;
using UnityEngine;

namespace LastEmber.Combat
{
    /// <summary>
    /// Health points for anything that can be damaged: the campfire, the player, enemies.
    /// Other scripts react to the Changed and Died events instead of checking health every frame.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _maxHealth = 100;
        [SerializeField] private Team _team = Team.Neutral;

        /// <summary>Called with (current, max) whenever health changes.</summary>
        public event Action<int, int> Changed;

        /// <summary>Called once when health reaches zero.</summary>
        public event Action Died;

        public int Current { get; private set; }
        public int Max => _maxHealth;
        public Team Team => _team;
        public bool IsDead => Current <= 0;

        private void Awake()
        {
            Current = _maxHealth;
        }

        public void TakeDamage(int amount)
        {
            if (IsDead || amount <= 0)
            {
                return;
            }

            Current = Mathf.Max(Current - amount, 0);
            Changed?.Invoke(Current, _maxHealth);

            if (IsDead)
            {
                Died?.Invoke();
            }
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0)
            {
                return;
            }

            Current = Mathf.Min(Current + amount, _maxHealth);
            Changed?.Invoke(Current, _maxHealth);
        }

        // Right-click the component header in Play Mode to test damage without enemies.
        [ContextMenu("Debug: Take 20% Damage")]
        private void DebugTakeDamage()
        {
            TakeDamage(Mathf.Max(1, _maxHealth / 5));
        }
    }
}
