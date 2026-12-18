using UnityEngine;
using UnityEngine.UI;

public sealed class GameRunHud : MonoBehaviour
{
    private static readonly Color Ink = new Color32(20, 26, 38, 238);
    private static readonly Color Accent = new Color32(255, 216, 124, 255);

    private Font font;
    private PlayerHUD common;
    private Text notice;
    private Image overlay;
    private Text heading;
    private Text results;
    private Text controls;
    internal Transform CanvasRoot => overlay.transform.parent;

    private void Awake()
    {
        font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Gulim" }, 24);
        var canvas = new GameObject("Game Run HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.transform.SetParent(transform, false);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 200;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = .5f;

        common = GetComponentInChildren<PlayerHUD>(true);
        notice = MakeText("Stage Award", canvas.transform, new Vector2(0f, -126f), new Vector2(440f, 36f), 21, Accent);
        notice.rectTransform.anchorMin = notice.rectTransform.anchorMax = new Vector2(.5f, 1f);
        notice.gameObject.AddComponent<Shadow>();

        var shade = MakeRect("Run Message", canvas.transform, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        overlay = shade.gameObject.AddComponent<Image>();
        var card = MakeRect("Run Message Card", shade, new Vector2(.5f, .5f), new Vector2(510f, 250f), Vector2.zero);
        card.gameObject.AddComponent<Image>().color = Ink;
        heading = MakeText("Heading", card, new Vector2(0f, 78f), new Vector2(480f, 54f), 34, Accent);
        results = MakeText("Results", card, new Vector2(0f, -6f), new Vector2(480f, 111f), 21, Color.white);
        controls = MakeText("Controls", card, new Vector2(0f, -91f), new Vector2(480f, 37f), 19, Accent);

        HideMessage();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        common.gameObject.SetActive(visible);
        notice.gameObject.SetActive(visible);
    }

    public void ShowClock(int stage, int seconds, int totalScore) => common.ShowClock(stage, seconds, totalScore);
    public void ShowHealth(int current, int maximum) => common.SetHealth(current, maximum);
    public void RestoreHealth() => common.RestoreHealth();

    public void SetNotice(string message) => notice.text = message;

    public void ShowMessage(string title, string detail, string input)
    {
        overlay.color = new Color(0f, 0f, 0f, .34f);
        overlay.gameObject.SetActive(true);
        heading.text = title;
        results.text = detail;
        controls.text = input;
    }

    public void HideMessage() => overlay.gameObject.SetActive(false);

    internal Text MakeText(string name, Transform parent, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        var rect = MakeRect(name, parent, new Vector2(.5f, .5f), size, position);
        var label = rect.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        return label;
    }

    internal static RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private void OnDestroy()
    {
        if (font != null)
            Destroy(font);
    }
}
