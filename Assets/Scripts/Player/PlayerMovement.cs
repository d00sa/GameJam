using UnityEngine;

/// <summary>
/// Top-down movement on the XZ plane. Input (x, y) maps to world (x, z),
/// so W moves toward +Z, which is "up" on the top-view camera.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    private const float MinInputSqrMagnitude = 0.0001f;

    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float turnSpeedDegrees = 720f;

    private Rigidbody body;
    private Vector2 moveInput;

    public float MoveSpeed => moveSpeed;
    public Vector2 MoveInput => moveInput;
    public bool HasMoveInput => moveInput.sqrMagnitude > MinInputSqrMagnitude;
    public bool IsMovementLocked { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    public void SetMoveInput(Vector2 input)
    {
        if (!IsMovementLocked)
            moveInput = Vector2.ClampMagnitude(input, 1f);
    }

    public void LockAt(Vector3 position)
    {
        IsMovementLocked = true;
        moveInput = Vector2.zero;
        position.y = body.position.y;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = true;
        body.position = position;
    }

    public void UnlockAt(Vector3 position)
    {
        position.y = body.position.y;
        body.position = position;
        body.isKinematic = false;
        IsMovementLocked = false;
    }

    private void FixedUpdate()
    {
        if (IsMovementLocked)
            return;

        var direction = new Vector3(moveInput.x, 0f, moveInput.y);

        Vector3 velocity = direction * moveSpeed;
        velocity.y = body.linearVelocity.y;
        body.linearVelocity = velocity;

        if (HasMoveInput)
        {
            Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
            body.MoveRotation(Quaternion.RotateTowards(
                body.rotation, target, turnSpeedDegrees * Time.fixedDeltaTime));
        }
    }
}
