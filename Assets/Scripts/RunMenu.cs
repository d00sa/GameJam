using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class RunMenu
{
    internal enum Command { None, Start, Title }

    private static readonly Vector2 Center = new(.5f, .5f);
    private static readonly Color Navy = new Color32(22, 32, 57, 255);
    private static readonly Color Paper = new Color32(255, 246, 216, 255);
    private static readonly Color Gold = new Color32(255, 201, 68, 255);
    private readonly GameRunHud hud;
    private readonly RectTransform root;
    private readonly RectTransform layout;
    private readonly Image background;
    private readonly RectTransform streetArt;
    private readonly RawImage resultArt;
    private readonly ResultStreet resultStreet;
    private readonly Text caption;
    private readonly Text title;
    private readonly Text shadow;
    private readonly Text detail;
    private readonly Text score;
    private readonly Image primary;
    private readonly Text primaryLabel;
    private readonly Image secondary;
    private readonly RectTransform playButton;
    private bool showingResult;
    private bool selectTitle;
    private int openedFrame;

    internal bool IsOpen => root.gameObject.activeSelf;

    internal RunMenu(GameRunHud hud)
    {
        this.hud = hud;
        root = GameRunHud.MakeRect("Run Menu", hud.CanvasRoot, Center, Vector2.zero, Vector2.zero);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        background = root.gameObject.AddComponent<Image>();
        layout = GameRunHud.MakeRect("Menu Art", root, Center, new Vector2(1280, 720), Vector2.zero);
        streetArt = GameRunHud.MakeRect("Street Art", layout, Center, Vector2.zero, Vector2.zero);
        DrawStreet();
        resultStreet = GameRunHud.MakeRect("Result Street", layout, Center, new Vector2(6000, 4000), Vector2.zero)
            .gameObject.AddComponent<ResultStreet>();
        resultStreet.raycastTarget = false;
        resultArt = GameRunHud.MakeRect("Result Art", layout, Center, Vector2.zero, new Vector2(320, -18))
            .gameObject.AddComponent<RawImage>();
        resultArt.raycastTarget = false;
        caption = Label("Caption", 0, 222, 31, Gold);
        shadow = Label("Title Shadow", 4, 119, 88, Navy);
        title = Label("Title", 0, 126, 88, Paper);
        detail = Label("Details", 0, 18, 26, Paper);
        score = Label("Total", -280, 26, 48, Gold);

        playButton = GameRunHud.MakeRect("Start Button", layout, Center, new Vector2(336, 78), Vector2.zero);
        Panel("Shadow", 0, -5, 336, 78, Navy);
        Panel("Rim", 0, 0, 324, 80, Navy);
        Panel("Edge", 0, -2, 324, 66, new Color32(205, 107, 38, 255));
        primary = Panel("Play", 0, 2, 324, 62, Gold);
        Panel("Glint", 0, 32, 312, 5, Paper);
        for (int i = 0; i < 4; i++)
            Panel("Arrow", -127 + 6 * i, 2, 6, 30 - i * 8, Navy);
        primaryLabel = hud.MakeText("Play Label", playButton, new Vector2(-28, 3), new Vector2(160, 58), 33, Navy);
        primaryLabel.fontStyle = FontStyle.Bold;
        var key = Panel("Key", 98, 2, 100, 40, Navy);
        var keyLabel = hud.MakeText("Shortcut", key.transform, Vector2.zero, new Vector2(100, 40), 21, Paper);
        keyLabel.fontStyle = FontStyle.Bold;
        keyLabel.text = "ENTER";

        var backRect = GameRunHud.MakeRect("Back", layout, Center, new Vector2(336, 60), new Vector2(0, -253));
        secondary = backRect.gameObject.AddComponent<Image>();
        var back = hud.MakeText("Back Label", secondary.transform, Vector2.zero, new Vector2(330, 58), 25, Paper);
        back.text = "타이틀로   [Esc]";
        back.fontStyle = FontStyle.Bold;
        Hide();
    }

    private void DrawStreet()
    {
        Image Block(string name, int x, int y, int w, int h, Color color)
        {
            var rect = GameRunHud.MakeRect(name, streetArt, Center, new Vector2(w, h), new Vector2(x, y));
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        Block("Sun", 345, 92, 312, 224, Gold);
        Block("Sun Rim", 345, 92, 224, 312, Gold);
        Block("Sun Core", 345, 92, 280, 280, Gold);
        var clouds = GameRunHud.MakeRect("Clouds", streetArt, Center, new Vector2(1280, 720), Vector2.zero);
        clouds.gameObject.AddComponent<TitleClouds>().raycastTarget = false;
        var street = GameRunHud.MakeRect("Street", streetArt, Center, new Vector2(6000, 4000), Vector2.zero);
        street.gameObject.AddComponent<TitleStreet>().raycastTarget = false;

        Block("Stop Pole", 536, -66, 14, 418, Navy);
        Block("Stop Sign", 536, 100, 160, 110, Navy);
        Block("Stop Stripe", 536, 60, 160, 10, Gold);
        var stop = hud.MakeText("Destination", streetArt, new Vector2(536, 108), new Vector2(160, 55), 34, Paper);
        stop.fontStyle = FontStyle.Bold;
        stop.text = "국민대";
        Block("Foot Shadow", 294, -268, 220, 16, new Color32(117, 109, 109, 255));
        var character = Block("Koomini", 294, -77, 300, 380, Color.white);
        character.sprite = Resources.Load<Sprite>("Player/ArmsUp");
        character.preserveAspect = true;
    }

    internal void ShowTitle() => Show(null, false, false);

    internal void ShowResult(StageRun run, bool lost) => Show(run, true, lost);

    private void Show(StageRun run, bool result, bool lost)
    {
        showingResult = result;
        selectTitle = false;
        openedFrame = Time.frameCount;
        root.gameObject.SetActive(true);
        streetArt.gameObject.SetActive(!result);
        resultStreet.gameObject.SetActive(result);
        resultArt.gameObject.SetActive(result);
        background.color = result
            ? (lost ? new Color32(45, 41, 67, 255) : new Color32(36, 65, 94, 255))
            : new Color32(131, 207, 230, 255);
        if (result)
        {
            resultStreet.SetNight(lost);
            var texture = Resources.Load<Texture2D>(lost ? "GameOverKoomini" : "EndingKoomini");
            resultArt.texture = texture;
            resultArt.uvRect = lost ? new Rect(.23f, .15f, .59f, .66f) : new Rect(.27f, .23f, .53f, .51f);
            if (texture != null)
            {
                var crop = resultArt.uvRect;
                var size = new Vector2(texture.width * crop.width, texture.height * crop.height);
                resultArt.rectTransform.sizeDelta = size * Mathf.Min(530f / size.x, 490f / size.y);
            }
        }
        title.text = shadow.text = result ? (lost ? "게임 오버" : "게임 클리어") : "나의 하루";
        title.rectTransform.anchoredPosition = result ? new Vector2(-280, 126) : new Vector2(-240, 0);
        shadow.rectTransform.anchoredPosition = title.rectTransform.anchoredPosition + new Vector2(4, -7);
        caption.text = result
            ? (lost ? (run != null ? $"스테이지 {run.Stage}  ·  시간 초과" : "시간 초과") : "모든 스테이지 완료")
            : "";
        detail.text = result && run != null
            ? $"1단계  {run.ScoreFor(1):N0}점     2단계  {run.ScoreFor(2):N0}점     3단계  {run.ScoreFor(3):N0}점"
            : "";
        score.text = "";
        if (result && run != null)
            score.text = $"최종 점수  {run.TotalScore:N0}점";
        else if (result && !lost)
            score.text = "최종 점수  —";
        caption.rectTransform.anchoredPosition = new Vector2(-280, 222);
        detail.rectTransform.anchoredPosition = new Vector2(-280, -55);
        secondary.rectTransform.anchoredPosition = new Vector2(-280, -253);
        playButton.anchoredPosition = showingResult ? new Vector2(-280, -157) : new Vector2(-240, -146);
        primaryLabel.text = showingResult ? "다시 시작" : "게임 시작";
        secondary.gameObject.SetActive(showingResult);
        secondary.color = Navy;
        primary.color = Gold;
        Layout();
    }
    internal void Hide() => root.gameObject.SetActive(false);

    private void Layout()
    {
        float scale = Mathf.Min(root.rect.width / 1280f, root.rect.height / 720f);
        layout.localScale = Vector3.one * scale;
    }

    internal Command ReadCommand()
    {
        Layout();
        if (showingResult && openedFrame == Time.frameCount)
            return Command.None;

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (showingResult && keyboard.escapeKey.wasPressedThisFrame)
                return Command.Title;
            if (showingResult && keyboard.rKey.wasPressedThisFrame)
                return Command.Start;
            if (showingResult && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame))
                selectTitle = !selectTitle;
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                keyboard.spaceKey.wasPressedThisFrame)
                return selectTitle ? Command.Title : Command.Start;
        }

        var mouse = Mouse.current;
        if (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.wasPressedThisFrame))
        {
            var position = mouse.position.ReadValue();
            bool overStart = RectTransformUtility.RectangleContainsScreenPoint(playButton, position);
            bool overBack = showingResult && RectTransformUtility.RectangleContainsScreenPoint(secondary.rectTransform, position);
            if (overStart || overBack)
            {
                selectTitle = overBack;
                if (mouse.leftButton.wasPressedThisFrame)
                    return selectTitle ? Command.Title : Command.Start;
            }
        }
        primary.color = selectTitle ? Paper : Gold;
        secondary.color = selectTitle ? new Color32(55, 82, 125, 255) : Navy;
        return Command.None;
    }

    private Image Panel(string name, float x, float y, float width, float height, Color color)
    {
        var rect = GameRunHud.MakeRect(name, playButton, Center, new Vector2(width, height), new Vector2(x, y));
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text Label(string name, float x, float y, int size, Color color)
    {
        var label = hud.MakeText(name, layout, new Vector2(x, y), new Vector2(690, size * 1.6f), size, color);
        label.fontStyle = FontStyle.Bold;
        return label;
    }
}
