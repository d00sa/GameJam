using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BusRouteMap : MonoBehaviour, IInteractable
{
    private const int NoSelection = -1;
    private const float RouteWidth = 864f;

    private static readonly Color32 BoardColor = new(28, 45, 58, 255);
    private static readonly Color32 StopColor = new(43, 65, 82, 255);
    private static readonly Color32 EndpointColor = new(49, 83, 82, 255);
    private static readonly Color32 RouteColor = new(112, 224, 195, 255);
    private static readonly Color32 TextColor = new(243, 250, 248, 255);

    [SerializeField] private string[] stops =
    {
        "길음역", "고개 입구", "시장 앞", "정릉 사거리", "국민대 앞"
    };
    [SerializeField] private UnityEvent onRouteConnected = new();
    [SerializeField] private Shader backdropBlurShader;

    private bool[] removed;
    private int remaining;
    private int selection = NoSelection;
    private Canvas canvas;
    private Font font;
    private RawImage backdrop;
    private Material blurMaterial;
    private RenderTexture blurredMap;
    private Coroutine backdropCapture;
    private Image[] stopCards;
    private Image[] stopPoints;
    private RectTransform routeLine;
    private Text status;
    private RectTransform closeArea;
    private PlayerInputHandler suspendedInput;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private bool isOpen;

    public bool IsConnected => removed != null && remaining == 2;

    public void Interact(PlayerInteractor interactor)
    {
        if (!isActiveAndEnabled || isOpen || stops == null || stops.Length < 3)
            return;

        if (canvas == null)
        {
            removed = new bool[stops.Length];
            remaining = stops.Length;
            BuildBoard();
        }

        isOpen = true;
        if (interactor.TryGetComponent(out PlayerInputHandler input) && input.enabled)
        {
            suspendedInput = input;
            input.enabled = false;
        }

        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        UpdateBoard();
        backdropCapture = StartCoroutine(CaptureBackdrop());
    }

    private void Update()
    {
        if (!isOpen)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        if (!canvas.gameObject.activeSelf)
            return;

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            Vector2 point = mouse.position.ReadValue();
            if (RectTransformUtility.RectangleContainsScreenPoint(closeArea, point))
            {
                Close();
                return;
            }

            selection = NoSelection;
            for (int i = 1; i < stops.Length - 1; i++)
            {
                if (!removed[i] && RectTransformUtility.RectangleContainsScreenPoint(stopCards[i].rectTransform, point))
                {
                    selection = i;
                    break;
                }
            }
        }

        if (selection != NoSelection && keyboard != null && keyboard.backspaceKey.wasPressedThisFrame)
        {
            removed[selection] = true;
            remaining--;
            selection = NoSelection;
            UpdateBoard();
            if (IsConnected)
                onRouteConnected.Invoke();
        }
    }

    private void OnDisable() => Close();

    private void OnDestroy()
    {
        if (canvas != null)
            Destroy(canvas.gameObject);
        if (blurMaterial != null)
            Destroy(blurMaterial);
        if (font != null)
            Destroy(font);
    }

    private void Close()
    {
        if (!isOpen)
            return;

        isOpen = false;
        selection = NoSelection;
        if (backdropCapture != null)
        {
            StopCoroutine(backdropCapture);
            backdropCapture = null;
        }
        if (canvas != null)
            canvas.gameObject.SetActive(false);
        if (blurredMap != null)
        {
            if (backdrop != null)
                backdrop.texture = null;
            RenderTexture.ReleaseTemporary(blurredMap);
            blurredMap = null;
        }
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;

        var input = suspendedInput;
        suspendedInput = null;
        if (input != null)
            input.enabled = true;
    }

    private IEnumerator CaptureBackdrop()
    {
        yield return new WaitForEndOfFrame();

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
        canvas.gameObject.SetActive(true);
    }

    private void BuildBoard()
    {
        font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Gulim" }, 28);

        var overlay = new GameObject("Bus Route Close-Up", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        SceneManager.MoveGameObjectToScene(overlay, gameObject.scene);
        canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1280f, 720f);

        backdrop = new GameObject("Blurred Map", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        backdrop.raycastTarget = false;
        backdrop.enabled = false;
        var background = backdrop.rectTransform;
        background.SetParent(overlay.transform, false);
        background.anchorMin = Vector2.zero;
        background.anchorMax = Vector2.one;
        background.offsetMin = Vector2.zero;
        background.offsetMax = Vector2.zero;

        var shade = AddImage("Shade", background, Vector2.zero, Vector2.zero, new Color32(12, 20, 29, 95)).rectTransform;
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;

        var board = AddImage("Route Sign", background, Vector2.zero, new Vector2(1080f, 414f), BoardColor).rectTransform;
        AddImage("Header Rule", board, new Vector2(0f, 94f), new Vector2(960f, 2f), StopColor);
        AddLabel("Heading", board, "길음역 버스 노선도", new Vector2(-245f, 139f), new Vector2(470f, 60f), 36, TextAnchor.MiddleLeft);
        var close = AddImage("Close Button", board, new Vector2(412f, 139f), new Vector2(136f, 48f), StopColor);
        closeArea = close.rectTransform;
        AddLabel("Close", closeArea, "닫기  Esc", Vector2.zero, closeArea.sizeDelta, 22, TextAnchor.MiddleCenter);

        routeLine = AddImage("Route Line", board, new Vector2(0f, 25f), new Vector2(RouteWidth, 6f), RouteColor).rectTransform;
        status = AddLabel("Connection Status", board, "직결 완료   ·   국민대 입구가 왼쪽 보도 끝에 생겼습니다",
            new Vector2(0f, -139f), new Vector2(960f, 56f), 24, TextAnchor.MiddleCenter);
        status.color = RouteColor;

        stopCards = new Image[stops.Length];
        stopPoints = new Image[stops.Length];
        float cardWidth = Mathf.Min(150f, RouteWidth / (stops.Length - 1) - 12f);
        for (int i = 0; i < stops.Length; i++)
        {
            var size = new Vector2(cardWidth, 62f);
            stopPoints[i] = AddImage("Stop Point", board, Vector2.zero, new Vector2(19f, 19f), RouteColor);
            stopCards[i] = AddImage("Stop Card", board, Vector2.zero, size, StopColor);
            AddLabel("Stop Name", stopCards[i].transform, stops[i], Vector2.zero, size, 22, TextAnchor.MiddleCenter);
        }

        overlay.SetActive(false);
    }

    private void UpdateBoard()
    {
        int visibleIndex = 0;
        for (int i = 0; i < stops.Length; i++)
        {
            var card = stopCards[i];
            var point = stopPoints[i];
            card.gameObject.SetActive(!removed[i]);
            point.gameObject.SetActive(!removed[i]);
            if (removed[i])
                continue;

            float x = Mathf.Lerp(-RouteWidth / 2f, RouteWidth / 2f, (float)visibleIndex / (remaining - 1));
            visibleIndex++;
            bool endpoint = i == 0 || i == stops.Length - 1;
            card.rectTransform.anchoredPosition = new Vector2(x, -37f);
            point.rectTransform.anchoredPosition = new Vector2(x, 25f);
            card.color = endpoint ? EndpointColor : StopColor;
        }

        routeLine.sizeDelta = new Vector2(RouteWidth, IsConnected ? 10f : 6f);
        status.gameObject.SetActive(IsConnected);
    }

    private static Image AddImage(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        Place(image.rectTransform, parent, position, size);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text AddLabel(string name, Transform parent, string value, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        Place(label.rectTransform, parent, position, size);
        label.font = font;
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.color = TextColor;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private static void Place(RectTransform rect, Transform parent, Vector2 position, Vector2 size)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
