using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ConvenienceStoreTests
{
    [UnityTearDown]
    public IEnumerator RestoreTestScene()
    {
        yield return SceneManager.LoadSceneAsync("SmokeTest3D");
    }

    [UnityTest]
    public IEnumerator BothShelvesOpenSevenItemsAndEscapeReturnsToFront()
    {
        yield return SceneManager.LoadSceneAsync("Stage01_2_ConvenienceStore");
        yield return null;
        var view = FirstPersonView.Instance;
        var store = view.CurrentRoom;
        var mouse = InputSystem.AddDevice<Mouse>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float width = Mathf.Min(Screen.width, Screen.height * (1672f / 941f));
                var pointer = new MouseState
                {
                    position = new Vector2(Screen.width * 0.5f + side * width * 0.22f, Screen.height * 0.5f)
                };
                InputSystem.QueueStateEvent(mouse, pointer);
                yield return null;
                InputSystem.QueueStateEvent(mouse, pointer.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, pointer.WithButton(MouseButton.Left, false));
                yield return null;
                yield return null;
                Assert.AreNotSame(store, view.CurrentRoom);
                var display = view.CurrentRoom.GetScreen(0).Find("SafeArea/Shelf");
                Assert.AreEqual(7, display.childCount);
                Assert.IsFalse(view.CanTurnLeft || view.CanTurnRight);
                yield return Press(keyboard, Key.D);
                Assert.AreEqual(0, view.CurrentScreen);
                yield return Press(keyboard, Key.Escape);
                Assert.AreSame(store, view.CurrentRoom);
                Assert.AreEqual(1, view.CurrentScreen);
            }
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
        }
    }

    [UnityTest]
    public IEnumerator StoreStartsFacingForwardAndStopsAtBothEnds(
        [Values("Stage01_2_ConvenienceStore", "Stage01_3_Cafe")] string scene)
    {
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
        var view = FirstPersonView.Instance;
        Assert.IsTrue(view.IsOpen);
        Assert.AreEqual(3, view.CurrentRoom.ScreenCount);
        Assert.AreEqual(1, view.CurrentScreen);
        Assert.IsNull(Object.FindFirstObjectByType<PlayerMovement>());

        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            yield return Press(keyboard, Key.A);
            Assert.AreEqual(0, view.CurrentScreen);
            Assert.IsFalse(view.CanTurnLeft);
            yield return Press(keyboard, Key.A);
            Assert.AreEqual(0, view.CurrentScreen);
            yield return Press(keyboard, Key.D);
            Assert.AreEqual(1, view.CurrentScreen);
            yield return Press(keyboard, Key.D);
            Assert.AreEqual(2, view.CurrentScreen);
            Assert.IsFalse(view.CanTurnRight);
            yield return Press(keyboard, Key.D);
            Assert.AreEqual(2, view.CurrentScreen);
            yield return Press(keyboard, Key.A);
            Assert.AreEqual(1, view.CurrentScreen);
            yield return Press(keyboard, Key.Escape);
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != "Stage01" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual("Stage01", SceneManager.GetActiveScene().name);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
        }
    }

    private static IEnumerator Press(Keyboard keyboard, Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }
}
