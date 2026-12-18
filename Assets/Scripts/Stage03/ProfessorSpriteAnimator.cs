using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public sealed class ProfessorSpriteAnimator : MonoBehaviour
{
    private enum Facing { Front, Back, Left }
    private Animator animator;
    private SpriteRenderer sprite;
    private Facing facing;
    private bool walking;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
    }

    public void SetMotion(Vector3 delta)
    {
        const float threshold = 0.001f;
        bool moving = delta.sqrMagnitude > threshold * threshold;
        Facing next = facing;
        if (moving)
        {
            // Keep the previous axis for near-diagonal steps.
            float x = Mathf.Abs(delta.x);
            float z = Mathf.Abs(delta.z);
            bool horizontal = Mathf.Abs(x - z) < threshold ? facing == Facing.Left : x > z;
            next = horizontal ? Facing.Left : delta.z > 0 ? Facing.Back : Facing.Front;
            sprite.flipX = horizontal && delta.x > 0;
        }

        if (walking == moving && facing == next)
            return;

        walking = moving;
        facing = next;
        animator.Play(walking ? $"Walk{facing}" : $"Idle{facing}", 0, 0f);
    }
}
