using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BusRouteMap : MonoBehaviour, IInteractable
{
    private const int InkWidth = 512;
    private const int BrushRadius = 2;
    private static readonly Color32 InkColor = new(14, 13, 16, 255);
    private static readonly Color32 LabelColor = new(24, 38, 42, 255);

    [SerializeField] private string[] stops =
    {
        "길음역", "고개 입구", "시장 앞", "정릉 사거리", "국민대 앞"
    };
    [SerializeField] private UnityEvent onRouteConnected = new();
    [SerializeField] private Shader backdropBlurShader;
    [SerializeField] private ItemData marker;
    [SerializeField] private Texture2D routeArtwork;

    private bool[] markedStops;
    private int unmarkedMiddleStops;
    private FirstPersonRoom room;
    private FirstPersonView view;
    private Font font;
    private RawImage backdrop;
    private Material blurMaterial;
    private RenderTexture blurredMap;
    private Coroutine backdropCapture;
    private RectInt[] inkBounds;
    private Texture2D inkTexture;
    private Color32[] inkPixels;
    private RectTransform board;
    private Text status;
    private Vector2 previousPointer;
    private bool painting;

    public bool IsConnected => GameSession.DirectBus || (markedStops != null && unmarkedMiddleStops == 0);

    public void Interact(PlayerInteractor interactor)
    {
        if (!isActiveAndEnabled || backdropCapture != null || FirstPersonView.IsAnyOpen || routeArtwork == null || stops == null || stops.Length < 3)
            return;

        view = FirstPersonView.GetOrCreate();
        if (view == null)
            return;

        if (room == null)
        {
            markedStops = new bool[stops.Length];
            unmarkedMiddleStops = stops.Length - 2;
            BuildBoard();
        }

        backdropCapture = StartCoroutine(CaptureBackdrop(interactor));
    }

    private void Update()
    {
        if (view == null || !view.IsOpen || view.CurrentRoom != room)
            return;

        var mouse = Mouse.current;
        if (marker == null || Inventory.Instance.Selected != marker || mouse == null || !mouse.leftButton.isPressed)
        {
            painting = false;
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(board, mouse.position.ReadValue(), null, out var position))
        {
            painting = false;
            return;
        }

        Rect frame = board.rect;
        position = new Vector2(
            (position.x - frame.xMin) * inkTexture.width / frame.width,
            (position.y - frame.yMin) * inkTexture.height / frame.height);
        if (!painting || mouse.leftButton.wasPressedThisFrame)
        {
            painting = true;
            previousPointer = position;
            return;
        }

        Vector2 movement = position - previousPointer;
        if (movement.sqrMagnitude < 0.01f)
            return;

        PaintStroke(previousPointer, movement);
        previousPointer = position;
        GameAudio.Scribble(movement.magnitude / Mathf.Max(Time.unscaledDeltaTime, 0.001f) / inkTexture.width);
    }

    private void PaintStroke(Vector2 start, Vector2 movement)
    {
        bool wasConnected = IsConnected;
        bool painted = false;
        for (int stop = 1; stop < stops.Length - 1; stop++)
        {
            RectInt bounds = inkBounds[stop];
            float first = 0f;
            float last = 1f;
            if (!ClipStrokeAxis(start.x, movement.x, bounds.xMin, bounds.xMax, ref first, ref last)
                || !ClipStrokeAxis(start.y, movement.y, bounds.yMin, bounds.yMax, ref first, ref last))
                continue;

            Vector2 from = start + movement * first;
            Vector2 to = start + movement * last;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to)));
            for (int sample = 0; sample <= steps; sample++)
                StampInk(Vector2.Lerp(from, to, (float)sample / steps), bounds);

            painted = true;
            if (!markedStops[stop])
            {
                markedStops[stop] = true;
                unmarkedMiddleStops--;
            }
        }

        if (painted)
        {
            inkTexture.SetPixels32(inkPixels);
            inkTexture.Apply(false);
        }

        if (!wasConnected && IsConnected)
        {
            status.gameObject.SetActive(true);
            GameSession.ConnectBusRoute();
            onRouteConnected.Invoke();
        }
    }

    private void StampInk(Vector2 center, RectInt bounds)
    {
        int x = Mathf.Clamp(Mathf.FloorToInt(center.x), bounds.xMin, bounds.xMax - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(center.y), bounds.yMin, bounds.yMax - 1);
        for (int dy = -BrushRadius; dy <= BrushRadius; dy++)
        {
            for (int dx = -BrushRadius; dx <= BrushRadius; dx++)
            {
                var pixel = new Vector2Int(x + dx, y + dy);
                if (dx * dx + dy * dy <= BrushRadius * BrushRadius && bounds.Contains(pixel))
                    inkPixels[pixel.y * inkTexture.width + pixel.x] = InkColor;
            }
        }
    }

    private static bool ClipStrokeAxis(float start, float delta, float min, float max, ref float first, ref float last)
    {
        if (Mathf.Approximately(delta, 0f))
            return start >= min && start <= max;

        float a = (min - start) / delta;
        float b = (max - start) / delta;
        first = Mathf.Max(first, Mathf.Min(a, b));
        last = Mathf.Min(last, Mathf.Max(a, b));
        return first <= last;
    }

    private void OnDisable() => Close();

    private void OnDestroy()
    {
        if (room != null)
            Destroy(room.gameObject);
        if (blurMaterial != null)
            Destroy(blurMaterial);
        if (font != null)
            Destroy(font);
        if (inkTexture != null)
            Destroy(inkTexture);
    }

    private void Close()
    {
        painting = false;
        if (backdropCapture != null)
        {
            StopCoroutine(backdropCapture);
            backdropCapture = null;
        }
        if (view != null)
        {
            view.Closed -= Close;
            if (view.CurrentRoom == room)
                view.Close();
        }
        if (blurredMap != null)
        {
            if (backdrop != null)
                backdrop.texture = null;
            RenderTexture.ReleaseTemporary(blurredMap);
            blurredMap = null;
        }
    }

    private IEnumerator CaptureBackdrop(PlayerInteractor interactor)
    {
        yield return new WaitForEndOfFrame();

        if (view == null || view.IsOpen || interactor == null)
        {
            backdropCapture = null;
            yield break;
        }

        if (backdropBlurShader != null && backdropBlurShader.isSupported)
        {
            if (blurMaterial == null)
                blurMaterial = new Material(backdropBlurShader);

            int width = Mathf.Max(1, Screen.width / 2);
            int height = Mathf.Max(1, Screen.height / 2);
            var frame = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            var downsampled = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var horizontal = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var previousTarget = RenderTexture.active;
            try
            {
                ScreenCapture.CaptureScreenshotIntoRenderTexture(frame);
                frame.filterMode = FilterMode.Bilinear;
                downsampled.filterMode = FilterMode.Bilinear;
                downsampled.wrapMode = TextureWrapMode.Clamp;
                horizontal.filterMode = FilterMode.Bilinear;
                horizontal.wrapMode = TextureWrapMode.Clamp;
                Graphics.Blit(frame, downsampled);

                blurredMap = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
                blurredMap.filterMode = FilterMode.Bilinear;
                blurMaterial.SetVector("_BlurStep", new Vector4(3f / width, 0f, 0f, 0f));
                Graphics.Blit(downsampled, horizontal, blurMaterial);
                blurMaterial.SetVector("_BlurStep", new Vector4(0f, 3f / height, 0f, 0f));
                Graphics.Blit(horizontal, blurredMap, blurMaterial);
                backdrop.texture = blurredMap;
                backdrop.enabled = true;
            }
            finally
            {
                RenderTexture.active = previousTarget;
                RenderTexture.ReleaseTemporary(horizontal);
                RenderTexture.ReleaseTemporary(downsampled);
                RenderTexture.ReleaseTemporary(frame);
            }
        }

        backdropCapture = null;
        view.Closed += Close;
        view.Open(room, interactor);
    }

    private void BuildBoard()
    {
        font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Gulim" }, 28);

        room = new GameObject("Bus Route Close-Up", typeof(RectTransform), typeof(FirstPersonRoom)).GetComponent<FirstPersonRoom>();
        room.transform.SetParent(transform, false);

        backdrop = new GameObject("Blurred Map", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        backdrop.raycastTarget = false;
        backdrop.enabled = false;
        var background = backdrop.rectTransform;
        background.SetParent(room.transform, false);
        background.anchorMin = Vector2.zero;
        background.anchorMax = Vector2.one;
        background.offsetMin = Vector2.zero;
        background.offsetMax = Vector2.zero;
        room.Configure(false, background);

        var shade = new GameObject("Shade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        Place(shade.rectTransform, background, Vector2.zero, Vector2.one);
        shade.color = new Color32(12, 20, 29, 95);
        shade.raycastTarget = false;

        var available = new GameObject("Board Area", typeof(RectTransform)).GetComponent<RectTransform>();
        Place(available, background, new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.96f));
        var artwork = new GameObject("Route Sign", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter))
            .GetComponent<RawImage>();
        board = artwork.rectTransform;
        board.SetParent(available, false);
        artwork.texture = routeArtwork;
        artwork.raycastTarget = false;
        var fit = artwork.GetComponent<AspectRatioFitter>();
        fit.aspectRatio = (float)routeArtwork.width / routeArtwork.height;
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        int inkHeight = Mathf.RoundToInt(InkWidth / fit.aspectRatio);
        inkTexture = new Texture2D(InkWidth, inkHeight, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        inkPixels = new Color32[InkWidth * inkHeight];
        inkTexture.SetPixels32(inkPixels);
        inkTexture.Apply(false);
        inkBounds = new RectInt[stops.Length];

        // The five printed label boxes form one fixed row in the illustration.
        for (int i = 0; i < stops.Length; i++)
        {
            float center = Mathf.Lerp(0.142f, 0.858f, (float)i / (stops.Length - 1));
            float halfWidth = Mathf.Min(0.081f, 0.35f / (stops.Length - 1));
            var min = new Vector2(center - halfWidth, 0.351f);
            var max = new Vector2(center + halfWidth, 0.459f);
            AddLabel("Stop Name", stops[i], min, max, 37);
            int left = Mathf.CeilToInt(min.x * InkWidth);
            int bottom = Mathf.CeilToInt(min.y * inkHeight);
            inkBounds[i] = new RectInt(left, bottom,
                Mathf.FloorToInt(max.x * InkWidth) - left, Mathf.FloorToInt(max.y * inkHeight) - bottom);
        }

        var ink = new GameObject("Marker Strokes", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        Place(ink.rectTransform, board, Vector2.zero, Vector2.one);
        ink.texture = inkTexture;
        ink.raycastTarget = false;
        status = AddLabel("Connection Status", "직결 완료\n버스 탑승", new Vector2(0.80f, 0.122f), new Vector2(0.918f, 0.225f), 25);
        status.gameObject.SetActive(IsConnected);
        room.gameObject.SetActive(false);
    }

    private Text AddLabel(string name, string value, Vector2 min, Vector2 max, int fontSize)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        Place(label.rectTransform, board, min, max);
        label.font = font;
        label.fontSize = fontSize;
        label.fontStyle = FontStyle.Bold;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 10;
        label.resizeTextMaxSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = LabelColor;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private static void Place(RectTransform rect, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
