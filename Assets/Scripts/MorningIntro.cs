using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class MorningIntro : MonoBehaviour
{
    private const int Width = 320;
    private const int Height = 180;
    private const int FramesPerSecond = 24;
    private const float Duration = 5.2f;
    private const int Ink = 0x15131d;
    private const int White = 0xfffefa;
    private const int Wood = 0x894c42;
    private const int LightWood = 0xd98f5d;

    private readonly Color32[] pixels = new Color32[Width * Height];
    private Texture2D texture;
    private RectTransform canvas;
    private RectTransform picture;
    private Text speech;
    private Image fade;
    private float elapsed;
    private int lastFrame = -1;

    internal static MorningIntro Create(GameRunHud hud)
    {
        Vector2 center = new(.5f, .5f);
        var root = GameRunHud.MakeRect("Morning Intro", hud.CanvasRoot, center, Vector2.zero, Vector2.zero);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.gameObject.AddComponent<Image>().color = new Color32(31, 26, 42, 255);

        var intro = root.gameObject.AddComponent<MorningIntro>();
        intro.canvas = root;
        intro.picture = GameRunHud.MakeRect("Bedroom", root, center, new Vector2(1280, 720), Vector2.zero);
        intro.texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        intro.picture.gameObject.AddComponent<RawImage>().texture = intro.texture;
        intro.speech = hud.MakeText("Morning Line", intro.picture, new Vector2(136, 273),
            new Vector2(604, 96), 42, new Color32(41, 35, 55, 255));
        intro.speech.fontStyle = FontStyle.Bold;
        intro.speech.text = "오늘 하루도 힘내보자!";
        var curtain = GameRunHud.MakeRect("Fade", root, center, Vector2.zero, Vector2.zero);
        curtain.anchorMin = Vector2.zero;
        curtain.anchorMax = Vector2.one;
        intro.fade = curtain.gameObject.AddComponent<Image>();
        intro.Draw();
        return intro;
    }

    internal bool Advance()
    {
        elapsed += Time.unscaledDeltaTime;
        var keys = Keyboard.current;
        if (elapsed > .25f && keys != null && (keys.enterKey.wasPressedThisFrame ||
            keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame))
            elapsed = Duration;

        Draw();
        return elapsed >= Duration;
    }

    private void Draw()
    {
        picture.localScale = Vector3.one * Mathf.Min(canvas.rect.width / 1280f, canvas.rect.height / 720f);
        float visibility = Mathf.Min(Mathf.Clamp01(elapsed / .4f), Mathf.Clamp01((Duration - elapsed) / .5f));
        fade.color = new Color(.09f, .07f, .13f, 1f - visibility);

        int frame = Mathf.FloorToInt(elapsed * FramesPerSecond);
        if (lastFrame == frame)
            return;

        lastFrame = frame;
        DrawRoom();
        DrawStudent();
        bool speaking = elapsed >= 2.05f;
        speech.enabled = speaking;
        if (speaking)
        {
            RoundedBox(111, 7, 170, 33, 6, 0xb47a60);
            RoundedBox(109, 5, 170, 33, 6, Ink);
            RoundedBox(111, 7, 166, 29, 5, White);
            for (int i = 0; i < 10; i++)
            {
                Box(186 + i, 38 + i, 11 - i, 1, Ink);
                if (i < 8) Box(188 + i, 36 + i, 7 - i, 1, White);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    private void DrawRoom()
    {
        Box(0, 0, Width, Height, 0xf4c693);
        for (int x = 0; x < Width; x += 14)
        {
            Box(x, 0, 2, 117, 0xeebc8a);
            for (int y = 6; y < 117; y += 20)
                Box(x + 6, y, 2, 2, 0xffd9a3);
        }
        Box(0, 0, Width, 4, 0xd29473);
        Box(0, 126, Width, 54, 0xcd8056);
        for (int y = 129; y < Height; y += 12)
        {
            Box(0, y, Width, 1, 0xb86c4d);
            for (int x = (y / 12 % 2) * 39; x < Width; x += 78)
                Box(x, y, 1, 12, 0xb86c4d);
        }
        Box(0, 117, Width, 10, Wood);
        Box(0, 117, Width, 3, LightWood);
        RoundedBox(112, 151, 164, 27, 12, 0x924645);
        RoundedBox(115, 152, 158, 24, 11, 0xf2b66e);
        RoundedBox(121, 154, 146, 20, 9, 0xc66150);
        for (int x = 135; x < 260; x += 12)
        {
            Box(x, 168, 5, 1, 0xf2b66e);
            Box(x + 2, 167, 1, 3, 0xf2b66e);
        }
        RoundedBox(101, 143, 192, 17, 6, 0xa4574c);
        RoundedBox(47, 150, 58, 10, 4, 0xa4574c);

        // Window, skyline and a pair of gathered curtains.
        Box(13, 12, 94, 82, Wood);
        Box(16, 15, 88, 76, White);
        Box(19, 18, 82, 70, 0x95dce6);
        Box(19, 36, 82, 18, 0xb4e6df);
        Box(19, 54, 82, 34, 0xffedbb);
        Disc(49, 45, 18, 0xffedbb);
        Disc(49, 45, 14, 0xfff6cd);
        RoundedBox(69, 33, 27, 4, 2, White);
        RoundedBox(74, 29, 13, 6, 2, White);
        RoundedBox(29, 26, 20, 3, 1, White);
        for (int i = 0; i < 8; i++)
        {
            int height = 10 + i * 7 % 16;
            Box(20 + i * 10, 88 - height, 9, height, 0xa6b9bb);
            Box(22 + i * 10, 91 - height, 4, 3, White);
            Box(20 + i * 10, 88 - height, 2, height, 0xc6d4c6);
            for (int row = 7; row < height - 1; row += 4)
                Box(23 + i * 10, 88 - height + row, 4, 2, 0x819daa);
        }
        Box(57, 16, 5, 74, White);
        Box(18, 49, 84, 4, White);
        Box(8, 91, 104, 6, Wood);
        Box(8, 91, 104, 3, White);
        for (int y = 8; y < 96; y++)
        {
            int fold = 8 + Mathf.Abs(62 - y) / 4 + Mathf.RoundToInt(2 * Mathf.Sin(elapsed * 2 + y * .04f));
            Box(7, y, fold, 1, 0xde7657);
            Box(9, y, fold / 2, 1, 0xf59966);
            Box(112 - fold, y, fold, 1, 0xde7657);
            Box(110 - fold, y, fold / 2, 1, 0xf59966);
            Box(6 + fold, y, 2, 1, 0xffc77d);
            Box(111 - fold, y, 2, 1, 0xffc77d);
        }
        Box(7, 59, 12, 4, 0xb55f46);
        Box(101, 59, 12, 4, 0xb55f46);
        Box(5, 6, 110, 3, Wood);

        // Wall shelf, textbooks and plant.
        Box(257, 72, 63, 4, 0xd79672);
        Box(254, 67, 66, 5, Wood);
        Box(254, 67, 66, 2, 0xe8a563);
        for (int i = 0; i < 5; i++)
        {
            int h = 14 + i * 5 % 8;
            Box(260 + i * 6, 67 - h, 5, h, i % 2 == 0 ? 0x466880 : 0xb0574b);
            Box(260 + i * 6, 63, 5, 2, White);
        }
        Disc(302, 50, 7, 0x467458);
        Disc(310, 48, 5, 0x73a267);
        Disc(305, 45, 4, 0x94b660);
        Disc(298, 49, 3, 0x779651);
        Box(298, 56, 14, 11, 0xb35549);
        Box(296, 56, 18, 3, 0xf3915f);

        // Bed frame and striped duvet.
        RoundedBox(104, 81, 179, 72, 6, Wood);
        RoundedBox(108, 85, 171, 47, 4, LightWood);
        Box(111, 85, 165, 2, 0xffbc79);
        for (int x = 116; x < 277; x += 18)
            Box(x, 88, 2, 24, 0xba6950);
        Box(107, 151, 9, 10, Wood);
        Box(269, 151, 9, 10, Wood);
        RoundedBox(102, 108, 183, 35, 5, White);
        for (int x = 111; x < 250; x += 96)
        {
            RoundedBox(x, 95, 65, 26, 6, 0xd39884);
            RoundedBox(x, 93, 65, 24, 6, 0xffe0bb);
            RoundedBox(x + 2, 94, 59, 16, 5, 0xfff1d6);
            Box(x + 5, 106, 6, 1, 0xf8d1ad);
        }
        RoundedBox(101, 118, 184, 30, 5, 0x496382);
        RoundedBox(101, 115, 184, 25, 5, 0x739ab0);
        for (int x = 112; x < 282; x += 16)
            Box(x, 116, 3, 23, 0x95b8be);
        Box(102, 121, 182, 3, 0xb9d3cc);
        Box(107, 144, 172, 1, 0x8499b0);
        RoundedBox(157, 125, 70, 19, 8, 0x4d6683);
        RoundedBox(165, 153, 52, 6, 3, 0x793d42);

        // Alarm clock on the bedside cabinet.
        Box(45, 120, 51, 37, Wood);
        Box(48, 124, 45, 26, LightWood);
        Box(67, 130, 7, 3, Wood);
        Box(42, 116, 57, 5, 0x9e5944);
        Disc(61, 103, 5, 0xb94e46);
        Disc(78, 103, 5, 0xb94e46);
        Disc(70, 107, 10, 0xbc4742);
        Disc(70, 107, 8, White);
        Box(69, 101, 2, 7, Ink);
        Box(66, 107, 4, 2, Ink);

        for (int y = 18; y < Height; y++)
        {
            int offset = (y - 18) * 4 / 5;
            Sunlight(26 + offset, y, 27);
            Sunlight(62 + offset, y, 36);
        }
        for (int i = 0; i < 20; i++)
        {
            int y = 32 + (i * 29 + (int)(elapsed * 5)) % 120;
            int x = 27 + (y - 18) * 4 / 5 + i * 17 % 69;
            Box(x, y, 2, 2, 0xfff1bb);
        }
    }

    private void DrawStudent()
    {
        float rise = Ease(.32f, 1.13f);
        float stretch = Ease(.83f, 1.95f) - Ease(3.08f, 4.16f);
        float settle = Mathf.Sin(Mathf.PI * Ease(4.04f, 4.54f));
        int lift = Mathf.RoundToInt(12 * rise + 6 * stretch - 2 * settle);
        int x = 190 + Mathf.RoundToInt(3 * stretch * Mathf.Sin(elapsed * 3));
        int y = 98 - lift;
        int shoulder = 112 - lift / 2;

        for (int side = -1; side <= 1; side += 2)
        {
            float delay = side == 1 ? .09f : 0;
            float reach = Ease(.83f + delay, 1.91f + delay) - Ease(3.08f + delay, 4.12f + delay);
            DrawArm(side, shoulder, reach);
            int foot = 190 + side * 12;
            RoundedBox(foot - 11, 134, 22, 22, 6, Ink);
            RoundedBox(foot - 9, 136, 18, 18, 5, 0xd6ced5);
            RoundedBox(foot - 9, 136, 17, 16, 4, White);
        }

        // Double-striped varsity hem, snap buttons and stitched K.
        RoundedBox(163, shoulder - 4, 54, 144 - shoulder, 6, Ink);
        RoundedBox(166, shoulder - 2, 48, 139 - shoulder, 4, 0x373443);
        Box(166, shoulder + 3, 3, 124 - shoulder, 0x625160);
        Box(210, shoulder + 2, 4, 129 - shoulder, 0x282735);
        Box(167, 130, 46, 2, White);
        Box(168, 135, 44, 2, White);
        Box(185, 108, 9, 22, 0x292835);
        for (int i = 0; i < 3; i++)
            Disc(190, 113 + i * 7, 2, White);
        Box(197, 114, 3, 12, White);
        Box(196, 114, 5, 2, White);
        Box(196, 124, 5, 2, White);
        Box(204, 114, 5, 2, White);
        Box(204, 124, 5, 2, White);
        for (int i = 0; i < 6; i++)
        {
            Box(199 + i, 119 - i, 3, 2, White);
            Box(199 + i, 119 + i, 3, 2, White);
        }

        // The mascot has a broad round head, solid eyes and a hand-drawn C nose.
        Disc(x, y, 31, Ink);
        Disc(x, y, 28, 0xe6dce1);
        Disc(x - 1, y - 1, 27, White);
        bool blink = elapsed < .69f || (elapsed > 1.42f && elapsed < 2.35f) ||
            (elapsed > 3.85f && elapsed < 3.98f);
        for (int side = -1; side <= 1; side += 2)
        {
            int eye = x + side * 16;
            if (blink)
            {
                Box(eye - 6, y + 3, 12, 3, Ink);
                Box(eye - 4, y + 2, 8, 2, Ink);
            }
            else
                Disc(eye, y + 3, 8, 0x090810);
        }

        // Keep the nose stroke open on the right, even with closed eyes.
        for (int i = 0; i <= 20; i++)
        {
            float a = i * Mathf.PI / 20f;
            int nx = x + 3 - Mathf.RoundToInt(9 * Mathf.Sin(a));
            int ny = y + 2 - Mathf.RoundToInt(8 * Mathf.Cos(a));
            Box(nx - 1, ny - 1, 3, 3, Ink);
        }
        Box(x - 6, y + 13, 3, 3, Ink);
        Box(x + 4, y + 13, 3, 3, Ink);
        Box(x - 4, y + 15, 9, 3, Ink);
        if (elapsed > 2.05f && elapsed < 3.72f && lastFrame % 7 < 4)
        {
            RoundedBox(x - 5, y + 14, 11, 7, 3, Ink);
            Box(x - 2, y + 18, 5, 2, 0xf08d79);
        }
    }

    private float Ease(float start, float end) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, elapsed));

    private void DrawArm(int side, int shoulder, float reach)
    {
        float swing = Mathf.Sin(reach * Mathf.PI);
        int handX = 190 + side * Mathf.RoundToInt(28 + 13 * reach + 18 * swing);
        int handY = Mathf.RoundToInt(Mathf.Lerp(126, 62, reach));
        int shoulderX = 190 + side * 20;
        for (int radius = 8; radius >= 5; radius -= 3)
        {
            int color = radius == 8 ? Ink : White;
            for (int step = 0; step <= 28; step++)
            {
                float t = step / 28f;
                int bend = Mathf.RoundToInt((10 - 6 * reach) * Mathf.Sin(t * Mathf.PI));
                Disc(Mathf.RoundToInt(Mathf.Lerp(shoulderX, handX, t)) + side * bend,
                    Mathf.RoundToInt(Mathf.Lerp(shoulder, handY, t)), radius, color);
            }
        }
        Disc(handX, handY, 8, Ink);
        Disc(handX, handY, 5, White);
    }

    private void Sunlight(int x, int y, int width)
    {
        int start = (Height - y - 1) * Width + x;
        for (int i = start; i < start + width; i++)
        {
            Color32 pixel = pixels[i];
            pixels[i] = new Color32((byte)((pixel.r * 3 + 255) / 4), (byte)((pixel.g * 3 + 239) / 4),
                (byte)((pixel.b * 3 + 158) / 4), 255);
        }
    }

    private void Disc(int x, int y, int radius, int color)
    {
        for (int row = -radius; row <= radius; row++)
        {
            int span = (int)Mathf.Sqrt(radius * radius - row * row);
            Box(x - span, y + row, span * 2 + 1, 1, color);
        }
    }

    private void RoundedBox(int x, int y, int width, int height, int bevel, int color)
    {
        for (int row = 0; row < height; row++)
        {
            int inset = Mathf.Max(0, bevel - Mathf.Min(row, height - row - 1));
            Box(x + inset, y + row, width - inset * 2, 1, color);
        }
    }

    private void Box(int x, int y, int width, int height, int color)
    {
        var tint = new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);
        int left = Mathf.Max(0, x);
        int right = Mathf.Min(Width, x + width);
        int bottom = Mathf.Min(Height, y + height);
        for (int row = Mathf.Max(0, y); row < bottom; row++)
        {
            int start = (Height - row - 1) * Width;
            for (int i = start + left; i < start + right; i++)
                pixels[i] = tint;
        }
    }

    private void OnDestroy()
    {
        if (texture != null)
            Destroy(texture);
    }
}
