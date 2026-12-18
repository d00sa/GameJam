using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class RuntimeSmokeTests
{
    [UnityTest]
    public IEnumerator GameObjectCanBeCreated()
    {
        var obj = new GameObject("TestObject");

        yield return null;

        Assert.IsNotNull(obj);

        Object.Destroy(obj);

        yield return null;

        Assert.IsTrue(obj == null);
    }

    [UnityTest]
    public IEnumerator SmokeTest2DCanBeLoaded()
    {
        yield return SceneManager.LoadSceneAsync(
            "SmokeTest2D"
        );

        Assert.AreEqual(
            "SmokeTest2D",
            SceneManager.GetActiveScene().name
        );
    }

    [UnityTest]
    public IEnumerator SmokeTest3DCanBeLoaded()
    {
        yield return SceneManager.LoadSceneAsync(
            "SmokeTest3D"
        );

        Assert.AreEqual(
            "SmokeTest3D",
            SceneManager.GetActiveScene().name
        );
    }
}