using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Drops the object it's on out of the sky like a meteor (seen from the top-down camera):
/// it comes in huge from the top-left with a fire trail, shrinks as it falls, then slams into
/// place — flash, screen shake, shockwave, dust, flying debris, a scorch mark and a boom.
/// Only the art moves; the object's collider stays where it lands.
/// </summary>
public sealed class MeteorLanding : MonoBehaviour
{
    [SerializeField] private float startDelay = 0.4f;
    [SerializeField] private float fallTime = 0.85f;
    [SerializeField] private Vector3 skyOffset = new Vector3(-11f, 0f, 15f);
    [SerializeField] private float startScale = 3.2f;
    [SerializeField] private bool lockPlayer = true;

    public bool IsFalling { get; private set; }
    public bool HasLanded { get; private set; }
    public bool IsDone { get; private set; }
    public float FallTime { get => fallTime; set => fallTime = value; }
    public float StartDelay { get => startDelay; set => startDelay = value; }

    private Transform art;
    private readonly List<SpriteRenderer> artRenderers = new List<SpriteRenderer>();
    private readonly List<Color> artColors = new List<Color>();
    private int topOrder;
    private float size;
    private float shake;
    private Vector3 shakeOffset;
    private Camera shakeCamera;
    private PlayerInputHandler lockedInput;

    private static Sprite softCircle;
    private static Sprite ring;
    private static Sprite square;

    private void Start()
    {
        // Gather all the art under one child so it can fly in while the collider stays put.
        art = new GameObject("Meteor Art").transform;
        art.SetParent(transform, false);
        var children = new List<Transform>();
        foreach (Transform child in transform)
            if (child != art)
                children.Add(child);
        foreach (Transform child in children)
            child.SetParent(art, true);

        topOrder = 0;
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        foreach (var sr in art.GetComponentsInChildren<SpriteRenderer>(true))
        {
            artRenderers.Add(sr);
            artColors.Add(sr.color);
            topOrder = Mathf.Max(topOrder, sr.sortingOrder);
            bounds.Encapsulate(sr.bounds);
        }
        size = Mathf.Max(2f, Mathf.Max(bounds.size.x, bounds.size.z));
        art.gameObject.SetActive(false);

        shakeCamera = Camera.main;
        RenderPipelineManager.beginCameraRendering += AddShake;
        RenderPipelineManager.endCameraRendering += RemoveShake;
        StartCoroutine(Fall());
    }

    private void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering -= AddShake;
        RenderPipelineManager.endCameraRendering -= RemoveShake;
        if (lockedInput != null)
            lockedInput.SetMovementLocked(false);
    }

    private IEnumerator Fall()
    {
        if (lockPlayer)
        {
            lockedInput = FindAnyObjectByType<PlayerInputHandler>();
            if (lockedInput != null)
                lockedInput.SetMovementLocked(true);
        }

        Vector3 target = transform.position;
        Vector3 ground = target + Vector3.up * 0.02f;

        // A dark spot grows where it's going to hit; the ground rumbles.
        var shadow = Blob("Meteor Shadow", ground, new Color(0f, 0f, 0f, 0f), topOrder - 3);
        yield return Wait(startDelay, k =>
        {
            shake = 0.06f * k;
            shadow.color = new Color(0.1f, 0f, 0f, 0.25f * k);
            shadow.transform.localScale = Vector3.one * size * 0.4f * k;
        });

        PlaySound(Whoosh(fallTime + 0.1f));
        art.gameObject.SetActive(true);
        IsFalling = true;
        var glow = Blob("Meteor Glow", target, new Color(1f, 0.5f, 0.1f, 0.8f), topOrder - 1);
        float trailTimer = 0f;
        for (float t = 0f; t < fallTime; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / fallTime);
            float e = k * k; // speeds up as it falls
            Vector3 worldOffset = skyOffset * (1f - e) + Vector3.up * 8f * (1f - e);
            float scale = Mathf.Lerp(startScale, 1f, e);
            art.localPosition = transform.InverseTransformVector(worldOffset);
            art.localScale = Vector3.one * scale;
            Tint(Color.Lerp(new Color(1f, 0.55f, 0.3f), new Color(1f, 0.75f, 0.5f), k));

            Vector3 at = target + new Vector3(worldOffset.x, 0.05f, worldOffset.z);
            glow.transform.position = at;
            glow.transform.localScale = Vector3.one * size * scale * 1.3f;
            shadow.color = new Color(0.1f, 0f, 0f, Mathf.Lerp(0.25f, 0.6f, e));
            shadow.transform.localScale = new Vector3(size * Mathf.Lerp(0.4f, 1.1f, e), size * Mathf.Lerp(0.2f, 0.55f, e), 1f);
            shake = Mathf.Lerp(0.06f, 0.15f, e);

            trailTimer -= Time.deltaTime;
            if (trailTimer <= 0f)
            {
                trailTimer = 0.02f;
                Vector3 jitter = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * size * 0.25f * scale;
                StartCoroutine(Puff(at + jitter - skyOffset.normalized * size * 0.3f * scale,
                    Color.Lerp(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.35f, 0.1f), Random.value),
                    size * 0.35f * scale, size * 0.9f * scale, Vector3.zero, 0.45f, topOrder - 2, smokeAfter: true));
            }
            yield return null;
        }

        // ---- impact ----
        IsFalling = false;
        HasLanded = true;
        art.localPosition = Vector3.zero;
        art.localScale = Vector3.one;
        Destroy(glow.gameObject);
        Destroy(shadow.gameObject);
        PlaySound(Boom());
        StartCoroutine(Flash());
        shake = 0.9f;

        var scorch = Blob("Scorch Mark", ground, new Color(0.12f, 0.08f, 0.06f, 0.55f), topOrder - 4);
        scorch.transform.localScale = new Vector3(size * 1.35f, size * 0.8f, 1f);
        scorch.transform.SetParent(transform, true);

        StartCoroutine(Shockwave(ground, size * 2.6f, 0.45f, new Color(1f, 0.9f, 0.6f, 0.9f)));
        StartCoroutine(Shockwave(ground, size * 1.6f, 0.3f, new Color(1f, 1f, 1f, 1f)));
        for (int i = 0; i < 18; i++)
        {
            float a = i / 18f * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.7f);
            StartCoroutine(Puff(ground + dir * size * 0.4f, new Color(0.78f, 0.72f, 0.62f, 0.9f),
                size * 0.25f, size * 0.7f, dir * size * Random.Range(1.2f, 2f), 0.9f, topOrder + 1, smokeAfter: false));
        }
        for (int i = 0; i < 14; i++)
            StartCoroutine(Debris(ground, topOrder + 2));

        // Squash on landing and cool down from glowing hot.
        for (float t = 0f; t < 0.9f; t += Time.deltaTime)
        {
            float k = t / 0.9f;
            float bounce = Mathf.Sin(k * Mathf.PI * 3f) * (1f - k) * 0.08f;
            art.localScale = new Vector3(1f + bounce, 1f, 1f - bounce);
            Tint(Color.Lerp(new Color(1f, 0.6f, 0.4f), Color.white, k));
            shake = Mathf.Lerp(0.9f, 0f, k);
            yield return null;
        }
        art.localScale = Vector3.one;
        Tint(Color.white);
        shake = 0f;

        yield return new WaitForSeconds(0.3f);
        if (lockedInput != null)
            lockedInput.SetMovementLocked(false);
        lockedInput = null;
        IsDone = true;
    }

    private IEnumerator Wait(float duration, System.Action<float> step)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            step(t / duration);
            yield return null;
        }
        step(1f);
    }

    private void Tint(Color tint)
    {
        for (int i = 0; i < artRenderers.Count; i++)
            if (artRenderers[i] != null)
                artRenderers[i].color = artColors[i] * tint;
    }

    // ---------- effects ----------

    private IEnumerator Puff(Vector3 at, Color color, float from, float to, Vector3 velocity, float life, int order, bool smokeAfter)
    {
        var sr = Blob("Puff", at, color, order);
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            velocity *= 1f - 3f * Time.deltaTime;
            sr.transform.position += velocity * Time.deltaTime;
            sr.transform.localScale = Vector3.one * Mathf.Lerp(from, to, k);
            Color c = smokeAfter ? Color.Lerp(color, new Color(0.35f, 0.32f, 0.3f), k) : color;
            c.a = color.a * (1f - k);
            sr.color = c;
            yield return null;
        }
        Destroy(sr.gameObject);
    }

    private IEnumerator Shockwave(Vector3 at, float radius, float life, Color color)
    {
        var sr = Blob("Shockwave", at, color, topOrder + 3);
        sr.sprite = Ring();
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            float r = radius * (1f - (1f - k) * (1f - k));
            sr.transform.localScale = new Vector3(r, r * 0.75f, 1f);
            sr.color = new Color(color.r, color.g, color.b, color.a * (1f - k));
            yield return null;
        }
        Destroy(sr.gameObject);
    }

    private IEnumerator Debris(Vector3 at, int order)
    {
        var sr = Blob("Debris", at, Color.Lerp(new Color(0.35f, 0.28f, 0.22f), new Color(0.6f, 0.55f, 0.5f), Random.value), order);
        sr.sprite = Square();
        float a = Random.Range(0f, Mathf.PI * 2f);
        Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        float speed = Random.Range(4f, 9f), height = Random.Range(0.6f, 1.6f), life = Random.Range(0.6f, 1f);
        float bit = Random.Range(0.25f, 0.5f);
        float spin = Random.Range(-720f, 720f);
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            float up = 4f * k * (1f - k) * height; // fake height: bigger when "higher"
            sr.transform.position = at + dir * speed * t + Vector3.forward * up;
            sr.transform.localScale = Vector3.one * bit * (1f + up * 0.6f);
            sr.transform.rotation = Quaternion.Euler(90f, 0f, spin * t);
            yield return null;
        }
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - t / 0.4f);
            yield return null;
        }
        Destroy(sr.gameObject);
    }

    private IEnumerator Flash()
    {
        var go = new GameObject("Impact Flash", typeof(Canvas), typeof(Image));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            image.color = new Color(1f, 0.97f, 0.85f, 0.85f * (1f - t / 0.35f));
            yield return null;
        }
        Destroy(go);
    }

    private SpriteRenderer Blob(string name, Vector3 at, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.position = at;
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SoftCircle();
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    // Shake only while drawing, so whatever moves the camera is left alone.
    private void AddShake(ScriptableRenderContext context, Camera cam)
    {
        if (cam != shakeCamera || shake <= 0f)
            return;
        shakeOffset = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * shake;
        cam.transform.position += shakeOffset;
    }

    private void RemoveShake(ScriptableRenderContext context, Camera cam)
    {
        if (cam != shakeCamera || shakeOffset == Vector3.zero)
            return;
        cam.transform.position -= shakeOffset;
        shakeOffset = Vector3.zero;
    }

    // ---------- made-on-the-spot art and sound ----------

    private static Sprite SoftCircle()
    {
        if (softCircle != null)
            return softCircle;
        softCircle = MakeSprite(64, (x, y) => { float d = Mathf.Clamp01(1f - new Vector2(x, y).magnitude); return d * d; });
        return softCircle;
    }

    private static Sprite Ring()
    {
        if (ring != null)
            return ring;
        ring = MakeSprite(128, (x, y) => { float d = new Vector2(x, y).magnitude; return Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) / 0.12f); });
        return ring;
    }

    private static Sprite Square()
    {
        if (square != null)
            return square;
        square = MakeSprite(8, (x, y) => 1f);
        square.texture.filterMode = FilterMode.Point;
        return square;
    }

    // alpha(x, y) with x, y in -1..1; sprite is 1 unit wide.
    private static Sprite MakeSprite(int n, System.Func<float, float, float> alpha)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(u, v)));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }

    private void PlaySound(AudioClip clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;
        source.volume = 0.55f; // whoosh and boom were too loud
        source.Play();
        Destroy(source, clip.length + 0.1f);
    }

    private static AudioClip Whoosh(float seconds)
    {
        const int rate = 44100;
        int n = (int)(rate * seconds);
        var data = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            float cutoff = Mathf.Lerp(0.02f, 0.25f, k * k);
            lp += (Random.Range(-1f, 1f) - lp) * cutoff;
            data[i] = lp * Mathf.Lerp(0.1f, 0.9f, k) * 0.8f;
        }
        var clip = AudioClip.Create("Whoosh", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip Boom()
    {
        const int rate = 44100;
        int n = (int)(rate * 1.6f);
        var data = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            lp += (Random.Range(-1f, 1f) - lp) * 0.06f;
            float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(70f, 32f, Mathf.Clamp01(t * 2f)) * t) * Mathf.Exp(-t * 4f);
            float crack = Random.Range(-1f, 1f) * Mathf.Exp(-t * 30f) * 0.5f;
            data[i] = Mathf.Clamp((lp * 3f * Mathf.Exp(-t * 2.5f) + thump + crack) * 0.7f, -1f, 1f);
        }
        var clip = AudioClip.Create("Boom", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
