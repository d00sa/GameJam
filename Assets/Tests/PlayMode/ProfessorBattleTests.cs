using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ProfessorBattleTests
{
    private LunchQueue queue;
    private PlayerMovement player;

    [UnitySetUp]
    public IEnumerator StandBehindTheFirstStudent()
    {
        Inventory.Instance.Clear();
        ProfessorBattle.Instant = true;
        yield return SceneManager.LoadSceneAsync("Stage02_Hallway");
        player = Object.FindFirstObjectByType<PlayerMovement>();
        player.GetComponent<PlayerInputHandler>().enabled = false;
        queue = Object.FindFirstObjectByType<LunchQueue>();
        player.GetComponent<Rigidbody>().position = queue.transform.position + Vector3.up;
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(queue.IsPlayerQueued);
        while (queue.StudentsAhead > 1)
        {
            Assert.IsTrue(queue.CutIn());
            float end = Time.time + 2f;
            while (queue.IsSwapping && Time.time < end)
                yield return null;
        }
    }

    [UnityTearDown]
    public IEnumerator CleanUp()
    {
        ProfessorBattle.Instant = false;
        if (ProfessorBattle.Current != null)
            ProfessorBattle.Current.Close();
        Inventory.Instance.Clear();
        Scene active = SceneManager.GetActiveScene();
        Scene empty = SceneManager.CreateScene("AfterBattleTests" + Time.frameCount);
        SceneManager.SetActiveScene(empty);
        if (active.IsValid() && active.isLoaded)
            yield return SceneManager.UnloadSceneAsync(active);
    }

    private ProfessorBattle StartBattle(int playerHp, int professorHp)
    {
        Assert.IsTrue(queue.CutIn());
        Assert.IsTrue(ProfessorBattle.IsOpen);
        ProfessorBattle battle = ProfessorBattle.Current;
        battle.SetStats(playerHp, professorHp);
        return battle;
    }

    private static IEnumerator WaitFor(ProfessorBattle battle, ProfessorBattle.Phase phase)
    {
        // Let the battle react to the last choice first.
        for (int i = 0; i < 3; i++)
            yield return null;
        float end = Time.time + 5f;
        while (battle != null && battle.CurrentPhase != phase && Time.time < end)
            yield return null;
        Assert.AreEqual(phase, battle.CurrentPhase);
    }

    private static IEnumerator WaitUntilClosed()
    {
        float end = Time.time + 5f;
        while (ProfessorBattle.IsOpen && Time.time < end)
            yield return null;
        Assert.IsFalse(ProfessorBattle.IsOpen);
        yield return new WaitForFixedUpdate();
    }

    [UnityTest]
    public IEnumerator MenuIsFightExcuseBagRunAndTheScreenIsBuilt()
    {
        CollectionAssert.AreEqual(new[] { "싸우기", "변명하기", "가방", "도망치기" }, ProfessorBattle.CommandLabels);
        ProfessorBattle battle = StartBattle(30, 70);
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        Assert.IsTrue(battle.Log.Any(l => l.Contains("김교수")), "The professor is announced.");

        var images = battle.GetComponentsInChildren<UnityEngine.UI.Image>(true);
        Assert.IsTrue(images.Any(i => i.sprite != null && i.sprite.name == "BattleBackground"));
        Assert.IsTrue(images.Any(i => i.sprite != null && i.sprite.name == "BattleProfessor"));
        Assert.IsTrue(images.Any(i => i.sprite != null && i.sprite.name == "BattlePlayer"));
        Assert.AreEqual(FilterMode.Point, images.First(i => i.sprite != null && i.sprite.name == "BattleProfessor").sprite.texture.filterMode,
            "Pixel art stays crisp.");
        Assert.IsTrue(player.IsMovementLocked, "Player can't walk off mid-battle.");

        // The skills sub-menu opens from 싸우기 and goes back.
        battle.Choose(ProfessorBattle.Command.Fight);
        yield return WaitFor(battle, ProfessorBattle.Phase.Skills);
        battle.Back();
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
    }

    [UnityTest]
    public IEnumerator RunningAwaySendsYouToTheBackQuietly()
    {
        ProfessorBattle battle = StartBattle(30, 70);
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        battle.Choose(ProfessorBattle.Command.Run);
        yield return WaitUntilClosed();
        Assert.AreEqual(ProfessorBattle.Result.Ran, battle.Outcome);
        Assert.AreEqual(0, queue.PlayerSlot, "Back at the end of the line.");
        Assert.IsTrue(queue.IsPlayerQueued);
        Assert.IsFalse(queue.IsInBattle);
        Assert.IsFalse(DialogueSystem.Existing != null && DialogueSystem.Existing.IsOpen, "No telling-off when you run.");
    }

    [UnityTest]
    public IEnumerator BeatingTheProfessorPutsYouAtTheFront()
    {
        int reached = 0;
        queue.OnReachedFront.AddListener(() => reached++);
        ProfessorBattle battle = StartBattle(30, 1);
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        battle.Choose(ProfessorBattle.Command.Fight);
        yield return WaitFor(battle, ProfessorBattle.Phase.Skills);
        battle.ChooseSkill(2); // 출석 체크 외치기 always hits
        yield return WaitUntilClosed();
        Assert.AreEqual(ProfessorBattle.Result.Won, battle.Outcome);
        Assert.AreEqual(0, battle.ProfessorHp);
        Assert.IsTrue(queue.IsAtFront, "At the very front of the line.");
        Assert.AreEqual(0, queue.StudentsAhead);
        Assert.AreEqual(1, reached);
        Assert.IsFalse(queue.CutIn(), "Nobody left to cut.");
        Assert.IsFalse(queue.Gate.enabled, "The way past the line opens.");
    }

    [UnityTest]
    public IEnumerator WinningGoesToTheNextSceneWhenOneIsSet()
    {
        queue.SceneAfterWin = "Stage03"; // stand-in for the real next scene
        queue.SceneLoadDelay = 0f;
        ProfessorBattle battle = StartBattle(40, 1);
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        battle.Choose(ProfessorBattle.Command.Fight);
        yield return WaitFor(battle, ProfessorBattle.Phase.Skills);
        battle.ChooseSkill(2);
        float end = Time.realtimeSinceStartup + 10f;
        while (SceneManager.GetActiveScene().name != "Stage03" && Time.realtimeSinceStartup < end)
            yield return null;
        Assert.AreEqual("Stage03", SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator UnknownNextSceneJustStaysAtTheFront()
    {
        queue.SceneAfterWin = "NoSuchScene";
        queue.SceneLoadDelay = 0f;
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("NoSuchScene"));
        ProfessorBattle battle = StartBattle(40, 1);
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        battle.Choose(ProfessorBattle.Command.Fight);
        yield return WaitFor(battle, ProfessorBattle.Phase.Skills);
        battle.ChooseSkill(2);
        yield return WaitUntilClosed();
        yield return null;
        Assert.IsTrue(queue.IsAtFront);
        Assert.IsFalse(queue.IsLoadingNextScene);
        Assert.AreEqual("Stage02_Hallway", SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator DefaultBattleIsEasyToWin()
    {
        // Play real fights with the default numbers, just swinging the tray every turn.
        int wins = 0, fights = 12;
        for (int seed = 0; seed < fights; seed++)
        {
            ProfessorBattle.Result? result = null;
            ProfessorBattle battle = ProfessorBattle.Begin(r => result = r, seed);
            float end = Time.time + 20f;
            while (result == null && Time.time < end)
            {
                if (battle != null && battle.CurrentPhase == ProfessorBattle.Phase.Commands)
                    battle.Choose(ProfessorBattle.Command.Fight);
                else if (battle != null && battle.CurrentPhase == ProfessorBattle.Phase.Skills)
                    battle.ChooseSkill(1);
                yield return null;
            }
            Assert.IsNotNull(result, $"Fight {seed} finished.");
            if (result == ProfessorBattle.Result.Won)
                wins++;
        }
        Assert.GreaterOrEqual(wins, fights - 1, $"Most fights are won ({wins}/{fights}).");
    }

    [UnityTest]
    public IEnumerator EmptyBagCostsNoTurnAndFoodHeals()
    {
        ProfessorBattle battle = StartBattle(20, 999);
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        battle.Choose(ProfessorBattle.Command.Bag);
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        Assert.IsTrue(battle.Log.Contains("가방이 비어 있다!"));
        Assert.AreEqual(20, battle.PlayerHp, "The professor didn't get a free hit.");

        var food = ScriptableObject.CreateInstance<ItemData>();
        food.Configure("삼각김밥");
        Inventory.Instance.Add(food);
        battle.SetStats(5, 999, playerMax: 30);
        battle.Choose(ProfessorBattle.Command.Bag);
        yield return WaitFor(battle, ProfessorBattle.Phase.Bag);
        battle.ChooseItem(0);
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        Assert.IsTrue(battle.Log.Any(l => l.Contains("회복")), "Eating heals.");
        Assert.IsFalse(Inventory.Instance.Contains(food), "The food is eaten.");
        Object.Destroy(food);
    }

    [UnityTest]
    public IEnumerator ExcuseTakesATurn()
    {
        ProfessorBattle battle = StartBattle(30, 70);
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        int before = battle.Log.Count;
        battle.Choose(ProfessorBattle.Command.Excuse);
        yield return null;
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        Assert.IsTrue(battle.Log.Skip(before).Any(l => l.StartsWith("나: \"")), "You make an excuse.");
    }

    [UnityTest]
    public IEnumerator TheEmergencyHammerMakesTheProfessorRun()
    {
        var hammer = ScriptableObject.CreateInstance<ItemData>();
        hammer.Configure("비상 망치");
        Inventory.Instance.Add(hammer);
        ProfessorBattle.Result? result = null;
        ProfessorBattle.Instant = true;
        ProfessorBattle battle = ProfessorBattle.Begin(r => result = r, 3);
        yield return WaitFor(battle, ProfessorBattle.Phase.Commands);
        battle.Choose(ProfessorBattle.Command.Bag);
        yield return WaitFor(battle, ProfessorBattle.Phase.Bag);
        battle.ChooseItem(Inventory.Instance.Items.ToList().IndexOf(hammer));
        for (int i = 0; i < 120 && result == null; i++)
            yield return null;
        Assert.AreEqual(ProfessorBattle.Result.Won, result, "The professor runs off: you win.");
        Assert.IsTrue(battle == null || battle.ProfessorFled);
        Inventory.Instance.Remove(hammer);
        Object.Destroy(hammer);
    }
}
