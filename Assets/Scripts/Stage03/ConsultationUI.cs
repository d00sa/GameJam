using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class ConsultationUI : MonoBehaviour
{
    [SerializeField] private Text speaker;
    [SerializeField] private Text dialogue;
    [SerializeField, Min(1)] private float charactersPerSecond = 32;
    [SerializeField] private GameObject advance;
    [SerializeField] private GameObject choices;
    [SerializeField] private Button[] buttons;
    [SerializeField] private RectTransform fill;
    [SerializeField] private Text score;
    [SerializeField] private Text change;
    [SerializeField] private RectTransform office;
    [SerializeField] private Image gauge;
    private Color scoreColor;
    private Color gaugeColor;
    private float shakeRemaining;

    public event Action<int> Selected;
    public bool Shaking => shakeRemaining > 0;

    public void Shake()
    {
        shakeRemaining = 0.25f;
        advance.SetActive(false);
        choices.SetActive(false);
        dialogue.text = sentence = "";
        speaker.text = "";
    }
    private string sentence;
    private float visible;
    private float target;
    private float hideChangeAt;
    public bool Typing => visible < sentence.Length;

    private void Awake()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i].onClick.AddListener(() => Selected?.Invoke(index));
        }
    }

    public void ShowLine(ConsultationData.Line line)
    {
        choices.SetActive(false);
        advance.SetActive(false);
        speaker.text = line.speaker;
        sentence = line.text;
        visible = 0;
        dialogue.text = "";
    }

    public bool CompleteTyping()
    {
        if (!Typing)
            return false;

        dialogue.text = sentence;
        visible = sentence.Length;
        advance.SetActive(true);
        return true;
    }

    public void ShowChoices(ConsultationData.Answer[] answers)
    {
        advance.SetActive(false);
        for (int i = 0; i < buttons.Length; i++)
            buttons[i].GetComponentInChildren<Text>(true).text = answers[i].label;
        choices.SetActive(true);
    }

    public void Finish() => advance.SetActive(false);

    public void ShowAffection(int value, int delta)
    {
        score.text = value + " / " + AffectionSystem.Maximum;
        if (scoreColor.a == 0)
        {
            scoreColor = score.color;
            gaugeColor = gauge.color;
        }
        Color red = new Color32(255, 74, 89, 255);
        score.color = value < 0 ? red : scoreColor;
        gauge.color = value < 0 ? red : gaugeColor;
        target = Mathf.Abs(value) / (float)AffectionSystem.Maximum;
        if (delta == 0 && value == 0)
            fill.anchorMax = Vector2.up;

        change.enabled = delta != 0;
        change.text = delta.ToString("+0;-0;0");
        change.color = delta > 0 ? new Color32(100, 255, 171, 255) : new Color32(255, 99, 115, 255);
        hideChangeAt = Time.unscaledTime + 1.3f;
    }

    private void Update()
    {
        if (Shaking)
        {
            shakeRemaining = Mathf.Max(0, shakeRemaining - Time.unscaledDeltaTime);
            office.anchoredPosition = new Vector2(Mathf.Sin(shakeRemaining * 124), Mathf.Cos(shakeRemaining * 91)) * (shakeRemaining * 65);
        }
        if (Typing)
        {
            float next = visible + Time.unscaledDeltaTime * charactersPerSecond;
            if (next >= sentence.Length)
                CompleteTyping();
            else
            {
                if ((int)next != (int)visible)
                    dialogue.text = sentence.Substring(0, (int)next);
                visible = next;
            }
        }

        if (fill.anchorMax.x != target)
            fill.anchorMax = new Vector2(Mathf.MoveTowards(fill.anchorMax.x, target, Time.unscaledDeltaTime * 0.65f), 1);
        if (change.enabled && Time.unscaledTime >= hideChangeAt)
            change.enabled = false;
    }
}
