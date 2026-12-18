/// <summary>
/// Anything the player can interact with (F key).
/// Implement on a MonoBehaviour that sits on, or above, an object with a Collider.
/// </summary>
public interface IInteractable
{
    void Interact(PlayerInteractor interactor);
}
