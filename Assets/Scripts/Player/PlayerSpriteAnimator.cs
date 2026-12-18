using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class PlayerSpriteAnimator : MonoBehaviour
{
    private enum Facing { Front, Back, Left, Right }

    [SerializeField] private PlayerMovement movement;

    private Animator animator;
    [SerializeField] private Facing facing;
    private bool walking;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        PlayState();
    }

    private void Update()
    {
        Vector2 input = movement.MoveInput;
        bool moving = movement.HasMoveInput;
        Facing direction = facing;
        if (moving)
        {
            if (Mathf.Abs(input.x) > Mathf.Abs(input.y))
                direction = input.x > 0f ? Facing.Right : Facing.Left;
            else
                direction = input.y > 0f ? Facing.Back : Facing.Front;
        }

        if (moving == walking && direction == facing)
            return;

        facing = direction;
        walking = moving;
        PlayState();
    }

    private void PlayState()
    {
        animator.Play(walking ? $"Walk{facing}" : $"Idle{facing}", 0, 0f);
    }

    private void LateUpdate()
    {
        // Keep the artwork aligned with the XZ map while the player turns.
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }
}
