using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class TrafficTests
{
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
        var go = new GameObject("TestVehicle");
        go.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // facing +X
        var vehicle = go.AddComponent<Vehicle>();
        vehicle.Launch(10f, 3f);

        yield return new WaitForSeconds(0.15f);
        Assert.Greater(go.transform.position.x, 0.5f, "Vehicle should drive along its forward (+X).");
        Assert.AreEqual(0f, go.transform.position.z, 0.01f);

        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(go == null, "Vehicle should be destroyed after its travel distance.");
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

        var tracked = Object.FindObjectsByType<Vehicle>().First();
        Vector3 before = tracked.transform.position;
        yield return new WaitForSeconds(0.3f);
        Assert.Greater(Vector3.Distance(before, tracked.transform.position), 0.5f, "Vehicles should be moving.");
    }

    [UnityTest]
    public IEnumerator Stage01KeepsSpawningWithoutOverlap()
    {
        yield return SceneManager.LoadSceneAsync("Stage01");

        var spawners = Object.FindObjectsByType<VehicleSpawner>();
        for (int frame = 0; frame < 6; frame++)
        {
            yield return new WaitForSeconds(1f);

            foreach (var spawner in spawners)
            {
                var lane = spawner.GetComponentsInChildren<Vehicle>();
                Assert.Greater(lane.Length, 0, $"{spawner.name} lane should never be empty.");

                var ordered = lane.OrderBy(v => Vector3.Dot(v.transform.position, spawner.transform.forward)).ToArray();
                for (int i = 1; i < ordered.Length; i++)
                {
                    float gap = Vector3.Distance(ordered[i].transform.position, ordered[i - 1].transform.position);
                    float minCenterGap = (ordered[i].Length + ordered[i - 1].Length) * 0.5f;
                    Assert.GreaterOrEqual(gap, minCenterGap, $"Vehicles overlap in {spawner.name}.");
                }
            }
        }
    }
}
