using System;
using System.Collections.Generic;
using LastEmber.Items;
using UnityEngine;

namespace LastEmber.Crafting
{
    /// <summary>
    /// One line of the crafting menu: what it takes from the inventory and what it gives.
    /// Create via Assets > Create > Last Ember > Crafting Recipe; adding a recipe needs no new code.
    /// </summary>
    [CreateAssetMenu(fileName = "Recipe", menuName = "Last Ember/Crafting Recipe")]
    public class CraftingRecipe : ScriptableObject
    {
        [Serializable]
        public struct Ingredient
        {
            public ItemData Item;
            [Min(1)] public int Amount;
        }

        [SerializeField] private ItemData _result;
        [SerializeField, Min(1)] private int _resultAmount = 1;
        [Tooltip("One short line under the name in the menu.")]
        [SerializeField] private string _description;
        [SerializeField] private List<Ingredient> _ingredients = new List<Ingredient>();

        public ItemData Result => _result;
        public int ResultAmount => _resultAmount;
        public string Description => _description;
        public IReadOnlyList<Ingredient> Ingredients => _ingredients;

        public bool CanCraft(PlayerInventory inventory)
        {
            if (_result == null || inventory == null)
            {
                return false;
            }

            foreach (Ingredient ingredient in _ingredients)
            {
                if (ingredient.Item != null && inventory.Count(ingredient.Item) < ingredient.Amount)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Takes the ingredients and adds the result. Does nothing if something is missing.</summary>
        public bool TryCraft(PlayerInventory inventory)
        {
            if (!CanCraft(inventory))
            {
                return false;
            }

            foreach (Ingredient ingredient in _ingredients)
            {
                if (ingredient.Item != null)
                {
                    inventory.Remove(ingredient.Item, ingredient.Amount);
                }
            }

            inventory.Add(_result, _resultAmount);
            return true;
        }
    }
}
