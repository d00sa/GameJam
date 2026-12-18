/// <summary>
/// Put a component with this next to an <see cref="Npc"/> to take over talking to it
/// in some situations (return true to say "handled").
/// </summary>
public interface INpcInteractionOverride
{
    bool TryInteract(PlayerInteractor interactor);
}
