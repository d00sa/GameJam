using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MeteorLandingTests
{
    private static void SetStatic(System.Type type, string property, bool value)
    {
        type.GetProperty(property, BindingFlags.Public | BindingFlags.Static)
            .SetValue(null, value);
    }

    [UnityTearDown]
    public IEnumerator Reset()
    {
        SetStatic(typeof(CafeMap), nameof(CafeMap.IsCampusNear), false);
        SetStatic(typeof(FoldedCampus), nameof(FoldedCampus.HasLanded), false);
        Scene active = SceneManager.GetActiveScene();
        Scene empty = SceneManager.CreateScene("AfterMeteor" + Time.frameCount);
        SceneManager.SetActiveScene(empty);
        if (active.IsValid() && active.isLoaded)
            yield return SceneManager.UnloadSceneAsync(active);
    }

    [UnityTest]
    public IEnumerator CampusCrashesDownOnceAfterFoldingTheMap()
    {
        SetStatic(typeof(FoldedCampus), nameof(FoldedCampus.HasLanded), false);
        SetStatic(typeof(CafeMap), nameof(CafeMap.IsCampusNear), true);
        yield return SceneManager.LoadSceneAsync("Stage01");

        var gate = GameObject.Find("KookminUniversityGate");
        Assert.IsNotNull(gate);
        var meteor = gate.GetComponent<MeteorLanding>();
        Assert.IsNotNull(meteor, "It falls from the sky.");
        Bounds landingSpot = gate.GetComponent<BoxCollider>().bounds;
        var input = Object.FindAnyObjectByType<PlayerInputHandler>();

        float end = Time.time + 3f;
        while (!meteor.IsFalling && Time.time < end)
            yield return null;
        yield return null;
        Assert.IsTrue(meteor.IsFalling);
        Transform art = gate.transform.Find("Meteor Art");
        Assert.IsNotNull(art);
        Assert.Greater(art.localScale.x, 1.2f, "Big while still high up.");
        Assert.Greater(art.position.z, gate.transform.position.z + 2f, "Coming in from the top of the screen.");
        Assert.IsTrue(input.IsMovementLocked, "Player watches it land.");
        Assert.AreEqual(landingSpot.center, gate.GetComponent<BoxCollider>().bounds.center, "The collider stays where it lands.");

        end = Time.time + 3f;
        while (!meteor.HasLanded && Time.time < end)
            yield return null;
        Assert.IsTrue(meteor.HasLanded);
        Assert.AreEqual(Vector3.zero, art.localPosition, "Slammed into place.");
        Assert.IsNotNull(gate.transform.Find("Scorch Mark"), "Leaves a scorch mark.");
        Assert.IsNotNull(GameObject.Find("Shockwave"));

        end = Time.time + 3f;
        while (!meteor.IsDone && Time.time < end)
            yield return null;
        Assert.IsTrue(meteor.IsDone);
        Assert.AreEqual(Vector3.one, art.localScale);
        Assert.IsFalse(input.IsMovementLocked, "Free to walk again.");

        // Coming back later: it's just there.
        yield return SceneManager.LoadSceneAsync("Stage01");
        gate = GameObject.Find("KookminUniversityGate");
        Assert.IsTrue(gate.activeInHierarchy);
        Assert.IsNull(gate.GetComponent<MeteorLanding>(), "Only crashes down the first time.");
    }
}
