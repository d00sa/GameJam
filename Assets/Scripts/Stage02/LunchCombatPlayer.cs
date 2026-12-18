using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController), typeof(LunchCombatHealth))]
public sealed class LunchCombatPlayer : MonoBehaviour
{
    private const float FinisherRange = 2.45f;
    private const float PunchInterval = .29f;
    private const float PunchFrameLength = .16f;
    private const float FinisherLength = .28f;
    private const int FinisherHeal = 8;
    private const float ImpactDuration = .18f;
    private const float DamageFlashDuration = .25f;
    private const float RetryDelay = .8f;

    [SerializeField] private Camera viewCamera;
    [SerializeField] private Sprite guard;
    [SerializeField] private Sprite leftPunch;
    [SerializeField] private Sprite rightPunch;
    [SerializeField] private float speed = 4.3f;
    [SerializeField, Min(.1f)] private float dashSpeed = 12f;
    [SerializeField, Min(.01f)] private float dashDuration = .18f;
    [SerializeField, Min(0f)] private float dashCooldown = .65f;
    [SerializeField] private float sensitivity = .12f;
    [SerializeField, Min(.1f)] private float punchReach = 2.9f;
    [SerializeField, Min(.01f)] private float punchRadius = .36f;

    private CharacterController controller;
    private LunchCombatHealth health;
    private InputAction move;
    private InputAction dash;
    private InputAction interact;
    private bool enabledMove;
    private bool enabledDash;
    private bool enabledInteract;
    private Vector3 dashDirection;
    private float dashUntil;
    private float nextDash;
    private bool captured;
    private bool rightNext;
    private float pitch;
    private float verticalSpeed;
    private float attackReady;
    private float poseUntil;
    private float finishUntil;
    private CursorLockMode previousLock;
    private bool previousCursor;
    private Image hands;
    private Text healthLabel;
    private Image healthFill;
    private Text remainingLabel;
    private Text prompt;
    private Text hitMarker;
    private Image damageFlash;
    private Canvas hud;
    private Font font;
    private AudioSource effects;
    private AudioClip finisherPop;
    private AudioClip hitSound;
    private int remaining;
    private Vector3 eyeRest;
    private float shakeStart;
    private float shakeStrength;
    private float hitVisibleUntil;
    private float damageFlashUntil;
    private float retryAt;

    public bool IsAlive => health.IsAlive;
    public Vector3 AimPoint => transform.TransformPoint(eyeRest);
    public Vector3 ProjectileTarget => transform.TransformPoint(controller.center);
    public LunchCombatHealth Health => health;
    private Ray AimRay => new(AimPoint, transform.rotation * (Quaternion.Euler(pitch, 0, 0) * Vector3.forward));

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        health = GetComponent<LunchCombatHealth>();
        eyeRest = viewCamera.transform.localPosition;
        pitch = Mathf.DeltaAngle(0, viewCamera.transform.localEulerAngles.x);
        BuildHud();
        health.Changed += OnHealthChanged;
        health.Depleted += OnDefeated;
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        finisherPop = CreateFinisherPop();
        hitSound = CreateHitSound();
    }

    private void OnEnable()
    {
        move = InputSystem.actions?.FindAction("Player/Move");
        dash = InputSystem.actions?.FindAction("Player/Sprint");
        interact = InputSystem.actions?.FindAction("Player/Interact");
        enabledMove = move != null && !move.enabled;
        enabledDash = dash != null && !dash.enabled;
        enabledInteract = interact != null && !interact.enabled;
        if (enabledMove) move.Enable();
        if (enabledDash) dash.Enable();
        if (enabledInteract) interact.Enable();
        previousLock = Cursor.lockState;
        previousCursor = Cursor.visible;
        SetCursorCapture(true);
    }

    private void OnDisable()
    {
        if (enabledMove) move.Disable();
        if (enabledDash) dash.Disable();
        if (enabledInteract) interact.Disable();
        Cursor.lockState = previousLock;
        Cursor.visible = previousCursor;
        viewCamera.transform.SetLocalPositionAndRotation(eyeRest, Quaternion.Euler(pitch, 0, 0));
    }

    private void SetCursorCapture(bool capture)
    {
        captured = capture;
        Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !capture;
    }

    private void Update()
    {
        if (GameSession.GameplayBlocked)
            return;

        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (!IsAlive)
        {
            if (Time.unscaledTime >= retryAt || keyboard?.rKey.wasPressedThisFrame == true)
            {
                enabled = false;
                SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
            }
            return;
        }

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            SetCursorCapture(false);
        if (!captured)
        {
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetCursorCapture(true);
            return;
        }
        if (Time.time < finishUntil)
            return;

        if (mouse != null)
        {
            Vector2 look = mouse.delta.ReadValue() * sensitivity;
            pitch = Mathf.Clamp(pitch - look.y, -72f, 72f);
            transform.Rotate(0, look.x, 0);
        }
        Move(dash?.WasPressedThisFrame() == true || keyboard?.rightShiftKey.wasPressedThisFrame == true);

        bool canFinish = TryAimAt(FinisherRange, out var target) && target.CanFinish;
        prompt.text = canFinish ? "F  ·  마무리" : remaining == 0 ? "배식대로 가세요" : string.Empty;
        if (canFinish && interact != null && interact.WasPressedThisFrame() && target.TryFinish())
        {
            health.Heal(FinisherHeal);
            hands.sprite = rightPunch;
            finishUntil = Time.time + FinisherLength;
            poseUntil = finishUntil;
            attackReady = finishUntil + .12f;
            effects.PlayOneShot(finisherPop, .9f);
            GameAudio.Play("Punch");
            ShowImpact(1.35f);
            prompt.text = string.Empty;
            return;
        }

        if (mouse != null && mouse.leftButton.isPressed && Time.time >= attackReady)
            Punch();
        else if (Time.time >= poseUntil)
        {
            hands.sprite = guard;
            if (Time.time >= attackReady + .24f)
                rightNext = false;
        }
    }

    private void LateUpdate()
    {
        float now = Time.time;
        float elapsed = now - shakeStart;
        float shake = shakeStrength * Mathf.Clamp01(1f - elapsed / ImpactDuration);
        float horizontal = Mathf.Sin(elapsed * 102f) * shake;
        float vertical = Mathf.Sin(elapsed * 137f) * shake;
        viewCamera.transform.SetLocalPositionAndRotation(
            eyeRest + new Vector3(horizontal * .048f, vertical * .038f, -shake * .045f),
            Quaternion.Euler(pitch + vertical * 1.7f, horizontal * 1.45f, horizontal * 1.8f));

        float markerAlpha = Mathf.Clamp01((hitVisibleUntil - now) / ImpactDuration);
        hitMarker.color = new Color(1f, .79f, .36f, markerAlpha);
        float damageAlpha = Mathf.Clamp01((damageFlashUntil - now) / DamageFlashDuration) * .30f;
        damageFlash.color = new Color(.82f, .08f, .05f, damageAlpha);
    }

    private void Move(bool dashPressed)
    {
        Vector2 movement = move != null ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        Vector3 forward = Quaternion.Euler(0, transform.eulerAngles.y, 0) * Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 moveDirection = right * movement.x + forward * movement.y;
        float now = Time.time;
        if (dashPressed && now >= nextDash && now >= dashUntil)
        {
            dashDirection = movement.sqrMagnitude > 0f ? moveDirection.normalized : forward;
            dashUntil = now + dashDuration;
            nextDash = now + dashCooldown;
        }

        if (controller.isGrounded && verticalSpeed < 0)
            verticalSpeed = -1f;
        verticalSpeed += Physics.gravity.y * Time.deltaTime;
        Vector3 velocity = now < dashUntil ? dashDirection * dashSpeed : moveDirection * speed;
        velocity.y = verticalSpeed;
        controller.Move(velocity * Time.deltaTime);
    }

    private bool TryAimAt(float range, out LunchCombatEnemy target)
    {
        target = null;
        return Physics.Raycast(AimRay, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider.TryGetComponent(out target);
    }

    private void Punch()
    {
        hands.sprite = rightNext ? rightPunch : leftPunch;
        rightNext = !rightNext;
        attackReady = Time.time + PunchInterval;
        poseUntil = Time.time + PunchFrameLength;
        if (TryAimAt(punchReach, out var target)
            || (Physics.SphereCast(AimRay, punchRadius, out RaycastHit hit, punchReach, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.TryGetComponent(out target)))
        {
            target.TakeHit(Random.Range(5, 11), target.transform.position - AimPoint);
            effects.PlayOneShot(hitSound, 1f);
            GameAudio.Play("Punch", 0.8f, Random.Range(0.92f, 1.08f));
            ShowImpact(1f);
        }
    }

    private void ShowImpact(float strength)
    {
        Shake(strength);
        hitVisibleUntil = Time.time + ImpactDuration;
    }

    private void Shake(float strength)
    {
        shakeStart = Time.time;
        shakeStrength = strength;
    }

    public void TakeDamage(int damage)
    {
        int healthBeforeHit = health.Current;
        health.TakeDamage(damage);
        if (health.Current < healthBeforeHit)
        {
            GameAudio.Play("Hurt");
            damageFlashUntil = Time.time + DamageFlashDuration;
            Shake(.82f);
        }
    }

    private void Start()
    {
        OnHealthChanged(health.Current, health.Maximum);
    }

    private void OnHealthChanged(int current, int maximum)
    {
        float fraction = (float)current / maximum;
        healthFill.rectTransform.anchorMax = new Vector2(fraction, 1f);
        healthFill.color = fraction <= .3f ? new Color32(200, 46, 51, 255) : new Color32(15, 133, 95, 255);
        healthLabel.text = $"체력  {current} / {maximum}";
    }

    private void OnDefeated()
    {
        hands.enabled = false;
        prompt.text = "쓰러졌습니다  ·  다시 도전합니다";
        retryAt = Time.unscaledTime + RetryDelay;
        SetCursorCapture(false);
    }

    public void SetRemaining(int count)
    {
        remaining = count;
        remainingLabel.text = $"남은 인원  {count}";
    }

    private void BuildHud()
    {
        font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Gulim" }, 28);
        hud = new GameObject("Lunch Combat HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        hud.renderMode = RenderMode.ScreenSpaceOverlay;
        hud.sortingOrder = 10;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        damageFlash = new GameObject("Damage Flash", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var flashRect = damageFlash.rectTransform;
        flashRect.SetParent(hud.transform, false);
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.offsetMin = flashRect.offsetMax = Vector2.zero;
        damageFlash.color = Color.clear;
        damageFlash.raycastTarget = false;

        hands = new GameObject("First Person Fists", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        Place(hands.rectTransform, new Vector2(.5f, 0), new Vector2(0, -10), new Vector2(550, 510));
        hands.rectTransform.pivot = new Vector2(.5f, 0);
        hands.preserveAspect = true;
        hands.raycastTarget = false;
        hands.sprite = guard;

        MakeLabel("+", new Vector2(.5f, .5f), Vector2.zero, new Vector2(42, 42), 22);
        hitMarker = MakeLabel("×", new Vector2(.5f, .5f), Vector2.zero, new Vector2(52, 52), 35);
        hitMarker.color = Color.clear;
        var topLeft = new Vector2(0, 1);
        var barCenter = new Vector2(140, -40);
        var barSize = new Vector2(240, 36);
        var track = new GameObject("Health Bar", typeof(Image)).GetComponent<Image>();
        Place(track.rectTransform, topLeft, barCenter, barSize);
        track.color = new Color32(20, 26, 38, 240);
        track.raycastTarget = false;
        healthFill = new GameObject("Health Fill", typeof(Image)).GetComponent<Image>();
        healthFill.rectTransform.SetParent(track.transform, false);
        healthFill.rectTransform.anchorMin = Vector2.zero;
        healthFill.rectTransform.offsetMin = healthFill.rectTransform.offsetMax = Vector2.zero;
        healthFill.raycastTarget = false;
        healthLabel = MakeLabel("", topLeft, barCenter, barSize, 20);
        remainingLabel = MakeLabel("", topLeft, new Vector2(140, -77), new Vector2(240, 30), 19);
        remainingLabel.alignment = TextAnchor.MiddleLeft;
        prompt = MakeLabel("", new Vector2(.5f, .5f), new Vector2(0, -64), new Vector2(660, 50), 28);
    }

    private Text MakeLabel(string value, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize)
    {
        var label = new GameObject("Combat Label", typeof(RectTransform), typeof(Text), typeof(Shadow)).GetComponent<Text>();
        Place(label.rectTransform, anchor, offset, size);
        label.text = value;
        label.font = font;
        label.fontSize = fontSize;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    private void Place(RectTransform rect, Vector2 anchor, Vector2 offset, Vector2 size)
    {
        rect.SetParent(hud.transform, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.Changed -= OnHealthChanged;
            health.Depleted -= OnDefeated;
        }
        if (hud != null) Destroy(hud.gameObject);
        if (font != null) Destroy(font);
        if (finisherPop != null) Destroy(finisherPop);
        if (hitSound != null) Destroy(hitSound);
    }

    private static AudioClip CreateHitSound()
    {
        const int sampleRate = 22050;
        var samples = new float[sampleRate / 11];
        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / sampleRate;
            float thump = Mathf.Sin(2f * Mathf.PI * (170f * time - 590f * time * time));
            float snap = Mathf.Sin(2f * Mathf.PI * 820f * time) * Mathf.Exp(-120f * time);
            samples[i] = (.75f * thump + .25f * snap) * Mathf.Min(time * 1000f, 1f) * Mathf.Exp(-45f * time);
        }

        var clip = AudioClip.Create("Punch Impact", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateFinisherPop()
    {
        const int sampleRate = 22050;
        var samples = new float[sampleRate / 9];
        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / sampleRate;
            float phase = 2f * Mathf.PI * (720f * time - 2500f * time * time);
            float envelope = Mathf.Min(time * 850f, 1f) * Mathf.Exp(-42f * time);
            samples[i] = Mathf.Sin(phase) * envelope;
        }

        var clip = AudioClip.Create("Finisher Pop", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
