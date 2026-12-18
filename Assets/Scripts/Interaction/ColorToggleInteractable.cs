using UnityEngine;

/// <summary>
/// Sample interactable: toggles its color and logs each time the player interacts.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ColorToggleInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private Color activeColor = Color.green;

    private Renderer cachedRenderer;
    private Color originalColor;
    private bool isActive;

    public int InteractCount { get; private set; }

    private void Awake()
    {
        cachedRenderer = GetComponent<Renderer>();
        originalColor = cachedRenderer.material.color;
    }

    public void Interact(PlayerInteractor interactor)
    {
        InteractCount++;
        isActive = !isActive;
        cachedRenderer.material.color = isActive ? activeColor : originalColor;
        Debug.Log($"[{name}] Interacted by {interactor.name} ({InteractCount})", this);
    }
}
