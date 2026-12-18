using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Stage 3, full affection: the professor stops talking and slowly comes at you to make you his grad student.
/// Click the water gun on the cabinet in time and it turns into a water-gun roulette facing the professor;
/// every splash on him knocks his affection down. Get it below zero and he snaps (the usual rage → chase).
/// Too slow, or soaked first: game over (R to try Stage 3 again).
/// </summary>
public sealed class WaterGunShowdown : MonoBehaviour
{
    public enum Status { Idle, Approaching, Roulette, GameOver, Done }

    [SerializeField] private ConsultationUI ui;
    [SerializeField] private ProfessorReaction reaction;
    [SerializeField] private RectTransform office;
    [SerializeField] private Image background;
    [SerializeField] private Button waterGun;
    [Tooltip("How long you have to grab the water gun.")]
    [SerializeField, Min(0.1f)] private float approachSeconds = 7f;
    [Tooltip("Affection lost per splash.")]
    [SerializeField, Min(1)] private int affectionPerHit = 30;
    [Tooltip("How big the professor gets right in front of you.")]
    [SerializeField, Min(1f)] private float approachScale = 1.75f;
    [Tooltip("Where his middle ends up, from the screen centre (negative = lower, so his face sits mid-screen).")]
    [SerializeField] private float approachHeight = -330f;
    [SerializeField] private string speaker = "교수님";
    [SerializeField, TextArea] private string[] approachLines =
    {
        "자네… 정말 마음에 드는군.",
        "자네 같은 인재를 그냥 보낼 수는 없지.",
        "내 대학원생이 되게. 석사, 박사… 평생 내 연구실에서!!",
    };
    [SerializeField] private string gameOverTitle = "게임 오버";
    [SerializeField, TextArea] private string tooSlowText = "교수님의 대학원생이 되었다…\n(교수님이 다가올 때 뒤쪽 물총을 클릭!)";
    [SerializeField, TextArea] private string soakedText = "흠뻑 젖은 채 교수님 연구실로 끌려갔다…";
    [SerializeField] private RouletteSettings settings = WaterGunSettings();

    public Status State { get; private set; }
    public RouletteSettings Settings => settings;
    public float ApproachSeconds { get => approachSeconds; set => approachSeconds = Mathf.Max(0.05f, value); }
    public int AffectionPerHit => affectionPerHit;
    public RouletteScreen Roulette { get; private set; }
    public string GameOverText { get; private set; }
    public RectTransform Professor => reaction != null ? reaction.Professor.rectTransform : null;
    public Button WaterGun => waterGun;

    private ProfessorConsultation consultation;
    private Coroutine approach;
    private Transform professorParent;
    private int professorSibling;
    private Vector3 professorPosition;
    private Vector3 professorScale;
    private Vector2 professorPivot;
    private bool professorMoved;
    private GameObject overlay;
    private Text overlayTitle;
    private Text overlayText;
    private AudioSource audioSource;

    public static RouletteSettings WaterGunSettings() => new RouletteSettings
    {
        title = "물총 룰렛",
        playerName = "나",
        opponentName = "교수님",
        roundName = "한 발",
        liveName = "물",
        blankName = "헛방",
        lifeName = "정신력",
        playerLives = 3,
        opponentLives = 4,
        minRounds = 2,
        maxRounds = 6,
        itemsPerLoad = 2,
        maxItems = 4,
        aimAtOpponent = "교수님에게 쏜다",
        aimAtSelf = "나에게 쏜다",
        intro = "(물총이다…! 이걸로 교수님 정신 좀 차리게 해 드리자!)",
        rules = "교수님: 오호, 물총 놀이인가? 좋지, 한 판 하세!\n물에 맞을 때마다 교수님 호감도가 떨어진다. 내 {life}이(가) 먼저 바닥나면 끝장이다…",
        loaded = "물 {liveCount}발, 헛방 {blankCount}발을 섞어 넣었다.",
        opponentThinking = "{opponent}은(는) 물총을 만지작거린다…",
        aims = "{shooter}은(는) {target}에게 물총을 쐈다!",
        aimsSelf = "{shooter}은(는) 자기 얼굴에 물총을 쐈다!",
        hitPlayer = "촤악! 얼굴이 흠뻑 젖었다… {life} -{damage}",
        hitOpponent = "촤악! {opponent}이(가) 흠뻑 젖었다! 호감도가 뚝 떨어진다!",
        blankLine = "피슉… 헛방이었다.",
        extraTurn = "{shooter}은(는) 한 번 더 쏠 수 있다!",
        skipped = "{target}은(는) 눈에 물이 들어가 이번 차례를 쉰다.",
        usedItem = "{shooter}은(는) {item}을(를) 썼다.",
        win = "교수님: …자네, 지금 나한테 무슨 짓을 한 건가?!",
        lose = "더 이상 버틸 수 없다…",
        items = new List<RouletteItem>
        {
            new RouletteItem("물통 들여다보기", "다음 한 발이 물인지 본다.", RouletteItemEffect.Peek),
            new RouletteItem("수건", "{life} +1", RouletteItemEffect.Heal),
            new RouletteItem("물 쏟아 버리기", "다음 한 발을 버린다.", RouletteItemEffect.Eject),
            new RouletteItem("눈에 물 튀기기", "상대가 한 턴 쉰다.", RouletteItemEffect.SkipTurn),
            new RouletteItem("물 꽉 채우기", "다음 물은 두 배로 젖는다.", RouletteItemEffect.DoubleDamage),
            new RouletteItem("몰래 바꿔치기", "다음 한 발의 물/헛방을 바꾼다.", RouletteItemEffect.Invert),
        },
    };

    private void Awake()
    {
        if (waterGun != null)
            waterGun.onClick.AddListener(PickUpGun);
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    /// <summary>Called by <see cref="ProfessorConsultation"/> when affection hits the maximum.</summary>
    public void Begin(ProfessorConsultation owner)
    {
        consultation = owner;
        ResetAll();
        State = Status.Approaching;
        approach = StartCoroutine(Approach());
    }

    /// <summary>Clicking the water gun (the button calls this).</summary>
    public void PickUpGun()
    {
        if (State != Status.Approaching)
            return;
        if (approach != null)
            StopCoroutine(approach);
        approach = null;
        State = Status.Roulette;
        if (waterGun != null)
            waterGun.transform.localScale = Vector3.one;

        int affection = consultation != null ? consultation.Affection : AffectionSystem.Maximum;
        settings.opponentLives = Mathf.Max(1, Mathf.CeilToInt((affection + 1) / (float)affectionPerHit));
        var look = new RouletteLook
        {
            background = background != null ? background.sprite : null,
            opponent = reaction != null ? reaction.SpriteFor(ConsultationData.Pose.Normal) : null,
            opponentHit = reaction != null ? reaction.SpriteFor(ConsultationData.Pose.Angry) : null,
            opponentHappy = reaction != null ? reaction.SpriteFor(ConsultationData.Pose.Excited) : null,
            opponentSize = new Vector2(480f, 640f),
            opponentPosition = new Vector2(0f, 80f),
            weapon = waterGun != null ? waterGun.image.sprite : null,
        };
        Roulette = RouletteScreen.Open(settings, Finished, null, look);
        Roulette.Fired += Splashed;
        Roulette.LifeLabel = side => side == RouletteGame.Side.Opponent
            ? $"교수님  호감도 {(consultation != null ? consultation.Affection : 0)}"
            : $"나  {settings.lifeName}";
    }

    private void Splashed(RouletteGame.Shot shot)
    {
        if (shot.live && shot.target == RouletteGame.Side.Opponent && consultation != null)
            consultation.ChangeAffection(-affectionPerHit * shot.damage);
    }

    private void Finished(RouletteScreen.Result result)
    {
        Roulette = null;
        if (result == RouletteScreen.Result.Won)
        {
            State = Status.Done;
            RestoreProfessor();
            if (consultation != null)
            {
                if (consultation.Affection >= 0)
                    consultation.ChangeAffection(-(consultation.Affection + 1));
                consultation.BeginRage();
            }
            return;
        }
        GameOver(soakedText);
    }

    private IEnumerator Approach()
    {
        var professor = Professor;
        if (professor != null && office != null)
        {
            professorParent = professor.parent;
            professorSibling = professor.GetSiblingIndex();
            professorPosition = professor.localPosition;
            professorScale = professor.localScale;
            professorPivot = professor.pivot;
            professorMoved = true;
            // Step out from behind the desk (but stay under the dialogue box).
            professor.SetParent(office, true);
            professor.SetSiblingIndex(professorParent.GetSiblingIndex() + 1);
            // Grow from his middle so he comes straight at the screen instead of spreading down-right.
            SetPivotKeepingPlace(professor, new Vector2(0.5f, 0.5f));
        }
        Vector3 startPos = professor != null ? professor.localPosition : Vector3.zero;
        Vector3 endPos = office != null ? (Vector3)(office.rect.center + new Vector2(0f, approachHeight)) : startPos;
        Vector3 startScale = professor != null ? professor.localScale : Vector3.one;

        int shown = -1;
        float beat = 0f;
        for (float t = 0f; t < approachSeconds; t += Time.deltaTime)
        {
            float k = t / approachSeconds;
            int lineIndex = Mathf.Min(approachLines.Length - 1, (int)(k * approachLines.Length));
            if (lineIndex != shown && lineIndex >= 0 && ui != null)
            {
                shown = lineIndex;
                ui.ShowLine(new ConsultationData.Line { speaker = speaker, text = approachLines[lineIndex] });
            }
            if (professor != null)
            {
                float step = Mathf.SmoothStep(0f, 1f, k);
                float bob = Mathf.Abs(Mathf.Sin(t * 7f)) * 12f * (1f - k * 0.5f);
                professor.localScale = startScale * Mathf.Lerp(1f, approachScale, step);
                professor.localPosition = Vector3.Lerp(startPos, endPos, step) + new Vector3(0f, bob, 0f);
            }
            if (waterGun != null)
                waterGun.transform.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(t * 5f)) * 0.08f);
            beat -= Time.deltaTime;
            if (beat <= 0f)
            {
                beat = Mathf.Lerp(0.9f, 0.35f, k);
                Thump();
            }
            yield return null;
        }
        approach = null;
        GameOver(tooSlowText);
    }

    private void GameOver(string detail)
    {
        State = Status.GameOver;
        GameOverText = detail;
        BuildOverlay();
        overlayTitle.text = gameOverTitle;
        overlayText.text = detail + "\n\nR   스테이지 3 다시 하기";
        overlay.SetActive(true);
    }

    private void Update()
    {
        if (State == Status.GameOver && Keyboard.current?.rKey.wasPressedThisFrame == true)
            Retry();
    }

    /// <summary>After a game over: back to the start of the consultation.</summary>
    public void Retry()
    {
        if (State != Status.GameOver)
            return;
        if (consultation != null)
            consultation.Restart(); // calls ResetAll
        else
            ResetAll();
    }

    /// <summary>Put everything back as it was before the showdown.</summary>
    public void ResetAll()
    {
        if (approach != null)
            StopCoroutine(approach);
        approach = null;
        if (Roulette != null)
        {
            Roulette.Fired -= Splashed;
            Destroy(Roulette.gameObject);
            Roulette = null;
        }
        RestoreProfessor();
        if (waterGun != null)
            waterGun.transform.localScale = Vector3.one;
        if (overlay != null)
            overlay.SetActive(false);
        GameOverText = null;
        State = Status.Idle;
    }

    private void RestoreProfessor()
    {
        if (!professorMoved)
            return;
        professorMoved = false;
        var professor = Professor;
        if (professor == null || professorParent == null)
            return;
        professor.SetParent(professorParent, true);
        professor.SetSiblingIndex(professorSibling);
        professor.pivot = professorPivot;
        professor.localPosition = professorPosition;
        professor.localScale = professorScale;
    }

    private static void SetPivotKeepingPlace(RectTransform rt, Vector2 pivot)
    {
        Vector2 size = rt.rect.size;
        Vector2 delta = pivot - rt.pivot;
        Vector3 scale = rt.localScale;
        rt.pivot = pivot;
        rt.localPosition += rt.localRotation * new Vector3(delta.x * size.x * scale.x, delta.y * size.y * scale.y, 0f);
    }

    private void BuildOverlay()
    {
        if (overlay != null)
            return;
        overlay = new GameObject("Game Over", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        dim.transform.SetParent(overlay.transform, false);
        dim.color = new Color(0.05f, 0f, 0f, 0.85f);
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        overlayTitle = OverlayText(font, 96, new Color(1f, 0.35f, 0.35f), 120f);
        overlayText = OverlayText(font, 36, Color.white, -110f);
    }

    private Text OverlayText(Font font, int size, Color color, float y)
    {
        var t = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(overlay.transform, false);
        t.font = font;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.rectTransform.sizeDelta = new Vector2(1600f, 300f);
        t.rectTransform.anchoredPosition = new Vector2(0f, y);
        return t;
    }

    private void Thump()
    {
        if (RouletteScreen.Instant)
            return;
        const int rate = 44100;
        int n = rate / 6;
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            data[i] = Mathf.Sin(2f * Mathf.PI * 60f * t) * Mathf.Exp(-t * 25f) * 0.5f;
        }
        var clip = AudioClip.Create("Thump", n, 1, rate, false);
        clip.SetData(data, 0);
        audioSource.PlayOneShot(clip);
    }
}
