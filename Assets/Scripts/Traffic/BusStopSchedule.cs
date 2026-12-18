using UnityEngine;

/// <summary>
/// Sends the player's bus to this stop. Place it at the stop point inside the bus bay.
/// The bus is slotted into <see cref="laneSpawner"/>'s traffic, drives in that lane, and pulls into the bay here.
/// While the bus waits at the stop, the given traffic lanes switch to rush mode.
/// </summary>
public class BusStopSchedule : MonoBehaviour
{
    [SerializeField] private StoppingBus busPrefab;
    [Tooltip("The lane the bus drives in before pulling into the bay.")]
    [SerializeField] private VehicleSpawner laneSpawner;
    [SerializeField] private float firstArrivalDelay = 2f;
    [Tooltip("Seconds between buses. 0 or less: only one bus.")]
    [SerializeField] private float repeatInterval = 30f;
    [SerializeField] private VehicleSpawner[] rushTraffic = System.Array.Empty<VehicleSpawner>();

    private StoppingBus currentBus;
    private bool requested;
    private float nextBusTime;

    public StoppingBus CurrentBus => currentBus;

    private void Start()
    {
        nextBusTime = Time.time + firstArrivalDelay;
    }

    private void Update()
    {
        if (requested || currentBus != null || busPrefab == null || laneSpawner == null || Time.time < nextBusTime)
        {
            return;
        }

        requested = true;
        laneSpawner.Enqueue(busPrefab.Vehicle != null ? busPrefab.Vehicle : busPrefab.GetComponent<Vehicle>(), OnBusSpawned);
        nextBusTime = repeatInterval > 0f ? Time.time + repeatInterval : float.PositiveInfinity;
    }

    private void OnBusSpawned(Vehicle spawned)
    {
        requested = false;
        currentBus = spawned.GetComponent<StoppingBus>();

        Vector3 lanePoint = spawned.LanePosition;
        Vector3 right = spawned.transform.right;
        float sideways = Vector3.Dot(transform.position - lanePoint, right);

        currentBus.Arrived += _ => SetRush(true);
        currentBus.Departed += _ => SetRush(false);
        currentBus.Begin(transform.position, sideways);
    }

    private void SetRush(bool active)
    {
        foreach (VehicleSpawner spawner in rushTraffic)
        {
            if (spawner != null)
            {
                spawner.SetRush(active);
            }
        }
    }

    private void OnDisable()
    {
        SetRush(false);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(1f, 2f, 1f));
    }
}
