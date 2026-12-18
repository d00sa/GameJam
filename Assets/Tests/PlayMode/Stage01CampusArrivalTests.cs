using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class Stage01CampusArrivalTests
{
    [UnityTearDown]
    public IEnumerator ReturnToSmokeScene()
    {
        yield return SceneManager.LoadSceneAsync("SmokeTest3D");
    }

    [UnityTest]
    public IEnumerator ClimbingToTheTopOfTheHillClearsTheStageAndContinues()
    {
        yield return SceneManager.LoadSceneAsync("SmokeTest3D");
        yield return SceneManager.LoadSceneAsync("Stage01_5_KookminUniversity");
        yield return null;

        var hill = Object.FindAnyObjectByType<Stage01CampusHill>();
        var player = Object.FindAnyObjectByType<PlayerMovement>();
        Assert.IsNotNull(hill, "The campus scene has a hill goal.");
        Assert.IsNotNull(player, "The player walks up the hill.");
        Assert.IsFalse(hill.Arrived, "Getting off the bus does not clear the stage by itself.");
        Assert.Less(player.transform.position.z, hill.transform.position.z - 20f, "The player starts at the bottom of the hill.");

        var body = player.GetComponent<Rigidbody>();
        Vector3 top = new Vector3(hill.transform.position.x, player.transform.position.y, hill.transform.position.z);
        if (body != null) body.position = top;
        player.transform.position = top;
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        yield return null;

        Assert.IsTrue(hill.Arrived);
        var heading = GameObject.Find("Game Run HUD/Run Message/Run Message Card/Heading");
        Assert.IsNotNull(heading);
        Assert.AreEqual("스테이지 1 클리어", heading.GetComponent<Text>().text);

        float deadline = Time.realtimeSinceStartup + 8f;
        while (SceneManager.GetActiveScene().name != "Stage02" && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.AreEqual("Stage02", SceneManager.GetActiveScene().name);
    }
}
