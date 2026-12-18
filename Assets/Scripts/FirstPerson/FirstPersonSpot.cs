using UnityEngine;

/// <summary>
/// Put on an object in the top-down map (with a Collider). Pressing F next to it
/// switches to the first-person screen showing <see cref="room"/>.
/// </summary>
public class FirstPersonSpot : MonoBehaviour, IInteractable
{
    [Tooltip("The room prefab (or a room already in the scene) to show.")]
    [SerializeField] private FirstPersonRoom room;
    [Tooltip("Which screen of the room you face when you enter.")]
    [SerializeField] private int startScreen;

    public FirstPersonRoom Room => room;

    public void Configure(FirstPersonRoom roomToShow, int screen = 0)
    {
        room = roomToShow;
        startScreen = screen;
    }

    public void Interact(PlayerInteractor interactor)
    {
        FirstPersonView view = FirstPersonView.GetOrCreate();
        if (view != null)
        {
            view.Open(room, interactor, startScreen);
        }
    }
}
