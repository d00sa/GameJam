using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class TrafficTests
{
    private const float WestboundLaneZ = -5.1f;

    [TearDown]
    public void TearDown()
    {
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Object.Destroy(go);
        }
    }

    [UnityTest]
    public IEnumerator VehicleDrivesForwardAndDespawns()
    {
        Vehicle vehicle = CreateVehicle(Vector3.zero, 90f); // facing +X
        vehicle.Launch(10f, 3f);
        GameObject go = vehicle.gameObject;

        yield return new WaitForSeconds(0.15f);
        Assert.Greater(go.transform.position.x, 0.5f, "Vehicle should drive along its forward (+X).");
        Assert.AreEqual(0f, go.transform.position.z, 0.01f);

        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(go == null, "Vehicle should be destroyed after its travel distance.");
    }

    [UnityTest]
    public IEnumerator VehicleStopsBehindStoppedVehicleWithoutOverlap()
    {
        Vehicle leader = CreateVehicle(new Vector3(6f, 0f, 0f), 90f);
        leader.Launch(8f, 100f);
        leader.SpeedLimit = 0f;
        Vehicle follower = CreateVehicle(Vector3.zero, 90f);
        follower.Launch(8f, 100f);

        yield return new WaitForSeconds(1.5f);

        float bumperGap = leader.transform.position.x - follower.transform.position.x - (leader.Length + follower.Length) * 0.5f;
        Assert.Greater(bumperGap, 0f, "Follower must not overlap the stopped vehicle.");
        Assert.Less(bumperGap, 0.5f, "Follower should queue right behind the stopped vehicle.");
        Assert.AreEqual(0f, follower.Speed, 0.05f);

        leader.SpeedLimit = null;
        yield return new WaitForSeconds(0.5f);
        Assert.Greater(follower.Speed, 1f, "Follower should drive on once the road is clear.");
    }

    [UnityTest]
    public IEnumerator Stage01HasTrafficFlowingBothWays()
    {
        yield return SceneManager.LoadSceneAsync("Stage01");

        var spawners = Object.FindObjectsByType<VehicleSpawner>();
        Assert.AreEqual(2, spawners.Length, "Stage01 should have one spawner per lane.");

        yield return null;
        foreach (var spawner in spawners)
        {
            Assert.Greater(spawner.GetComponentsInChildren<Vehicle>().Length, 0,
                $"{spawner.name} should start with vehicles on the road.");
        }

        var tracked = spawners[0].GetComponentsInChildren<Vehicle>()
            .OrderBy(v => Vector3.Distance(v.transform.position, spawners[0].transform.position))
            .First();
        Vector3 before = tracked.transform.position;
        yield return new WaitForSeconds(0.3f);
        Assert.Greater(Vector3.Distance(before, tracked.transform.position), 0.5f, "Vehicles should be moving.");
    }

    [UnityTest]
    public IEnumerator Stage01GapsStayInRangeWithoutOverlap()
    {
        yield return SceneManager.LoadSceneAsync("Stage01");
        // The braking bus deliberately opens a gap ahead of itself; check normal flow on its own.
        Object.FindObjectsByType<BusStopSchedule>().Single().gameObject.SetActive(false);
        var spawners = Object.FindObjectsByType<VehicleSpawner>();

        for (int sample = 0; sample < 6; sample++)
        {
            yield return new WaitForSeconds(1f);

            foreach (var spawner in spawners)
            {
                Vector2 range = spawner.CurrentGapRange;
                var lane = spawner.GetComponentsInChildren<Vehicle>()
                    .Where(v => Mathf.Approximately(v.LaneOffset, 0f))
                    .OrderBy(v => Vector3.Dot(v.LanePosition, spawner.transform.forward))
                    .ToArray();
                Assert.Greater(lane.Length, 3, $"{spawner.name} lane should be busy.");

                for (int i = 1; i < lane.Length; i++)
                {
                    float centreGap = Vector3.Dot(lane[i].LanePosition - lane[i - 1].LanePosition, spawner.transform.forward);
                    float bumperGap = centreGap - (lane[i].Length + lane[i - 1].Length) * 0.5f;
                    Assert.GreaterOrEqual(bumperGap, 0.05f, $"Vehicles overlap in {spawner.name}.");
                    Assert.LessOrEqual(bumperGap, range.y + 0.6f, $"{spawner.name} has an unexpectedly wide gap ({bumperGap:F2}).");
                }
            }
        }
    }

    [UnityTest]
    public IEnumerator StoppingBusWaitsAboutFiveSecondsThenLeaves()
    {
        Vehicle busVehicle = CreateVehicle(new Vector3(8f, 0f, 0f), -90f); // facing -X
        busVehicle.Launch(8f, 40f);
        var bus = busVehicle.gameObject.AddComponent<StoppingBus>();

        float arrivedAt = -1f, departedAt = -1f;
        bus.Arrived += _ => arrivedAt = Time.time;
        bus.Departed += _ => departedAt = Time.time;
        bus.Begin(new Vector3(0f, 0f, 2f), 2f); // stop at x=0, 2 units to the right (+Z) of the lane

        yield return WaitUntilOrTimeout(() => arrivedAt >= 0f, 6f);
        Assert.GreaterOrEqual(arrivedAt, 0f, "Bus should reach the stop.");
        Assert.IsTrue(bus.IsStopped);
        Assert.AreEqual(0f, busVehicle.transform.position.x, 0.05f, "Bus should stop level with the stop point.");
        Assert.AreEqual(2f, busVehicle.transform.position.z, 0.05f, "Bus should pull sideways into the bay.");

        yield return WaitUntilOrTimeout(() => departedAt >= 0f, bus.StopDuration + 2f);
        Assert.AreEqual(bus.StopDuration, departedAt - arrivedAt, 0.2f, "Bus should wait about StopDuration seconds.");

        yield return new WaitForSeconds(2f);
        Assert.Less(busVehicle.transform.position.x, -1f, "Bus should drive away after waiting.");
        Assert.AreEqual(0f, busVehicle.transform.position.z, 0.05f, "Bus should pull back into its lane.");
    }

    [UnityTest]
    public IEnumerator Stage01BusDrivesInTrafficLaneThenStopsAtBay()
    {
        yield return SceneManager.LoadSceneAsync("Stage01");
        var schedule = Object.FindObjectsByType<BusStopSchedule>().Single();
        var spawners = Object.FindObjectsByType<VehicleSpawner>();

        yield return WaitUntilOrTimeout(() => schedule.CurrentBus != null, 6f);
        StoppingBus bus = schedule.CurrentBus;
        Assert.IsNotNull(bus, "The player's bus should be sent.");
        Assert.AreEqual(WestboundLaneZ, bus.transform.position.z, 0.1f, "Bus should start in the normal traffic lane.");
        Assert.IsTrue(bus.transform.IsChildOf(spawners.Single(s => s.name.Contains("West")).transform),
            "Bus should be part of the westbound traffic.");

        yield return WaitUntilOrTimeout(() => bus != null && bus.IsStopped, 20f);
        Assert.IsTrue(bus.IsStopped, "The player's bus should stop at the bus stop.");
        Assert.AreEqual(schedule.transform.position.x, bus.transform.position.x, 0.1f);
        Assert.AreEqual(schedule.transform.position.z, bus.transform.position.z, 0.1f, "Bus should be inside the bus bay.");
        Assert.IsTrue(spawners.All(s => s.IsRush), "Traffic should rush while the bus waits.");

        // While the bus waits in the bay, the cars that were queued behind it drive past it.
        Transform westbound = spawners.Single(s => s.name.Contains("West")).transform;
        Bounds busBounds = bus.GetComponent<Collider>().bounds;
        float busFrontX = busBounds.min.x; // westbound drives toward -X
        var behindBus = new System.Collections.Generic.HashSet<Vehicle>(
            westbound.GetComponentsInChildren<Vehicle>().Where(v => v.transform.position.x > busBounds.max.x));
        Assert.IsNotEmpty(behindBus, "Expected traffic queued behind the bus.");
        bool someonePassed = false;
        float waitEnd = Time.time + bus.StopDuration - 0.2f;
        while (Time.time < waitEnd && bus.IsStopped)
        {
            foreach (Vehicle car in westbound.GetComponentsInChildren<Vehicle>())
            {
                if (car.gameObject == bus.gameObject)
                {
                    continue;
                }

                Bounds carBounds = car.GetComponent<Collider>().bounds;
                Assert.IsFalse(carBounds.Intersects(busBounds), $"{car.name} drove through the parked bus.");
                if (behindBus.Contains(car) && carBounds.max.x < busFrontX)
                {
                    someonePassed = true;
                }
            }
            yield return null;
        }
        // Cars squeeze past; wider buses move over a little and pass too.
        Assert.IsTrue(someonePassed, "Traffic behind the parked bus should drive past it.");

        yield return new WaitForSeconds(0.7f);
        Assert.IsTrue(spawners.All(s => !s.IsRush), "Traffic should calm down after the bus leaves.");

        yield return WaitUntilOrTimeout(() => bus == null || Mathf.Abs(bus.transform.position.z - WestboundLaneZ) < 0.05f, 10f);
        Assert.IsTrue(bus == null || Mathf.Abs(bus.transform.position.z - WestboundLaneZ) < 0.05f,
            "Bus should pull back out into the lane (cars behind yield).");
    }

    [UnityTest]
    public IEnumerator PlayerCanWalkIntoTheShelterWhileTheBusIsAtTheStop()
    {
        yield return SceneManager.LoadSceneAsync("Stage01");
        var schedule = Object.FindObjectsByType<BusStopSchedule>().Single();
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        player.GetComponent<PlayerInputHandler>().enabled = false;

        yield return WaitUntilOrTimeout(() => schedule.CurrentBus != null && schedule.CurrentBus.IsStopped, 25f);
        StoppingBus bus = schedule.CurrentBus;
        Assert.IsTrue(bus != null && bus.IsStopped, "The bus is at the stop.");

        Bounds busBounds = bus.GetComponent<Collider>().bounds;
        const float ShelterFrontZ = -0.48f; // front of the shelter posts
        Assert.GreaterOrEqual(ShelterFrontZ - busBounds.max.z, 1.1f, "Room for the player between the bus and the shelter.");

        // From the sidewalk left of the bus, walk along the curb to the front of the shelter, then into it.
        float stopX = schedule.transform.position.x;
        var body = player.GetComponent<Rigidbody>();
        body.position = new Vector3(busBounds.max.x + 1.5f, body.position.y, -1.05f);
        player.SetMoveInput(Vector2.left);
        yield return WaitUntilOrTimeout(() => player.transform.position.x < stopX, 4f);
        Assert.Less(player.transform.position.x, stopX, "Walked past the bus along the curb.");
        player.SetMoveInput(Vector2.up);
        yield return new WaitForSeconds(0.25f);
        player.SetMoveInput(Vector2.zero);
        Assert.Greater(player.transform.position.z, -0.3f, "Stepped into the shelter.");
    }

#if UNITY_EDITOR
    [UnityTest]
    public IEnumerator AnotherBusMovesOverAndPassesTheParkedBus()
    {
        const float BayOffset = 2.15f; // same as Stage01: stop at z=-2.95, lane at z=-5.1
        var parkedPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Traffic/PlayerBus.prefab");
        var busPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Traffic/Bus.prefab");

        var parkedGo = Object.Instantiate(parkedPrefab, new Vector3(12f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f));
        var parked = parkedGo.GetComponent<StoppingBus>();
        parked.Vehicle.Launch(8f, 80f);
        parked.Begin(new Vector3(0f, 0f, BayOffset), BayOffset);

        var otherGo = Object.Instantiate(busPrefab, new Vector3(26f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f));
        var other = otherGo.GetComponent<Vehicle>();
        other.Launch(8f, 120f);

        yield return WaitUntilOrTimeout(() => parked.IsStopped, 8f);
        Assert.IsTrue(parked.IsStopped);

        Bounds parkedBounds = parkedGo.GetComponent<Collider>().bounds;
        float maxSideways = 0f;
        bool passed = false;
        float end = Time.time + parked.StopDuration - 0.2f;
        while (Time.time < end && parked.IsStopped && !passed)
        {
            Bounds b = otherGo.GetComponent<Collider>().bounds;
            Assert.IsFalse(b.Intersects(parkedBounds), "The other bus must not drive through the parked one.");
            maxSideways = Mathf.Max(maxSideways, Mathf.Abs(otherGo.transform.position.z));
            passed = b.max.x < parkedBounds.min.x;
            yield return null;
        }
        Assert.IsTrue(passed, "The other bus gets past the parked bus while it waits.");
        Assert.Greater(maxSideways, 0.05f, "It moved over to fit.");
        Assert.LessOrEqual(maxSideways, 0.6f, "Only a little, not into the oncoming lane.");
        Assert.Less(otherGo.transform.position.z, 0f, "Moved away from the bay side.");

        yield return WaitUntilOrTimeout(() => otherGo == null || Mathf.Abs(otherGo.transform.position.z) < 0.01f, 3f);
        Assert.IsTrue(otherGo == null || Mathf.Abs(otherGo.transform.position.z) < 0.01f, "Back to the lane centre after passing.");
    }

    [UnityTest]
    public IEnumerator OncomingTrafficDoesNotMakeVehiclesBrake()
    {
        Vehicle west = CreateVehicle(new Vector3(6f, 0f, 0f), -90f);
        west.Launch(8f, 100f);
        // Oncoming car overlapping our scan a little (lanes are close together).
        Vehicle east = CreateVehicle(new Vector3(-4f, 0f, -1.8f), 90f);
        east.Launch(8f, 100f);

        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(8f, west.Speed, 0.1f, "Keeps cruising past oncoming traffic.");
        Assert.AreEqual(8f, east.Speed, 0.1f);
    }
#endif

    private static Vehicle CreateVehicle(Vector3 position, float yaw)
    {
        var go = new GameObject("TestVehicle");
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        var collider = go.AddComponent<BoxCollider>();
        collider.size = new Vector3(2f, 1.5f, 4f);
        collider.center = new Vector3(0f, 0.75f, 0f);
        return go.AddComponent<Vehicle>();
    }

    private static IEnumerator WaitUntilOrTimeout(System.Func<bool> condition, float timeout)
    {
        float end = Time.time + timeout;
        while (!condition() && Time.time < end)
        {
            yield return null;
        }
    }
}
