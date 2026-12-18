using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The bus the player is meant to take. Drives in the normal lane with the rest of the traffic,
/// pulls sideways into the bus bay near its stop, waits there, then pulls back out
/// (cars behind yield to it) and drives on.
/// </summary>
[RequireComponent(typeof(Vehicle))]
public class StoppingBus : MonoBehaviour
{
    private enum State { Idle, Approaching, Stopped, WaitingToMerge, Merging, Leaving }

    private static readonly List<StoppingBus> merging = new List<StoppingBus>();

    [SerializeField] private float brakingDistance = 10f;
    [SerializeField] private float minApproachSpeed = 1f;
    [Tooltip("Start drifting into the bay this far before the stop.")]
    [SerializeField] private float pullInDistance = 14f;
    [SerializeField] private float stopDuration = 5f;

    private const float PulledOverTolerance = 0.05f;

    private readonly Collider[] overlaps = new Collider[16];

    private Vehicle vehicle;
    private State state = State.Idle;
    private float stopDistance;
    private float bayOffset;
    private float stoppedTime;

    /// <summary>Buses currently pulling out of a bay; cars behind them yield.</summary>
    public static IReadOnlyList<StoppingBus> MergingBuses => merging;

    public event Action<StoppingBus> Arrived;
    public event Action<StoppingBus> Departed;

    public Vehicle Vehicle => vehicle;
    public bool IsStopped => state == State.Stopped;

    /// <summary>
    /// True while the bus sits in the bay, out of the traffic lane. Cars behind it then drive past
    /// instead of queueing behind it.
    /// </summary>
    public bool IsPulledOver =>
        (state == State.Approaching || state == State.Stopped || state == State.WaitingToMerge)
        && bayOffset != 0f
        && Mathf.Abs(vehicle.LaneOffset) >= Mathf.Abs(bayOffset) - PulledOverTolerance;
    public float StopDuration => stopDuration;

    private void Awake()
    {
        vehicle = GetComponent<Vehicle>();
    }

    /// <summary>
    /// Call after the Vehicle is launched. The bus stops level with <paramref name="stopPoint"/>,
    /// shifted <paramref name="sidewaysIntoBay"/> to the right of its lane.
    /// </summary>
    public void Begin(Vector3 stopPoint, float sidewaysIntoBay)
    {
        stopDistance = vehicle.DistanceAlongLane(stopPoint);
        bayOffset = sidewaysIntoBay;
        vehicle.StopAt = stopDistance;
        state = State.Approaching;
    }

    private void FixedUpdate()
    {
        switch (state)
        {
            case State.Approaching:
                Approach();
                break;

            case State.Stopped:
                stoppedTime += Time.fixedDeltaTime;
                if (stoppedTime >= stopDuration)
                {
                    state = State.WaitingToMerge;
                    merging.Add(this);
                    Departed?.Invoke(this);
                }
                break;

            case State.WaitingToMerge:
                if (vehicle.TargetLaneOffset == 0f || IsLaneBesideClear())
                {
                    vehicle.TargetLaneOffset = 0f;
                    vehicle.StopAt = null;
                    vehicle.SpeedLimit = minApproachSpeed;
                    state = State.Merging;
                }
                break;

            case State.Merging:
                if (Mathf.Approximately(vehicle.LaneOffset, 0f))
                {
                    vehicle.SpeedLimit = null;
                    merging.Remove(this);
                    state = State.Leaving;
                }
                break;
        }
    }

    private void Approach()
    {
        float remaining = stopDistance - vehicle.Travelled;
        if (remaining <= pullInDistance)
        {
            vehicle.TargetLaneOffset = bayOffset;
        }

        vehicle.SpeedLimit = Mathf.Clamp(vehicle.CruiseSpeed * remaining / brakingDistance, minApproachSpeed, vehicle.CruiseSpeed);

        if (remaining <= 0.01f)
        {
            vehicle.SpeedLimit = 0f;
            stoppedTime = 0f;
            state = State.Stopped;
            Arrived?.Invoke(this);
        }
    }

    /// <summary>True when no other vehicle is beside the bus in the lane it wants to pull back into.</summary>
    private bool IsLaneBesideClear()
    {
        Vector3 centre = vehicle.LanePosition + Vector3.up * 0.5f;
        var halfExtents = new Vector3(vehicle.Width * 0.45f, 0.3f, vehicle.Length * 0.5f - 0.05f);
        int count = Physics.OverlapBoxNonAlloc(centre, halfExtents, overlaps, transform.rotation);

        for (int i = 0; i < count; i++)
        {
            var other = overlaps[i].GetComponentInParent<Vehicle>();
            if (other != null && other != vehicle)
            {
                return false;
            }
        }
        return true;
    }

    private void OnDestroy()
    {
        merging.Remove(this);
    }
}
