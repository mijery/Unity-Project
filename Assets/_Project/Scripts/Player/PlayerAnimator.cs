using UnityEngine;

namespace LastEmber.Player
{
    /// <summary>
    /// Passes movement state from PlayerMovement to the Animator.
    /// The Animator Controller picks the idle/walk clip for the facing direction.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerAnimator : MonoBehaviour
    {
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

        private Animator _animator;
        private PlayerMovement _movement;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _movement = GetComponent<PlayerMovement>();
        }

        private void Update()
        {
            Vector2 direction = ToCardinal(_movement.FacingDirection);

            _animator.SetFloat(MoveXHash, direction.x);
            _animator.SetFloat(MoveYHash, direction.y);
            _animator.SetBool(IsMovingHash, _movement.IsMoving);
        }

        // The sprite sheet has only 4 directions, so diagonals snap to the dominant axis.
        private static Vector2 ToCardinal(Vector2 direction)
        {
            if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            {
                return new Vector2(Mathf.Sign(direction.x), 0f);
            }

            return new Vector2(0f, Mathf.Sign(direction.y));
        }
    }
}
