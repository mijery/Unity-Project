namespace LastEmber.Items
{
    /// <summary>An item together with how many of it there are.</summary>
    public readonly struct ItemStack
    {
        public readonly ItemData Item;
        public readonly int Amount;

        public ItemStack(ItemData item, int amount)
        {
            Item = item;
            Amount = amount;
        }
    }
}
