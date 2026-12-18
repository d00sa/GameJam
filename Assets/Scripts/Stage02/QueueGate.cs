using UnityEngine;

/// <summary>
/// The invisible wall past the front of the lunch line. Bumping into it: the first student
/// stops you with "줄을 서!" and the same options as talking to them.
/// </summary>
public sealed class QueueGate : MonoBehaviour
{
    public LunchQueue Queue { get; set; }

    private void OnCollisionEnter(Collision collision)
    {
        var player = collision.collider.GetComponentInParent<PlayerInteractor>();
        if (player != null && Queue != null)
            Queue.Confront(Queue.StudentCount - 1, player);
    }
}
