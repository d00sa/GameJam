using UnityEngine;

/// <summary>
/// A car or bus driving along a straight lane (its forward direction at launch).
/// Follows the vehicle ahead: matches its speed and stops just behind it, so vehicles never overlap.
/// Uses a kinematic Rigidbody so it pushes the player instead of being pushed.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Vehicle : MonoBehaviour
{
    private const int MaxHits = 8;
    private const float ScanHeight = 0.5f;
    private const float ScanStartOffset = 0.05f;
    private const float PassClearance = 0.02f;
    private const float StopDeadZone = 0.05f;

    [Tooltip("Length along the forward axis, used by spawners and car-following.")]
    [SerializeField] private float length = 4f;
    [SerializeField] private float width = 2f;

    [Header("Car following")]
    [Tooltip("How far ahead to look for the next vehicle.")]
    [SerializeField] private float lookAhead = 8f;
    [Tooltip("Bumper gap kept when stopped behind another vehicle.")]
    [SerializeField] private float stopGap = 0.2f;
    [Tooltip("How quickly a larger gap is closed (1/s).")]
    [SerializeField] private float gapClosingRate = 3f;
    [SerializeField] private float acceleration = 6f;
    [SerializeField] private float deceleration = 30f;
    [SerializeField] private float laneChangeSpeed = 2.5f;

    private readonly RaycastHit[] hits = new RaycastHit[MaxHits];

    private Rigidbody body;
    private Vector3 laneOrigin;
    private Vector3 laneForward;
    private Vector3 laneRight;
    private float cruiseSpeed;
    private float speed;
    private float travelled;
    private float travelDistance;
    private float laneOffset;
    private bool launched;

    public float Length => length;
    public float Width => width;
    public float Speed => speed;
    public float CruiseSpeed => cruiseSpeed;
    public float Travelled => travelled;
    public float LaneOffset => laneOffset;

    /// <summary>Upper speed limit set by a controller (e.g. a bus braking for its stop). Null = no limit.</summary>
    public float? SpeedLimit { get; set; }

    /// <summary>Do not travel past this distance along the lane. Null = no stop target.</summary>
    public float? StopAt { get; set; }

    /// <summary>Sideways offset from the lane centre (positive = to the right). The vehicle drifts toward it.</summary>
    public float TargetLaneOffset { get; set; }

    /// <summary>Position on the lane centre line, ignoring any sideways offset.</summary>
    public Vector3 LanePosition => laneOrigin + laneForward * travelled;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    /// <summary>Starts driving at <paramref name="moveSpeed"/>; destroyed after travelling <paramref name="distance"/>.</summary>
    public void Launch(float moveSpeed, float distance)
    {
        cruiseSpeed = moveSpeed;
        speed = moveSpeed;
        travelDistance = distance;
        travelled = 0f;
        laneOrigin = transform.position;
        laneForward = transform.forward;
        laneRight = transform.right;
        launched = true;
    }

    /// <summary>Distance along this vehicle's lane from its launch point to <paramref name="point"/>.</summary>
    public float DistanceAlongLane(Vector3 point) => Vector3.Dot(point - laneOrigin, laneForward);

    private void FixedUpdate()
    {
        if (!launched)
        {
            return;
        }

        float dt = Time.fixedDeltaTime;
        float gap = ScanAhead(out float leaderSpeed);

        float desired = cruiseSpeed;
        if (SpeedLimit.HasValue)
        {
            desired = Mathf.Min(desired, SpeedLimit.Value);
        }
        if (gap < lookAhead)
        {
            // Within a few centimetres of the stop gap counts as "there" — avoids endless creeping.
            float excess = gap - stopGap;
            if (excess < StopDeadZone)
            {
                excess = Mathf.Min(excess, 0f);
            }
            desired = Mathf.Min(desired, Mathf.Max(0f, leaderSpeed + gapClosingRate * excess));
        }

        speed = desired < speed
            ? Mathf.Max(desired, speed - deceleration * dt)
            : Mathf.Min(desired, speed + acceleration * dt);

        float step = speed * dt;
        if (gap < lookAhead)
        {
            step = Mathf.Min(step, Mathf.Max(0f, gap - stopGap * 0.5f));
        }
        if (StopAt.HasValue)
        {
            step = Mathf.Min(step, Mathf.Max(0f, StopAt.Value - travelled));
        }

        travelled += step;
        laneOffset = Mathf.MoveTowards(laneOffset, TargetLaneOffset, laneChangeSpeed * dt);
        body.MovePosition(laneOrigin + laneForward * travelled + laneRight * laneOffset);

        if (travelled >= travelDistance)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>True when <paramref name="other"/> is a bus parked in its bay far enough to the side for us to pass.</summary>
    public bool CanSqueezePast(Vehicle other)
    {
        var parkedBus = other.GetComponent<StoppingBus>();
        if (parkedBus == null || !parkedBus.IsPulledOver)
        {
            return false;
        }

        float sideways = Mathf.Abs(Vector3.Dot(other.body.position - body.position, laneRight));
        return sideways >= (other.width + width) * 0.5f + PassClearance;
    }

    /// <summary>Bumper-to-bumper distance to the nearest vehicle ahead in this lane (or lookAhead if none).</summary>
    private float ScanAhead(out float leaderSpeed)
    {
        leaderSpeed = cruiseSpeed;
        float nearest = lookAhead;

        Vector3 front = body.position + laneForward * (length * 0.5f + ScanStartOffset) + Vector3.up * ScanHeight;
        var halfExtents = new Vector3(width * 0.45f, 0.3f, 0.05f);
        int count = Physics.BoxCastNonAlloc(front, halfExtents, laneForward, hits, body.rotation, lookAhead);

        for (int i = 0; i < count; i++)
        {
            var other = hits[i].collider.GetComponentInParent<Vehicle>();
            if (other == null || other == this)
            {
                continue;
            }

            // A bus parked in the bay is out of our lane: drive past it if we fit beside it.
            if (CanSqueezePast(other))
            {
                continue;
            }

            float distance = hits[i].distance + ScanStartOffset;
            if (distance < nearest)
            {
                nearest = distance;
                leaderSpeed = other.Speed;
            }
        }

        // Yield to a bus that is pulling out in front of us.
        foreach (StoppingBus bus in StoppingBus.MergingBuses)
        {
            Vehicle busVehicle = bus.Vehicle;
            if (busVehicle == this || Vector3.Dot(busVehicle.laneForward, laneForward) < 0.9f)
            {
                continue;
            }

            Vector3 toBus = busVehicle.LanePosition - LanePosition;
            if (Mathf.Abs(Vector3.Dot(toBus, laneRight)) > width)
            {
                continue;
            }

            float distance = Vector3.Dot(toBus, laneForward) - (busVehicle.length + length) * 0.5f;
            // Only vehicles fully behind the bus yield; one already alongside keeps going so the lane can clear.
            if (distance >= 0f && distance < nearest)
            {
                nearest = distance;
                leaderSpeed = 0f;
            }
        }

        return nearest;
    }
}
