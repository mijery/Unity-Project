namespace LastEmber.Combat
{
    /// <summary>
    /// Who a Health belongs to. Attacks never damage their own team:
    /// the player cannot hurt the campfire, enemies will not hurt each other.
    /// </summary>
    public enum Team
    {
        Neutral,
        Player,
        Enemy,
    }
}
