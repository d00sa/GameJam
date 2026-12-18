using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

/// <summary>
/// Dialogue state for the scene — no visuals. NPCs call Show/Close; a UI subscribes to the events.
///
/// To hook up a dialogue window (UI):
///   - In the Inspector: add listeners to On Line Shown (string speaker, string line) and On Dialogue Ended, or
///   - In code: DialogueSystem.Instance.LineShown += (speaker, line) => ...; DialogueSystem.Instance.Ended += ...;
///
/// While a conversation is open the talking player's movement is locked; F advances to the next line.
/// If there is none in the scene, one is created automatically the first time an NPC talks.
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    [Serializable] public class LineEvent : UnityEvent<string, string> { }

    [Tooltip("Also print each line to the Console (handy while there is no dialogue UI yet).")]
    [SerializeField] private bool logLinesToConsole = true;
    [SerializeField] private UnityEvent onDialogueStarted = new UnityEvent();
    [SerializeField] private LineEvent onLineShown = new LineEvent();
    [SerializeField] private UnityEvent onDialogueEnded = new UnityEvent();

    private static DialogueSystem instance;
    private readonly Queue<string> queuedLines = new Queue<string>();
    private PlayerInputHandler lockedPlayer;
    private PlayerInteractor currentListener;
    private Npc linesFace;

    /// <summary>The scene's dialogue system (created on demand).</summary>
    public static DialogueSystem Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<DialogueSystem>();
            }
            if (instance == null)
            {
                instance = new GameObject(nameof(DialogueSystem)).AddComponent<DialogueSystem>();
            }
            return instance;
        }
    }

    /// <summary>The scene's dialogue system if there is one (never creates one).</summary>
    public static DialogueSystem Existing => instance != null ? instance : FindAnyObjectByType<DialogueSystem>();

    public bool IsOpen { get; private set; }
    public Npc CurrentNpc { get; private set; }
    /// <summary>Whose portrait the dialogue window shows: the talking NPC, or the face given to ShowLines.</summary>
    public Npc CurrentFace => CurrentNpc != null ? CurrentNpc : linesFace;
    public string CurrentSpeaker { get; private set; } = string.Empty;
    public string CurrentLine { get; private set; } = string.Empty;

    /// <summary>A conversation started.</summary>
    public event Action Started;
    /// <summary>A line should be displayed: (speaker name, line text).</summary>
    public event Action<string, string> LineShown;
    /// <summary>The conversation ended; hide the window.</summary>
    public event Action Ended;
    /// <summary>The highlighted choice moved.</summary>
    public event Action ChoicesChanged;

    private List<string> choices;
    private List<string> pendingChoices;
    private Action<int> onChoice;

    /// <summary>Options shown under the current line (empty when there are none).</summary>
    public IReadOnlyList<string> CurrentChoices => choices ?? (IReadOnlyList<string>)Array.Empty<string>();
    public bool HasChoices => choices != null && choices.Count > 0;
    /// <summary>The highlighted option (↑↓ / W S move it, F / Enter picks it, 1-9 pick directly).</summary>
    public int ChoiceCursor { get; private set; }

    public UnityEvent OnDialogueStarted => onDialogueStarted;
    public LineEvent OnLineShown => onLineShown;
    public UnityEvent OnDialogueEnded => onDialogueEnded;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void OnDisable()
    {
        Close();
    }

    /// <summary>Shows a line, starting the conversation (and locking <paramref name="listener"/>'s movement) if needed.</summary>
    public void Show(string speaker, string line, PlayerInteractor listener, Npc npc = null)
    {
        CurrentNpc = npc;
        if (npc != null)
            linesFace = null;
        currentListener = listener;
        if (!IsOpen)
        {
            IsOpen = true;
            lockedPlayer = listener != null ? listener.GetComponent<PlayerInputHandler>() : null;
            if (lockedPlayer != null)
            {
                lockedPlayer.SetMovementLocked(true);
            }
            Started?.Invoke();
            onDialogueStarted.Invoke();
        }

        choices = pendingChoices;
        pendingChoices = null;
        if (choices == null)
            onChoice = null;
        ChoiceCursor = 0;

        CurrentSpeaker = speaker ?? string.Empty;
        CurrentLine = line ?? string.Empty;
        if (logLinesToConsole)
        {
            Debug.Log($"[대화] {CurrentSpeaker}: {CurrentLine}", this);
        }
        LineShown?.Invoke(CurrentSpeaker, CurrentLine);
        onLineShown.Invoke(CurrentSpeaker, CurrentLine);
    }

    /// <summary>
    /// Shows several lines from something that is not an NPC (a hotspot, an object...).
    /// Each Advance shows the next one; after the last the dialogue closes.
    /// </summary>
    /// <param name="face">Optional NPC whose portrait is shown with these lines (they don't start that NPC's talk).</param>
    public void ShowLines(string speaker, IReadOnlyList<string> lines, PlayerInteractor listener = null, Npc face = null)
    {
        queuedLines.Clear();
        linesFace = face;
        if (lines == null || lines.Count == 0)
        {
            return;
        }

        for (int i = 1; i < lines.Count; i++)
        {
            queuedLines.Enqueue(lines[i]);
        }
        Show(speaker, lines[0], listener);
    }

    /// <summary>
    /// Shows one line with options under it. Picking one closes the dialogue and calls
    /// <paramref name="chosen"/> with the option's index.
    /// </summary>
    public void ShowChoices(string speaker, string line, IReadOnlyList<string> options, Action<int> chosen,
        PlayerInteractor listener = null, Npc face = null)
    {
        queuedLines.Clear();
        linesFace = face;
        pendingChoices = options != null ? new List<string>(options) : new List<string>();
        onChoice = chosen;
        Show(speaker, line, listener);
    }

    /// <summary>Picks option <paramref name="index"/> of the current choices.</summary>
    public void Choose(int index)
    {
        if (!HasChoices || index < 0 || index >= choices.Count)
            return;
        Action<int> callback = onChoice;
        choices = null;
        onChoice = null;
        Close();
        callback?.Invoke(index);
    }

    public void MoveChoiceCursor(int delta)
    {
        if (!HasChoices)
            return;
        ChoiceCursor = (ChoiceCursor + delta + choices.Count) % choices.Count;
        ChoicesChanged?.Invoke();
    }

    private void Update()
    {
        if (!HasChoices)
            return;
        Keyboard kb = Keyboard.current;
        if (kb == null)
            return;
        if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
            MoveChoiceCursor(-1);
        if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
            MoveChoiceCursor(1);
        if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            Choose(ChoiceCursor);
        for (int i = 0; i < choices?.Count && i < 9; i++)
        {
            if (kb[Key.Digit1 + i].wasPressedThisFrame)
            {
                Choose(i);
                break;
            }
        }
    }

    public static bool TryAdvance(PlayerInteractor listener)
    {
        // F moves on any conversation that was opened for this player (an NPC's, or lines like a warning).
        if (instance == null || !instance.IsOpen || listener == null || instance.currentListener != listener)
            return false;

        instance.Advance();
        return true;
    }

    public void Advance()
    {
        // With options on screen, F picks the highlighted one.
        if (HasChoices)
        {
            Choose(ChoiceCursor);
            return;
        }

        if (queuedLines.Count > 0)
        {
            Show(CurrentSpeaker, queuedLines.Dequeue(), currentListener);
            return;
        }

        if (CurrentNpc != null)
            CurrentNpc.Interact(currentListener);
        else
            Close();
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        queuedLines.Clear();
        choices = null;
        pendingChoices = null;
        onChoice = null;
        CurrentNpc = null;
        linesFace = null;
        currentListener = null;
        CurrentSpeaker = string.Empty;
        CurrentLine = string.Empty;
        if (lockedPlayer != null)
        {
            lockedPlayer.SetMovementLocked(false);
            lockedPlayer = null;
        }
        Ended?.Invoke();
        onDialogueEnded.Invoke();
    }
}
