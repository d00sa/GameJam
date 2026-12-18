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

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    public void SetMoveInput(Vector2 input)
    {
        moveInput = Vector2.ClampMagnitude(input, 1f);
    }

    private void FixedUpdate()
    {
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
