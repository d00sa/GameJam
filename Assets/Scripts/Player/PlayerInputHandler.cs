using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Reads Player/Move and Player/Interact from the project's Input Actions
/// and forwards them to PlayerMovement and PlayerInteractor.
/// </summary>
[RequireComponent(typeof(PlayerMovement), typeof(PlayerInteractor))]
public class PlayerInputHandler : MonoBehaviour
{
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference interactAction;

    private PlayerMovement movement;
    private PlayerInteractor interactor;

    /// <summary>True while movement input is ignored (e.g. during a conversation). Interact still works.</summary>
    public bool IsMovementLocked { get; private set; }

    public void SetMovementLocked(bool locked)
    {
        IsMovementLocked = locked;
        if (locked && movement != null)
        {
            movement.SetMoveInput(Vector2.zero);
        }
    }

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        interactor = GetComponent<PlayerInteractor>();
    }

    private void OnEnable()
    {
        if (moveAction == null || interactAction == null)
        {
            Debug.LogWarning($"[{name}] Move/Interact action is not assigned.", this);
            return;
        }

        moveAction.action.Enable();
        interactAction.action.performed += OnInteractPerformed;
        interactAction.action.Enable();
    }

    private void OnDisable()
    {
        if (interactAction != null)
        {
            interactAction.action.performed -= OnInteractPerformed;
        }

        movement.SetMoveInput(Vector2.zero);
    }

    private void Update()
    {
        if (moveAction != null)
        {
            movement.SetMoveInput(IsMovementLocked ? Vector2.zero : moveAction.action.ReadValue<Vector2>());
        }
    }

    private void OnInteractPerformed(InputAction.CallbackContext context)
    {
        // The professor battle reads its own keys; nothing behind it reacts to F.
        if (GameSession.GameplayBlocked || ProfessorBattle.IsOpen || ItemGetFanfare.IsOpen || RouletteScreen.IsOpen)
        {
            return;
        }

        // In the first-person view F only moves a conversation on; the map behind it is not interactable.
        if (FirstPersonView.IsAnyOpen)
        {
            DialogueSystem dialogue = DialogueSystem.Existing;
            if (dialogue != null && dialogue.IsOpen)
            {
                dialogue.Advance();
            }
            return;
        }

        interactor.TryInteract();
    }
}
