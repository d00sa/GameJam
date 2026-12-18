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
    public IEnumerator EnteringCampusShowsTheClearScreenAndContinuesWithoutInput()
    {
        yield return SceneManager.LoadSceneAsync("SmokeTest3D");
        yield return SceneManager.LoadSceneAsync("Stage01_5_KookminUniversity");
        yield return null;

        var heading = GameObject.Find("Game Run HUD/Run Message/Run Message Card/Heading");
        Assert.IsNotNull(heading, "Campus arrival shows a clear screen even when opened directly.");
        Assert.AreEqual("스테이지 1 클리어", heading.GetComponent<Text>().text);

        float deadline = Time.realtimeSinceStartup + 8f;
        while (SceneManager.GetActiveScene().name != "Stage02" && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.AreEqual("Stage02", SceneManager.GetActiveScene().name);
    }
}
