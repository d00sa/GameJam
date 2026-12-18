using UnityEngine;
using UnityEngine.UI;

/// <summary>One square of the inventory bar.</summary>
public class InventorySlot : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [Tooltip("Shown around the slot while its item is held.")]
    [SerializeField] private GameObject selectedFrame;

    public Button Button => button;
    public ItemData Item { get; private set; }
    public bool IsSelected => selectedFrame != null && selectedFrame.activeSelf;

    public void Show(ItemData item, bool selected)
    {
        Item = item;
        if (icon != null)
        {
            icon.sprite = item != null ? item.Icon : null;
            icon.enabled = item != null;
            // Items without an icon still show a plain square so they are visible.
            icon.color = item != null && item.Icon == null ? new Color(1f, 1f, 1f, 0.6f) : Color.white;
        }
        if (selectedFrame != null)
        {
            selectedFrame.SetActive(selected);
        }
    }
}
