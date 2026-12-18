using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class Stage02Tests
{
    [UnityTearDown]
    public IEnumerator RestoreTestScene()
    {
        yield return SceneManager.LoadSceneAsync("SmokeTest3D");
    }

    [UnityTest]
    public IEnumerator ClassroomDoorLeadsToQueueAndThought()
    {
        yield return SceneManager.LoadSceneAsync("Stage02");
        var player = TakeControl();
        Assert.IsNotNull(GameObject.Find("Objective"));
        player.SetMoveInput(Vector2.up);
        yield return new WaitForSeconds(0.7f);
        Assert.Less(player.transform.position.z, -4f, "The rear desk must block movement.");

        player.SetMoveInput(Vector2.down);
        float deadline = Time.realtimeSinceStartup + 10f;
        while (SceneManager.GetActiveScene().name != "Stage02_Hallway" && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.AreEqual("Stage02_Hallway", SceneManager.GetActiveScene().name);
        player = TakeControl();
        var queue = Object.FindFirstObjectByType<LunchQueue>();
        Assert.GreaterOrEqual(queue.transform.Find("Students").GetComponentsInChildren<SpriteRenderer>().Length, 12);
        var thought = player.transform.Find("Visual/Thought").gameObject;
        Assert.IsFalse(thought.activeInHierarchy);

        Vector3 offset = queue.transform.position - player.transform.position;
        player.SetMoveInput(new Vector2(offset.x, offset.z));
        deadline = Time.realtimeSinceStartup + 4f;
        while (!thought.activeInHierarchy && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.IsTrue(player.IsMovementLocked);
        player.SetMoveInput(Vector2.left);
        yield return new WaitForSeconds(0.4f);
        Assert.IsFalse(player.HasMoveInput);
        Assert.AreEqual(queue.transform.position.x, player.transform.position.x, 0.01f);
        Assert.AreEqual(queue.transform.position.z, player.transform.position.z, 0.01f);
        Assert.IsTrue(player.GetComponent<PlayerInteractor>().enabled);
        Assert.IsTrue(thought.activeInHierarchy);
    }

    [UnityTest]
    public IEnumerator FShowsStudentPortraitAndClosesWithoutLeavingQueue()
    {
        yield return SceneManager.LoadSceneAsync("Stage02_Hallway");
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        var queue = Object.FindFirstObjectByType<LunchQueue>();
        var ui = Object.FindFirstObjectByType<DialogueUI>();
        var portrait = ui.transform.Find("Portrait").gameObject;
        var panel = ui.transform.Find("DialogueBox").gameObject;
        Assert.IsFalse(panel.activeInHierarchy);
        player.GetComponent<Rigidbody>().position = queue.transform.position + Vector3.up;
        yield return new WaitForSeconds(0.2f);

        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            var dialogue = DialogueSystem.Instance;
            Assert.AreSame(queue.transform.Find("Students").GetChild(0).GetComponent<Npc>(), dialogue.CurrentNpc);
            Assert.IsNotEmpty(dialogue.CurrentLine);
            Assert.IsTrue(portrait.activeInHierarchy);
            Assert.IsTrue(panel.activeInHierarchy);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            yield return null;
            Assert.IsFalse(dialogue.IsOpen);
            Assert.IsFalse(portrait.activeInHierarchy);
            Assert.IsFalse(panel.activeInHierarchy);
            Assert.IsTrue(player.IsMovementLocked);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
        }
    }

    [UnityTest]
    public IEnumerator QLeavesQueueAndAllowsRejoining()
    {
        yield return SceneManager.LoadSceneAsync("Stage02_Hallway");
        var player = TakeControl();
        var queue = Object.FindFirstObjectByType<LunchQueue>();
        var hint = player.transform.Find("Visual/Thought/LeaveHint").gameObject;
        Assert.IsFalse(hint.activeInHierarchy);
        player.GetComponent<Rigidbody>().position = queue.transform.position + Vector3.up;
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(hint.activeInHierarchy);

        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Assert.IsFalse(player.IsMovementLocked);
            Assert.IsFalse(hint.activeInHierarchy);
            Assert.Less(player.transform.position.x, queue.transform.position.x - 1f);

            player.SetMoveInput(Vector2.right);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(player.IsMovementLocked);
            Assert.IsTrue(hint.activeInHierarchy);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
        }
    }

    [UnityTest]
    public IEnumerator HallwayDoorReturnsToClassroomBeforeJoining()
    {
        yield return SceneManager.LoadSceneAsync("Stage02_Hallway");
        TakeControl().SetMoveInput(Vector2.up);
        float deadline = Time.realtimeSinceStartup + 10f;
        while (SceneManager.GetActiveScene().name != "Stage02" && Time.realtimeSinceStartup < deadline)
            yield return null;

        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual("Stage02", SceneManager.GetActiveScene().name);
        Assert.IsFalse(Object.FindFirstObjectByType<PlayerMovement>().IsMovementLocked);
    }

    private static PlayerMovement TakeControl()
    {
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        player.GetComponent<PlayerInputHandler>().enabled = false;
        return player;
    }
}
