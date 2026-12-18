using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CafeMapTests
{
    [UnityTearDown]
    public IEnumerator RestoreTestScene()
    {
        yield return SceneManager.LoadSceneAsync("SmokeTest3D");
    }

    [UnityTest]
    public IEnumerator TableMapFoldsTwiceAndResetsWhenReopened()
    {
        yield return SceneManager.LoadSceneAsync("Stage01");
        var entrance = Object.FindFirstObjectByType<CafeEntrance>();
        var player = Object.FindFirstObjectByType<PlayerInteractor>();
        Assert.IsNull(GameObject.Find("KookminUniversityGate"));
        player.GetComponent<Rigidbody>().position = entrance.transform.position + Vector3.up + Vector3.back;
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.AreSame(entrance, player.FindClosestInteractable());

        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return WaitForScene("Stage01_3_Cafe");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
        }
        yield return null;
        var view = FirstPersonView.Instance;
        var cafe = view.CurrentRoom;
        view.Turn(1);
        yield return null;
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            var center = new Vector2(Screen.width, Screen.height) * 0.5f;
            float cafeHeight = Mathf.Min(Screen.height, Screen.width * 941f / 1672f);
            Vector2 table = center + new Vector2(0.34f, -0.09f) * cafeHeight;
            yield return Drag(mouse, table, Vector2.zero);
            var map = Object.FindFirstObjectByType<CafeMap>();
            Assert.IsNotNull(map);
            Assert.AreEqual(0, map.FoldCount);
            float width = Mathf.Min(Screen.width, Screen.height * 1.2f);
            yield return Drag(mouse, center, Vector2.right * (width * 0.03f));
            Assert.AreEqual(0, map.FoldCount);
            yield return Drag(mouse, center, Vector2.left * (width * 0.32f));
            Assert.AreEqual(1, map.FoldCount);
            Assert.IsFalse(CafeMap.IsCampusNear);
            yield return Drag(mouse, center, Vector2.right * (width * 0.22f));
            Assert.AreEqual(2, map.FoldCount);
            Assert.IsTrue(CafeMap.IsCampusNear);
            yield return Drag(mouse, center, Vector2.left * (width * 0.3f));
            Assert.AreEqual(2, map.FoldCount);
            view.Close();
            yield return null;
            Assert.AreSame(cafe, view.CurrentRoom);
            Assert.AreEqual(2, view.CurrentScreen);
            yield return Drag(mouse, table, Vector2.zero);
            Assert.IsTrue(map.isActiveAndEnabled);
            Assert.AreEqual(0, map.FoldCount);
            view.Close();
            view.Close();
            yield return WaitForScene("Stage01");
            var gate = GameObject.Find("KookminUniversityGate");
            Assert.IsNotNull(gate);
            var bounds = gate.GetComponent<BoxCollider>().bounds;
            var destination = Object.FindAnyObjectByType<StageDestination>();
            Assert.IsNotNull(destination, "The folded gate exposes an active scene transition.");
            var gateTrigger = destination.GetComponent<BoxCollider>();
            Assert.IsTrue(gateTrigger.isTrigger);
            Assert.That(gateTrigger.bounds.center.x, Is.EqualTo(bounds.center.x).Within(.05f));
            Assert.Less(gateTrigger.bounds.min.z, bounds.min.z, "The trigger reaches the approach to the gate.");
            var cafeWall = GameObject.Find("Cafe").transform.Find("Building Collision");
            var storeWall = GameObject.Find("Stationery Store").transform.Find("Building Collision");
            Assert.That(bounds.min.x - cafeWall.GetComponent<BoxCollider>().bounds.max.x, Is.InRange(0f, 1f));
            Assert.Less(bounds.max.x, storeWall.GetComponent<BoxCollider>().bounds.min.x);
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
        }
    }

    private static IEnumerator WaitForScene(string scene)
    {
        float deadline = Time.realtimeSinceStartup + 10f;
        while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
    }

    private static IEnumerator Drag(Mouse mouse, Vector2 start, Vector2 distance)
    {
        var state = new MouseState { position = start };
        InputSystem.QueueStateEvent(mouse, state);
        yield return null;
        InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
        yield return null;
        state.position += distance;
        InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
        yield return null;
        InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, false));
        yield return null;
        yield return null;
    }
}
