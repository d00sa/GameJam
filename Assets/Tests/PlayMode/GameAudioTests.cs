using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GameAudioTests
{
    private static readonly string[] Music = { "Title", "Town", "Campus", "Cafeteria", "Battle", "Office", "Chase", "Roulette", "ProfessorBattle", "GameOver", "Ending" };
    private static readonly string[] Effects =
        { "Click", "Talk", "Select", "Cursor", "Pickup", "Step", "Splash", "Squirt", "StageClear", "Clear", "GameOver", "BusEngine",
          "Encounter", "Lunge", "Hit", "HitLight", "Miss", "HpDrain", "Heal", "Faint", "BattleWin", "BattleLose", "Escape",
          "Interact", "CutIn", "Punch", "KnockDown", "Hurt", "AffectionDown", "Scare", "Dread", "CarEngine", "Horn", "PaperRustle", "PaperFold", "Scribble" };

    [Test]
    public void EverySoundFileIsThere()
    {
        foreach (var name in Music)
        {
            var clip = Resources.Load<AudioClip>("Audio/BGM/" + name);
            Assert.IsNotNull(clip, name);
            Assert.Greater(clip.length, 15f, name + " is a proper loop");
        }
        foreach (var name in Effects)
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/SFX/" + name), name);
    }

    [Test]
    public void EachSceneHasFittingMusic()
    {
        Assert.AreEqual("Title", GameAudio.MusicFor("Title"));
        Assert.AreEqual("Town", GameAudio.MusicFor("Stage01"));
        Assert.AreEqual("Town", GameAudio.MusicFor("Stage01_1_Bus"));
        Assert.AreEqual("Campus", GameAudio.MusicFor("Stage01_5_KookminUniversity"));
        Assert.AreEqual("Cafeteria", GameAudio.MusicFor("Stage02_Hallway"));
        Assert.AreEqual("Battle", GameAudio.MusicFor("Stage02_1_LunchQueue"));
        Assert.AreEqual("Office", GameAudio.MusicFor("Stage03"));
        Assert.AreEqual("Chase", GameAudio.MusicFor("Stage03_2"));
        Assert.AreEqual("GameOver", GameAudio.MusicFor("GameOver"));
        Assert.AreEqual("Ending", GameAudio.MusicFor("Ending"));
    }

    [UnityTest]
    public IEnumerator MusicFollowsTheSceneAndTheRoulette()
    {
        Assert.IsTrue(GameAudio.Exists, "Made automatically.");
        yield return SceneManager.LoadSceneAsync("Stage03");
        yield return null;
        yield return null;
        Assert.AreEqual("Office", GameAudio.CurrentMusic);

        RouletteScreen.Instant = true;
        var roulette = RouletteScreen.Open(new RouletteSettings(), _ => { });
        yield return null;
        Assert.AreEqual("Roulette", GameAudio.CurrentMusic);
        Object.Destroy(roulette.gameObject);
        RouletteScreen.Instant = false;
        yield return null;
        yield return null;
        Assert.AreEqual("Office", GameAudio.CurrentMusic, "Back to the scene's music.");

        ProfessorBattle.Instant = true;
        var battle = ProfessorBattle.Begin(_ => { });
        yield return null;
        Assert.AreEqual("ProfessorBattle", GameAudio.CurrentMusic, "The professor battle has its own music.");
        battle.Close();
        ProfessorBattle.Instant = false;
        yield return null;
        yield return null;
        Assert.AreEqual("Office", GameAudio.CurrentMusic);

        GameAudio.Play("Splash");
        GameAudio.Play("Talk", 0.5f, 1.2f);
        GameAudio.Jingle("StageClear");
        yield return null;

        var empty = SceneManager.CreateScene("AfterAudio");
        SceneManager.SetActiveScene(empty);
        yield return SceneManager.UnloadSceneAsync("Stage03");
    }

    [UnityTest]
    public IEnumerator ResultScenesPlayTheirMusicAndCanBeHeard()
    {
        foreach (var scene in new[] { "GameOver", "Ending" })
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            yield return null;
            Assert.AreEqual(scene, GameAudio.CurrentMusic, scene + " has its own music.");
            int listening = 0;
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.isActiveAndEnabled) listening++;
            Assert.AreEqual(1, listening, scene + ": exactly one listener, so the music is heard.");
        }
    }
}
