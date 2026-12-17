using UnityEngine;

namespace LastEmber.Combat
{
    /// <summary>
    /// Something a hit can push back (knockback). Attacks look for it next to Health,
    /// so the attacker does not need to know what kind of object it hit.
    /// </summary>
    public interface IPushable
    {
        /// <summary>Pushes the object about <paramref name="distance"/> units along <paramref name="direction"/>.</summary>
        void Push(Vector2 direction, float distance);
    }
}
