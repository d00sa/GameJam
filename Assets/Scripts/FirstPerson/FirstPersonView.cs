using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// The first-person (point &amp; click) screen: shows a FirstPersonRoom full screen with
/// left/right arrows to turn, the inventory bar at the bottom and an exit button.
///
/// Controls: click hotspots / inventory slots, ← → (or A D) to turn, Esc or the exit button to leave,
/// right click to put the held item away.
///
/// There is one per scene. FirstPersonSpot opens it; if the scene has none it is loaded from
/// Resources/FirstPersonView.
/// </summary>
public class FirstPersonView : MonoBehaviour
{
    public const string ResourcePath = "FirstPersonView";

    [Tooltip("Everything visible; hidden while the view is closed.")]
    [SerializeField] private GameObject root;
    [Tooltip("Rooms are placed under this.")]
    [SerializeField] private RectTransform roomContainer;
    [SerializeField] private Button leftArrow;
    [SerializeField] private Button rightArrow;
    [SerializeField] private Button exitButton;

    private static FirstPersonView instance;

    // Rooms opened from a prefab are created once and kept, so what the player changed stays changed.
    private readonly Dictionary<FirstPersonRoom, FirstPersonRoom> roomInstances =
        new Dictionary<FirstPersonRoom, FirstPersonRoom>();

    private PlayerInputHandler lockedPlayer;
    private Image heldItemPointer;

    public static FirstPersonView Instance => instance;

    /// <summary>True while any first-person view is on screen.</summary>
    public static bool IsAnyOpen => instance != null && instance.IsOpen;

    public bool IsOpen { get; private set; }
    public FirstPersonRoom CurrentRoom { get; private set; }
    public int CurrentScreen { get; private set; }
    public bool CanTurnLeft => leftArrow != null && leftArrow.gameObject.activeSelf;
    public bool CanTurnRight => rightArrow != null && rightArrow.gameObject.activeSelf;
    public Text ExitLabel => exitButton != null ? exitButton.GetComponentInChildren<Text>(true) : null;

    public event Action Opened;
    public event Action Closed;
    public event Action<int> ScreenChanged;

    /// <summary>The scene's view, loading it from Resources if the scene has none.</summary>
    public static FirstPersonView GetOrCreate()
    {
        if (instance != null)
        {
            return instance;
        }

        instance = FindAnyObjectByType<FirstPersonView>(FindObjectsInactive.Include);
        if (instance == null)
        {
            var prefab = Resources.Load<FirstPersonView>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"FirstPersonView prefab not found at Resources/{ResourcePath}.");
                return null;
            }
            instance = Instantiate(prefab);
            instance.name = prefab.name;
        }
        return instance;
    }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }

        if (root == null)
        {
            root = gameObject;
        }
        if (roomContainer == null)
        {
            roomContainer = (RectTransform)transform;
        }

        if (leftArrow != null)
        {
            leftArrow.onClick.AddListener(() => Turn(-1));
        }
        if (rightArrow != null)
        {
            rightArrow.onClick.AddListener(() => Turn(1));
        }
        if (exitButton != null)
        {
            exitButton.onClick.AddListener(Close);
        }

        if (!IsOpen && root != gameObject)
        {
            root.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (IsOpen)
        {
            Close();
        }
        if (instance == this)
        {
            instance = null;
        }
    }

    /// <summary>
    /// Opens <paramref name="room"/> (a prefab or a room already in the scene) at <paramref name="startScreen"/>.
    /// <paramref name="player"/>'s movement is locked until the view closes.
    /// </summary>
    public void Open(FirstPersonRoom room, PlayerInteractor player = null, int startScreen = 0)
    {
        if (room == null)
        {
            Debug.LogWarning("FirstPersonView.Open: no room given.", this);
            return;
        }

        if (IsOpen)
        {
            HideCurrentRoom();
        }

        CurrentRoom = ResolveRoom(room);
        CurrentRoom.gameObject.SetActive(true);

        if (!IsOpen)
        {
            IsOpen = true;
            root.SetActive(true);
            EnsureEventSystem();
            lockedPlayer = player != null ? player.GetComponent<PlayerInputHandler>() : null;
            if (lockedPlayer != null)
            {
                lockedPlayer.SetMovementLocked(true);
            }
            ShowScreen(startScreen);
            Opened?.Invoke();
        }
        else
        {
            ShowScreen(startScreen);
        }
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        if (heldItemPointer != null)
            heldItemPointer.enabled = false;
        DialogueSystem dialogue = DialogueSystem.Existing;
        if (dialogue != null && dialogue.IsOpen)
        {
            dialogue.Close();
        }
        Inventory.Instance.Select(null);
        HideCurrentRoom();
        CurrentRoom = null;
        if (root != gameObject)
        {
            root.SetActive(false);
        }

        if (lockedPlayer != null)
        {
            lockedPlayer.SetMovementLocked(false);
            lockedPlayer = null;
        }
        Closed?.Invoke();
    }

    /// <summary>Turns left (-1) or right (+1).</summary>
    public void Turn(int direction)
    {
        if (!IsOpen || CurrentRoom == null || direction == 0)
        {
            return;
        }

        int count = CurrentRoom.ScreenCount;
        int next = CurrentScreen + Math.Sign(direction);
        if (CurrentRoom.WrapAround)
        {
            next = (next % count + count) % count;
        }
        else if (next < 0 || next >= count)
        {
            return;
        }
        ShowScreen(next);
    }

    /// <summary>Jumps straight to a screen (e.g. a close-up of a drawer).</summary>
    public void ShowScreen(int index)
    {
        if (CurrentRoom == null)
        {
            return;
        }

        int count = CurrentRoom.ScreenCount;
        CurrentScreen = Mathf.Clamp(index, 0, Mathf.Max(0, count - 1));
        CurrentRoom.ShowScreen(CurrentScreen);

        bool many = count > 1;
        bool wrap = CurrentRoom.WrapAround;
        SetActive(leftArrow, many && (wrap || CurrentScreen > 0));
        SetActive(rightArrow, many && (wrap || CurrentScreen < count - 1));
        ScreenChanged?.Invoke(CurrentScreen);
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
            {
                Turn(-1);
            }
            else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
            {
                Turn(1);
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.wasPressedThisFrame)
        {
            Inventory.Instance.Select(null);
        }
    }

    private void LateUpdate()
    {
        if (!IsOpen)
            return;

        var held = Inventory.Instance.Selected;
        var mouse = Mouse.current;
        if (mouse == null || held == null || !held.ShowIconBesidePointer || held.Icon == null)
        {
            if (heldItemPointer != null)
                heldItemPointer.enabled = false;
            return;
        }

        var parent = (RectTransform)root.transform;
        if (heldItemPointer == null)
        {
            heldItemPointer = new GameObject("Held Item Pointer", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = heldItemPointer.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = parent.pivot;
            rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(56, 56);
            heldItemPointer.raycastTarget = false;
            heldItemPointer.preserveAspect = true;
        }

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, mouse.position.ReadValue(), null, out var point))
        {
            heldItemPointer.sprite = held.Icon;
            heldItemPointer.rectTransform.anchoredPosition = point + new Vector2(13, -12);
            heldItemPointer.enabled = true;
        }
    }

    private FirstPersonRoom ResolveRoom(FirstPersonRoom room)
    {
        // A room that already lives in a scene is used as is.
        if (room.gameObject.scene.IsValid())
        {
            Place(room);
            return room;
        }

        if (!roomInstances.TryGetValue(room, out FirstPersonRoom made) || made == null)
        {
            made = Instantiate(room);
            made.name = room.name;
            roomInstances[room] = made;
        }
        Place(made);
        return made;
    }

    private void Place(FirstPersonRoom room)
    {
        var rect = (RectTransform)room.transform;
        if (rect.parent != roomContainer)
        {
            rect.SetParent(roomContainer, false);
        }
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.SetAsLastSibling();
    }

    private void HideCurrentRoom()
    {
        if (CurrentRoom != null)
        {
            CurrentRoom.gameObject.SetActive(false);
        }
    }

    private static void SetActive(Component component, bool active)
    {
        if (component != null)
        {
            component.gameObject.SetActive(active);
        }
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }
}
