using UnityEngine;

namespace LastEmber.Items
{
    /// <summary>
    /// Describes one kind of item (branch, berry, stone...). Create via Assets > Create > Last Ember > Item.
    /// Pickups and the inventory only reference these assets, so adding an item needs no new code.
    /// </summary>
    [CreateAssetMenu(fileName = "Item", menuName = "Last Ember/Item")]
    public class ItemData : ScriptableObject
    {
        [SerializeField] private string _displayName = "Item";
        [SerializeField] private Sprite _icon;

        [Header("Use")]
        [Tooltip("Hearts restored when the player eats it. 0 = not edible.")]
        [SerializeField, Min(0)] private int _healAmount;

        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public int HealAmount => _healAmount;
        public bool IsEdible => _healAmount > 0;
    }
}
