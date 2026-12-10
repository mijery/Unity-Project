using UnityEngine;

namespace LastEmber.Player
{
    /// <summary>
    /// Passes movement state from PlayerMovement to the Animator.
    /// The Animator Controller picks the idle/walk/attack clip for the facing direction.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerAnimator : MonoBehaviour
    {
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int AttackHash = Animator.StringToHash("Attack");

        private Animator _animator;
        private PlayerMovement _movement;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _movement = GetComponent<PlayerMovement>();
        }

        private void Update()
        {
            Vector2 direction = _movement.FacingCardinal;

            _animator.SetFloat(MoveXHash, direction.x);
            _animator.SetFloat(MoveYHash, direction.y);
            _animator.SetBool(IsMovingHash, _movement.IsMoving);
        }

        public void PlayAttack()
        {
            _animator.SetTrigger(AttackHash);
        }
    }
}
