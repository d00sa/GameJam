using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class BusInteriorTests
{
    private const string TrafficLine = "차가 막혀서 버스가 느리네";

    [UnityTearDown]
    public IEnumerator LeaveAnEmptyScene()
    {
        FirstPersonView view = FirstPersonView.Instance;
        if (view != null)
            view.Close();

        Scene active = SceneManager.GetActiveScene();
        Scene empty = SceneManager.CreateScene("AfterBusTests" + Time.frameCount);
        SceneManager.SetActiveScene(empty);
        if (active.IsValid() && active.isLoaded)
            yield return SceneManager.UnloadSceneAsync(active);
    }

    [UnityTest]
    public IEnumerator GettingOnTheStoppedBusLoadsTheBusInterior()
    {
        yield return SceneManager.LoadSceneAsync("Stage01");
        var schedule = Object.FindFirstObjectByType<BusStopSchedule>();
        var player = Object.FindFirstObjectByType<PlayerInteractor>();

        float deadline = Time.realtimeSinceStartup + 60f;
        while ((schedule.CurrentBus == null || !schedule.CurrentBus.GetComponent<BoardableBus>().CanBoard)
               && Time.realtimeSinceStartup < deadline)
        {
            // Can't get on a bus that is still driving.
            if (schedule.CurrentBus != null)
            {
                var driving = schedule.CurrentBus.GetComponent<BoardableBus>();
                Assert.IsNotNull(driving, "The player's bus can be boarded.");
                if (!driving.CanBoard)
                {
                    driving.Interact(player);
                    Assert.AreEqual("Stage01", SceneManager.GetActiveScene().name);
                }
            }
            yield return null;
        }

        var bus = schedule.CurrentBus.GetComponent<BoardableBus>();
        Assert.IsTrue(bus.CanBoard, "The bus pulled into the stop.");
        bus.Interact(player);

        deadline = Time.realtimeSinceStartup + 10f;
        while (SceneManager.GetActiveScene().name != "Stage01_1_Bus" && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.AreEqual("Stage01_1_Bus", SceneManager.GetActiveScene().name);
        Assert.IsNotNull(Object.FindFirstObjectByType<PlayerMovement>(), "The player is inside the bus.");
    }

    [UnityTest]
    public IEnumerator BusHasPassengersWithRandomLinesAndAFirstPersonSpotInTheMiddle()
    {
        yield return SceneManager.LoadSceneAsync("Stage01_1_Bus");
        yield return null;

        var player = Object.FindFirstObjectByType<PlayerInteractor>();
        Assert.IsNotNull(player);
        var passengers = Object.FindObjectsByType<Npc>();
        Assert.GreaterOrEqual(passengers.Length, 4, "Several passengers.");
        Npc driver = passengers.Single(n => n.DisplayName == "기사님");
        Assert.IsNotNull(GameObject.Find("Interior/Seats and Driver Area/Driver Seat"), "The driver has a seat of their own.");
        Assert.Less(driver.transform.position.x, -1.5f, "Driver sits on the left at the front.");
        Assert.Less(driver.transform.position.z, passengers.Where(n => n != driver).Min(n => n.transform.position.z), "In front of every passenger.");
        Assert.IsTrue(driver.RandomOrder);
        Assert.Greater(driver.ConversationCount, 1);

        foreach (Npc npc in passengers.Where(n => n != driver))
        {
            Assert.IsTrue(npc.RandomOrder, npc.name);
            var lines = Enumerable.Range(0, npc.ConversationCount).SelectMany(npc.GetConversation).ToArray();
            CollectionAssert.Contains(lines, TrafficLine, npc.name);
            Assert.Greater(lines.Length, 1, $"{npc.name} has other lines too.");
        }

        // Talking: random lines, the traffic line among them but not every time.
        Npc first = passengers.First(n => n != driver);
        var seen = new System.Collections.Generic.HashSet<string>();
        DialogueSystem dialogue = DialogueSystem.Instance;
        for (int i = 0; i < 40; i++)
        {
            first.Interact(player);
            Assert.IsTrue(dialogue.IsOpen);
            Assert.AreSame(first, dialogue.CurrentFace);
            seen.Add(dialogue.CurrentLine);
            first.Interact(player); // F again closes the one-line talk
            Assert.IsFalse(dialogue.IsOpen);
        }
        CollectionAssert.Contains(seen, TrafficLine, "The traffic line shows up sometimes.");
        Assert.Greater(seen.Count, 1, "Other lines show up too.");

        // The first-person spot sits in the middle of the bus.
        var spot = Object.FindFirstObjectByType<FirstPersonSpot>();
        Assert.IsNotNull(spot);
        float busMiddleZ = GameObject.Find("Interior").transform.position.z;
        Assert.AreEqual(busMiddleZ, spot.transform.position.z, 1.5f, "Spot is around the middle of the bus.");
        Assert.AreEqual(0f, spot.transform.position.x, 0.5f, "Spot is in the aisle.");

        // Walk the player onto it and press F.
        player.GetComponent<Rigidbody>().position = new Vector3(spot.transform.position.x, 1f, spot.transform.position.z - 0.8f);
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.AreSame(spot, player.FindClosestInteractable() as FirstPersonSpot, "From the aisle, the spot is what F uses.");
        Assert.IsTrue(player.TryInteract());
        Assert.IsTrue(FirstPersonView.IsAnyOpen, "Switches to first person.");
        Assert.IsTrue(player.GetComponent<PlayerInputHandler>().IsMovementLocked);

        // The bus art: front, right, back, left, turning all the way round.
        FirstPersonRoom busRoom = FirstPersonView.Instance.CurrentRoom;
        Assert.AreEqual(4, busRoom.ScreenCount);
        string[] art = { "bus_2", "BUS_3", "BUS_1", "BUS_4" };
        for (int i = 0; i < art.Length; i++)
            Assert.AreEqual(art[i], busRoom.GetScreen(i).GetComponent<UnityEngine.UI.Image>().sprite.name, $"Screen {i}");
        Assert.AreEqual(0, FirstPersonView.Instance.CurrentScreen, "Starts facing the front.");
        Assert.IsTrue(busRoom.GetScreen(0).gameObject.activeInHierarchy);
        FirstPersonView.Instance.Close();

        // The floor where F switches to first person is painted a different colour.
        var zone = GameObject.Find("FirstPersonZone");
        Assert.IsNotNull(zone, "First-person zone is marked on the floor.");
        Bounds zoneBounds = zone.GetComponentInChildren<Renderer>().bounds;
        Assert.IsTrue(zoneBounds.min.z < spot.transform.position.z - 0.8f && zoneBounds.max.z > spot.transform.position.z + 0.8f,
            "The zone covers where the spot can be used.");
        Assert.IsFalse(player.GetComponent<PlayerInputHandler>().IsMovementLocked);
    }

    [UnityTest]
    public IEnumerator PlayerCanTalkToTheDriverFromTheFront()
    {
        yield return SceneManager.LoadSceneAsync("Stage01_1_Bus");
        var player = Object.FindFirstObjectByType<PlayerInteractor>();
        var driver = Object.FindObjectsByType<Npc>().Single(n => n.DisplayName == "기사님");

        player.GetComponent<Rigidbody>().position = new Vector3(-0.9f, 1f, driver.transform.position.z);
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.AreSame(driver, player.FindClosestInteractable() as Npc);
        Assert.IsTrue(player.TryInteract());
        Assert.AreEqual("기사님", DialogueSystem.Instance.CurrentSpeaker);
    }

    [UnityTest]
    public IEnumerator PlayerCanReachAPassengerFromTheAisle()
    {
        yield return SceneManager.LoadSceneAsync("Stage01_1_Bus");
        var player = Object.FindFirstObjectByType<PlayerInteractor>();
        var npc = Object.FindObjectsByType<Npc>().Where(n => n.DisplayName != "기사님").OrderBy(n => n.transform.position.z).First();

        player.GetComponent<Rigidbody>().position = new Vector3(0f, 1f, npc.transform.position.z);
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.AreSame(npc, player.FindClosestInteractable() as Npc, "Standing in the aisle next to them.");
        Assert.IsTrue(player.TryInteract());
        Assert.AreSame(npc, DialogueSystem.Instance.CurrentNpc);
    }
}
