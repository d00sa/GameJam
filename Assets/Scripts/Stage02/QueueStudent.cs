using UnityEngine;

/// <summary>
/// Added to each student in the lunch line by <see cref="LunchQueue"/>. Talking to them while
/// you're not in the line: "줄을 서!" with 새치기 / 줄 서기 / 대화 끝내기. In the line they chat as usual.
/// </summary>
public sealed class QueueStudent : MonoBehaviour, INpcInteractionOverride
{
    public LunchQueue Queue { get; set; }

    public bool TryInteract(PlayerInteractor interactor)
    {
        if (Queue == null || Queue.IsPlayerQueued)
            return false;
        return Queue.Confront(transform.GetSiblingIndex(), interactor);
    }
}
