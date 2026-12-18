using UnityEngine;

/// <summary>
/// A car or bus that drives straight along its forward direction at a fixed speed
/// and removes itself after travelling a set distance.
/// Uses a kinematic Rigidbody so it pushes the player instead of being pushed.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Vehicle : MonoBehaviour
{
    [Tooltip("Length along the forward axis, used by spawners to keep a gap between vehicles.")]
    [SerializeField] private float length = 4f;

    private Rigidbody body;
    private Vector3 startPosition;
    private float speed;
    private float travelDistance;

    public float Length => length;
    public float Speed => speed;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    /// <summary>Starts driving. The vehicle is destroyed after moving <paramref name="distance"/> units.</summary>
    public void Launch(float moveSpeed, float distance)
    {
        speed = moveSpeed;
        travelDistance = distance;
        startPosition = transform.position;
    }

    private void FixedUpdate()
    {
        Vector3 next = body.position + transform.forward * (speed * Time.fixedDeltaTime);
        body.MovePosition(next);

        if ((next - startPosition).sqrMagnitude >= travelDistance * travelDistance)
        {
            Destroy(gameObject);
        }
    }
}
