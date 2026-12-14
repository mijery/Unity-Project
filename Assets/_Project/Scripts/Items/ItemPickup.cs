using UnityEngine;

namespace LastEmber.Items
{
    /// <summary>
    /// An item lying on the ground. It pops out of the broken object, then flies to the player
    /// when they come close and goes into their inventory.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemPickup : MonoBehaviour
    {
        [Header("Pop out")]
        [SerializeField, Min(0.01f)] private float _popDuration = 0.35f;
        [SerializeField, Min(0f)] private float _popHeight = 0.6f;

        [Header("Collect")]
        [SerializeField, Min(0f)] private float _pickupDelay = 0.5f;
        [SerializeField, Min(0f)] private float _magnetRadius = 1.6f;
        [SerializeField, Min(0f)] private float _magnetSpeed = 8f;
        [SerializeField, Min(0.01f)] private float _collectDistance = 0.3f;
        [Tooltip("The player's pivot is at their feet; aim at the body instead.")]
        [SerializeField] private Vector2 _playerOffset = new Vector2(0f, 0.5f);

        private ItemData _item;
        private Vector2 _from;
        private Vector2 _to;
        private float _age;

        /// <summary>The item this pickup gives (used by the save system).</summary>
        public ItemData Item => _item;

        public static ItemPickup Spawn(ItemPickup prefab, ItemData item, Vector2 from, Vector2 to)
        {
            ItemPickup pickup = Instantiate(prefab, from, Quaternion.identity);
            pickup._item = item;
            pickup._from = from;
            pickup._to = to;
            pickup.GetComponent<SpriteRenderer>().sprite = item.Icon;
            pickup.name = $"Pickup_{item.name}";
            return pickup;
        }

        private void Update()
        {
            _age += Time.deltaTime;

            if (_age < _popDuration)
            {
                float t = _age / _popDuration;
                Vector2 position = Vector2.Lerp(_from, _to, t);
                position.y += Mathf.Sin(t * Mathf.PI) * _popHeight;
                transform.position = position;
                return;
            }

            PlayerInventory inventory = PlayerInventory.Current;
            if (_age < _pickupDelay || inventory == null)
            {
                return;
            }

            Vector2 target = (Vector2)inventory.transform.position + _playerOffset;
            float distance = Vector2.Distance(transform.position, target);

            if (distance <= _collectDistance)
            {
                inventory.Add(_item, 1);
                Destroy(gameObject);
            }
            else if (distance <= _magnetRadius)
            {
                transform.position = Vector2.MoveTowards(transform.position, target, _magnetSpeed * Time.deltaTime);
            }
        }
    }
}
