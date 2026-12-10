using UnityEngine;

namespace LastEmber.Combat
{
    /// <summary>
    /// An object that disappears when its Health runs out (trees, rocks, bushes...).
    /// Add a LootDropper next to it to drop resources.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Breakable : MonoBehaviour
    {
        private Health _health;

        private void Awake()
        {
            _health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            _health.Died += Break;
        }

        private void OnDisable()
        {
            _health.Died -= Break;
        }

        private void Break()
        {
            Destroy(gameObject);
        }
    }
}
