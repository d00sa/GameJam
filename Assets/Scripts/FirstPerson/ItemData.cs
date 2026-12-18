using UnityEngine;

/// <summary>
/// An item the player can carry (key, note, coin...). Create one with
/// Project window → right click → Create → GameJam → Item.
/// </summary>
[CreateAssetMenu(menuName = "GameJam/Item", fileName = "NewItem")]
public class ItemData : ScriptableObject
{
    [SerializeField] private string displayName = "아이템";
    [SerializeField] private Sprite icon;
    [SerializeField] private bool showIconBesidePointer;
    [TextArea(1, 3)]
    [SerializeField] private string description = string.Empty;

    public string DisplayName => displayName;
    public Sprite Icon => icon;
    public bool ShowIconBesidePointer => showIconBesidePointer;
    public string Description => description;

    /// <summary>Sets the fields from code (tests, items made at runtime).</summary>
    public void Configure(string itemName, Sprite itemIcon = null, string itemDescription = "")
    {
        displayName = itemName;
        icon = itemIcon;
        description = itemDescription ?? string.Empty;
    }
}
