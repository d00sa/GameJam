using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A character the player can talk to with F.
/// Each talk plays the next conversation in the list (one line per F press);
/// once all have been heard, the last one repeats.
/// With Random Order on, each talk picks one of the conversations at random instead.
/// </summary>
public class Npc : MonoBehaviour, IInteractable
{
    [Serializable]
    public class Conversation
    {
        [TextArea(1, 3)] public string[] lines = Array.Empty<string>();
    }

    [SerializeField] private string displayName = "NPC";
    [SerializeField] private Sprite portrait;
    [SerializeField] private SpriteRenderer portraitTintSource;
    [SerializeField] private Conversation[] conversations = Array.Empty<Conversation>();
    [Tooltip("Pick a random conversation each time (never the same one twice in a row).")]
    [SerializeField] private bool randomOrder;
    [Tooltip("Called after the player finishes a conversation (argument: how many conversations finished so far).")]
    [SerializeField] private UnityEvent<int> onConversationFinished = new UnityEvent<int>();

    private int lineIndex = -1;
    private int lastPicked = -1;
    private string[] activeLines;

    public string DisplayName => displayName;
    public Sprite Portrait => portrait;
    public Color PortraitColor => portraitTintSource != null ? portraitTintSource.color : Color.white;
    public int TimesTalked { get; private set; }
    public bool IsTalking => activeLines != null;
    public UnityEvent<int> ConversationFinished => onConversationFinished;
    public bool RandomOrder { get => randomOrder; set => randomOrder = value; }
    public int ConversationCount => conversations.Length;
    public string[] GetConversation(int index) => conversations[index]?.lines ?? Array.Empty<string>();

    /// <summary>Sets name and conversations from code (tests, spawned NPCs).</summary>
    public void Configure(string npcName, params string[][] conversationLines)
    {
        displayName = npcName;
        conversations = Array.ConvertAll(conversationLines, lines => new Conversation { lines = lines });
    }

    public void Interact(PlayerInteractor interactor)
    {
        DialogueSystem box = DialogueSystem.Instance;

        if (!IsTalking)
        {
            foreach (INpcInteractionOverride other in GetComponents<INpcInteractionOverride>())
            {
                if (other.TryInteract(interactor))
                    return;
            }
        }

        if (!IsTalking)
        {
            activeLines = PickConversation();
            if (activeLines.Length == 0)
            {
                activeLines = null;
                return;
            }
            lineIndex = -1;
        }

        lineIndex++;
        if (lineIndex < activeLines.Length)
        {
            box.Show(displayName, activeLines[lineIndex], interactor, this);
            return;
        }

        activeLines = null;
        lineIndex = -1;
        TimesTalked++;
        box.Close();
        onConversationFinished.Invoke(TimesTalked);
    }

    private string[] PickConversation()
    {
        if (conversations.Length == 0)
        {
            return Array.Empty<string>();
        }

        int index;
        if (randomOrder && conversations.Length > 1)
        {
            index = UnityEngine.Random.Range(0, conversations.Length - (lastPicked >= 0 ? 1 : 0));
            if (lastPicked >= 0 && index >= lastPicked)
                index++;
        }
        else
        {
            index = randomOrder ? 0 : Mathf.Min(TimesTalked, conversations.Length - 1);
        }
        lastPicked = index;

        Conversation conversation = conversations[index];
        return conversation?.lines ?? Array.Empty<string>();
    }
}
