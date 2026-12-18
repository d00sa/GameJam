using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Keeps one lane of traffic flowing: spawns random vehicles at this transform,
/// driving along its forward direction, with a minimum gap between them.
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
    [SerializeField] private Vector2 spawnIntervalRange = new Vector2(1f, 3f);
    [SerializeField] private float minGap = 2f;
    [Tooltip("Fill the lane with vehicles when the scene starts so the road is never empty.")]
    [SerializeField] private bool prewarm = true;

    private Vehicle lastSpawned;
    private float nextSpawnTime;

    private void Start()
    {
        if (prewarm)
        {
            Prewarm();
        }
        ScheduleNext();
    }

    private void Update()
    {
        if (Time.time < nextSpawnTime)
        {
            return;
        }

        Vehicle prefab = PickPrefab();
        if (prefab == null || !HasRoomFor(prefab))
        {
            return;
        }

        lastSpawned = Spawn(prefab, 0f);
        ScheduleNext();
    }

    private void Prewarm()
    {
        // Place vehicles from the far end back toward the spawner, so the last one placed is the nearest.
        float distance = travelDistance;
        while (true)
        {
            Vehicle prefab = PickPrefab();
            if (prefab == null)
            {
                return;
            }

            distance -= prefab.Length + minGap + speed * Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);
            if (distance < prefab.Length * 0.5f)
            {
                return;
            }

            lastSpawned = Spawn(prefab, distance);
            distance -= prefab.Length * 0.5f;
        }
    }

    private Vehicle Spawn(Vehicle prefab, float offset)
    {
        Vector3 position = transform.position + transform.forward * offset;
        Vehicle vehicle = Instantiate(prefab, position, transform.rotation, transform);
        vehicle.Launch(speed, travelDistance - offset);
        return vehicle;
    }

    private bool HasRoomFor(Vehicle prefab)
    {
        if (lastSpawned == null)
        {
            return true;
        }

        float required = (lastSpawned.Length + prefab.Length) * 0.5f + minGap;
        return Vector3.Distance(lastSpawned.transform.position, transform.position) >= required;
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

    private void ScheduleNext()
    {
        nextSpawnTime = Time.time + Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * travelDistance);
    }
}
