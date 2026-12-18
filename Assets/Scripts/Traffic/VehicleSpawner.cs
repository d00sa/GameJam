using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Keeps one lane of traffic flowing: spawns random vehicles at this transform, driving along its
/// forward direction, each one a random bumper gap behind the previous one.
/// Can also slot a special vehicle (e.g. the player's bus) into the flow.
/// </summary>
public class VehicleSpawner : MonoBehaviour
{
    [Serializable]
    private struct VehicleEntry
    {
        public Vehicle prefab;
        [Min(0f)] public float weight;
    }

    [SerializeField] private VehicleEntry[] vehicles = Array.Empty<VehicleEntry>();
    [SerializeField] private float speed = 8f;
    [SerializeField] private float travelDistance = 60f;
    [Tooltip("Random bumper-to-bumper gap between vehicles (min, max).")]
    [SerializeField] private Vector2 gapRange = new Vector2(0.3f, 0.55f);
    [Tooltip("Fill the lane with vehicles when the scene starts so the road is never empty.")]
    [SerializeField] private bool prewarm = true;

    [Header("Rush")]
    [Tooltip("Gap range used while rush mode is on (e.g. while the player's bus waits at the stop).")]
    [SerializeField] private Vector2 rushGapRange = new Vector2(0.3f, 0.55f);

    private const int MaxSpawnsPerFrame = 4;
    private const float MaxCatchUp = 20f;

    private Vehicle lastSpawned;
    private Vehicle nextPrefab;
    private float nextGap;
    private bool isRush;
    private Vehicle pendingSpecial;
    private Action<Vehicle> pendingCallback;

    public bool IsRush => isRush;
    public Vector2 CurrentGapRange => isRush ? rushGapRange : gapRange;
    public float Speed => speed;

    public void SetRush(bool active)
    {
        if (isRush == active)
        {
            return;
        }

        isRush = active;
        PickNextGap();
    }

    /// <summary>Spawns <paramref name="prefab"/> as the next vehicle in this lane, as soon as there is room.</summary>
    public void Enqueue(Vehicle prefab, Action<Vehicle> onSpawned)
    {
        pendingSpecial = prefab;
        pendingCallback = onSpawned;
    }

    private void Start()
    {
        PickNextGap();
        if (prewarm)
        {
            Prewarm();
        }
    }

    private void Update()
    {
        // Several spawns per frame are allowed so a long frame never leaves a hole in the traffic.
        for (int i = 0; i < MaxSpawnsPerFrame; i++)
        {
            bool special = pendingSpecial != null;
            if (!special && nextPrefab == null)
            {
                nextPrefab = PickPrefab();
            }

            Vehicle prefab = special ? pendingSpecial : nextPrefab;
            if (prefab == null)
            {
                return;
            }

            float slack = FreeSpaceFor(prefab);
            if (slack < 0f)
            {
                return;
            }

            // Place it exactly one gap behind the last vehicle, even if that is a little past the spawn point.
            Vehicle spawned = Spawn(prefab, Mathf.Min(slack, MaxCatchUp));
            if (special)
            {
                Action<Vehicle> callback = pendingCallback;
                pendingSpecial = null;
                pendingCallback = null;
                callback?.Invoke(spawned);
            }
            else
            {
                nextPrefab = null;
            }
        }
    }

    private void Prewarm()
    {
        // Place vehicles from the far end back toward the spawner, each a random gap behind the one in front.
        float frontOfNext = travelDistance;
        while (true)
        {
            Vehicle prefab = PickPrefab();
            if (prefab == null)
            {
                return;
            }

            float centre = frontOfNext - prefab.Length * 0.5f;
            if (centre < prefab.Length * 0.5f)
            {
                return;
            }

            Spawn(prefab, centre);
            frontOfNext = centre - prefab.Length * 0.5f - nextGap;
        }
    }

    private Vehicle Spawn(Vehicle prefab, float offset)
    {
        Vector3 position = transform.position + transform.forward * offset;
        Vehicle vehicle = Instantiate(prefab, position, transform.rotation, transform);
        vehicle.Launch(speed, travelDistance - offset);
        lastSpawned = vehicle;
        PickNextGap();
        return vehicle;
    }

    /// <summary>
    /// How far past the spawn point <paramref name="prefab"/> could be placed while keeping the chosen gap
    /// to the last vehicle. Negative means there is not enough room yet.
    /// </summary>
    private float FreeSpaceFor(Vehicle prefab)
    {
        if (lastSpawned == null)
        {
            return 0f;
        }

        // Distance from the spawn point to the rear bumper of the last vehicle, along the lane.
        float rearOfLast = Vector3.Dot(lastSpawned.LanePosition - transform.position, transform.forward)
                           - lastSpawned.Length * 0.5f;
        return rearOfLast - prefab.Length * 0.5f - nextGap;
    }

    private void PickNextGap()
    {
        Vector2 range = CurrentGapRange;
        nextGap = Random.Range(range.x, range.y);
    }

    private Vehicle PickPrefab()
    {
        float total = 0f;
        foreach (VehicleEntry entry in vehicles)
        {
            if (entry.prefab != null)
            {
                total += entry.weight;
            }
        }

        if (total <= 0f)
        {
            return null;
        }

        float roll = Random.value * total;
        foreach (VehicleEntry entry in vehicles)
        {
            if (entry.prefab == null)
            {
                continue;
            }

            roll -= entry.weight;
            if (roll <= 0f)
            {
                return entry.prefab;
            }
        }

        return null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * travelDistance);
    }
}
