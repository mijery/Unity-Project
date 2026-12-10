using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastEmber.Items
{
    /// <summary>
    /// What an object drops when it breaks. Each entry is rolled on its own, so a rock can
    /// always drop stone and sometimes also coal. Entries can unlock and get likelier on later days,
    /// which is how crates give better loot as the game goes on.
    /// Create via Assets > Create > Last Ember > Loot Table.
    /// </summary>
    [CreateAssetMenu(fileName = "Loot", menuName = "Last Ember/Loot Table")]
    public class LootTable : ScriptableObject
    {
        [Serializable]
        private class Entry
        {
            public ItemData Item;
            [Range(0f, 1f)] public float Chance = 1f;
            [Tooltip("Added to Chance for every day after the first.")]
            [Range(0f, 0.5f)] public float ChancePerDay;
            [Min(1)] public int MinDay = 1;
            [Min(1)] public int MinAmount = 1;
            [Min(1)] public int MaxAmount = 1;
        }

        [SerializeField] private List<Entry> _entries = new List<Entry>();

        public List<ItemStack> Roll(int day)
        {
            var drops = new List<ItemStack>();

            foreach (Entry entry in _entries)
            {
                if (entry.Item == null || day < entry.MinDay)
                {
                    continue;
                }

                float chance = Mathf.Clamp01(entry.Chance + entry.ChancePerDay * (day - 1));
                if (UnityEngine.Random.value <= chance)
                {
                    int amount = UnityEngine.Random.Range(entry.MinAmount, Mathf.Max(entry.MinAmount, entry.MaxAmount) + 1);
                    drops.Add(new ItemStack(entry.Item, amount));
                }
            }

            return drops;
        }
    }
}
