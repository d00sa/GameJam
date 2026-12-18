using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// On the bus driver. Talking to the driver switches to a first-person close-up (and the
/// usual chat). There, pick the hammer in the bag and click the driver to "ask" them to
/// step on it: the bus then drives much faster.
/// </summary>
[RequireComponent(typeof(Npc))]
public sealed class DriverThreat : MonoBehaviour, INpcInteractionOverride
{
    [SerializeField] private ItemData hammer;
    [Tooltip("First-person close-up of the driver (needs a child image named 'Driver').")]
    [SerializeField] private FirstPersonRoom closeUp;
    [SerializeField] private BusRideEffect bus;
    [SerializeField] private string playerName = "나";
    [TextArea(1, 3)]
    [SerializeField] private string[] playerLines = { "(비상 망치를 슬쩍 꺼내 든다)", "기사님… 좀 밟아 주시죠." };
    [TextArea(1, 3)]
    [SerializeField] private string[] driverLines = { "히, 히익!", "알, 알겠습니다! 꽉 잡으세요!!" };
    [TextArea(1, 3)]
    [SerializeField] private string[] alreadyLines = { "이, 이미 최대로 밟고 있어요!" };
    [TextArea(1, 3)]
    [SerializeField] private string[] wrongItemLines = { "운전 중이에요. 그런 건 넣어 두세요." };

    private Npc npc;
    private PlayerInteractor player;
    private Coroutine scene;

    public ItemData Hammer => hammer;
    public bool IsThreatening => scene != null;
    public bool IsCloseUpOpen => FirstPersonView.IsAnyOpen && closeUp != null
        && FirstPersonView.Instance.CurrentRoom != null
        && FirstPersonView.Instance.CurrentRoom.name.StartsWith(closeUp.name);

    public void Configure(ItemData hammerItem, FirstPersonRoom room, BusRideEffect busRide)
    {
        hammer = hammerItem;
        closeUp = room;
        bus = busRide;
    }

    private void Awake()
    {
        npc = GetComponent<Npc>();
        if (bus == null)
            bus = FindAnyObjectByType<BusRideEffect>();
    }

    /// <summary>Talking opens the close-up; the normal chat then carries on inside it.</summary>
    public bool TryInteract(PlayerInteractor interactor)
    {
        if (interactor != null)
            player = interactor;
        if (closeUp == null || FirstPersonView.IsAnyOpen)
            return false;

        FirstPersonView view = FirstPersonView.GetOrCreate();
        if (view == null)
            return false;
        view.Open(closeUp, interactor);
        PrepareCloseUp(view.CurrentRoom);
        return false; // let the Npc start its usual conversation
    }

    /// <summary>The driver in the close-up was clicked (with or without an item picked in the bag).</summary>
    public void UseOnDriver()
    {
        if (scene != null)
            return;
        DialogueSystem dialogue = DialogueSystem.Existing;
        if (dialogue != null && dialogue.IsOpen)
        {
            dialogue.Advance();
            return;
        }

        Inventory inventory = Inventory.Instance;
        ItemData held = inventory.Selected;
        if (held == null)
        {
            npc.Interact(player);
            return;
        }

        inventory.Select(null);
        if (held != hammer)
        {
            DialogueSystem.Instance.ShowLines(npc.DisplayName, wrongItemLines, player, npc);
            return;
        }
        if (bus != null && bus.IsHurrying)
        {
            DialogueSystem.Instance.ShowLines(npc.DisplayName, alreadyLines, player, npc);
            return;
        }
        scene = StartCoroutine(Threaten());
    }

    private void PrepareCloseUp(FirstPersonRoom room)
    {
        if (room == null)
            return;
        Transform driver = FindDeep(room.transform, "Driver");
        if (driver != null)
        {
            var image = driver.GetComponent<Image>();
            if (image != null)
                image.raycastTarget = true;
            var target = driver.GetComponent<DriverCloseUpTarget>() ?? driver.gameObject.AddComponent<DriverCloseUpTarget>();
            target.Owner = this;
            var shiver = driver.GetComponent<ThreatShiver>();
            if (shiver != null)
                shiver.enabled = false;
        }
        Transform hand = FindDeep(room.transform, "HammerInHand");
        if (hand != null)
            hand.gameObject.SetActive(false);
    }

    private IEnumerator Threaten()
    {
        FirstPersonView view = FirstPersonView.Instance;
        FirstPersonRoom room = view != null ? view.CurrentRoom : null;
        if (room != null)
        {
            Transform hand = FindDeep(room.transform, "HammerInHand");
            if (hand != null)
                hand.gameObject.SetActive(true);
            Transform driver = FindDeep(room.transform, "Driver");
            var shiver = driver != null ? driver.GetComponent<ThreatShiver>() : null;
            if (shiver != null)
                shiver.enabled = true;
        }

        DialogueSystem dialogue = DialogueSystem.Instance;
        dialogue.ShowLines(playerName, playerLines, player);
        while (dialogue.IsOpen)
            yield return null;

        if (bus != null)
            bus.Hurry();
        dialogue.ShowLines(npc.DisplayName, driverLines, player, npc);
        while (dialogue.IsOpen)
            yield return null;

        if (view != null && view.IsOpen)
            view.Close();
        scene = null;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
                return t;
        return null;
    }
}

