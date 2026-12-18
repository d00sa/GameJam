using UnityEngine;
using UnityEngine.UI;

public sealed class PlayerHUD : MonoBehaviour
{
    [SerializeField] private RectTransform healthFill;
    [SerializeField] private Text healthValue;
    [SerializeField] private RectTransform staminaFill;
    [SerializeField] private Text staminaValue;
    [SerializeField] private Text timer;
    [SerializeField] private Text stageLabel;
    [SerializeField] private Text scoreLabel;

    private int displayedSeconds = -1;
    private int displayedStage;
    private int displayedScore = -1;
    private int health = -1;
    private int maxHealth;
    private string defaultHealth;
    private Vector2 defaultFill;

    private void Awake()
    {
        defaultHealth = healthValue.text;
        defaultFill = healthFill.anchorMax;
    }

    public void RestoreHealth()
    {
        if (health < 0)
            return;
        health = -1;
        healthValue.text = defaultHealth;
        healthFill.anchorMax = defaultFill;
    }

    public void SetHealth(int current, int maximum)
    {
        if (current == health && maximum == maxHealth)
            return;
        health = current;
        maxHealth = maximum;
        SetBar(healthFill, healthValue, current, maximum);
    }

    public void SetStamina(int current, int maximum)
    {
        SetBar(staminaFill, staminaValue, current, maximum);
    }

    private static void SetBar(RectTransform fill, Text label, int current, int maximum)
    {
        maximum = Mathf.Max(0, maximum);
        current = Mathf.Clamp(current, 0, maximum);
        fill.anchorMax = new Vector2(maximum > 0 ? (float)current / maximum : 0f, 1f);
        label.text = $"{current} / {maximum}";
    }

    public void ShowClock(int stage, int seconds, int totalScore)
    {
        if (stage != displayedStage)
        {
            displayedStage = stage;
            stageLabel.text = stage.ToString();
        }
        if (totalScore != displayedScore)
        {
            displayedScore = totalScore;
            scoreLabel.text = totalScore.ToString("N0");
        }
        if (displayedSeconds == seconds)
            return;

        displayedSeconds = seconds;
        timer.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
