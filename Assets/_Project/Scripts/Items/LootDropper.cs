using LastEmber.Combat;
using LastEmber.World;
using UnityEngine;

namespace LastEmber.Items
{
    /// <summary>
    /// Scatters pickups from a loot table when this object's Health runs out.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class LootDropper : MonoBehaviour
    {
        [SerializeField] private LootTable _lootTable;
        [SerializeField] private ItemPickup _pickupPrefab;
        [SerializeField, Min(0f)] private float _scatterRadius = 0.8f;

        private Health _health;

        private void Awake()
        {
            _health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            _health.Died += Drop;
        }

        private void OnDisable()
        {
            _health.Died -= Drop;
        }

        private void Drop()
        {
            if (_lootTable == null || _pickupPrefab == null)
            {
                return;
            }

            int day = DayNightCycle.Current != null ? DayNightCycle.Current.Day : 1;
            Vector2 origin = transform.position;

            foreach (ItemStack stack in _lootTable.Roll(day))
            {
                // One pickup per item, so a drop of 3 branches looks like 3 branches on the ground.
                for (int i = 0; i < stack.Amount; i++)
                {
                    Vector2 target = origin + Random.insideUnitCircle * _scatterRadius;
                    ItemPickup.Spawn(_pickupPrefab, stack.Item, origin, target);
                }
            }
        }
    }
}
