using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class NpcTests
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
    public IEnumerator TalkingShowsLinesInOrderAndLocksMovement()
    {
        DialogueSystem box = new GameObject("DialogueSystem").AddComponent<DialogueSystem>();
        PlayerInteractor player = CreatePlayer(Vector3.zero);
        Npc npc = CreateNpc(new Vector3(1f, 1f, 0f));
        npc.Configure("학생", new[] { "첫 줄", "둘째 줄" });
        int started = 0, ended = 0;
        var shown = new System.Collections.Generic.List<string>();
        box.Started += () => started++;
        box.LineShown += (speaker, line) => shown.Add($"{speaker}:{line}");
        box.Ended += () => ended++;
        yield return new WaitForFixedUpdate();

        Assert.IsTrue(player.TryInteract(), "Player should be able to talk to a nearby NPC.");
        Assert.IsTrue(box.IsOpen);
        Assert.AreEqual("학생", box.CurrentSpeaker);
        Assert.AreEqual("첫 줄", box.CurrentLine);
        Assert.IsTrue(player.GetComponent<PlayerInputHandler>().IsMovementLocked, "Player should not move while talking.");

        player.TryInteract();
        Assert.AreEqual("둘째 줄", box.CurrentLine);

        player.TryInteract();
        Assert.IsFalse(box.IsOpen, "Dialogue should close after the last line.");
        Assert.IsFalse(player.GetComponent<PlayerInputHandler>().IsMovementLocked, "Player should move again after talking.");
        Assert.AreEqual(1, npc.TimesTalked);
        Assert.AreEqual(1, started, "Started should fire once per conversation (for the UI to open).");
        CollectionAssert.AreEqual(new[] { "학생:첫 줄", "학생:둘째 줄" }, shown, "UI should receive each line.");
        Assert.AreEqual(1, ended, "Ended should fire once (for the UI to close).");
    }

    [UnityTest]
    public IEnumerator DialogueSystemIsCreatedWhenSceneHasNone()
    {
        PlayerInteractor player = CreatePlayer(Vector3.zero);
        Npc npc = CreateNpc(new Vector3(1f, 1f, 0f));
        npc.Configure("행인", new[] { "안녕" });
        yield return new WaitForFixedUpdate();

        Assert.IsTrue(player.TryInteract());
        Assert.IsTrue(DialogueSystem.Instance.IsOpen);
        Assert.AreEqual("안녕", DialogueSystem.Instance.CurrentLine);
    }

    [UnityTest]
    public IEnumerator EachTalkPlaysNextConversationThenRepeatsLast()
    {
        DialogueSystem box = new GameObject("DialogueSystem").AddComponent<DialogueSystem>();
        PlayerInteractor player = CreatePlayer(Vector3.zero);
        Npc npc = CreateNpc(new Vector3(1f, 1f, 0f));
        npc.Configure("교수님", new[] { "길게 말함" }, new[] { "짧게" }, new[] { "…" });
        int finishedCalls = 0;
        npc.ConversationFinished.AddListener(_ => finishedCalls++);
        yield return new WaitForFixedUpdate();

        string[] firstLines = new string[4];
        for (int talk = 0; talk < 4; talk++)
        {
            player.TryInteract();
            firstLines[talk] = box.CurrentLine;
            player.TryInteract(); // single-line conversations: second press closes
        }

        CollectionAssert.AreEqual(new[] { "길게 말함", "짧게", "…", "…" }, firstLines);
        Assert.AreEqual(4, finishedCalls);
        Assert.IsFalse(box.IsOpen);
    }

    [UnityTest]
    public IEnumerator Stage01HasTalkableNpc()
    {
        yield return SceneManager.LoadSceneAsync("Stage01");

        Npc npc = Object.FindObjectsByType<Npc>().FirstOrDefault();
        Assert.IsNotNull(npc, "Stage01 should have at least one NPC.");

        npc.Interact(Object.FindAnyObjectByType<PlayerInteractor>());
        Assert.IsTrue(DialogueSystem.Instance.IsOpen, "Talking to an NPC should open a conversation.");
    }

    private static PlayerInteractor CreatePlayer(Vector3 position)
    {
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.transform.position = position + Vector3.up;
        player.AddComponent<Rigidbody>().isKinematic = true;
        player.AddComponent<PlayerMovement>();
        var interactor = player.AddComponent<PlayerInteractor>();
        player.AddComponent<PlayerInputHandler>();
        return interactor;
    }

    private static Npc CreateNpc(Vector3 position)
    {
        var npc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        npc.transform.position = position;
        return npc.AddComponent<Npc>();
    }
}
