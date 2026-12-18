using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider))]
public sealed class LunchQueue : MonoBehaviour
{
    [SerializeField] private Transform students;
    [SerializeField, Min(1)] private int studentCount = 18;
    [SerializeField, Min(1.1f)] private float spacing = 1.65f;
    [SerializeField] private Transform frontMarker;
    [SerializeField] private GameObject thought;

    private PlayerMovement queuedPlayer;
    private InputAction leaveQueue;

    private void Awake()
    {
        leaveQueue = new InputAction("LeaveQueue", InputActionType.Button, "<Keyboard>/q");
        leaveQueue.performed += LeaveQueue;

        int count = Mathf.Min(studentCount, students.childCount);
        for (int i = 0; i < students.childCount; i++)
        {
            Transform student = students.GetChild(i);
            student.localPosition = Vector3.right * (spacing * (i + 1));
            student.gameObject.SetActive(i < count);
        }

        frontMarker.localPosition = students.localPosition + Vector3.right * (spacing * count);
        thought.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isActiveAndEnabled || queuedPlayer != null ||
            !other.TryGetComponent<PlayerMovement>(out var player) || player.IsMovementLocked)
            return;

        queuedPlayer = player;
        player.LockAt(transform.position);
        thought.SetActive(true);
        leaveQueue.Enable();
    }

    private void LeaveQueue(InputAction.CallbackContext context)
    {
        ReleasePlayer();
    }

    private void ReleasePlayer()
    {
        leaveQueue.Disable();
        if (queuedPlayer == null)
            return;

        queuedPlayer.UnlockAt(transform.position - transform.right * spacing);
        queuedPlayer = null;
        thought.SetActive(false);
    }

    private void OnDisable()
    {
        ReleasePlayer();
    }

    private void OnDestroy()
    {
        leaveQueue.performed -= LeaveQueue;
        leaveQueue.Dispose();
    }
}
