using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastEmber.Items
{
    /// <summary>
    /// Counts the items the player carries. The UI listens to Changed.
    /// A real inventory with slots and a hotbar comes later; this keeps the same API.
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        private readonly Dictionary<ItemData, int> _counts = new Dictionary<ItemData, int>();
        private readonly List<ItemData> _items = new List<ItemData>();

        /// <summary>The player's inventory in the scene.</summary>
        public static PlayerInventory Current { get; private set; }

        public event Action Changed;

        /// <summary>Items the player has, in the order they were first picked up.</summary>
        public IReadOnlyList<ItemData> Items => _items;

        private void Awake()
        {
            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        public int Count(ItemData item)
        {
            return item != null && _counts.TryGetValue(item, out int count) ? count : 0;
        }

        public void Add(ItemData item, int amount)
        {
            if (item == null || amount <= 0)
            {
                return;
            }

            if (!_counts.ContainsKey(item))
            {
                _counts[item] = 0;
                _items.Add(item);
            }

            _counts[item] += amount;
            Changed?.Invoke();
        }

        public bool Remove(ItemData item, int amount)
        {
            if (amount <= 0 || Count(item) < amount)
            {
                return false;
            }

            _counts[item] -= amount;
            if (_counts[item] == 0)
            {
                _counts.Remove(item);
                _items.Remove(item);
            }

            Changed?.Invoke();
            return true;
        }
    }
}
