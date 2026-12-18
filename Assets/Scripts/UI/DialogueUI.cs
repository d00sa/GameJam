using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class DialogueUI : MonoBehaviour
{
    [SerializeField] private Image portrait;
    [SerializeField] private GameObject dialogueBox;
    [SerializeField] private Text speakerName;
    [SerializeField] private Text dialogueText;
    [SerializeField] private ScrollRect dialogueScroll;
    [SerializeField] private Button nextButton;
    [SerializeField] private ScrollRect choices;
    [SerializeField] private Button choiceTemplate;

    public event Action<int> ChoiceSelected;
    public Button NextButton => nextButton;

    private DialogueSystem dialogue;

    private void OnEnable()
    {
        dialogue = DialogueSystem.Instance;
        dialogue.LineShown += ShowLine;
        dialogue.Ended += Hide;
        dialogue.ChoicesChanged += RefreshChoices;
        ChoiceSelected += dialogue.Choose;
        nextButton.onClick.AddListener(dialogue.Advance);
        if (dialogue.IsOpen)
            ShowLine(dialogue.CurrentSpeaker, dialogue.CurrentLine);
        else
            Hide();
    }

    private void OnDisable()
    {
        dialogue.LineShown -= ShowLine;
        dialogue.Ended -= Hide;
        dialogue.ChoicesChanged -= RefreshChoices;
        ChoiceSelected -= dialogue.Choose;
        nextButton.onClick.RemoveListener(dialogue.Advance);
    }

    private void ShowLine(string speaker, string line)
    {
        Npc npc = dialogue.CurrentFace;
        SetPortrait(npc != null ? npc.Portrait : null);
        portrait.color = npc != null ? npc.PortraitColor : Color.white;
        portrait.gameObject.SetActive(portrait.enabled);
        dialogueBox.SetActive(true);
        SetLine(speaker, line, ChoiceLabels());
    }

    private void RefreshChoices()
    {
        if (dialogue.IsOpen)
            SetLine(dialogue.CurrentSpeaker, dialogue.CurrentLine, ChoiceLabels());
    }

    // "▶ 1. 새치기" for the highlighted option, "   2. 줄 서기" for the rest.
    private List<string> ChoiceLabels()
    {
        if (!dialogue.HasChoices)
            return null;
        var labels = new List<string>();
        for (int i = 0; i < dialogue.CurrentChoices.Count; i++)
            labels.Add($"{(i == dialogue.ChoiceCursor ? "▶" : "  ")} {i + 1}. {dialogue.CurrentChoices[i]}");
        return labels;
    }

    private void Hide()
    {
        dialogueBox.SetActive(false);
        portrait.gameObject.SetActive(false);
    }

    public void SetPortrait(Sprite sprite)
    {
        portrait.sprite = sprite;
        portrait.enabled = sprite != null;
    }

    public void SetLine(string speaker, string line, IReadOnlyList<string> options = null)
    {
        speakerName.text = speaker;
        dialogueText.text = line;
        dialogueScroll.StopMovement();
        dialogueScroll.content.anchoredPosition = Vector2.zero;

        int count = options?.Count ?? 0;
        // Hide the whole NextArea so the layout releases its reserved width.
        nextButton.transform.parent.gameObject.SetActive(count == 0);
        choices.gameObject.SetActive(count > 0);
        choices.StopMovement();
        choices.content.anchoredPosition = Vector2.zero;

        // The first child is the inactive template. Reuse buttons across lines.
        for (int i = 0; i < count; i++)
        {
            Button button;
            if (i + 1 < choices.content.childCount)
            {
                button = choices.content.GetChild(i + 1).GetComponent<Button>();
            }
            else
            {
                int index = i;
                button = Instantiate(choiceTemplate, choices.content);
                button.onClick.AddListener(() => ChoiceSelected?.Invoke(index));
            }

            button.GetComponentInChildren<Text>(true).text = options[i];
            button.gameObject.SetActive(true);
        }

        for (int i = count + 1; i < choices.content.childCount; i++)
            choices.content.GetChild(i).gameObject.SetActive(false);
    }
}
