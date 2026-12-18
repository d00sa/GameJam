using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Turn-based showdown with the professor, shown over the game in pixel art.
/// Menu: 싸우기 · 변명하기 / 가방 · 도망치기. Keys: arrows/WASD move, F/Enter/Space choose,
/// Esc/Backspace/X go back. Mouse clicks work too.
/// Build it with <see cref="Begin"/>; the result comes back through the callback.
/// </summary>
public sealed class ProfessorBattle : MonoBehaviour
{
    public enum Result { Won, Lost, Ran }
    public enum Command { Fight = 0, Excuse = 1, Bag = 2, Run = 3 }
    public enum Phase { Intro, Message, Commands, Skills, Bag, Over }

    public sealed class Skill
    {
        public string name;
        public string info;
        public int minDamage;
        public int maxDamage;
        public float accuracy;
        public bool lowersAttack;
        public float flinchChance;
    }

    private sealed class EnemyMove
    {
        public string name;
        public int minDamage;
        public int maxDamage;
        public int heal;
        public float weight;
    }

    // ---------- tuning ----------
    public const string ProfessorName = "김교수";
    public const string PlayerName = "나";
    private const int PlayerLevel = 1;
    private const int ProfessorLevel = 99;
    private const float Unit = 8f; // one art pixel (240x135 art) = 8 UI pixels on the 1920x1080 stage

    public static readonly string[] CommandLabels = { "싸우기", "변명하기", "가방", "도망치기" };

    public static readonly Skill[] Skills =
    {
        new Skill { name = "째려보기", info = "공격력 ↓", minDamage = 0, maxDamage = 0, accuracy = 1f, lowersAttack = true },
        new Skill { name = "식판 휘두르기", info = "위력 9~13 · 명중 95", minDamage = 9, maxDamage = 13, accuracy = 0.95f },
        new Skill { name = "출석 체크 외치기", info = "위력 5~7 · 자주 움찔", minDamage = 5, maxDamage = 7, accuracy = 1f, flinchChance = 0.5f },
        new Skill { name = "학식 플렉스", info = "위력 14~20 · 명중 80", minDamage = 14, maxDamage = 20, accuracy = 0.8f },
    };

    private static readonly EnemyMove[] ProfessorMoves =
    {
        new EnemyMove { name = "기습 퀴즈", minDamage = 2, maxDamage = 4, weight = 0.4f },
        new EnemyMove { name = "과제 폭탄", minDamage = 3, maxDamage = 5, weight = 0.3f },
        new EnemyMove { name = "출석 부르기", minDamage = 1, maxDamage = 2, heal = 3, weight = 0.2f },
        new EnemyMove { name = "F 학점", minDamage = 6, maxDamage = 8, weight = 0.1f },
    };

    private static readonly string[] Excuses =
    {
        "버스가 너무 막혔어요!",
        "강의실이 너무 멀어요!",
        "아침을 못 먹었어요…",
        "친구가 자리 맡아 달랬어요!",
        "교수님 수업 너무 좋아해요!",
    };

    private static readonly string[] HealingWords = { "김밥", "도시락", "빵", "우유", "물", "라면", "밥", "커피", "음료", "과자", "샌드위치" };

    /// <summary>Tests: no waiting for keys and no animation time.</summary>
    public static bool Instant { get; set; }

    /// <summary>The professor ran off (the emergency hammer came out of the bag).</summary>
    public bool ProfessorFled { get; private set; }

    public static ProfessorBattle Current { get; private set; }
    public static bool IsOpen => Current != null;

    // ---------- state ----------
    private Action<Result> onFinished;
    private System.Random rng = new System.Random();
    private int playerMaxHp = 40;
    private int professorMaxHp = 40;
    private float shownPlayerHp;
    private float shownProfessorHp;
    private int attackDownStacks;
    private bool professorAngry;
    private bool professorSkipsTurn;

    private int cursor;
    private int? choice;
    private bool backPressed;
    private bool advanceRequested;
    private readonly List<string> log = new List<string>();

    public Phase CurrentPhase { get; private set; } = Phase.Intro;
    public int PlayerHp { get; private set; }
    public int ProfessorHp { get; private set; }
    public IReadOnlyList<string> Log => log;
    public Result? Outcome { get; private set; }

    // ---------- UI ----------
    private RectTransform stage;
    private Image flash;
    private RectTransform professorSprite;
    private RectTransform playerSprite;
    private Image professorImage;
    private Image playerImage;
    private RectTransform professorStatus;
    private RectTransform playerStatus;
    private RectTransform professorHpFill;
    private RectTransform playerHpFill;
    private Text playerHpText;
    private Text message;
    private Text moreArrow;
    private GameObject commandPanel;
    private GameObject skillPanel;
    private GameObject bagPanel;
    private Text skillInfo;
    private readonly List<Text> commandTexts = new List<Text>();
    private readonly List<Text> skillTexts = new List<Text>();
    private readonly List<Text> bagTexts = new List<Text>();
    private readonly List<ItemData> bagItems = new List<ItemData>();
    private Font font;

    /// <summary>Opens the battle. <paramref name="finished"/> gets the result after the screen closes.</summary>
    public static ProfessorBattle Begin(Action<Result> finished, int? seed = null)
    {
        if (Current != null)
            Current.Close();

        var go = new GameObject("ProfessorBattle");
        var battle = go.AddComponent<ProfessorBattle>();
        battle.onFinished = finished;
        if (seed.HasValue)
            battle.rng = new System.Random(seed.Value);
        battle.PlayerHp = battle.playerMaxHp;
        battle.ProfessorHp = battle.professorMaxHp;
        battle.Build();
        Current = battle;
        battle.StartCoroutine(battle.Run());
        return battle;
    }

    /// <summary>Change hit points (tests, or tuning a scene).</summary>
    public void SetStats(int playerHp, int professorHp, int? playerMax = null)
    {
        playerMaxHp = Mathf.Max(1, playerMax ?? playerHp);
        PlayerHp = Mathf.Clamp(playerHp, 1, playerMaxHp);
        ProfessorHp = professorMaxHp = Mathf.Max(1, professorHp);
        shownPlayerHp = PlayerHp;
        shownProfessorHp = ProfessorHp;
        RefreshHp();
    }

    // ---------- choices (keyboard, mouse and tests all end up here) ----------

    public void Choose(Command command) => Pick((int)command, Phase.Commands);
    public void ChooseSkill(int index) => Pick(index, Phase.Skills);
    public void ChooseItem(int index) => Pick(index, Phase.Bag);
    public void Back() => backPressed = true;
    public void Advance() => advanceRequested = true;

    private void Pick(int index, Phase phase)
    {
        if (CurrentPhase != phase)
            return;
        cursor = index;
        choice = index;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || GameSession.GameplayBlocked)
            return;

        bool confirm = kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
        bool back = kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame;

        if (CurrentPhase == Phase.Message || CurrentPhase == Phase.Intro)
        {
            if (confirm && CurrentPhase == Phase.Message)
                GameAudio.Play("Cursor", 0.6f);
            if (confirm)
                advanceRequested = true;
            return;
        }

        int count = CurrentPhase == Phase.Commands ? 4 : CurrentPhase == Phase.Skills ? Skills.Length : bagItems.Count;
        if (CurrentPhase == Phase.Commands || CurrentPhase == Phase.Skills || CurrentPhase == Phase.Bag)
        {
            int c = cursor;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) c -= c % 2 == 1 ? 1 : 0;
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) c += c % 2 == 0 ? 1 : 0;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) c -= 2;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) c += 2;
            if (count > 0 && c >= 0 && c < count && c != cursor)
            {
                cursor = c;
                GameAudio.Play("Cursor");
            }
            RefreshCursor();

            if (confirm && count > 0)
            {
                choice = cursor;
                GameAudio.Play("Select");
            }
            if (back && CurrentPhase != Phase.Commands)
                backPressed = true;
        }
    }

    // ---------- the battle ----------

    private IEnumerator Run()
    {
        yield return Intro();
        yield return Say($"앗! 맨 앞에 있던 건 {ProfessorName}였다!");
        yield return Say($"{ProfessorName}이(가) 승부를 걸어왔다!");

        while (true)
        {
            professorSkipsTurn = false;
            bool tookTurn = false;
            while (!tookTurn)
            {
                ShowPanel(Phase.Commands);
                yield return WaitForChoice();
                var command = (Command)choice.Value;

                switch (command)
                {
                    case Command.Fight:
                        ShowPanel(Phase.Skills);
                        yield return WaitForChoice();
                        if (choice == null)
                            continue; // went back
                        yield return UseSkill(Skills[choice.Value]);
                        tookTurn = true;
                        break;

                    case Command.Excuse:
                        yield return MakeExcuse();
                        tookTurn = true;
                        break;

                    case Command.Bag:
                        if (Inventory.Instance.Count == 0)
                        {
                            yield return Say("가방이 비어 있다!");
                            continue;
                        }
                        ShowPanel(Phase.Bag);
                        yield return WaitForChoice();
                        if (choice == null)
                            continue;
                        yield return UseItem(bagItems[choice.Value]);
                        if (ProfessorFled)
                        {
                            yield return Finish(Result.Won);
                            yield break;
                        }
                        tookTurn = true;
                        break;

                    case Command.Run:
                        GameAudio.Play("Escape");
                        yield return Say("줄 맨 뒤로 도망쳤다…");
                        yield return Finish(Result.Ran);
                        yield break;
                }
            }

            if (ProfessorHp <= 0)
            {
                yield return Faint(professorSprite, professorImage);
                GameAudio.Jingle("BattleWin");
                yield return Say($"{ProfessorName}은(는) 쓰러졌다!");
                yield return Say($"{ProfessorName}: 허허… 자네, 먼저 먹게.");
                yield return Finish(Result.Won);
                yield break;
            }

            if (professorSkipsTurn)
                continue;

            yield return ProfessorTurn();
            if (PlayerHp <= 0)
            {
                yield return Faint(playerSprite, playerImage);
                GameAudio.Jingle("BattleLose");
                yield return Say("정신이 아득해졌다…");
                yield return Finish(Result.Lost);
                yield break;
            }
        }
    }

    private IEnumerator UseSkill(Skill skill)
    {
        ShowPanel(Phase.Message);
        yield return Say($"{PlayerName}의 {skill.name}!");
        yield return Lunge(playerSprite, new Vector2(1f, 0.6f));

        if (rng.NextDouble() > skill.accuracy)
        {
            GameAudio.Play("Miss");
            yield return Say("하지만 빗나갔다!");
            yield break;
        }

        if (skill.maxDamage > 0)
        {
            int damage = rng.Next(skill.minDamage, skill.maxDamage + 1);
            ProfessorHp = Mathf.Max(0, ProfessorHp - damage);
            yield return Hit(professorSprite, professorImage);
            yield return DrainHp();
            yield return Say(damage >= 14 ? "제대로 먹혔다!" : $"{ProfessorName}에게 {damage}의 데미지!");
        }

        if (skill.lowersAttack)
        {
            if (attackDownStacks < 2)
            {
                attackDownStacks++;
                yield return Hit(professorSprite, professorImage, light: true);
                yield return Say($"{ProfessorName}이(가) 살짝 움츠러들었다! (공격력 ↓)");
            }
            else
            {
                yield return Say($"{ProfessorName}은(는) 더 이상 움츠러들지 않는다!");
            }
        }

        if (ProfessorHp > 0 && skill.flinchChance > 0f && rng.NextDouble() < skill.flinchChance)
        {
            professorSkipsTurn = true;
            yield return Say($"{ProfessorName}이(가) 깜짝 놀라 움찔했다!");
        }
    }

    private IEnumerator MakeExcuse()
    {
        ShowPanel(Phase.Message);
        string excuse = Excuses[rng.Next(Excuses.Length)];
        yield return Say($"{PlayerName}: \"{excuse}\"");

        double roll = rng.NextDouble();
        if (roll < 0.55)
        {
            professorSkipsTurn = true;
            yield return Say($"{ProfessorName}은(는) 어이가 없어서 할 말을 잃었다!");
        }
        else if (roll < 0.9)
        {
            yield return Say($"{ProfessorName}: \"핑계는 됐네.\"");
        }
        else
        {
            professorAngry = true;
            yield return Hit(professorSprite, professorImage, light: true);
            yield return Say($"{ProfessorName}이(가) 화났다! 다음 공격이 세진다!");
        }
    }

    private IEnumerator UseItem(ItemData item)
    {
        ShowPanel(Phase.Message);
        yield return Say($"{PlayerName}은(는) {item.DisplayName}을(를) 꺼냈다!");

        bool food = false;
        foreach (string word in HealingWords)
            food |= item.DisplayName.Contains(word);

        if (item.DisplayName.Contains("망치"))
        {
            // The emergency hammer from the bus: the professor wants no part of it.
            yield return Lunge(playerSprite, new Vector2(1f, 0.6f));
            yield return Say($"{PlayerName}은(는) {item.DisplayName}을(를) 번쩍 들어 올렸다!");
            yield return Hit(professorSprite, professorImage, light: true);
            yield return Say($"{ProfessorName}의 얼굴이 하얗게 질렸다…!");
            ProfessorFled = true;
            GameAudio.Play("Escape");
            Vector2 home = professorSprite.anchoredPosition;
            yield return Tween(0.5f, k => professorSprite.anchoredPosition = home + new Vector2(260f * Unit * k * k, 0f));
            professorImage.enabled = false;
            GameAudio.Jingle("BattleWin");
            yield return Say($"{ProfessorName}은(는) 줄을 버리고 도망쳤다!");
        }
        else if (food)
        {
            int before = PlayerHp;
            PlayerHp = Mathf.Min(playerMaxHp, PlayerHp + 10);
            Inventory.Instance.Remove(item);
            yield return DrainHp();
            yield return Say($"체력이 {PlayerHp - before} 회복됐다!");
        }
        else
        {
            yield return Say("…하지만 아무 일도 일어나지 않았다.");
        }
    }

    private IEnumerator ProfessorTurn()
    {
        EnemyMove move = PickProfessorMove();
        yield return Say($"{ProfessorName}의 {move.name}!");
        yield return Lunge(professorSprite, new Vector2(-1f, -0.6f));

        float damage = rng.Next(move.minDamage, move.maxDamage + 1);
        damage *= Mathf.Pow(0.7f, attackDownStacks);
        if (professorAngry)
            damage *= 1.5f;
        professorAngry = false;
        int dealt = Mathf.Max(1, Mathf.RoundToInt(damage));

        PlayerHp = Mathf.Max(0, PlayerHp - dealt);
        yield return Hit(playerSprite, playerImage);
        yield return DrainHp();
        yield return Say(dealt >= 10 ? "엄청 아프다…!" : $"{PlayerName}은(는) {dealt}의 데미지를 입었다!");

        if (move.heal > 0 && ProfessorHp < professorMaxHp)
        {
            ProfessorHp = Mathf.Min(professorMaxHp, ProfessorHp + move.heal);
            yield return DrainHp();
            yield return Say($"{ProfessorName}은(는) 출석부를 보며 기운을 차렸다!");
        }
    }

    private EnemyMove PickProfessorMove()
    {
        float total = 0f;
        foreach (EnemyMove m in ProfessorMoves)
            total += m.weight;
        double roll = rng.NextDouble() * total;
        foreach (EnemyMove m in ProfessorMoves)
        {
            roll -= m.weight;
            if (roll <= 0)
                return m;
        }
        return ProfessorMoves[0];
    }

    private IEnumerator Finish(Result result)
    {
        Outcome = result;
        CurrentPhase = Phase.Over;
        yield return FadeOut();
        Close();
        onFinished?.Invoke(result);
    }

    /// <summary>Removes the battle screen without a result (e.g. the line was left).</summary>
    public void Close()
    {
        if (Current == this)
            Current = null;
        if (this != null && gameObject != null)
            Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (Current == this)
            Current = null;
    }

    // ---------- waiting ----------

    private IEnumerator WaitForChoice()
    {
        choice = null;
        backPressed = false;
        RefreshCursor();
        while (choice == null && !backPressed)
            yield return null;
        if (backPressed)
            choice = null;
        // Wait a frame so the key that chose doesn't also skip the next message.
        yield return null;
    }

    private IEnumerator Say(string text)
    {
        log.Add(text);
        Phase previous = CurrentPhase;
        CurrentPhase = Phase.Message;
        ShowPanel(Phase.Message);
        moreArrow.enabled = false;

        if (Instant)
        {
            message.text = text;
            yield break;
        }

        advanceRequested = false;
        message.text = "";
        float shown = 0f;
        while (shown < text.Length)
        {
            if (advanceRequested)
            {
                advanceRequested = false;
                break;
            }
            shown += Time.deltaTime * 40f;
            message.text = text.Substring(0, Mathf.Min(text.Length, Mathf.FloorToInt(shown)));
            yield return null;
        }
        message.text = text;
        yield return null;

        advanceRequested = false;
        float t = 0f;
        while (!advanceRequested)
        {
            t += Time.deltaTime;
            moreArrow.enabled = (t % 0.8f) < 0.5f;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                break;
            yield return null;
        }
        advanceRequested = false;
        moreArrow.enabled = false;
        yield return null;
    }

    // ---------- animations ----------

    private IEnumerator Tween(float duration, Action<float> step)
    {
        if (Instant || duration <= 0f)
        {
            step(1f);
            yield break;
        }
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            step(Mathf.Clamp01(t / duration));
            yield return null;
        }
        step(1f);
    }

    private IEnumerator Intro()
    {
        CurrentPhase = Phase.Intro;
        GameAudio.Jingle("Encounter");
        commandPanel.SetActive(false);
        professorStatus.gameObject.SetActive(false);
        playerStatus.gameObject.SetActive(false);
        message.text = "";

        // Flash, flash, then a wipe into the battle.
        flash.gameObject.SetActive(true);
        for (int i = 0; i < 3; i++)
        {
            flash.color = Color.white;
            yield return Tween(0.07f, _ => { });
            flash.color = new Color(0f, 0f, 0f, 0.9f);
            yield return Tween(0.07f, _ => { });
        }
        flash.color = Color.black;
        stage.gameObject.SetActive(true);

        Vector2 profHome = professorSprite.anchoredPosition;
        Vector2 playerHome = playerSprite.anchoredPosition;
        yield return Tween(0.6f, k =>
        {
            float e = 1f - (1f - k) * (1f - k);
            flash.color = new Color(0f, 0f, 0f, 1f - k);
            professorSprite.anchoredPosition = profHome + new Vector2(-170f * Unit * (1f - e), 0f);
            playerSprite.anchoredPosition = playerHome + new Vector2(200f * Unit * (1f - e), 0f);
        });
        flash.gameObject.SetActive(false);

        professorStatus.gameObject.SetActive(true);
        yield return Pop(professorStatus);
        playerStatus.gameObject.SetActive(true);
        yield return Pop(playerStatus);
    }

    private IEnumerator Pop(RectTransform rt)
    {
        yield return Tween(0.18f, k => rt.localScale = Vector3.one * (0.6f + 0.4f * Mathf.Sin(k * Mathf.PI * 0.5f) + 0.08f * Mathf.Sin(k * Mathf.PI)));
        rt.localScale = Vector3.one;
    }

    private IEnumerator Lunge(RectTransform rt, Vector2 direction)
    {
        Vector2 home = rt.anchoredPosition;
        Vector2 offset = direction.normalized * 12f * Unit;
        GameAudio.Play("Lunge");
        yield return Tween(0.09f, k => rt.anchoredPosition = home + offset * k);
        yield return Tween(0.14f, k => rt.anchoredPosition = home + offset * (1f - k));
        rt.anchoredPosition = home;
    }

    private IEnumerator Hit(RectTransform rt, Image image, bool light = false)
    {
        Vector2 home = rt.anchoredPosition;
        int blinks = light ? 2 : 4;
        GameAudio.Play(light ? "HitLight" : "Hit");
        for (int i = 0; i < blinks; i++)
        {
            image.enabled = false;
            rt.anchoredPosition = home + new Vector2((i % 2 == 0 ? 2f : -2f) * Unit, 0f);
            yield return Tween(0.06f, _ => { });
            image.enabled = true;
            rt.anchoredPosition = home;
            yield return Tween(0.06f, _ => { });
        }
        image.enabled = true;
        rt.anchoredPosition = home;
    }

    private IEnumerator Faint(RectTransform rt, Image image)
    {
        GameAudio.Play("Faint");
        Vector2 home = rt.anchoredPosition;
        yield return Tween(0.5f, k =>
        {
            rt.anchoredPosition = home + new Vector2(0f, -40f * Unit * k * k);
            image.color = new Color(1f, 1f, 1f, 1f - k);
        });
        image.enabled = false;
    }

    private IEnumerator DrainHp()
    {
        float fromP = shownPlayerHp, fromE = shownProfessorHp;
        if (PlayerHp > fromP + 0.5f || ProfessorHp > fromE + 0.5f)
            GameAudio.Play("Heal");
        else if (PlayerHp < fromP - 0.5f || ProfessorHp < fromE - 0.5f)
            GameAudio.Play("HpDrain");
        yield return Tween(0.45f, k =>
        {
            shownPlayerHp = Mathf.Lerp(fromP, PlayerHp, k);
            shownProfessorHp = Mathf.Lerp(fromE, ProfessorHp, k);
            RefreshHp();
        });
        shownPlayerHp = PlayerHp;
        shownProfessorHp = ProfessorHp;
        RefreshHp();
    }

    private IEnumerator FadeOut()
    {
        flash.gameObject.SetActive(true);
        flash.transform.SetAsLastSibling();
        yield return Tween(0.4f, k => flash.color = new Color(0f, 0f, 0f, k));
    }

    // ---------- building the screen ----------

    private static readonly Color Ink = new Color32(24, 24, 32, 255);
    private static readonly Color Frame = new Color32(120, 132, 150, 255);
    private static readonly Color Paper = new Color32(248, 246, 236, 255);
    private static readonly Color Night = new Color32(52, 64, 86, 255);

    private void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();

        var backdrop = NewImage("Backdrop", transform, Color.black);
        Stretch(backdrop.rectTransform);

        stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
        stage.SetParent(transform, false);
        stage.sizeDelta = new Vector2(240f * Unit, 135f * Unit);
        stage.gameObject.SetActive(false);

        var bg = NewImage("Background", stage, Color.white);
        bg.sprite = Resources.Load<Sprite>("Battle/BattleBackground");
        Place(bg.rectTransform, 0, 0, 240, 135);

        professorImage = NewImage("Professor", stage, Color.white);
        professorImage.sprite = Resources.Load<Sprite>("Battle/BattleProfessor");
        professorSprite = professorImage.rectTransform;
        Place(professorSprite, 159, 2, 48, 64);

        playerImage = NewImage("Player", stage, Color.white);
        playerImage.sprite = Resources.Load<Sprite>("Battle/BattlePlayer");
        playerSprite = playerImage.rectTransform;
        Place(playerSprite, 28, 34, 72, 96);

        // Professor status (top left).
        professorStatus = Box("ProfessorStatus", 6, 8, 104, 34, Paper);
        Label(professorStatus, ProfessorName, 5, 1, 60, 13, 72, Ink);
        Label(professorStatus, $"Lv.{ProfessorLevel}", 64, 3, 32, 11, 52, Ink);
        professorHpFill = HpBar(professorStatus, 10, 17, 70);

        // Player status (right).
        playerStatus = Box("PlayerStatus", 130, 74, 234, 106, Paper);
        Label(playerStatus, PlayerName, 6, 1, 40, 13, 72, Ink);
        Label(playerStatus, $"Lv.{PlayerLevel}", 68, 3, 30, 11, 52, Ink);
        playerHpFill = HpBar(playerStatus, 12, 16, 70);
        playerHpText = Label(playerStatus, "", 40, 21, 56, 10, 52, Ink, TextAnchor.UpperRight);

        // Message box (left) — always there, menus sit on its right or over it.
        var messageBox = Box("MessageBox", 0, 107, 239, 134, Night);
        message = Label(messageBox, "", 7, 2, 222, 24, 60, Color.white);
        message.lineSpacing = 1.1f;
        moreArrow = Label(messageBox, "▼", 224, 15, 10, 10, 48, new Color32(255, 220, 120, 255));
        moreArrow.enabled = false;

        // Commands: 싸우기 변명하기 / 가방 도망치기
        commandPanel = Box("Commands", 135, 107, 239, 134, Paper).gameObject;
        for (int i = 0; i < 4; i++)
        {
            int col = i % 2, row = i / 2;
            commandTexts.Add(Option(commandPanel.transform, CommandLabels[i], 6 + col * 50, 2 + row * 12, 48, 11, i, Phase.Commands));
        }

        // Skills over the whole bottom, with info on the right.
        skillPanel = new GameObject("Skills", typeof(RectTransform));
        skillPanel.transform.SetParent(stage, false);
        Stretch((RectTransform)skillPanel.transform);
        var skillBox = Box("SkillList", 0, 107, 170, 134, Paper, skillPanel.transform);
        for (int i = 0; i < Skills.Length; i++)
        {
            int col = i % 2, row = i / 2;
            skillTexts.Add(Option(skillBox, Skills[i].name, 6 + col * 82, 2 + row * 12, 80, 11, i, Phase.Skills));
        }
        var infoBox = Box("SkillInfo", 171, 107, 239, 134, Paper, skillPanel.transform);
        skillInfo = Label(infoBox, "", 4, 2, 62, 24, 44, Ink);
        Label(infoBox, "X: 뒤로", 4, 17, 62, 9, 40, new Color32(110, 110, 120, 255));
        skillPanel.SetActive(false);

        // Bag: items in two columns over the bottom.
        bagPanel = new GameObject("Bag", typeof(RectTransform));
        bagPanel.transform.SetParent(stage, false);
        Stretch((RectTransform)bagPanel.transform);
        var bagBox = Box("BagList", 0, 79, 239, 134, Paper, bagPanel.transform);
        Label(bagBox, "가방  (X: 뒤로)", 6, 1, 120, 11, 52, Ink);
        for (int i = 0; i < Inventory.DefaultCapacity + 1; i++)
        {
            int col = i % 2, row = i / 2;
            bagTexts.Add(Option(bagBox, "", 6 + col * 116, 13 + row * 10, 110, 10, i, Phase.Bag));
        }
        bagPanel.SetActive(false);

        flash = NewImage("Flash", transform, Color.black);
        Stretch(flash.rectTransform);
        flash.raycastTarget = false;

        shownPlayerHp = PlayerHp;
        shownProfessorHp = ProfessorHp;
        RefreshHp();
    }

    private void ShowPanel(Phase phase)
    {
        if (phase == Phase.Commands || phase == Phase.Skills || phase == Phase.Bag)
        {
            CurrentPhase = phase;
            cursor = 0;
        }

        commandPanel.SetActive(phase == Phase.Commands);
        skillPanel.SetActive(phase == Phase.Skills);
        bagPanel.SetActive(phase == Phase.Bag);

        if (phase == Phase.Commands)
            message.text = "무엇을 할까?";
        if (phase == Phase.Bag)
        {
            bagItems.Clear();
            bagItems.AddRange(Inventory.Instance.Items);
            for (int i = 0; i < bagTexts.Count; i++)
            {
                bool has = i < bagItems.Count;
                bagTexts[i].transform.parent.gameObject.SetActive(has);
                if (has)
                    bagTexts[i].text = bagItems[i].DisplayName;
            }
        }
        RefreshCursor();
    }

    private void RefreshCursor()
    {
        List<Text> list = CurrentPhase == Phase.Commands ? commandTexts
            : CurrentPhase == Phase.Skills ? skillTexts
            : CurrentPhase == Phase.Bag ? bagTexts : null;
        foreach (var group in new[] { commandTexts, skillTexts, bagTexts })
        {
            for (int i = 0; i < group.Count; i++)
            {
                Text arrow = group[i].transform.parent.Find("Arrow").GetComponent<Text>();
                arrow.enabled = group == list && i == cursor;
            }
        }
        if (CurrentPhase == Phase.Skills && cursor < Skills.Length)
            skillInfo.text = Skills[cursor].info;
    }

    private void RefreshHp()
    {
        if (playerHpFill == null)
            return;
        SetFill(playerHpFill, shownPlayerHp / playerMaxHp);
        SetFill(professorHpFill, shownProfessorHp / professorMaxHp);
        playerHpText.text = $"{Mathf.CeilToInt(shownPlayerHp)}/ {playerMaxHp}";
    }

    private static void SetFill(RectTransform fill, float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        fill.anchorMax = new Vector2(fraction, 1f);
        var image = fill.GetComponent<Image>();
        image.color = fraction > 0.5f ? new Color32(88, 200, 104, 255)
            : fraction > 0.2f ? new Color32(240, 196, 48, 255)
            : new Color32(226, 70, 60, 255);
    }

    private RectTransform HpBar(RectTransform parent, float x, float y, float width)
    {
        var frame = NewImage("HpBar", parent, Ink);
        PlaceIn(frame.rectTransform, x, y, width + 14, 5);
        var tag = NewImage("Tag", frame.rectTransform, new Color32(255, 196, 60, 255));
        PlaceIn(tag.rectTransform, 1, 1, 11, 3);
        var hp = Label(tag.rectTransform, "HP", 0, -1, 11, 5, 28, Ink, TextAnchor.MiddleCenter);
        hp.fontStyle = FontStyle.Bold;
        var track = NewImage("Track", frame.rectTransform, new Color32(80, 80, 88, 255));
        PlaceIn(track.rectTransform, 13, 1, width, 3);
        var fill = NewImage("Fill", track.rectTransform, Color.green);
        var rt = fill.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    private Text Option(Transform parent, string text, float x, float y, float w, float h, int index, Phase phase)
    {
        var hit = NewImage($"Option{index}", parent, new Color(0, 0, 0, 0));
        PlaceIn(hit.rectTransform, x, y, w, h);
        hit.raycastTarget = true;
        var button = hit.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() =>
        {
            if (phase == Phase.Bag && index >= bagItems.Count)
                return;
            Pick(index, phase);
        });
        var arrow = Label(hit.rectTransform, "▶", -1, 0, 6, h, 44, Ink);
        arrow.name = "Arrow";
        arrow.enabled = false;
        return Label(hit.rectTransform, text, 6, 0, w - 6, h, h >= 11 ? 58 : 52, Ink);
    }

    private RectTransform Box(string name, float x0, float y0, float x1, float y1, Color fill, Transform parent = null)
    {
        var outer = NewImage(name, parent != null ? parent : stage, Ink);
        Place(outer.rectTransform, x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        var mid = NewImage("Frame", outer.rectTransform, Frame);
        Inset(mid.rectTransform, 1);
        var inner = NewImage("Fill", mid.rectTransform, fill);
        Inset(inner.rectTransform, 1);
        return outer.rectTransform;
    }

    private Text Label(RectTransform parent, string text, float x, float y, float w, float h, int size, Color color,
        TextAnchor anchor = TextAnchor.UpperLeft)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.text = text;
        PlaceIn(t.rectTransform, x, y, w, h);
        return t;
    }

    private static Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>Position in art pixels (240x135, top-left origin) on the stage.</summary>
    private static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x * Unit, -y * Unit);
        rt.sizeDelta = new Vector2(w * Unit, h * Unit);
    }

    /// <summary>Position in art pixels relative to the top-left of <paramref name="rt"/>'s parent.</summary>
    private static void PlaceIn(RectTransform rt, float x, float y, float w, float h) => Place(rt, x, y, w, h);

    private static void Inset(RectTransform rt, float pixels)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pixels * Unit, pixels * Unit);
        rt.offsetMax = new Vector2(-pixels * Unit, -pixels * Unit);
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
