using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WaterGunShowdownTests
{
    private ProfessorConsultation consultation;
    private WaterGunShowdown showdown;

    [UnitySetUp]
    public IEnumerator LoadStage3()
    {
        RouletteScreen.Instant = true;
        yield return SceneManager.LoadSceneAsync("Stage03");
        yield return null;
        consultation = Object.FindAnyObjectByType<ProfessorConsultation>();
        showdown = Object.FindAnyObjectByType<WaterGunShowdown>();
        Assert.IsNotNull(showdown, "Stage 3 has the water gun showdown.");
        Assert.AreSame(showdown, consultation.Showdown);
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        RouletteScreen.Instant = false;
        if (RouletteScreen.Current != null)
            Object.Destroy(RouletteScreen.Current.gameObject);
        var empty = SceneManager.CreateScene("AfterWaterGun" + Time.frameCount);
        SceneManager.SetActiveScene(empty);
        yield return SceneManager.UnloadSceneAsync("Stage03");
    }

#if UNITY_EDITOR
    [UnityTest]
    public IEnumerator NeutralAnswersCycleUntilFullAffectionStartsTheShowdown()
    {
        var data = UnityEditor.AssetDatabase.LoadAssetAtPath<ConsultationData>("Assets/Stage03/Consultation.asset");
        Assert.AreEqual(18, data.questions.Length);
        var ui = Object.FindAnyObjectByType<ConsultationUI>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var previousBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        var seen = new System.Collections.Generic.HashSet<int>();
        int previous = -1;
        try
        {
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard.MakeCurrent();
            for (int i = 0; i < 40; i++)
            {
                yield return AdvanceToChoices(ui, keyboard);
                var first = GameObject.Find("Answer1");
                Assert.IsNotNull(first, $"Expected question {i + 1}, blocked={GameSession.GameplayBlocked}, keyboard={Keyboard.current == keyboard}");
                string label = first.GetComponentInChildren<UnityEngine.UI.Text>().text;
                int index = System.Array.FindIndex(data.questions, q => q.answers[0].label == label);
                Assert.GreaterOrEqual(index, 0);
                if (i < 18)
                    Assert.AreEqual(i, index);
                if (i % 18 == 0)
                    seen.Clear();
                Assert.AreNotEqual(previous, index);
                Assert.IsTrue(seen.Add(index));
                previous = index;

                int points = i < 36 ? 0 : 20;
                int answer = System.Array.FindIndex(data.questions[index].answers, a => a.points == points);
                GameObject.Find($"Answer{answer + 1}").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                if (points == 0)
                    Assert.AreEqual(20, consultation.Affection);
                yield return null;
            }
            yield return AdvanceToChoices(ui, keyboard);
            Assert.AreEqual(100, consultation.Affection);
            Assert.IsTrue(consultation.InShowdown);
        }
        finally
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = previousBehavior;
            InputSystem.RemoveDevice(keyboard);
        }
    }

    private IEnumerator AdvanceToChoices(ConsultationUI ui, Keyboard keyboard)
    {
        for (int i = 0; i < 15 && !consultation.InShowdown && GameObject.Find("Answer1") == null; i++)
        {
            ui.CompleteTyping();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
    }
#endif

    private IEnumerator StartShowdown()
    {
        consultation.ChangeAffection(AffectionSystem.Maximum);
        Assert.AreEqual(100, consultation.Affection);
        consultation.BeginShowdown();
        yield return null;
        Assert.AreEqual(WaterGunShowdown.Status.Approaching, showdown.State);
    }

    [UnityTest]
    public IEnumerator WaterGunSitsInTheOfficeAndTheProfessorComesCloser()
    {
        var gun = showdown.WaterGun;
        Assert.IsNotNull(gun);
        Assert.AreEqual("WaterGun", gun.image.sprite.name);
        float scale = showdown.Professor.localScale.x;
        showdown.ApproachSeconds = 3f;
        yield return StartShowdown();
        yield return new WaitForSeconds(1f);
        Assert.Greater(showdown.Professor.localScale.x, scale * 1.05f, "He's coming closer.");
        yield return new WaitForSeconds(2.2f);
        var corners = new Vector3[4];
        showdown.Professor.GetWorldCorners(corners);
        var office = showdown.Professor.parent as RectTransform;
        var officeCorners = new Vector3[4];
        office.GetWorldCorners(officeCorners);
        float centerX = (corners[0].x + corners[2].x) / 2f;
        float officeX = (officeCorners[0].x + officeCorners[2].x) / 2f;
        float officeWidth = officeCorners[2].x - officeCorners[0].x;
        Assert.That(Mathf.Abs(centerX - officeX), Is.LessThan(officeWidth * 0.05f), "Right in the middle, face to face.");
        Assert.Greater(corners[1].y, (officeCorners[0].y + officeCorners[1].y) / 2f, "His head is in the upper half.");
    }

    [UnityTest]
    public IEnumerator TooSlowIsGameOverAndRTriesAgain()
    {
        showdown.ApproachSeconds = 0.2f;
        string reported = null;
        showdown.OnGameOver.AddListener(text => reported = text);
        yield return StartShowdown();
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(WaterGunShowdown.Status.GameOver, showdown.State);
        Assert.IsTrue(showdown.GameOverText.Contains("대학원생"));
        Assert.AreEqual(showdown.GameOverText, reported, "Game over event fires (for a screen later).");
        Assert.IsNull(GameObject.Find("Game Over"), "No game over screen yet.");

        showdown.Retry();
        yield return null;
        Assert.AreEqual(WaterGunShowdown.Status.Idle, showdown.State);
        Assert.AreEqual(20, consultation.Affection, "Stage 3 starts over.");
        Assert.IsFalse(consultation.InShowdown);
    }

    [UnityTest]
    public IEnumerator SplashingTheProfessorDropsAffectionUntilHeSnaps()
    {
        showdown.Settings.playerLives = 60; // so the test can't lose
        yield return StartShowdown();
        showdown.PickUpGun();
        Assert.AreEqual(WaterGunShowdown.Status.Roulette, showdown.State);
        var roulette = showdown.Roulette;
        Assert.IsNotNull(roulette);
        Assert.IsNull(roulette.Look.background, "No background, just the professor.");
        Assert.IsNotNull(roulette.Look.opponent);
        Assert.AreEqual("Guard", roulette.Look.arms.name, "First-person arms from the lunch queue fight.");
        Assert.IsNotNull(GameObject.Find("Arms"));
        Assert.AreEqual("WaterGunBack", GameObject.Find("Weapon").GetComponent<UnityEngine.UI.Image>().sprite.name,
            "You hold it and see it from behind.");
        Assert.IsNotNull(roulette.Look.weapon);
        Assert.AreEqual(4, roulette.Game.Lives[(int)RouletteGame.Side.Opponent]);

        for (int f = 0; f < 60 && roulette.CurrentPhase != RouletteScreen.Phase.Choosing; f++)
            yield return null;
        roulette.Game.SetRounds(true);
        roulette.AimAtOpponent();
        for (int f = 0; f < 60 && consultation.Affection == 100; f++)
            yield return null;
        Assert.AreEqual(100 - showdown.AffectionPerHit, consultation.Affection, "One splash, less affection.");

        for (int frame = 0; frame < 5000 && RouletteScreen.IsOpen; frame++)
        {
            if (roulette.CurrentPhase == RouletteScreen.Phase.Choosing)
            {
                roulette.Game.SetRounds(true);
                roulette.AimAtOpponent();
            }
            yield return null;
        }
        Assert.IsFalse(RouletteScreen.IsOpen);
        Assert.Less(consultation.Affection, 0);
        Assert.AreEqual(Stage03State.RageDialogue, consultation.State, "On to the angry professor (then the chase).");
        Assert.AreEqual(WaterGunShowdown.Status.Done, showdown.State);
    }

    [UnityTest]
    public IEnumerator GettingSoakedIsGameOver()
    {
        showdown.Settings.playerLives = 1;
        yield return StartShowdown();
        showdown.PickUpGun();
        var roulette = showdown.Roulette;
        for (int frame = 0; frame < 2000 && RouletteScreen.IsOpen; frame++)
        {
            if (roulette.CurrentPhase == RouletteScreen.Phase.Choosing)
            {
                roulette.Game.SetRounds(true);
                roulette.AimAtSelf();
            }
            yield return null;
        }
        Assert.AreEqual(WaterGunShowdown.Status.GameOver, showdown.State);
        Assert.IsTrue(showdown.GameOverText.Contains("젖은"));
    }
}
