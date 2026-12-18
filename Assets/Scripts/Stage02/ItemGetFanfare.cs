using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// "Ta-da!" moment when the player gets something big: the screen dims, the item rises over the
/// player's head with spinning light rays and sparkles, a short jingle plays, and a box at the
/// bottom says what you got. F / Enter / Space / click closes it.
/// </summary>
public sealed class ItemGetFanfare : MonoBehaviour
{
    /// <summary>Tests: no animation time.</summary>
    public static bool Instant { get; set; }
    public static ItemGetFanfare Current { get; private set; }
    public static bool IsOpen => Current != null;

    public string Title { get; private set; }
    public string Subtitle { get; private set; }
    public bool IsReady { get; private set; }

    private Action onClosed;
    private PlayerInputHandler lockedInput;
    private PlayerMovement lockedMovement;
    private bool movementWasLocked;
    private bool closeRequested;

    // The player's "holding it up" pose.
    private SpriteRenderer poseRenderer;
    private Sprite poseOldSprite;
    private Behaviour[] pausedAnimation;
    private Transform poseVisual;
    private Vector3 poseVisualHome;

    private Image dim;
    private RectTransform rays;
    private RectTransform rays2;
    private RectTransform item;
    private CanvasGroup box;
    private Text arrow;
    private RectTransform[] sparkles;

    public static ItemGetFanfare Play(PlayerInteractor player, Sprite icon, string itemName, string subtitle, Action closed = null)
    {
        if (Current != null)
            Current.Finish();
        var go = new GameObject("ItemGetFanfare");
        var fanfare = go.AddComponent<ItemGetFanfare>();
        fanfare.Title = $"{itemName}{Object(itemName)} 얻었다!";
        fanfare.Subtitle = subtitle;
        fanfare.onClosed = closed;
        Current = fanfare;
        fanfare.Lock(player);
        fanfare.Build(player, icon, itemName, subtitle);
        fanfare.StartCoroutine(fanfare.Show());
        return fanfare;
    }

    /// <summary>을 or 를, whichever fits after <paramref name="word"/>.</summary>
    public static string Object(string word)
    {
        if (string.IsNullOrEmpty(word))
            return "을(를)";
        char last = word[word.Length - 1];
        if (last < '가' || last > '힣')
            return "을(를)";
        return (last - '가') % 28 != 0 ? "을" : "를";
    }

    /// <summary>Same as pressing F once it's all shown.</summary>
    public void Confirm() => closeRequested = true;

    private void Lock(PlayerInteractor player)
    {
        if (player == null)
            return;
        lockedInput = player.GetComponent<PlayerInputHandler>();
        if (lockedInput != null)
            lockedInput.SetMovementLocked(true);
        lockedMovement = player.GetComponent<PlayerMovement>();
        if (lockedMovement != null)
            lockedMovement.SetMoveInput(Vector2.zero);
        StrikePose(player.transform);
    }

    /// <summary>The player is showing the arms-up pose right now.</summary>
    public bool IsPosing => poseRenderer != null && poseRenderer.sprite != poseOldSprite;

    // Stop the walk/idle animation and raise both arms (Resources/Player/ArmsUp).
    private void StrikePose(Transform player)
    {
        Sprite pose = Resources.Load<Sprite>("Player/ArmsUp");
        var animator = player.GetComponentInChildren<Animator>();
        poseRenderer = player.GetComponentInChildren<SpriteRenderer>();
        if (pose == null || poseRenderer == null)
            return;

        var paused = new System.Collections.Generic.List<Behaviour>();
        if (animator != null && animator.enabled)
        {
            animator.enabled = false;
            paused.Add(animator);
        }
        var spriteAnimator = player.GetComponentInChildren<PlayerSpriteAnimator>();
        if (spriteAnimator != null && spriteAnimator.enabled)
        {
            spriteAnimator.enabled = false;
            paused.Add(spriteAnimator);
        }
        pausedAnimation = paused.ToArray();
        poseOldSprite = poseRenderer.sprite;
        poseRenderer.sprite = pose;
        poseVisual = poseRenderer.transform;
        poseVisualHome = poseVisual.localPosition;
    }

    private void EndPose()
    {
        if (poseRenderer != null)
        {
            poseRenderer.sprite = poseOldSprite;
            poseVisual.localPosition = poseVisualHome;
        }
        if (pausedAnimation != null)
            foreach (Behaviour b in pausedAnimation)
                if (b != null)
                    b.enabled = true;
        poseRenderer = null;
        pausedAnimation = null;
    }

    private void Update()
    {
        if (!IsReady)
            return;
        Keyboard kb = Keyboard.current;
        bool pressed = kb != null && (kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
        pressed |= Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (pressed)
            closeRequested = true;

        float t = Time.unscaledTime;
        if (rays != null)
        {
            rays.localRotation = Quaternion.Euler(0, 0, t * 18f);
            rays2.localRotation = Quaternion.Euler(0, 0, -t * 11f);
        }
        if (arrow != null)
            arrow.rectTransform.anchoredPosition = new Vector2(0f, 14f + Mathf.Abs(Mathf.Sin(t * 5f)) * 8f);
        for (int i = 0; i < sparkles.Length; i++)
        {
            float k = t * 1.3f + i * 1.05f;
            float r = 150f + 30f * Mathf.Sin(k * 1.7f);
            sparkles[i].anchoredPosition = item.anchoredPosition + new Vector2(Mathf.Cos(k), Mathf.Sin(k)) * r;
            float s = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 4f + i));
            sparkles[i].localScale = Vector3.one * s;
        }
    }

    private IEnumerator Show()
    {
        PlayJingle();
        Vector2 itemTop = item.anchoredPosition;
        Vector2 itemStart = itemTop - new Vector2(0f, 120f);

        yield return Tween(0.25f, k => dim.color = new Color(0f, 0f, 0f, 0.45f * k));
        yield return Tween(0.45f, k =>
        {
            float e = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f); // overshoot
            item.anchoredPosition = Vector2.LerpUnclamped(itemStart, itemTop, e);
            item.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, e);
            rays.localScale = rays2.localScale = Vector3.one * k;
            if (poseVisual != null)
                poseVisual.localPosition = poseVisualHome + poseVisual.parent.InverseTransformVector(
                    new Vector3(0f, 0f, Mathf.Sin(k * Mathf.PI) * 0.25f)); // hop up the screen
        });
        item.anchoredPosition = itemTop;
        item.localScale = Vector3.one;
        foreach (var s in sparkles)
            s.gameObject.SetActive(true);
        yield return Tween(0.2f, k => box.alpha = k);
        IsReady = true;
        arrow.enabled = true;

        if (!Instant)
            yield return new WaitForSecondsRealtime(0.3f);
        closeRequested = false;
        while (!closeRequested)
            yield return null;

        arrow.enabled = false;
        yield return Tween(0.25f, k =>
        {
            box.alpha = 1f - k;
            dim.color = new Color(0f, 0f, 0f, 0.45f * (1f - k));
            item.localScale = rays.localScale = rays2.localScale = Vector3.one * (1f - k);
        });
        Finish();
    }

    private void Finish()
    {
        if (Current == this)
            Current = null;
        EndPose();
        if (lockedInput != null)
            lockedInput.SetMovementLocked(false);
        lockedInput = null;
        Action done = onClosed;
        onClosed = null;
        Destroy(gameObject);
        done?.Invoke();
    }

    private void OnDestroy()
    {
        EndPose();
        if (Current == this)
            Current = null;
    }

    private IEnumerator Tween(float duration, Action<float> step)
    {
        if (Instant)
        {
            step(1f);
            yield break;
        }
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            step(Mathf.Clamp01(t / duration));
            yield return null;
        }
        step(1f);
    }

    // ---------- screen ----------

    private void Build(PlayerInteractor player, Sprite icon, string itemName, string subtitle)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        dim = NewImage("Dim", transform, null, new Color(0, 0, 0, 0));
        Stretch(dim.rectTransform);

        // Where the player's head is on screen (falls back to the middle).
        Vector2 head = new Vector2(0f, 60f);
        Camera cam = Camera.main;
        if (player != null && cam != null)
        {
            Vector3 vp = cam.WorldToViewportPoint(player.transform.position);
            head = new Vector2((vp.x - 0.5f) * 1920f, (vp.y - 0.5f) * 1080f);
        }
        Vector2 itemPos = head + new Vector2(0f, 170f);
        itemPos.y = Mathf.Min(itemPos.y, 230f); // keep it clear of the top HUD

        Sprite raySprite = RaySprite();
        rays = NewImage("Rays", transform, raySprite, new Color(1f, 0.96f, 0.75f, 0.85f)).rectTransform;
        Center(rays, itemPos, new Vector2(620f, 620f));
        rays.localScale = Vector3.zero;
        rays2 = NewImage("Rays2", transform, raySprite, new Color(1f, 0.85f, 0.5f, 0.5f)).rectTransform;
        Center(rays2, itemPos, new Vector2(480f, 480f));
        rays2.localScale = Vector3.zero;

        var itemImage = NewImage("Item", transform, icon, Color.white);
        itemImage.preserveAspect = true;
        item = itemImage.rectTransform;
        float aspect = icon != null ? icon.rect.width / icon.rect.height : 1.3f;
        Center(item, itemPos, new Vector2(300f, 300f / aspect));

        Sprite star = StarSprite();
        sparkles = new RectTransform[6];
        for (int i = 0; i < sparkles.Length; i++)
        {
            sparkles[i] = NewImage("Sparkle", transform, star, new Color(1f, 1f, 0.85f, 0.95f)).rectTransform;
            Center(sparkles[i], itemPos, new Vector2(34f, 34f));
            sparkles[i].gameObject.SetActive(false);
        }

        // Message box at the bottom.
        var boxImage = NewImage("Box", transform, null, new Color(0.08f, 0.08f, 0.1f, 0.9f));
        var boxRect = boxImage.rectTransform;
        boxRect.anchorMin = boxRect.anchorMax = new Vector2(0.5f, 0f);
        boxRect.pivot = new Vector2(0.5f, 0f);
        boxRect.anchoredPosition = new Vector2(0f, 50f);
        boxRect.sizeDelta = new Vector2(1060f, 190f);
        var outline = boxImage.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.75f, 0.72f, 0.6f, 0.9f);
        outline.effectDistance = new Vector2(3f, -3f);
        box = boxImage.gameObject.AddComponent<CanvasGroup>();
        box.alpha = 0f;

        var title = NewText(boxRect, font, $"<color=#FF7BA9>{itemName}</color>{Object(itemName)} 얻었다!", 50, Color.white);
        title.rectTransform.anchoredPosition = new Vector2(0f, 40f);
        var sub = NewText(boxRect, font, subtitle, 36, new Color(0.85f, 0.85f, 0.8f));
        sub.rectTransform.anchoredPosition = new Vector2(0f, -22f);
        arrow = NewText(boxRect, font, "▼", 30, new Color(1f, 0.82f, 0.4f));
        arrow.rectTransform.anchorMin = arrow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        arrow.rectTransform.sizeDelta = new Vector2(60f, 40f);
        arrow.enabled = false;
    }

    private static Text NewText(RectTransform parent, Font font, string text, int size, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.raycastTarget = false;
        t.text = text;
        t.rectTransform.sizeDelta = new Vector2(1000f, 70f);
        return t;
    }

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Center(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // Soft light rays fanning out from the middle.
    private static Sprite RaySprite()
    {
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var c = new Vector2(n / 2f, n / 2f);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            Vector2 d = new Vector2(x + 0.5f, y + 0.5f) - c;
            float r = d.magnitude / (n / 2f);
            float ang = Mathf.Atan2(d.y, d.x);
            float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 6f)), 6f); // 12 rays
            float a = ray * Mathf.Clamp01(1f - r) + Mathf.Clamp01(1f - r * 2.2f) * 0.8f;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    // A small four-pointed twinkle.
    private static Sprite StarSprite()
    {
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float dx = Mathf.Abs(x + 0.5f - n / 2f) / (n / 2f), dy = Mathf.Abs(y + 0.5f - n / 2f) / (n / 2f);
            float a = Mathf.Clamp01(1f - (dx * 6f * dy + dx + dy) * 0.9f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    // A short rising "ta-da" arpeggio, made on the spot (no sound file needed).
    private void PlayJingle()
    {
        if (Instant)
            return;
        const int rate = 44100;
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f }; // C E G C
        float step = 0.11f, hold = 0.7f;
        int length = (int)(rate * (step * notes.Length + hold));
        var data = new float[length];
        for (int n = 0; n < notes.Length; n++)
        {
            int start = (int)(rate * step * n);
            bool last = n == notes.Length - 1;
            int dur = (int)(rate * (last ? hold : step * 1.6f));
            for (int i = 0; i < dur && start + i < length; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * (last ? 3.5f : 9f)) * Mathf.Clamp01(t * 200f);
                // soft bell-like tone (sine + a little octave), not a harsh square
                float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * t) * 0.8f + Mathf.Sin(2f * Mathf.PI * notes[n] * 2f * t) * 0.15f;
                data[start + i] += wave * env * 0.115f;
            }
        }
        var clip = AudioClip.Create("ItemGet", length, 1, rate, false);
        clip.SetData(data, 0);
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;
        source.ignoreListenerPause = true;
        source.Play();
    }
}
