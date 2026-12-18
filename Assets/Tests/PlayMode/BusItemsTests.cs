using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class BusItemsTests
{
    private BusRideEffect bus;
    private PlayerInteractor player;

    [UnitySetUp]
    public IEnumerator BoardTheBus()
    {
        Inventory.Instance.Clear();
        yield return SceneManager.LoadSceneAsync("Stage01_1_Bus");
        player = Object.FindAnyObjectByType<PlayerInteractor>();
        player.GetComponent<PlayerInputHandler>().enabled = false;
        bus = Object.FindAnyObjectByType<BusRideEffect>();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator GetOff()
    {
        if (FirstPersonView.Instance != null)
            FirstPersonView.Instance.Close();
        if (DialogueSystem.Existing != null)
            DialogueSystem.Existing.Close();
        Inventory.Instance.Clear();
        Scene active = SceneManager.GetActiveScene();
        Scene empty = SceneManager.CreateScene("AfterBusItems" + Time.frameCount);
        SceneManager.SetActiveScene(empty);
        if (active.IsValid() && active.isLoaded)
            yield return SceneManager.UnloadSceneAsync(active);
    }

    private static IEnumerator FinishDialogue()
    {
        for (int i = 0; i < 20 && DialogueSystem.Existing != null && DialogueSystem.Existing.IsOpen; i++)
        {
            DialogueSystem.Existing.Advance();
            yield return null;
        }
        Assert.IsFalse(DialogueSystem.Existing != null && DialogueSystem.Existing.IsOpen);
    }

    [UnityTest]
    public IEnumerator HammerAndStopBellCanBeTakenInFirstPerson()
    {
        Object.FindAnyObjectByType<FirstPersonSpot>().Interact(player);
        FirstPersonView view = FirstPersonView.Instance;
        Assert.IsTrue(view.IsOpen);
        var pickups = view.CurrentRoom.GetComponentsInChildren<BusPickup>(true);
        Assert.AreEqual(2, pickups.Length);

        BusPickup hammer = pickups.First(p => p.Item.DisplayName == "비상 망치");
        BusPickup bell = pickups.First(p => p.Item.DisplayName == "하차벨");
        Assert.AreEqual("Screen_Right", hammer.transform.parent.name, "The hammer hangs on the right side.");
        Assert.AreEqual("Screen_Left", bell.transform.parent.name, "The bell is on the left side.");
        Assert.IsNotNull(hammer.Item.Icon);
        Assert.IsNotNull(bell.Item.Icon);

        view.ShowScreen(1);
        hammer.Click();
        Assert.IsTrue(Inventory.Instance.Contains(hammer.Item));
        Assert.AreEqual("비상 망치를 챙겼다!", DialogueSystem.Instance.CurrentLine);
        Assert.IsTrue(hammer.transform.parent.Find("HammerTaken").gameObject.activeSelf, "It's gone from the wall.");
        yield return FinishDialogue();

        Assert.IsFalse(bus.NoStops);
        view.ShowScreen(3);
        bell.Click();
        Assert.IsTrue(Inventory.Instance.Contains(bell.Item));
        Assert.IsTrue(bus.NoStops, "Nobody can ring for a stop now.");
        Assert.IsTrue(bell.transform.parent.Find("StopBellTaken").gameObject.activeSelf);
        yield return FinishDialogue();

        bell.Click();
        Assert.AreEqual(2, Inventory.Instance.Count, "Taking again does nothing.");
    }

    [UnityTest]
    public IEnumerator WithTheStopBellTakenTheBusNeverStops()
    {
        Inventory.Instance.Add(bus.StopBell);
        bus.SetTiming(new Vector2(0.2f, 0.2f), new Vector2(3f, 3f));
        float end = Time.time + 2f;
        while (Time.time < end)
        {
            Assert.IsTrue(bus.IsDriving, "Never switches to a stop.");
            yield return null;
        }
        Assert.Greater(bus.Speed, 1f);
    }

    [UnityTest]
    public IEnumerator TalkingToTheDriverOpensTheCloseUpAndJustHavingTheHammerDoesNothing()
    {
        var threat = Object.FindAnyObjectByType<DriverThreat>();
        var npc = threat.GetComponent<Npc>();
        Inventory.Instance.Add(threat.Hammer);

        npc.Interact(player);
        Assert.IsTrue(threat.IsCloseUpOpen, "First-person close-up of the driver.");
        Assert.AreSame(npc, DialogueSystem.Instance.CurrentNpc, "Normal driver talk, even with the hammer in the bag.");
        Assert.IsFalse(threat.IsThreatening);
        Assert.IsFalse(FirstPersonView.Instance.CurrentRoom.transform.Find("Screen_Driver/HammerInHand").gameObject.activeSelf,
            "No hammer out yet.");
        yield return FinishDialogue();
        Assert.IsFalse(bus.IsHurrying, "Carrying it isn't enough.");

        // Clicking the driver with nothing picked: just talks again.
        threat.UseOnDriver();
        Assert.AreSame(npc, DialogueSystem.Instance.CurrentNpc);
        yield return FinishDialogue();
        Assert.IsFalse(bus.IsHurrying);

        // Another item picked: the driver waves it off.
        Inventory.Instance.Add(bus.StopBell);
        Inventory.Instance.Select(bus.StopBell);
        threat.UseOnDriver();
        Assert.AreEqual("운전 중이에요. 그런 건 넣어 두세요.", DialogueSystem.Instance.CurrentLine);
        Assert.IsNull(Inventory.Instance.Selected);
        yield return FinishDialogue();
        Assert.IsFalse(bus.IsHurrying);
    }

    [UnityTest]
    public IEnumerator UsingTheHammerOnTheDriverMakesTheBusFast()
    {
        var threat = Object.FindAnyObjectByType<DriverThreat>();
        var npc = threat.GetComponent<Npc>();
        Inventory.Instance.Add(threat.Hammer);
        float before = bus.CruiseSpeed;

        npc.Interact(player);
        yield return FinishDialogue();
        Assert.IsTrue(threat.IsCloseUpOpen);

        // Pick the hammer in the bag, then click the driver.
        Inventory.Instance.Select(threat.Hammer);
        var target = FirstPersonView.Instance.CurrentRoom.GetComponentInChildren<DriverCloseUpTarget>();
        Assert.IsNotNull(target, "The driver can be clicked.");
        Assert.IsTrue(target.GetComponent<UnityEngine.UI.Image>().raycastTarget);
        target.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left });
        Assert.IsTrue(threat.IsThreatening);
        Assert.AreEqual("나", DialogueSystem.Instance.CurrentSpeaker);
        Assert.IsTrue(FirstPersonView.Instance.CurrentRoom.transform.Find("Screen_Driver/HammerInHand").gameObject.activeSelf,
            "Hammer out.");
        Assert.IsTrue(target.GetComponent<ThreatShiver>().enabled, "The driver trembles.");

        for (int i = 0; i < 30 && threat.IsThreatening; i++)
        {
            if (DialogueSystem.Instance.IsOpen)
                DialogueSystem.Instance.Advance();
            yield return null;
        }
        Assert.IsFalse(threat.IsThreatening);
        Assert.IsTrue(bus.IsHurrying);
        Assert.Greater(bus.CruiseSpeed, before * 2f, "Much faster.");
        Assert.IsFalse(FirstPersonView.IsAnyOpen, "Back to the bus.");
        Assert.IsTrue(Inventory.Instance.Contains(threat.Hammer), "Hammer kept.");

        // Asking again: already flat out.
        npc.Interact(player);
        yield return FinishDialogue();
        Inventory.Instance.Select(threat.Hammer);
        threat.UseOnDriver();
        Assert.AreEqual("이, 이미 최대로 밟고 있어요!", DialogueSystem.Instance.CurrentLine);
    }
}
