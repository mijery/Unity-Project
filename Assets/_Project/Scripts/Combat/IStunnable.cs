namespace LastEmber.Combat
{
    /// <summary>Something a heavy hit can stun: it cannot move or act for a while.</summary>
    public interface IStunnable
    {
        bool IsStunned { get; }

        void Stun(float seconds);
    }
}
