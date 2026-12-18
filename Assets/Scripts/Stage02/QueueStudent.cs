using UnityEngine;

/// <summary>
/// Starts the queue dialogue when the player speaks to a student from outside the line.
/// </summary>
public sealed class QueueStudent : MonoBehaviour, INpcInteractionOverride
{
    public LunchQueue Queue { get; set; }

    public bool TryInteract(PlayerInteractor interactor)
    {
        return Queue != null && !Queue.IsPlayerQueued &&
            Queue.Confront(transform.GetSiblingIndex(), interactor);
    }
}
