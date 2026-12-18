using System.Collections;
using UnityEngine;

/// <summary>
/// On the bus driver. Talking to the driver while carrying the hammer switches to a
/// first-person close-up where you "ask" them to step on it: the bus then drives much faster.
/// Without the hammer the driver just talks as usual.
/// </summary>
[RequireComponent(typeof(Npc))]
public sealed class DriverThreat : MonoBehaviour, INpcInteractionOverride
{
    [SerializeField] private ItemData hammer;
    [Tooltip("First-person close-up of the driver.")]
    [SerializeField] private FirstPersonRoom closeUp;
    [SerializeField] private BusRideEffect bus;
    [SerializeField] private string playerName = "나";
    [TextArea(1, 3)]
    [SerializeField] private string[] playerLines = { "(비상 망치를 슬쩍 꺼내 든다)", "기사님… 좀 밟아 주시죠." };
    [TextArea(1, 3)]
    [SerializeField] private string[] driverLines = { "히, 히익!", "알, 알겠습니다! 꽉 잡으세요!!" };
    [TextArea(1, 3)]
    [SerializeField] private string[] alreadyLines = { "이, 이미 최대로 밟고 있어요!" };

    private Npc npc;
    private Coroutine scene;

    public ItemData Hammer => hammer;
    public bool IsThreatening => scene != null;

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

    public bool TryInteract(PlayerInteractor interactor)
    {
        if (hammer == null || !Inventory.Instance.Contains(hammer) || scene != null)
            return false;

        if (bus != null && bus.IsHurrying)
        {
            DialogueSystem.Instance.ShowLines(npc.DisplayName, alreadyLines, interactor, npc);
            return true;
        }

        scene = StartCoroutine(Threaten(interactor));
        return true;
    }

    private IEnumerator Threaten(PlayerInteractor interactor)
    {
        FirstPersonView view = closeUp != null ? FirstPersonView.GetOrCreate() : null;
        if (view != null)
            view.Open(closeUp, interactor);

        DialogueSystem dialogue = DialogueSystem.Instance;
        dialogue.ShowLines(playerName, playerLines, interactor);
        while (dialogue.IsOpen)
            yield return null;

        if (bus != null)
            bus.Hurry();
        dialogue.ShowLines(npc.DisplayName, driverLines, interactor, npc);
        while (dialogue.IsOpen)
            yield return null;

        if (view != null && view.IsOpen)
            view.Close();
        scene = null;
    }
}
