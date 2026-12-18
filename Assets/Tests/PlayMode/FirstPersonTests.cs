using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class FirstPersonTests
{
    private readonly List<Object> created = new List<Object>();

    [SetUp]
    public void SetUp()
    {
        Inventory.Instance.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        if (FirstPersonView.Instance != null)
        {
            FirstPersonView.Instance.Close();
            Object.Destroy(FirstPersonView.Instance.gameObject);
        }

        DialogueSystem dialogue = DialogueSystem.Existing;
        if (dialogue != null)
        {
            Object.Destroy(dialogue.gameObject);
        }

        // Only what the test made — never the test runner's own objects.
        foreach (Object o in created)
        {
            if (o != null)
            {
                Object.Destroy(o);
            }
        }
        created.Clear();
        Inventory.Instance.Clear();
    }

    [Test]
    public void InventoryHoldsSevenItemsAndSelectsOnlyItsOwn()
    {
        var bag = new Inventory();
        ItemData[] items = new ItemData[8];
        for (int i = 0; i < items.Length; i++)
        {
            items[i] = MakeItem($"아이템{i}");
        }

        for (int i = 0; i < 7; i++)
        {
            Assert.IsTrue(bag.Add(items[i]));
        }
        Assert.IsFalse(bag.Add(items[7]), "The bar has 7 slots.");
        Assert.IsTrue(bag.IsFull);

        bag.Select(items[2]);
        Assert.AreEqual(items[2], bag.Selected);
        bag.Select(items[7]);
        Assert.IsNull(bag.Selected, "Can't hold an item that isn't in the bag.");

        bag.Select(items[3]);
        bag.Remove(items[3]);
        Assert.IsNull(bag.Selected, "Using up the held item puts nothing in hand.");
        Assert.AreEqual(6, bag.Count);
    }

    [UnityTest]
    public IEnumerator ViewOpensFromResourcesAndArrowsTurnAround()
    {
        FirstPersonRoom room = MakeRoom(3, wrap: true);
        FirstPersonView view = FirstPersonView.GetOrCreate();
        Assert.IsNotNull(view, "FirstPersonView prefab should load from Resources.");
        yield return null;

        view.Open(room);
        Assert.IsTrue(FirstPersonView.IsAnyOpen);
        Assert.AreEqual(0, view.CurrentScreen);
        Assert.IsTrue(room.GetScreen(0).gameObject.activeSelf);
        Assert.IsFalse(room.GetScreen(1).gameObject.activeSelf);
        Assert.IsTrue(view.CanTurnLeft && view.CanTurnRight, "A room with several screens shows both arrows.");

        view.Turn(1);
        Assert.AreEqual(1, view.CurrentScreen);
        Assert.IsTrue(room.GetScreen(1).gameObject.activeSelf);
        Assert.IsFalse(room.GetScreen(0).gameObject.activeSelf);

        view.Turn(-1);
        view.Turn(-1);
        Assert.AreEqual(2, view.CurrentScreen, "Turning left from the first screen wraps to the last.");

        view.Close();
        Assert.IsFalse(FirstPersonView.IsAnyOpen);
        Assert.IsFalse(room.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator ArrowsHideWhereYouCannotTurn()
    {
        FirstPersonView view = FirstPersonView.GetOrCreate();
        yield return null;

        view.Open(MakeRoom(1, wrap: true));
        Assert.IsFalse(view.CanTurnLeft || view.CanTurnRight, "One screen: no arrows.");

        view.Open(MakeRoom(2, wrap: false));
        Assert.IsFalse(view.CanTurnLeft, "Not wrapping: no left arrow on the first screen.");
        Assert.IsTrue(view.CanTurnRight);
        view.Turn(1);
        Assert.IsTrue(view.CanTurnLeft);
        Assert.IsFalse(view.CanTurnRight, "Not wrapping: no right arrow on the last screen.");
        view.Turn(1);
        Assert.AreEqual(1, view.CurrentScreen);
    }

    [UnityTest]
    public IEnumerator HotspotGivesItemOnceAndShowsAllLines()
    {
        ItemData key = MakeItem("열쇠");
        Hotspot drawer = MakeHotspot();
        drawer.Configure(new[] { "서랍 안에 열쇠가 있다.", "챙겼다." }, give: key, once: true);
        int interacted = 0;
        drawer.OnInteract.AddListener(() => interacted++);
        yield return null;

        drawer.Click();
        Assert.IsTrue(Inventory.Instance.Contains(key));
        Assert.AreEqual("서랍 안에 열쇠가 있다.", DialogueSystem.Instance.CurrentLine);

        drawer.Click(); // clicking while a line is up moves the dialogue on
        Assert.AreEqual("챙겼다.", DialogueSystem.Instance.CurrentLine);
        drawer.Click();
        Assert.IsFalse(DialogueSystem.Instance.IsOpen);

        drawer.Click(); // once only: says the 'used' line, gives nothing more
        DialogueSystem.Instance.Close();
        Assert.AreEqual(1, Inventory.Instance.Count);
        Assert.AreEqual(1, interacted);
    }

    [UnityTest]
    public IEnumerator LockedHotspotOpensOnlyWithTheRightItem()
    {
        ItemData key = MakeItem("열쇠");
        ItemData note = MakeItem("쪽지");
        Inventory.Instance.Add(note);
        Inventory.Instance.Add(key);

        Hotspot door = MakeHotspot();
        door.Configure(new[] { "문이 열렸다!" }, required: key, consume: true);
        int locked = 0, unlocked = 0;
        door.OnLocked.AddListener(() => locked++);
        door.OnUnlocked.AddListener(() => unlocked++);
        yield return null;

        door.Click();
        Assert.AreEqual(1, locked, "Nothing held: the door stays locked.");
        Assert.IsFalse(door.IsUnlocked);
        DialogueSystem.Instance.Close();

        Inventory.Instance.Select(note);
        door.Click();
        Assert.IsFalse(door.IsUnlocked, "The wrong item doesn't open it.");
        Assert.IsTrue(Inventory.Instance.Contains(note), "The wrong item isn't used up.");
        Assert.IsNull(Inventory.Instance.Selected, "The item is put away after trying it.");
        DialogueSystem.Instance.Close();

        Inventory.Instance.Select(key);
        door.Click();
        Assert.IsTrue(door.IsUnlocked);
        Assert.AreEqual(1, unlocked);
        Assert.IsFalse(Inventory.Instance.Contains(key), "The key is used up.");
        Assert.AreEqual("문이 열렸다!", DialogueSystem.Instance.CurrentLine);
    }

    [UnityTest]
    public IEnumerator InventoryBarShowsItemsAndClickingSelects()
    {
        FirstPersonView view = FirstPersonView.GetOrCreate();
        yield return null;
        view.Open(MakeRoom(1, wrap: true));
        InventoryBar bar = view.GetComponentInChildren<InventoryBar>();
        Assert.IsNotNull(bar, "The view has an inventory bar.");
        Assert.AreEqual(Inventory.DefaultCapacity, bar.SlotCount);

        ItemData key = MakeItem("열쇠");
        Inventory.Instance.Add(key);
        InventorySlot first = bar.GetComponentsInChildren<InventorySlot>(true)[0];
        Assert.AreEqual(key, first.Item, "New items appear in the bar.");

        bar.ClickSlot(0);
        Assert.AreEqual(key, Inventory.Instance.Selected);
        Assert.IsTrue(first.IsSelected);
        bar.ClickSlot(0);
        Assert.IsNull(Inventory.Instance.Selected, "Clicking the held item again puts it away.");
        bar.ClickSlot(5);
        Assert.IsNull(Inventory.Instance.Selected, "Empty slots select nothing.");
    }

    [UnityTest]
    public IEnumerator SpotOpensViewAndLocksPlayerUntilExit()
    {
        PlayerInteractor player = MakePlayer();
        FirstPersonRoom room = MakeRoom(2, wrap: true);
        var spotObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        created.Add(spotObject);
        spotObject.transform.position = new Vector3(1f, 1f, 0f);
        spotObject.AddComponent<FirstPersonSpot>().Configure(room, 1);
        yield return new WaitForFixedUpdate();

        Assert.IsTrue(player.TryInteract(), "F next to the spot should enter first person.");
        Assert.IsTrue(FirstPersonView.IsAnyOpen);
        Assert.AreEqual(1, FirstPersonView.Instance.CurrentScreen, "Starts facing the spot's start screen.");
        Assert.IsTrue(player.GetComponent<PlayerInputHandler>().IsMovementLocked, "Can't walk around in first person.");

        FirstPersonView.Instance.Close();
        Assert.IsFalse(player.GetComponent<PlayerInputHandler>().IsMovementLocked, "Walking again after leaving.");

        // Coming back keeps what was changed in the room.
        room.GetScreen(0).gameObject.name = "Changed";
        player.TryInteract();
        Assert.AreEqual("Changed", FirstPersonView.Instance.CurrentRoom.GetScreen(0).name);
    }

    private ItemData MakeItem(string itemName)
    {
        var item = ScriptableObject.CreateInstance<ItemData>();
        item.Configure(itemName);
        created.Add(item);
        return item;
    }

    private FirstPersonRoom MakeRoom(int screenCount, bool wrap)
    {
        var roomObject = new GameObject("TestRoom", typeof(RectTransform));
        created.Add(roomObject);
        var screens = new RectTransform[screenCount];
        for (int i = 0; i < screenCount; i++)
        {
            var screen = new GameObject($"Screen_{i}", typeof(RectTransform));
            screen.transform.SetParent(roomObject.transform, false);
            screens[i] = (RectTransform)screen.transform;
        }
        var room = roomObject.AddComponent<FirstPersonRoom>();
        room.Configure(wrap, screens);
        return room;
    }

    private Hotspot MakeHotspot()
    {
        var go = new GameObject("TestHotspot", typeof(RectTransform));
        created.Add(go);
        return go.AddComponent<Hotspot>();
    }

    private PlayerInteractor MakePlayer()
    {
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        created.Add(player);
        player.transform.position = Vector3.up;
        player.AddComponent<Rigidbody>().isKinematic = true;
        player.AddComponent<PlayerMovement>();
        var interactor = player.AddComponent<PlayerInteractor>();
        player.AddComponent<PlayerInputHandler>();
        return interactor;
    }
}
