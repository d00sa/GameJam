using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Side = RouletteGame.Side;

public class RouletteTests
{
    [TearDown]
    public void Cleanup()
    {
        if (RouletteScreen.Current != null)
            Object.Destroy(RouletteScreen.Current.gameObject);
        RouletteScreen.Instant = false;
    }

    private static int Slot(RouletteGame game, Side side, RouletteItemEffect effect)
    {
        game.Items[(int)side].Clear();
        game.Items[(int)side].Add(game.Settings.items.FindIndex(i => i.effect == effect));
        return 0;
    }

    [Test]
    public void ParticlesFitTheName()
    {
        Assert.AreEqual("나는 돋보기를 썼다.", KoreanJosa.Apply("나은(는) 돋보기을(를) 썼다."));
        Assert.AreEqual("교수님은 수갑을 썼다.", KoreanJosa.Apply("교수님은(는) 수갑을(를) 썼다."));
        Assert.AreEqual("공포탄이었다. 꽝이었다. 통과였다.", KoreanJosa.Apply("공포탄이었다(였다). 꽝이었다(였다). 통과이었다(였다)."));
        Assert.AreEqual("목숨이 줄었다. 교실로 간다.", KoreanJosa.Apply("목숨이(가) 줄었다. 교실으로(로) 간다."));
    }

    [Test]
    public void BlankOnYourselfKeepsTheTurnAndLiveOnTheOtherSideHurts()
    {
        var game = new RouletteGame(new RouletteSettings(), 1);
        game.SetRounds(false, true, true);

        var shot = game.Fire(Side.Player);
        Assert.IsFalse(shot.live);
        Assert.AreEqual(Side.Player, game.Turn, "Blank on yourself: go again.");

        shot = game.Fire(Side.Opponent);
        Assert.IsTrue(shot.live);
        Assert.AreEqual(3, game.Lives[(int)Side.Opponent]);
        Assert.AreEqual(Side.Opponent, game.Turn);

        shot = game.Fire(Side.Opponent);
        Assert.AreEqual(2, game.Lives[(int)Side.Opponent]);
        Assert.AreEqual(Side.Player, game.Turn, "Live on yourself still passes the turn.");
    }

    [Test]
    public void ItemsDoWhatTheySay()
    {
        var game = new RouletteGame(new RouletteSettings(), 2);
        game.SetRounds(true, false, true);

        Assert.AreEqual(true, game.UseItem(Side.Player, Slot(game, Side.Player, RouletteItemEffect.Peek)).revealed);
        Assert.AreEqual(true, game.Knows(Side.Player));
        Assert.IsNull(game.Knows(Side.Opponent));

        game.UseItem(Side.Player, Slot(game, Side.Player, RouletteItemEffect.Invert));
        Assert.IsFalse(game.Rounds[0]);
        Assert.AreEqual(false, game.Knows(Side.Player), "Still knows it after flipping.");

        Assert.AreEqual(false, game.UseItem(Side.Player, Slot(game, Side.Player, RouletteItemEffect.Eject)).revealed);
        Assert.AreEqual(2, game.Rounds.Count);

        Assert.IsFalse(game.UseItem(Side.Player, Slot(game, Side.Player, RouletteItemEffect.Heal)).used, "Full life: can't heal.");

        game.SetRounds(true);
        game.UseItem(Side.Player, Slot(game, Side.Player, RouletteItemEffect.DoubleDamage));
        game.Fire(Side.Opponent);
        Assert.AreEqual(2, game.Lives[(int)Side.Opponent]);

        game.Turn = Side.Player;
        game.SetRounds(true, true);
        Assert.IsTrue(game.UseItem(Side.Player, Slot(game, Side.Player, RouletteItemEffect.SkipTurn)).used);
        var shot = game.Fire(Side.Opponent);
        Assert.IsTrue(shot.nextSkipped);
        Assert.AreEqual(Side.Player, game.Turn, "Opponent skipped.");
        Assert.AreEqual(1, game.Lives[(int)Side.Opponent]);

        game.Items[1].Clear();
        int heal = Slot(game, Side.Opponent, RouletteItemEffect.Heal);
        Assert.IsTrue(game.UseItem(Side.Opponent, heal).used);
        Assert.AreEqual(2, game.Lives[(int)Side.Opponent]);
    }

    [Test]
    public void LoadsMixBothKindsAndHandOutItems()
    {
        var settings = new RouletteSettings { itemsPerLoad = 2, maxItems = 3 };
        var game = new RouletteGame(settings, 3);
        for (int i = 0; i < 20; i++)
        {
            var (live, blank) = game.Load();
            Assert.GreaterOrEqual(live, 1);
            Assert.GreaterOrEqual(blank, 1);
            Assert.That(game.Rounds.Count, Is.InRange(settings.minRounds, settings.maxRounds));
        }
        Assert.AreEqual(3, game.Items[0].Count, "Capped at maxItems.");
        Assert.AreEqual(3, game.Items[1].Count);
    }

    [Test]
    public void OpponentAimsByWhatItKnows()
    {
        var game = new RouletteGame(new RouletteSettings(), 4);
        game.SetRounds(true, true);
        Assert.AreEqual((-1, Side.Player), game.Think(Side.Opponent), "All live: shoots you.");
        game.SetRounds(false, false);
        Assert.AreEqual((-1, Side.Opponent), game.Think(Side.Opponent), "All blank: itself for another turn.");
        game.SetRounds(true, false);
        int peek = Slot(game, Side.Opponent, RouletteItemEffect.Peek);
        Assert.AreEqual((peek, Side.Opponent), game.Think(Side.Opponent), "Unsure: looks first.");
    }

    [Test]
    public void OpponentOnlyKnowsWhatEveryoneSaw()
    {
        var game = new RouletteGame(new RouletteSettings(), 5);
        game.SetRounds(false, false);
        Assert.AreEqual(0, game.BelievedLive(Side.Opponent));

        // I flip the next one without anyone seeing what it became.
        game.UseItem(Side.Player, Slot(game, Side.Player, RouletteItemEffect.Invert));
        Assert.IsTrue(game.Rounds[0]);
        Assert.AreEqual(1, game.LiveLeft);
        Assert.AreEqual(0, game.BelievedLive(Side.Opponent), "Doesn't learn about the flip.");
        Assert.AreEqual((-1, Side.Opponent), game.Think(Side.Opponent), "Still thinks it's safe to aim at itself.");

        game.Turn = Side.Opponent;
        var shot = game.Fire(Side.Opponent);
        Assert.IsTrue(shot.live, "Gets caught by it.");
        Assert.AreEqual(0, game.BelievedLive(Side.Opponent));
        Assert.AreEqual(false, game.Knows(Side.Opponent), "One left, and it saw all the live ones it expected.");

        // Peeking before the flip keeps it in the know.
        game.SetRounds(false, true);
        game.Items[1].Clear();
        game.Items[1].Add(game.Settings.items.FindIndex(i => i.effect == RouletteItemEffect.Peek));
        game.Items[1].Add(game.Settings.items.FindIndex(i => i.effect == RouletteItemEffect.Invert));
        game.UseItem(Side.Opponent, 0);
        game.UseItem(Side.Opponent, 0);
        Assert.AreEqual(true, game.Knows(Side.Opponent));
        Assert.AreEqual(2, game.BelievedLive(Side.Opponent));
        Assert.AreEqual(1, game.BelievedLive(Side.Player), "I didn't see it.");
    }

    [UnityTest]
    public IEnumerator ScreenUsesTheSettingsAndPlaysToTheEnd()
    {
        RouletteScreen.Instant = true;
        var settings = new RouletteSettings
        {
            opponentName = "테스트교수", liveName = "꽝", blankName = "통과", lifeName = "HP",
            aimAtOpponent = "{opponent}에게!", playerLives = 2, opponentLives = 2,
        };
        int finished = 0;
        RouletteScreen.Result? result = null;
        var screen = RouletteScreen.Open(settings, r => { finished++; result = r; }, 7);
        screen.HoldOpponent = true;

        for (int f = 0; f < 60 && screen.CurrentPhase != RouletteScreen.Phase.Choosing; f++)
            yield return null;
        Assert.AreEqual(RouletteScreen.Phase.Choosing, screen.CurrentPhase);
        Assert.AreEqual("테스트교수에게!", screen.Options[0]);
        Assert.Greater(screen.Options.Count, 2, "Items show up in the menu.");

        screen.Game.SetRounds(true, false);
        screen.AimAtOpponent();
        for (int f = 0; f < 60 && screen.CurrentPhase != RouletteScreen.Phase.Opponent; f++)
            yield return null;
        Assert.AreEqual(1, screen.Game.Lives[(int)Side.Opponent]);
        Assert.AreEqual(RouletteScreen.Phase.Opponent, screen.CurrentPhase);
        Assert.IsTrue(System.Linq.Enumerable.Any(screen.Log, l => l.Contains("꽝") && l.Contains("테스트교수")));
        foreach (var line in screen.Log)
        {
            Assert.IsFalse(line.Contains("{"), "Every placeholder filled in: " + line);
            Assert.IsFalse(line.Contains("(는)") || line.Contains("(가)") || line.Contains("(를)"), "Particles picked: " + line);
        }

        screen.HoldOpponent = false;
        for (int frame = 0; frame < 5000 && RouletteScreen.IsOpen; frame++)
        {
            if (screen.CurrentPhase == RouletteScreen.Phase.Choosing)
                screen.AimAtOpponent();
            yield return null;
        }
        Assert.IsFalse(RouletteScreen.IsOpen);
        Assert.AreEqual(1, finished);
        Assert.IsNotNull(result);
    }

    [UnityTest]
    public IEnumerator Stage3RouletteSceneStartsTheGame()
    {
        RouletteScreen.Instant = true;
        yield return SceneManager.LoadSceneAsync("Stage03_3_Roulette");
        yield return null;
        Assert.IsTrue(RouletteScreen.IsOpen);
        Assert.IsNotNull(Object.FindAnyObjectByType<RouletteStarter>());
        Object.Destroy(RouletteScreen.Current.gameObject);
        yield return null;
        SceneManager.CreateScene("AfterRoulette");
        SceneManager.SetActiveScene(SceneManager.GetSceneByName("AfterRoulette"));
        yield return SceneManager.UnloadSceneAsync("Stage03_3_Roulette");
    }
}
