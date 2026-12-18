using UnityEngine;

/// <summary>Makes a UI picture tremble (the scared driver in the close-up).</summary>
[RequireComponent(typeof(RectTransform))]
public sealed class ThreatShiver : MonoBehaviour
{
    [SerializeField] private float amount = 6f;
    [SerializeField] private float speed = 38f;

    private RectTransform rect;
    private Vector2 home;

    private void Awake()
    {
        rect = (RectTransform)transform;
        home = rect.anchoredPosition;
    }

    private void OnDisable()
    {
        if (rect != null)
            rect.anchoredPosition = home;
    }

    private void Update()
    {
        float t = Time.unscaledTime * speed;
        rect.anchoredPosition = home + new Vector2(Mathf.Sin(t) * amount, Mathf.Sin(t * 1.7f + 1f) * amount * 0.4f);
    }
}
