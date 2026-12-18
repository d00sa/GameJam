using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class BusRideEffectTests
{
    [UnityTearDown]
    public IEnumerator LeaveAnEmptyScene()
    {
        Scene active = SceneManager.GetActiveScene();
        Scene empty = SceneManager.CreateScene("AfterBusRideTests" + Time.frameCount);
        SceneManager.SetActiveScene(empty);
        if (active.IsValid() && active.isLoaded)
            yield return SceneManager.UnloadSceneAsync(active);
    }

    [UnityTest]
    public IEnumerator RoadScrollsPastAndTheBusGoesAndStopsInTraffic()
    {
        yield return SceneManager.LoadSceneAsync("Stage01_1_Bus");
        var ride = Object.FindFirstObjectByType<BusRideEffect>();
        Assert.IsNotNull(ride, "The bus interior has the ride effect.");
        Transform camera = Camera.main.transform;
        Vector3 cameraStart = camera.position;

        // Scenery stays outside the bus (bus is about 7.3 wide) or under its floor.
        var parts = ride.Scenery.GetComponentsInChildren<SpriteRenderer>();
        Assert.Greater(parts.Length, 20);
        Assert.IsTrue(parts.All(p => p.sortingOrder < 0), "Scenery is drawn under the bus.");
        Assert.IsTrue(parts.All(p => p.transform.position.y < 0f), "Scenery is below the bus floor.");

        Transform dash = ride.Scenery.Cast<Transform>().First(t => t.name == "Moving");
        float dashStart = dash.localPosition.z;
        yield return new WaitForSeconds(0.5f);
        Assert.Greater(ride.Speed, 0.5f, "The bus is driving.");
        Assert.AreNotEqual(dashStart, dash.localPosition.z, "The road moves past the windows.");

        // Stuck in traffic: stops, then pulls away again.
        ride.SetTiming(new Vector2(0.3f, 0.4f), new Vector2(1f, 1.2f));
        float deadline = Time.time + 5f;
        while (!ride.IsStopped && Time.time < deadline)
            yield return null;
        Assert.IsTrue(ride.IsStopped, "The bus stops in the jam.");
        ride.SetTiming(new Vector2(3f, 3f), new Vector2(1f, 1.2f)); // a proper drive after this stop
        float stoppedZ = dash.localPosition.z;
        yield return new WaitForSeconds(0.2f);
        if (ride.IsStopped)
            Assert.AreEqual(stoppedZ, dash.localPosition.z, 0.001f, "Nothing outside moves while stopped.");

        deadline = Time.time + 5f;
        while (ride.Speed < 1f && Time.time < deadline)
            yield return null;
        Assert.Greater(ride.Speed, 1f, "Then it pulls away again.");

        Assert.Less(Vector3.Distance(camera.position, cameraStart), 0.3f, "The camera only rumbles a little.");
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        Assert.IsFalse(player.IsMovementLocked, "The player can still walk around.");
    }
}
