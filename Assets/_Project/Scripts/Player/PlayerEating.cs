using LastEmber.Combat;
using LastEmber.Items;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastEmber.Player
{
    /// <summary>
    /// Eats one edible item (berries) on the Eat action to restore health.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerInventory))]
    public class PlayerEating : MonoBehaviour
    {
        [SerializeField] private InputActionReference _eatAction;

        private Health _health;
        private PlayerInventory _inventory;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _inventory = GetComponent<PlayerInventory>();
        }

        private void OnEnable()
        {
            if (_eatAction == null)
            {
                Debug.LogError("PlayerEating: Eat Action is not assigned.", this);
                return;
            }

            _eatAction.action.performed += OnEat;
            _eatAction.action.Enable();
        }

        private void OnDisable()
        {
            if (_eatAction != null)
            {
                _eatAction.action.performed -= OnEat;
            }
        }

        private void OnEat(InputAction.CallbackContext context)
        {
            if (_health.IsDead || _health.Current >= _health.Max)
            {
                return;
            }

            foreach (ItemData item in _inventory.Items)
            {
                if (item.IsEdible)
                {
                    _inventory.Remove(item, 1);
                    _health.Heal(item.HealAmount);
                    return;
                }
            }
        }
    }
}
