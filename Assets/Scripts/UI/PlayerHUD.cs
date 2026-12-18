using UnityEngine;
using UnityEngine.UI;

public sealed class PlayerHUD : MonoBehaviour
{
    [SerializeField] private RectTransform healthFill;
    [SerializeField] private Text healthValue;
    [SerializeField] private RectTransform staminaFill;
    [SerializeField] private Text staminaValue;
    [SerializeField] private Text timer;
    [SerializeField, Min(0)] private int timeLimitSeconds = 300;

    private double deadline;
    private int displayedSeconds = -1;
    private GameObject timerPanel;

    private void Awake()
    {
        timerPanel = timer.transform.parent.gameObject;
        StartTimer(timeLimitSeconds);
    }

    public void SetHealth(int current, int maximum)
    {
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

    public void StartTimer(int seconds)
    {
        deadline = Time.timeAsDouble + Mathf.Max(0, seconds);
        RefreshTimer();
    }

    private void Update()
    {
        bool showLocalTimer = !GameSession.HasRun;
        if (timerPanel.activeSelf != showLocalTimer)
            timerPanel.SetActive(showLocalTimer);
        if (!showLocalTimer)
            return;

        if (displayedSeconds > 0)
            RefreshTimer();
    }

    private void RefreshTimer()
    {
        int seconds = (int)System.Math.Ceiling(System.Math.Max(0, deadline - Time.timeAsDouble));
        if (displayedSeconds == seconds)
            return;

        displayedSeconds = seconds;
        timer.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
