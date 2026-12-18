using UnityEngine;

/// <summary>
/// Added to the bus's front door once the bus pulls in at the campus: press F next to it to get off.
/// </summary>
public sealed class BusDoorExit : MonoBehaviour, IInteractable
{
    public BusRideEffect Bus { get; set; }

    public void Interact(PlayerInteractor interactor)
    {
        if (Bus == null)
            return;
        if (!Bus.IsStopped)
        {
            GameSession.ShowBusNotice("버스가 멈출 때까지 기다리세요");
            return;
        }
        Bus.GetOff();
    }
}
