using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class LunchQueueCutInTests
{
    [UnityTearDown]
    public IEnumerator UnloadHallway()
    {
        ProfessorBattle.Instant = false;
        if (ProfessorBattle.Current != null)
            ProfessorBattle.Current.Close();

        // Leave an empty scene behind so later tests don't run inside the hallway.
        Scene hallway = SceneManager.GetSceneByName("Stage02_Hallway");
        if (!hallway.IsValid() || !hallway.isLoaded)
            yield break;

        Scene empty = SceneManager.CreateScene("AfterLunchQueueTests");
        SceneManager.SetActiveScene(empty);
        yield return SceneManager.UnloadSceneAsync(hallway);
    }

    [UnityTest]
    public IEnumerator CutInSwapsWithTheStudentInFrontAllTheWayToTheFrontThenQLeaves()
    {
        yield return SceneManager.LoadSceneAsync("Stage02_Hallway");
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        player.GetComponent<PlayerInputHandler>().enabled = false; // drive it from the test only
        var queue = Object.FindFirstObjectByType<LunchQueue>();
        Transform students = queue.transform.Find("Students");
        Transform[] line = Enumerable.Range(0, students.childCount)
            .Select(students.GetChild).Where(s => s.gameObject.activeSelf).ToArray();
        Vector3[] startPositions = line.Select(s => s.position).ToArray();
        var cutHint = player.transform.Find("Visual/Thought/CutInHint")?.gameObject;

        player.GetComponent<Rigidbody>().position = queue.transform.position + Vector3.up;
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(queue.IsPlayerQueued, "Walking into the line queues the player.");
        Assert.AreEqual(line.Length, queue.StudentsAhead);
        Assert.IsNotNull(cutHint, "The thought bubble shows a cut-in hint.");
        Assert.IsTrue(cutHint.activeInHierarchy);

        // First cut: swap places with the student right in front.
        Vector3 playerBefore = player.transform.position;
        Assert.IsTrue(queue.CutIn());
        yield return WaitForSwap(queue);
        AssertSameSpot(startPositions[0], player.transform.position, "Player takes the front student's spot.");
        AssertSameSpot(playerBefore, line[0].position, "That student goes to the player's old spot.");
        Assert.AreEqual(1, queue.PlayerSlot);
        Assert.IsTrue(player.IsMovementLocked, "Still standing in line.");

        // Keep cutting until only the very first student is left in front.
        for (int i = 1; i < line.Length - 1; i++)
        {
            Assert.IsTrue(queue.CutIn(), $"Cut #{i + 1}");
            yield return WaitForSwap(queue);
            AssertSameSpot(startPositions[i], player.transform.position, $"After cut #{i + 1}");
        }
        Assert.AreEqual(1, queue.StudentsAhead, "Right behind the first student.");
        // Everyone passed moved back exactly one spot.
        for (int i = 1; i < line.Length - 1; i++)
            AssertSameSpot(startPositions[i - 1], line[i].position, $"Student {i} moved back one spot");

        // Trying to pass the first student starts the professor battle; losing it gets you
        // told off and sent to the back.
        int caught = 0;
        queue.OnCaughtCutting.AddListener(() => caught++);
        ProfessorBattle.Instant = true;
        Assert.IsTrue(queue.CutIn());
        Assert.IsTrue(ProfessorBattle.IsOpen, "Battle starts.");
        Assert.IsTrue(queue.IsInBattle);
        Assert.IsFalse(queue.CutIn(), "No cutting during the battle.");
        ProfessorBattle battle = ProfessorBattle.Current;
        battle.SetStats(1, 999);
        yield return WaitForPhase(battle, ProfessorBattle.Phase.Commands);
        battle.Choose(ProfessorBattle.Command.Fight);
        yield return WaitForPhase(battle, ProfessorBattle.Phase.Skills);
        battle.ChooseSkill(0); // a glare does no damage; the professor hits back and wins
        float end = Time.time + 5f;
        while (ProfessorBattle.IsOpen && Time.time < end)
            yield return null;
        Assert.IsFalse(ProfessorBattle.IsOpen, "Battle over.");
        Assert.AreEqual(ProfessorBattle.Result.Lost, battle.Outcome);
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(1, caught);
        Assert.IsTrue(DialogueSystem.Instance.IsOpen);
        Assert.AreEqual("새치기 하지 마세요!", DialogueSystem.Instance.CurrentLine);
        Assert.AreEqual(line[line.Length - 1].GetComponent<Npc>()?.DisplayName ?? "학생", DialogueSystem.Instance.CurrentSpeaker,
            "The first student is the one who says it.");
        Assert.AreSame(line[line.Length - 1].GetComponent<Npc>(), DialogueSystem.Instance.CurrentFace, "Their portrait is shown.");
        Assert.IsNull(DialogueSystem.Instance.CurrentNpc, "F won't start that student's normal talk.");
        var dialogueUi = Object.FindFirstObjectByType<DialogueUI>();
        if (dialogueUi != null)
        {
            var portrait = dialogueUi.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                .FirstOrDefault(i => i.gameObject.name.ToLower().Contains("portrait") && i.sprite != null);
            Assert.IsNotNull(portrait, "The dialogue window shows a portrait sprite.");
            Assert.IsTrue(portrait.gameObject.activeInHierarchy, "Portrait visible.");
        }
        Assert.AreEqual(0, queue.PlayerSlot, "Back at the end of the line.");
        Assert.IsTrue(queue.IsPlayerQueued, "Still in the line, just at the back.");
        AssertSameSpot(playerBefore, player.transform.position, "Standing at the back again.");
        for (int i = 0; i < line.Length; i++)
            AssertSameSpot(startPositions[i], line[i].position, $"Student {i} is back in place");
        Assert.IsTrue(cutHint.activeInHierarchy, "Can try again.");

        // F closes the warning.
        Assert.IsTrue(DialogueSystem.TryAdvance(player.GetComponent<PlayerInteractor>()));
        Assert.IsFalse(DialogueSystem.Instance.IsOpen);

        // Cutting works again from the back.
        Assert.IsTrue(queue.CutIn());
        yield return WaitForSwap(queue);
        Assert.AreEqual(1, queue.PlayerSlot);

        // Q still works: leave, and the line goes back to how it was.
        queue.Leave();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.IsFalse(queue.IsPlayerQueued);
        Assert.IsFalse(player.IsMovementLocked, "Free to walk after leaving.");
        Assert.Less(player.transform.position.x, queue.transform.position.x - 1f, "Leaves at the back of the line.");
        for (int i = 0; i < line.Length; i++)
            AssertSameSpot(startPositions[i], line[i].position, $"Student {i} is back in place");
    }

    [UnityTest]
    public IEnumerator LeavingHalfwayAlsoWorks()
    {
        yield return SceneManager.LoadSceneAsync("Stage02_Hallway");
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        player.GetComponent<PlayerInputHandler>().enabled = false;
        var queue = Object.FindFirstObjectByType<LunchQueue>();
        player.GetComponent<Rigidbody>().position = queue.transform.position + Vector3.up;
        yield return new WaitForSeconds(0.2f);

        queue.CutIn();
        queue.CutIn(); // ignored: the first swap is still moving
        yield return WaitForSwap(queue);
        queue.CutIn();
        yield return WaitForSwap(queue);
        Assert.AreEqual(2, queue.PlayerSlot);

        queue.Leave();
        yield return new WaitForFixedUpdate();
        Assert.IsFalse(player.IsMovementLocked);
        Assert.AreEqual(0, queue.PlayerSlot);
    }

    private static IEnumerator WaitForPhase(ProfessorBattle battle, ProfessorBattle.Phase phase)
    {
        // Let the battle react to the last choice first.
        for (int i = 0; i < 3; i++)
            yield return null;
        float end = Time.time + 5f;
        while (battle != null && battle.CurrentPhase != phase && Time.time < end)
            yield return null;
        Assert.AreEqual(phase, battle.CurrentPhase);
    }

    private static IEnumerator WaitForSwap(LunchQueue queue)
    {
        float end = Time.time + 2f;
        while (queue.IsSwapping && Time.time < end)
            yield return null;
        yield return new WaitForFixedUpdate();
    }

    private static void AssertSameSpot(Vector3 expected, Vector3 actual, string message)
    {
        Assert.AreEqual(expected.x, actual.x, 0.05f, message);
        Assert.AreEqual(expected.z, actual.z, 0.05f, message);
    }
}
