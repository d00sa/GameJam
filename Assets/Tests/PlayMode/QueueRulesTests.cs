using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class QueueRulesTests
{
    private LunchQueue queue;
    private PlayerMovement player;
    private PlayerInteractor interactor;

    [UnitySetUp]
    public IEnumerator LoadHallway()
    {
        yield return SceneManager.LoadSceneAsync("Stage02_Hallway");
        player = Object.FindAnyObjectByType<PlayerMovement>();
        player.GetComponent<PlayerInputHandler>().enabled = false;
        interactor = player.GetComponent<PlayerInteractor>();
        queue = Object.FindAnyObjectByType<LunchQueue>();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator CleanUp()
    {
        ProfessorBattle.Instant = false;
        if (ProfessorBattle.Current != null)
            ProfessorBattle.Current.Close();
        if (DialogueSystem.Existing != null)
            DialogueSystem.Existing.Close();
        Scene active = SceneManager.GetActiveScene();
        Scene empty = SceneManager.CreateScene("AfterQueueRules" + Time.frameCount);
        SceneManager.SetActiveScene(empty);
        if (active.IsValid() && active.isLoaded)
            yield return SceneManager.UnloadSceneAsync(active);
    }

    private static void AssertSameSpot(Vector3 expected, Vector3 actual, string message)
    {
        Assert.AreEqual(expected.x, actual.x, 0.05f, message + " (x)");
        Assert.AreEqual(expected.z, actual.z, 0.05f, message + " (z)");
    }

    [UnityTest]
    public IEnumerator CuttingPastTheFirstStudentInTheSecondQueueStartsFirstPersonCombat()
    {
        yield return SceneManager.LoadSceneAsync("Stage02_SecondQueue");
        queue = Object.FindAnyObjectByType<LunchQueue>();
        player = Object.FindAnyObjectByType<PlayerMovement>();
        player.GetComponent<PlayerInputHandler>().enabled = false;
        interactor = player.GetComponent<PlayerInteractor>();

        queue.GetStudent(0).GetComponent<Npc>().Interact(interactor);
        Assert.IsTrue(DialogueSystem.Instance.IsOpen, "F still opens the queue dialogue.");
        DialogueSystem.Instance.Choose(0);
        Assert.IsTrue(queue.IsPlayerQueued);
        Assert.AreEqual(1, queue.PlayerSlot);

        for (int slot = queue.PlayerSlot; slot < queue.StudentCount - 1; slot++)
        {
            Assert.IsTrue(queue.CutIn());
            float swapDeadline = Time.realtimeSinceStartup + 2f;
            while (queue.IsSwapping && Time.realtimeSinceStartup < swapDeadline)
                yield return null;
            Assert.IsFalse(queue.IsSwapping);
            Assert.IsFalse(queue.IsLoadingNextScene);
        }

        Assert.IsTrue(queue.CutIn());
        Assert.IsTrue(queue.IsAtFront);
        Assert.IsFalse(ProfessorBattle.IsOpen);

        float end = Time.realtimeSinceStartup + 5f;
        while (SceneManager.GetActiveScene().name != "Stage02_1_LunchQueue" && Time.realtimeSinceStartup < end)
            yield return null;

        Assert.AreEqual("Stage02_1_LunchQueue", SceneManager.GetActiveScene().name);
        Assert.IsNotNull(Object.FindAnyObjectByType<LunchCombatPlayer>());
    }

    [UnityTest]
    public IEnumerator TalkingToAStudentOutsideTheLineSaysGetInLineWithThreeChoices()
    {
        Npc npc = queue.GetStudent(5).GetComponent<Npc>();
        npc.Interact(interactor);
        DialogueSystem dialogue = DialogueSystem.Instance;
        Assert.IsTrue(dialogue.IsOpen);
        Assert.AreEqual("줄을 서!", dialogue.CurrentLine);
        Assert.AreEqual(npc.DisplayName, dialogue.CurrentSpeaker);
        Assert.AreSame(npc, dialogue.CurrentFace, "Their portrait is shown.");
        CollectionAssert.AreEqual(new[] { "새치기", "줄 서기", "대화 끝내기" }, dialogue.CurrentChoices.ToArray());

        var ui = Object.FindAnyObjectByType<DialogueUI>();
        if (ui != null)
        {
            yield return null;
            var labels = ui.GetComponentsInChildren<UnityEngine.UI.Button>(false)
                .Select(b => b.GetComponentInChildren<UnityEngine.UI.Text>(true)?.text ?? "")
                .Where(t => t.Contains("새치기") || t.Contains("줄 서기") || t.Contains("대화 끝내기")).ToArray();
            Assert.AreEqual(3, labels.Length, "Three choice buttons on screen.");
        }

        dialogue.Choose(2); // 대화 끝내기
        Assert.IsFalse(dialogue.IsOpen);
        Assert.IsFalse(queue.IsPlayerQueued);
    }

    [UnityTest]
    public IEnumerator JoinGoesToTheBackOfTheLine()
    {
        queue.GetStudent(7).GetComponent<Npc>().Interact(interactor);
        // F picks the highlighted option: move down once to 줄 서기.
        DialogueSystem.Instance.MoveChoiceCursor(1);
        Assert.AreEqual(1, DialogueSystem.Instance.ChoiceCursor);
        DialogueSystem.Instance.Advance();
        yield return new WaitForFixedUpdate();
        Assert.IsTrue(queue.IsPlayerQueued);
        Assert.AreEqual(0, queue.PlayerSlot);
        AssertSameSpot(queue.transform.position, player.transform.position, "At the back.");
    }

    [UnityTest]
    public IEnumerator CutInSqueezesInFrontOfThatStudentAndQStillLeaves()
    {
        Vector3[] start = Enumerable.Range(0, queue.StudentCount).Select(i => queue.GetStudent(i).position).ToArray();
        queue.GetStudent(5).GetComponent<Npc>().Interact(interactor);
        DialogueSystem.Instance.Choose(0); // 새치기
        yield return new WaitForFixedUpdate();

        Assert.IsTrue(queue.IsPlayerQueued);
        Assert.AreEqual(6, queue.PlayerSlot, "Right in front of student 5.");
        Assert.AreEqual(queue.StudentCount - 6, queue.StudentsAhead);
        AssertSameSpot(start[5], player.transform.position, "Took that student's spot.");
        AssertSameSpot(start[4], queue.GetStudent(5).position, "They step back one spot.");
        AssertSameSpot(queue.transform.position, queue.GetStudent(0).position, "The last student moves to the tail.");
        AssertSameSpot(start[6], queue.GetStudent(6).position, "Students ahead stay put.");

        // Talking while in line is normal chat again.
        Npc ahead = queue.GetStudent(6).GetComponent<Npc>();
        ahead.Interact(interactor);
        Assert.AreSame(ahead, DialogueSystem.Instance.CurrentNpc);
        DialogueSystem.Instance.Close();

        Assert.IsTrue(queue.CutIn(), "E keeps cutting from there.");
        float end = Time.time + 2f;
        while (queue.IsSwapping && Time.time < end)
            yield return null;
        Assert.AreEqual(7, queue.PlayerSlot);

        queue.Leave();
        Assert.IsFalse(queue.IsPlayerQueued);
        for (int i = 0; i < start.Length; i++)
            AssertSameSpot(start[i], queue.GetStudent(i).position, $"Student {i} back in place");
    }

    [UnityTest]
    public IEnumerator CuttingInFrontOfTheFirstStudentStartsTheProfessorBattle()
    {
        ProfessorBattle.Instant = true;
        queue.GetStudent(queue.StudentCount - 1).GetComponent<Npc>().Interact(interactor);
        DialogueSystem.Instance.Choose(0);
        yield return null;
        Assert.IsTrue(ProfessorBattle.IsOpen, "The professor steps in.");
        Assert.IsTrue(queue.IsInBattle);
        Assert.AreEqual(queue.StudentCount - 1, queue.PlayerSlot);
    }

    [UnityTest]
    public IEnumerator WalkingPastTheLineIsBlockedAndTheFirstStudentSaysGetInLine()
    {
        Collider gate = queue.Gate;
        Assert.IsNotNull(gate, "There's a wall past the front of the line.");
        Assert.IsTrue(gate.enabled);
        Transform first = queue.GetStudent(queue.StudentCount - 1);
        Vector3 along = (first.position - queue.transform.position).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, along).normalized;

        // Walk beside the line toward the cafeteria end.
        Vector3 startPos = first.position - along * 1.5f + side * 1.6f;
        startPos.y = player.transform.position.y;
        player.GetComponent<Rigidbody>().position = startPos;
        yield return new WaitForFixedUpdate();
        player.SetMoveInput(new Vector2(along.x, along.z));
        float end = Time.time + 2f;
        while (Time.time < end && !(DialogueSystem.Existing != null && DialogueSystem.Existing.IsOpen))
            yield return null;
        player.SetMoveInput(Vector2.zero);

        float passed = Vector3.Dot(player.transform.position - gate.transform.position, along);
        Assert.Less(passed, 0f, "Can't get past the front of the line.");
        Assert.IsTrue(DialogueSystem.Instance.IsOpen, "Bumping the wall gets you stopped.");
        Assert.AreEqual("줄을 서!", DialogueSystem.Instance.CurrentLine);
        Assert.AreSame(first.GetComponent<Npc>(), DialogueSystem.Instance.CurrentFace, "The first student says it.");
        Assert.AreEqual(3, DialogueSystem.Instance.CurrentChoices.Count);
    }
}
