using UnityEngine;

/// <summary>
/// Routes student interactions to the first-person encounter or the queue dialogue.
/// </summary>
public sealed class QueueStudent : MonoBehaviour, INpcInteractionOverride
{
    public LunchQueue Queue { get; set; }

    public bool TryInteract(PlayerInteractor interactor)
    {
        if (Queue == null)
            return false;
        return Queue.TryEnterFirstPerson(interactor) ||
            (!Queue.IsPlayerQueued && Queue.Confront(transform.GetSiblingIndex(), interactor));
    }
}
