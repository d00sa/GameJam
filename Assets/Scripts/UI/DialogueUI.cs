using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class DialogueUI : MonoBehaviour
{
    [SerializeField] private Image portrait;
    [SerializeField] private Text speakerName;
    [SerializeField] private Text dialogueText;
    [SerializeField] private ScrollRect dialogueScroll;
    [SerializeField] private Button nextButton;
    [SerializeField] private ScrollRect choices;
    [SerializeField] private Button choiceTemplate;

    public event Action<int> ChoiceSelected;
    public Button NextButton => nextButton;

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
