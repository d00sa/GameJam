using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

/// <summary>
/// A clickable spot on a first-person screen (drawer, door, poster...).
/// Put it on a UI object (an Image, can be fully transparent) on top of the background.
///
/// Click with nothing held:
///   - needs an item and not opened yet → "Locked Lines"
///   - otherwise → it works: gives "Give Item", says "Lines", runs On Interact, can jump to a screen
/// Click while holding an item (selected in the inventory):
///   - the right item → it opens (item used up if "Consume Item"), then works as above
///   - any other item → "Wrong Item Lines"
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class Hotspot : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("Name shown in the dialogue box for this spot's lines (empty = no name).")]
    [SerializeField] private string speaker = string.Empty;

    [Header("When it works")]
    [TextArea(1, 3)]
    [SerializeField] private string[] lines = Array.Empty<string>();
    [Tooltip("Item put in the bag the first time this works.")]
    [SerializeField] private ItemData giveItem;
    [Tooltip("Works only once; later clicks say 'Used Lines'.")]
    [SerializeField] private bool onlyOnce;
    [TextArea(1, 3)]
    [SerializeField] private string[] usedLines = { "더 이상 볼 건 없다." };
    [Tooltip("Hide this spot after it works (e.g. an item picked up off the floor).")]
    [SerializeField] private bool hideAfterUse;
    [Tooltip("Jump to this screen of the room after it works (-1 = stay). E.g. a close-up.")]
    [SerializeField] private int goToScreen = -1;

    [Header("Needs an item")]
    [Tooltip("Leave empty if anyone can use this.")]
    [SerializeField] private ItemData requiredItem;
    [Tooltip("The item disappears from the bag when used here.")]
    [SerializeField] private bool consumeItem = true;
    [TextArea(1, 3)]
    [SerializeField] private string[] lockedLines = { "잠겨 있다." };
    [TextArea(1, 3)]
    [SerializeField] private string[] wrongItemLines = { "그건 여기에 쓸 수 없을 것 같다." };
    [TextArea(1, 3)]
    [SerializeField] private string[] bagFullLines = { "가방이 꽉 찼다." };

    [Header("Events")]
    [SerializeField] private UnityEvent onInteract = new UnityEvent();
    [SerializeField] private UnityEvent onUnlocked = new UnityEvent();
    [SerializeField] private UnityEvent onLocked = new UnityEvent();

    private bool unlocked;
    private bool itemGiven;

    public bool IsUnlocked => requiredItem == null || unlocked;
    public bool HasBeenUsed { get; private set; }
    public ItemData RequiredItem => requiredItem;
    public UnityEvent OnInteract => onInteract;
    public UnityEvent OnUnlocked => onUnlocked;
    public UnityEvent OnLocked => onLocked;

    /// <summary>Sets the main options from code (tests, spots made at runtime).</summary>
    public void Configure(string[] workLines = null, ItemData give = null, ItemData required = null,
        bool consume = true, bool once = false, bool hide = false, int screen = -1)
    {
        lines = workLines ?? Array.Empty<string>();
        giveItem = give;
        requiredItem = required;
        consumeItem = consume;
        onlyOnce = once;
        hideAfterUse = hide;
        goToScreen = screen;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Click();
        }
    }

    /// <summary>Same as the player clicking this spot.</summary>
    public void Click()
    {
        // A line is on screen: a click moves the conversation on instead.
        DialogueSystem dialogue = DialogueSystem.Existing;
        if (dialogue != null && dialogue.IsOpen)
        {
            dialogue.Advance();
            return;
        }

        Inventory inventory = Inventory.Instance;
        ItemData held = inventory.Selected;

        if (held != null)
        {
            inventory.Select(null);
            if (requiredItem != null && !unlocked && held == requiredItem)
            {
                unlocked = true;
                if (consumeItem)
                {
                    inventory.Remove(held);
                }
                onUnlocked.Invoke();
                Work();
            }
            else
            {
                Say(wrongItemLines);
            }
            return;
        }

        if (!IsUnlocked)
        {
            Say(lockedLines);
            onLocked.Invoke();
            return;
        }

        if (onlyOnce && HasBeenUsed)
        {
            Say(usedLines);
            return;
        }

        Work();
    }

    private void Work()
    {
        if (giveItem != null && !itemGiven)
        {
            if (!Inventory.Instance.Add(giveItem))
            {
                Say(bagFullLines);
                return;
            }
            itemGiven = true;
        }

        HasBeenUsed = true;
        Say(lines);
        onInteract.Invoke();

        if (goToScreen >= 0 && FirstPersonView.Instance != null)
        {
            FirstPersonView.Instance.ShowScreen(goToScreen);
        }
        if (hideAfterUse)
        {
            gameObject.SetActive(false);
        }
    }

    private void Say(string[] text)
    {
        if (text != null && text.Length > 0)
        {
            DialogueSystem.Instance.ShowLines(speaker, text);
        }
    }
}
