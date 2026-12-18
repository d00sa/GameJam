using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The lunch at the end of Stage 2: the dish floats and glows; press F next to it and
/// it's yours, with a big "item get" moment (<see cref="ItemGetFanfare"/>).
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class FoodReward : MonoBehaviour, IInteractable
{
    [SerializeField] private Sprite foodSprite;
    [SerializeField] private string foodName = "파인애플볶음밥";
    [TextArea(1, 2)]
    [SerializeField] private string subtitle = "드디어… 점심을 먹을 수 있다!";
    [SerializeField, Min(0.1f)] private float width = 1.6f;
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 2.2f;
    [SerializeField] private int sortingOrder = 20;
    [SerializeField] private UnityEvent onTaken = new UnityEvent();

    private Transform dish;
    private SpriteRenderer glow;
    private Vector3 dishHome;
    private ItemData item;

    public bool IsTaken { get; private set; }
    public string FoodName => foodName;
    public ItemData Item => item;
    public UnityEvent OnTaken => onTaken;

    private void Awake()
    {
        if (foodSprite == null)
            foodSprite = Resources.Load<Sprite>("Food/PineappleFriedRice");
        item = ScriptableObject.CreateInstance<ItemData>();
        item.Configure(foodName, foodSprite, subtitle);
        Build();
    }

    private void Build()
    {
        // Lie flat like the other sprites (the camera looks straight down).
        var visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);
        visual.localRotation = Quaternion.Euler(90f, 0f, 0f);
        visual.localPosition = new Vector3(0f, 0.6f, 0f);

        float scale = foodSprite != null ? width / foodSprite.bounds.size.x : 1f;

        glow = MakeSprite("Glow", visual, SoftCircle(), new Color(1f, 0.93f, 0.55f, 0.45f), sortingOrder - 2);
        glow.transform.localScale = Vector3.one * width * 1.5f;

        var shadow = MakeSprite("Shadow", visual, SoftCircle(), new Color(0f, 0f, 0f, 0.35f), sortingOrder - 1);
        shadow.transform.localScale = new Vector3(width * 0.8f, width * 0.25f, 1f);
        shadow.transform.localPosition = new Vector3(0f, -width * 0.38f, 0.01f);

        var food = MakeSprite("Dish", visual, foodSprite, Color.white, sortingOrder);
        food.transform.localScale = Vector3.one * scale;
        dish = food.transform;
        dishHome = dish.localPosition;
    }

    private void Update()
    {
        if (IsTaken || dish == null)
            return;
        float t = Time.time;
        // In the flat visual, +Y is "up the screen".
        dish.localPosition = dishHome + new Vector3(0f, Mathf.Sin(t * bobSpeed) * bobHeight, 0f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f);
        glow.color = new Color(1f, 0.93f, 0.55f, 0.25f + 0.25f * pulse);
        glow.transform.localScale = Vector3.one * width * (1.35f + 0.15f * pulse);
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (IsTaken || ItemGetFanfare.IsOpen || GameSession.GameplayBlocked)
            return;
        IsTaken = true;
        transform.Find("Visual").gameObject.SetActive(false);
        GetComponent<Collider>().enabled = false;

        ItemGetFanfare.Play(interactor, foodSprite, foodName, subtitle, () =>
        {
            if (GameSession.GameplayBlocked)
                return;
            Inventory.Instance.Add(item);
            onTaken.Invoke();
            GameSession.CompleteLunch();
        });
    }

    private static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    private static Sprite softCircle;

    private static Sprite SoftCircle()
    {
        if (softCircle != null)
            return softCircle;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
            float a = Mathf.Clamp01(1f - d);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
        }
        tex.Apply();
        softCircle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return softCircle;
    }
}
