using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class CafeMap : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private RawImage page;
    [SerializeField] private RawImage flap;
    [SerializeField] private Texture firstFold;
    [SerializeField] private Texture secondFold;
    [SerializeField, Range(0.05f, 0.4f)] private float threshold = 0.15f;

    private Texture fullMap;
    private RectTransform frame;
    private bool dragging;
    public int FoldCount { get; private set; }
    public static bool IsCampusNear { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    internal static void ResetShortcut()
    {
        IsCampusNear = false;
    }

    private void Awake()
    {
        frame = (RectTransform)transform;
        fullMap = page.texture;
    }

    private void OnEnable()
    {
        FoldCount = 0;
        ShowPage();
    }

    private void ShowPage()
    {
        dragging = false;
        flap.gameObject.SetActive(false);
        page.texture = FoldCount == 0 ? fullMap : FoldCount == 1 ? firstFold : secondFold;
        SetRegion(page, new Rect(0, 0, 1, 1));
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (FoldCount >= 2 || data.button != PointerEventData.InputButton.Left)
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, data.pressPosition,
            data.pressEventCamera, out var point);
        Vector2 start = Rect.PointToNormalized(frame.rect, point);
        // The folded illustration has a wider dark margin than the full map.
        dragging = PaperBounds.Contains(start);
        if (dragging)
            GameAudio.Play("PaperRustle");
    }

    private Rect PaperBounds => FoldCount == 0
        ? new Rect(0.05f, 0.07f, 0.9f, 0.86f)
        : new Rect(0.24f, 0.2f, 0.52f, 0.6f);

    private Vector2 DragDistance(PointerEventData data)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, data.pressPosition,
            data.pressEventCamera, out var start);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, data.position,
            data.pressEventCamera, out var end);
        return (end - start) / frame.rect.size;
    }

    public void OnDrag(PointerEventData data)
    {
        if (!dragging)
            return;

        Vector2 delta = DragDistance(data);
        int axis = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? 0 : 1;
        Rect paper = PaperBounds;
        float travel = Mathf.Min(Mathf.Abs(delta[axis]), paper.size[axis]);
        float edge = delta[axis] > 0 ? paper.min[axis] : paper.max[axis];
        float crease = edge + Mathf.Sign(delta[axis]) * travel * 0.5f;
        Vector2 min = Vector2.zero;
        Vector2 max = Vector2.one;
        if (delta[axis] > 0)
            min[axis] = crease;
        else
            max[axis] = crease;
        SetRegion(page, Rect.MinMaxRect(min.x, min.y, max.x, max.y));

        // The reverse side extends from the crease to the dragged edge.
        Vector2 size = paper.size;
        size[axis] = travel * 0.5f;
        Vector2 origin = paper.min;
        origin[axis] = delta[axis] > 0 ? crease : crease - size[axis];
        flap.rectTransform.anchorMin = origin;
        flap.rectTransform.anchorMax = origin + size;
        flap.gameObject.SetActive(true);
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (!dragging || data.button != PointerEventData.InputButton.Left)
            return;

        Vector2 delta = DragDistance(data) / PaperBounds.size;
        if (Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) >= threshold)
        {
            FoldCount++;
            GameAudio.Play("PaperFold");
            if (FoldCount == 2)
                IsCampusNear = true;
        }
        ShowPage();
    }

    private static void SetRegion(RawImage image, Rect region)
    {
        image.rectTransform.anchorMin = region.min;
        image.rectTransform.anchorMax = region.max;
        image.uvRect = region;
    }
}
