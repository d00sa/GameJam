using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Something on a bus first-person screen you can take (the stop bell, the emergency hammer).
/// Put it on a transparent UI Image over the drawing. Once taken, <see cref="takenCover"/>
/// (a patch of the drawing without the thing) is shown and the spot can't be clicked again.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public sealed class BusPickup : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private ItemData item;
    [Tooltip("Shown once the item is taken: the wall without it.")]
    [SerializeField] private GameObject takenCover;
    [TextArea(1, 3)]
    [SerializeField] private string[] takeLines = { "챙겼다!" };
    [TextArea(1, 3)]
    [SerializeField] private string[] bagFullLines = { "가방이 꽉 찼다." };

    public ItemData Item => item;
    public bool IsTaken => item != null && Inventory.Instance.Contains(item);

    public void Configure(ItemData itemToGive, GameObject cover, params string[] lines)
    {
        item = itemToGive;
        takenCover = cover;
        if (lines != null && lines.Length > 0)
            takeLines = lines;
        Refresh();
    }

    private void OnEnable()
    {
        Refresh();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            Click();
    }

    /// <summary>Same as the player clicking it.</summary>
    public void Click()
    {
        DialogueSystem dialogue = DialogueSystem.Existing;
        if (dialogue != null && dialogue.IsOpen)
        {
            dialogue.Advance();
            return;
        }
        if (item == null || IsTaken)
            return;

        if (!Inventory.Instance.Add(item))
        {
            DialogueSystem.Instance.ShowLines(string.Empty, bagFullLines);
            return;
        }
        DialogueSystem.Instance.ShowLines(string.Empty, takeLines);
        Refresh();
    }

    private void Refresh()
    {
        bool taken = IsTaken;
        if (takenCover != null)
            takenCover.SetActive(taken);
        var image = GetComponent<UnityEngine.UI.Image>();
        if (image != null)
            image.raycastTarget = !taken;
    }
}
