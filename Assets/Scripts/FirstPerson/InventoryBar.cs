using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The slot bar at the bottom of the first-person screen. Click a slot to hold that item
/// (click again or right click to put it away), then click a hotspot to use it.
/// </summary>
public class InventoryBar : MonoBehaviour
{
    [SerializeField] private InventorySlot[] slots = new InventorySlot[0];
    [Tooltip("Shows the held item's name (optional).")]
    [SerializeField] private Text heldLabel;

    private Inventory inventory;

    public int SlotCount => slots.Length;

    private void Awake()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            if (slots[i] != null && slots[i].Button != null)
            {
                slots[i].Button.onClick.AddListener(() => ClickSlot(index));
            }
        }
    }

    private void OnEnable()
    {
        inventory = Inventory.Instance;
        inventory.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (inventory != null)
        {
            inventory.Changed -= Refresh;
        }
    }

    /// <summary>Same as the player clicking slot <paramref name="index"/>.</summary>
    public void ClickSlot(int index)
    {
        ItemData item = index < inventory.Count ? inventory.Items[index] : null;
        inventory.Select(item == null || item == inventory.Selected ? null : item);
    }

    private void Refresh()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null)
            {
                continue;
            }

            ItemData item = i < inventory.Count ? inventory.Items[i] : null;
            slots[i].Show(item, item != null && item == inventory.Selected);
        }

        if (heldLabel != null)
        {
            ItemData held = inventory.Selected;
            heldLabel.text = held != null ? $"{held.DisplayName} — 사용할 곳을 클릭 (우클릭: 내려놓기)" : string.Empty;
        }
    }
}
