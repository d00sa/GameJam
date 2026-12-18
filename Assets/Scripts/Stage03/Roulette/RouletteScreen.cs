using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Optional art: with it the roulette is played facing the opponent over a background.</summary>
public sealed class RouletteLook
{
    public Sprite background;
    public Sprite opponent;
    public Sprite opponentHit;    // shown for a moment when the opponent gets hit
    public Sprite opponentHappy;  // shown for a moment when you get hit
    public Vector2 opponentSize = new Vector2(576f, 768f);
    public Vector2 opponentPosition = new Vector2(0f, 120f);
    public Sprite weapon;         // nozzle pointing left; held in the right fist
    public Sprite arms;           // first-person arms (bottom centre), drawn over the weapon's grip
    public Sprite heldWeapon;     // optional: the weapon seen from behind, gripped in the right fist
    public Vector2 heldGrip = new Vector2(0.62f, 0.125f);   // where the fist holds it (0..1 of the sprite)
    public Vector2 heldNozzle = new Vector2(0.49f, 0.62f);  // where the water comes out
    public float heldScale = 6.2f;                         // screen pixels per sprite pixel
    public Color hitColor = new Color32(70, 160, 255, 255);
    public Sprite aimingWeapon;   // optional: hand + weapon from behind, raised at the opponent (replaces the arms)
    public float aimingHeight = 640f;
    public Vector2 aimingNozzle = new Vector2(0.48f, 0.98f);
    public Sprite opponentWeapon; // optional: the weapon pointed at you, held in front of the opponent on their turn
    public Vector2 opponentWeaponPosition = new Vector2(70f, -30f);
    public float opponentWeaponHeight = 330f;
    public Vector2 opponentWeaponNozzle = new Vector2(0.5f, 0.5f);
}

/// <summary>
/// Plain placeholder screen for <see cref="RouletteGame"/> (no art needed): the opponent at the top,
/// the loaded rounds in the middle, you at the bottom, messages and a menu below.
/// Keys: ↑↓/WS move, F/Enter/Space choose, 1~9 pick directly. Mouse works too.
/// Open it with <see cref="Open"/>; the result comes back through the callback.
/// </summary>
public sealed class RouletteScreen : MonoBehaviour
{
    public enum Phase { Message, Choosing, Opponent, Over }
    public enum Result { Won, Lost }

    /// <summary>Tests: no waiting for keys and no animation time.</summary>
    public static bool Instant { get; set; }
    public static RouletteScreen Current { get; private set; }
    public static bool IsOpen => Current != null;

    public RouletteGame Game { get; private set; }
    public Phase CurrentPhase { get; private set; } = Phase.Message;
    public Result? Outcome { get; private set; }
    public IReadOnlyList<string> Log => log;
    public IReadOnlyList<string> Options => options;
    /// <summary>Tests: the opponent waits until this is false.</summary>
    public bool HoldOpponent { get; set; }
    /// <summary>Called right after every shot (before its message).</summary>
    public event Action<RouletteGame.Shot> Fired;
    /// <summary>Optional: replaces the "name  life" label for a side.</summary>
    public Func<RouletteGame.Side, string> LifeLabel { get; set; }
    public RouletteLook Look { get; private set; }

    private RouletteSettings S => Game.Settings;
    private Action<Result> onFinished;
    private readonly List<string> log = new List<string>();
    private readonly List<string> options = new List<string>();
    private int cursor;
    private int? choice;
    private bool advance;
    private PlayerInputHandler lockedInput;

    // ---------- screen ----------
    private static readonly Color Bg = new Color32(22, 24, 32, 255);
    private static readonly Color Panel = new Color32(40, 44, 58, 255);
    private static readonly Color Hidden = new Color32(90, 96, 112, 255);
    private static readonly Color LiveColor = new Color32(220, 64, 64, 255);
    private static readonly Color BlankColor = new Color32(80, 150, 230, 255);
    private static readonly Color LifeOn = new Color32(110, 220, 120, 255);
    private static readonly Color LifeOff = new Color32(60, 64, 76, 255);

    private Font font;
    private RectTransform root;
    private Text title, message, moreArrow, roundsLabel;
    private readonly Text[] names = new Text[2];
    private readonly Text[] itemTexts = new Text[2];
    private readonly List<Image>[] lifeCells = { new List<Image>(), new List<Image>() };
    private RectTransform roundsRow;
    private readonly List<Image> roundImages = new List<Image>();
    private RectTransform menu;
    private readonly List<Text> optionTexts = new List<Text>();
    private Image flash;
    private Image opponentImage;
    private Image weapon;
    private Image arms;
    private RectTransform hands;
    private int reactionToken;
    private bool revealRounds;
    private AudioSource audioSource;

    /// <summary>Opens the roulette. <paramref name="finished"/> gets the result after the screen closes.</summary>
    public static RouletteScreen Open(RouletteSettings settings, Action<Result> finished, int? seed = null, RouletteLook look = null)
    {
        if (Current != null)
            Current.Close();
        var go = new GameObject("Roulette");
        var screen = go.AddComponent<RouletteScreen>();
        screen.Game = new RouletteGame(settings, seed);
        screen.onFinished = finished;
        screen.Look = look;
        Current = screen;
        screen.Build();
        screen.lockedInput = FindAnyObjectByType<PlayerInputHandler>();
        if (screen.lockedInput != null)
            screen.lockedInput.SetMovementLocked(true);
        screen.StartCoroutine(screen.Run());
        return screen;
    }

    // ---------- choices (keys, mouse and tests all end up here) ----------

    public void Choose(int option)
    {
        if (CurrentPhase != Phase.Choosing || option < 0 || option >= options.Count)
            return;
        cursor = option;
        choice = option;
    }

    public void AimAtOpponent() => Choose(0);
    public void AimAtSelf() => Choose(1);
    public void UseItem(int slot) => Choose(2 + slot);
    public void Advance() => advance = true;

    private void Update()
    {
        if (GameSession.GameplayBlocked)
            return;

        var kb = Keyboard.current;
        bool confirm = kb != null && (kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
        var mouse = Mouse.current;
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;

        if (CurrentPhase == Phase.Message || CurrentPhase == Phase.Over)
        {
            if (confirm || click)
                advance = true;
            return;
        }
        if (CurrentPhase != Phase.Choosing)
            return;

        if (kb != null)
        {
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) cursor = Mathf.Max(0, cursor - 1);
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) cursor = Mathf.Min(options.Count - 1, cursor + 1);
            for (int i = 0; i < Mathf.Min(9, options.Count); i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame)
                    choice = cursor = i;
            if (confirm)
                choice = cursor;
        }
        if (click)
        {
            Vector2 point = mouse.position.ReadValue();
            for (int i = 0; i < optionTexts.Count && i < options.Count; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(optionTexts[i].rectTransform, point))
                    choice = cursor = i;
        }
        RefreshMenu();
    }

    // ---------- the game ----------

    private IEnumerator Run()
    {
        Refresh();
        yield return Say(S.intro);
        yield return Say(S.rules);

        Game.Turn = RouletteGame.Side.Player;
        while (!Game.IsOver)
        {
            if (Game.Rounds.Count == 0)
                yield return LoadRounds();
            if (Game.Turn == RouletteGame.Side.Player)
                yield return PlayerTurn();
            else
                yield return OpponentTurn();
        }

        Outcome = Game.Winner == RouletteGame.Side.Player ? Result.Won : Result.Lost;
        yield return Say(Outcome == Result.Won ? S.win : S.lose);
        Close();
    }

    private IEnumerator LoadRounds()
    {
        var (live, blank) = Game.Load();
        revealRounds = true; // show what went in, then hide it
        Refresh();
        Beep(660f, 0.08f);
        yield return Say(S.loaded, ("liveCount", live.ToString()), ("blankCount", blank.ToString()));
        revealRounds = false;
        Refresh();
    }

    private IEnumerator PlayerTurn()
    {
        while (true)
        {
            BuildMenu();
            CurrentPhase = Phase.Choosing;
            choice = null;
            while (choice == null)
                yield return null;
            int picked = choice.Value;
            HideMenu();

            if (picked < 2)
            {
                yield return Shoot(picked == 0 ? RouletteGame.Side.Opponent : RouletteGame.Side.Player);
                yield break;
            }

            int slot = picked - 2;
            if (!Game.CanUse(RouletteGame.Side.Player, slot))
            {
                yield return Say("지금은 쓸 수 없다.");
                continue;
            }
            yield return DoItem(RouletteGame.Side.Player, slot);
            if (Game.Rounds.Count == 0)
                yield break; // reload, still your turn
        }
    }

    private IEnumerator OpponentTurn()
    {
        CurrentPhase = Phase.Opponent;
        while (HoldOpponent)
            yield return null;
        yield return Say(S.opponentThinking);
        yield return Wait(0.4f);
        for (int guard = 0; guard < 8; guard++)
        {
            var (slot, target) = Game.Think(RouletteGame.Side.Opponent);
            if (slot >= 0)
            {
                yield return DoItem(RouletteGame.Side.Opponent, slot);
                if (Game.Rounds.Count == 0)
                    yield break;
                continue;
            }
            yield return Shoot(target);
            yield break;
        }
        yield return Shoot(RouletteGame.Side.Player);
    }

    private IEnumerator Shoot(RouletteGame.Side target)
    {
        var shooter = Game.Turn;
        yield return Say(target == shooter ? S.aimsSelf : S.aims, ("shooter", NameOf(shooter)), ("target", NameOf(target)));
        Beep(440f, 0.05f);
        yield return Wait(0.6f); // suspense

        yield return Aim(shooter, target);
        var shot = Game.Fire(target);
        Fired?.Invoke(shot);
        Refresh();
        var extra = new[] { ("shooter", NameOf(shooter)), ("target", NameOf(target)), ("damage", shot.damage.ToString()) };
        if (shot.live)
        {
            if (Look == null) Boom(); // with art, the scene picks its own hit sound (Fired)
            StartCoroutine(Flash(Look != null ? Look.hitColor : LiveColor));
            StartCoroutine(Shake(0.35f, 18f));
            StartCoroutine(Spray(shooter, target, true));
            StartCoroutine(React(target == RouletteGame.Side.Opponent ? Look?.opponentHit : Look?.opponentHappy));
            yield return Say(target == RouletteGame.Side.Player ? S.hitPlayer : S.hitOpponent, extra);
        }
        else
        {
            if (Look == null) Beep(880f, 0.06f);
            StartCoroutine(Spray(shooter, target, false));
            yield return Say(S.blankLine, extra);
        }
        RestWeapon();

        if (Game.IsOver)
            yield break;
        if (shot.nextSkipped)
            yield return Say(S.skipped, ("target", NameOf(RouletteGame.Other(shooter))));
        else if (shot.nextTurn == shooter)
            yield return Say(S.extraTurn, extra);
    }

    private IEnumerator DoItem(RouletteGame.Side user, int slot)
    {
        var use = Game.UseItem(user, slot);
        if (!use.used)
            yield break;
        Refresh();
        Beep(990f, 0.05f);
        bool mine = user == RouletteGame.Side.Player;
        yield return Say(S.usedItem, ("shooter", NameOf(user)), ("item", use.item.name));

        string What(bool live) => live ? S.liveName : S.blankName;
        switch (use.item.effect)
        {
            case RouletteItemEffect.Peek:
                yield return Say(mine ? $"다음 {S.roundName}은(는)… {What(use.revealed == true)}!" : "{opponent}은(는) 몰래 확인했다…");
                break;
            case RouletteItemEffect.Eject:
                yield return Say($"버린 {S.roundName}은(는) {What(use.revealed == true)}이었다(였다).");
                break;
            case RouletteItemEffect.Heal:
                yield return Say($"{NameOf(user)}의 {{life}} +1");
                break;
            case RouletteItemEffect.SkipTurn:
                yield return Say($"{NameOf(RouletteGame.Other(user))}은(는) 다음 차례를 쉰다.");
                break;
            case RouletteItemEffect.DoubleDamage:
                yield return Say("다음 {live}은(는) 피해 2배!");
                break;
            case RouletteItemEffect.Invert:
                yield return Say(mine ? $"다음 {S.roundName}을(를) 뒤집었다." : "{opponent}은(는) 뭔가를 뒤집었다…");
                break;
        }
    }

    // ---------- helpers ----------

    private string NameOf(RouletteGame.Side side) => side == RouletteGame.Side.Player ? S.playerName : S.opponentName;

    public string Format(string template, params (string key, string value)[] extra)
    {
        if (string.IsNullOrEmpty(template))
            return "";
        var s = template;
        foreach (var (key, value) in extra)
            s = s.Replace("{" + key + "}", value);
        s = s.Replace("{player}", S.playerName).Replace("{opponent}", S.opponentName)
            .Replace("{live}", S.liveName).Replace("{blank}", S.blankName).Replace("{life}", S.lifeName)
            .Replace("{round}", S.roundName).Replace("{count}", Game.Rounds.Count.ToString());
        return KoreanJosa.Apply(s);
    }

    private IEnumerator Say(string template, params (string key, string value)[] extra)
    {
        string text = Format(template, extra);
        if (string.IsNullOrEmpty(text))
            yield break;
        log.Add(text);
        var before = CurrentPhase;
        CurrentPhase = Phase.Message;
        message.text = text;
        if (!Instant)
        {
            advance = false;
            moreArrow.enabled = true;
            yield return null;
            while (!advance)
                yield return null;
            moreArrow.enabled = false;
        }
        CurrentPhase = before == Phase.Opponent ? Phase.Opponent : Phase.Message;
    }

    private IEnumerator Wait(float seconds)
    {
        if (!Instant)
            yield return new WaitForSeconds(seconds);
    }

    private void Close()
    {
        CurrentPhase = Phase.Over;
        if (lockedInput != null)
            lockedInput.SetMovementLocked(false);
        lockedInput = null;
        if (Current == this)
            Current = null;
        var done = onFinished;
        onFinished = null;
        Destroy(gameObject);
        if (Outcome.HasValue)
            done?.Invoke(Outcome.Value);
    }

    private void OnDestroy()
    {
        if (lockedInput != null)
            lockedInput.SetMovementLocked(false);
        if (Current == this)
            Current = null;
    }

    // ---------- drawing ----------

    private void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        var bg = NewImage("Background", transform, Bg);
        Stretch(bg.rectTransform);
        root = new GameObject("Root", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(transform, false);
        root.sizeDelta = new Vector2(1920f, 1080f);

        bool art = Look != null;
        if (art)
        {
            if (Look.background != null)
            {
                var scene = NewImage("Scene", root, Color.white);
                scene.sprite = Look.background;
                scene.rectTransform.sizeDelta = new Vector2(1920f, 1080f);
            }
            if (Look.opponent != null)
            {
                opponentImage = NewImage("Opponent", root, Color.white);
                opponentImage.sprite = Look.opponent;
                opponentImage.rectTransform.sizeDelta = Look.opponentSize;
                opponentImage.rectTransform.anchoredPosition = Look.opponentPosition;
            }
            // First-person hands: the weapon in the right fist, arms drawn over its grip.
            hands = new GameObject("Hands", typeof(RectTransform)).GetComponent<RectTransform>();
            hands.SetParent(root, false);
            if (Look.weapon != null || Look.heldWeapon != null)
            {
                weapon = NewImage("Weapon", hands, Color.white);
                weapon.preserveAspect = true;
                weapon.rectTransform.anchoredPosition = RightFist;
            }
            if (Look.arms != null)
            {
                arms = NewImage("Arms", hands, Color.white);
                arms.sprite = Look.arms;
                arms.preserveAspect = true;
                arms.rectTransform.pivot = new Vector2(0.5f, 0f);
                arms.rectTransform.sizeDelta = new Vector2(825f, 765f);
                arms.rectTransform.anchoredPosition = new Vector2(0f, ArmsBottom);
            }
            if (Look.opponentWeapon != null)
            {
                theirWeapon = NewImage("Opponent Weapon", root, Color.white);
                theirWeapon.preserveAspect = true;
                theirWeapon.gameObject.SetActive(false);
            }
            RestWeapon();

            var shade = new Color(0f, 0f, 0f, 0.55f);
            Rect("Top Shade", 0, 465, 1920, 150, shade);
            Rect("Your Shade", -680, 215, 520, 170, shade);
            Rect("Rounds Shade", 640, 215, 560, 170, shade);
        }

        title = Label(root, "", 0, 338, 1200, 50, 36, Color.white, TextAnchor.MiddleCenter);
        BuildSide(RouletteGame.Side.Opponent, art ? 463 : 276, art ? 635 : 0);
        BuildSide(RouletteGame.Side.Player, art ? 245 : -110, art ? -620 : 0);

        roundsRow = new GameObject("Rounds", typeof(RectTransform)).GetComponent<RectTransform>();
        roundsRow.SetParent(root, false);
        roundsRow.anchoredPosition = new Vector2(art ? 640f : 0f, art ? 240f : 130f);
        if (art) roundsRow.localScale = Vector3.one * 0.6f;
        roundsLabel = Label(root, "", art ? 640 : 0, art ? 160 : 40, 500, 40, 26, new Color(0.8f, 0.82f, 0.9f), TextAnchor.MiddleCenter);

        var box = Rect("Message Box", -250, -370, 1300, 230, Panel);
        message = Label(box, "", 0, 0, 1220, 180, 34, Color.white, TextAnchor.MiddleLeft);
        moreArrow = Label(box, "▼", 600, -85, 40, 40, 28, Color.white, TextAnchor.MiddleCenter);
        moreArrow.enabled = false;

        menu = Rect("Menu", 670, -370, 500, 330, Panel);
        menu.gameObject.SetActive(false);

        flash = NewImage("Flash", transform, Color.clear);
        Stretch(flash.rectTransform);
    }

    private void BuildSide(RouletteGame.Side side, float y, float x = 0f)
    {
        int s = (int)side;
        bool compact = x != 0f;
        names[s] = Label(root, "", x - (compact ? 120 : 300), y, compact ? 360 : 600, 50, compact ? 30 : 36, Color.white, TextAnchor.MiddleRight);
        var cells = new GameObject("Lives", typeof(RectTransform)).GetComponent<RectTransform>();
        cells.SetParent(root, false);
        cells.anchoredPosition = new Vector2(x + 90f, y);
        for (int i = 0; side == RouletteGame.Side.Opponent && i < Game.MaxLives[s]; i++)
        {
            var cell = NewImage("Life", cells, LifeOn);
            cell.rectTransform.sizeDelta = new Vector2(44f, 36f);
            cell.rectTransform.anchoredPosition = new Vector2(i * 54f, 0f);
            lifeCells[s].Add(cell);
        }
        itemTexts[s] = Label(root, "", x, y - 55, compact ? 500 : 1500, 80, compact ? 22 : 26, new Color(1f, 0.85f, 0.5f), TextAnchor.UpperCenter);
    }

    private void Refresh()
    {
        if (root == null)
            return;
        title.text = S.title;
        for (int s = 0; s < 2; s++)
        {
            var side = (RouletteGame.Side)s;
            names[s].text = side == RouletteGame.Side.Player ? NameOf(side) :
                LifeLabel != null ? LifeLabel(side) : $"{NameOf(side)}  {S.lifeName}";
            for (int i = 0; i < lifeCells[s].Count; i++)
                lifeCells[s][i].color = i < Game.Lives[s] ? LifeOn : LifeOff;
            var list = new List<string>();
            foreach (int index in Game.Items[s])
                list.Add($"[{S.items[index].name}]");
            itemTexts[s].text = list.Count > 0 ? string.Join("  ", list) : "(아이템 없음)";
        }

        while (roundImages.Count < Game.Rounds.Count)
        {
            var img = NewImage("Round", roundsRow, Hidden);
            img.rectTransform.sizeDelta = new Vector2(64f, 110f);
            roundImages.Add(img);
        }
        float start = -(Game.Rounds.Count - 1) * 40f;
        for (int i = 0; i < roundImages.Count; i++)
        {
            bool on = i < Game.Rounds.Count;
            roundImages[i].gameObject.SetActive(on);
            if (!on) continue;
            roundImages[i].rectTransform.anchoredPosition = new Vector2(start + i * 80f, 0f);
            roundImages[i].color = revealRounds ? (Game.Rounds[i] ? LiveColor : BlankColor) : Hidden;
        }
        roundsLabel.text = Game.Rounds.Count > 0
            ? $"남은 {S.roundName} {Game.Rounds.Count}개" + (Game.DoubleDamage ? "  · 피해 2배!" : "")
            : "";
    }

    private void BuildMenu()
    {
        options.Clear();
        options.Add(Format(S.aimAtOpponent));
        options.Add(Format(S.aimAtSelf));
        foreach (int index in Game.Items[0])
            options.Add($"{S.items[index].name} — {Format(S.items[index].description)}");
        cursor = Mathf.Clamp(cursor, 0, options.Count - 1);

        while (optionTexts.Count < options.Count)
            optionTexts.Add(Label(menu, "", 0, 0, 460, 44, 26, Color.white, TextAnchor.MiddleLeft));
        float height = Mathf.Max(330f, options.Count * 50f + 30f);
        menu.sizeDelta = new Vector2(500f, height);
        menu.anchoredPosition = new Vector2(670f, -370f + (height - 330f) / 2f);
        menu.gameObject.SetActive(true);
        RefreshMenu();
        Refresh();
    }

    private void RefreshMenu()
    {
        if (menu == null || !menu.gameObject.activeSelf)
            return;
        float top = menu.sizeDelta.y / 2f - 40f;
        for (int i = 0; i < optionTexts.Count; i++)
        {
            bool on = i < options.Count;
            optionTexts[i].gameObject.SetActive(on);
            if (!on) continue;
            optionTexts[i].rectTransform.anchoredPosition = new Vector2(10f, top - i * 50f);
            optionTexts[i].text = (i == cursor ? "▶ " : "   ") + $"{i + 1}. {options[i]}";
            optionTexts[i].color = i == cursor ? new Color(1f, 0.9f, 0.4f) : Color.white;
            optionTexts[i].fontSize = options[i].Length > 18 ? 20 : 26;
        }
    }

    private void HideMenu()
    {
        if (menu != null)
            menu.gameObject.SetActive(false);
    }

    private const float ArmsBottom = -300f;
    private static readonly Vector2 RightFist = new Vector2(168f, ArmsBottom + 219f);
    private Vector2 FaceOf(RouletteGame.Side side) => side == RouletteGame.Side.Opponent
        ? (Look != null ? Look.opponentPosition + new Vector2(0f, Look.opponentSize.y * 0.22f) : new Vector2(0f, 360f))
        : new Vector2(0f, -330f);

    // Where the water comes out: the nozzle in your hand, or the opponent's hands.
    private Vector2 Nozzle(RouletteGame.Side shooter)
    {
        if (shooter == RouletteGame.Side.Opponent)
        {
            if (theirWeapon != null && theirWeapon.gameObject.activeSelf)
                return PointIn(theirWeapon.rectTransform, theirNozzle);
            return Look != null ? Look.opponentPosition + new Vector2(-60f, -Look.opponentSize.y * 0.1f) : new Vector2(0f, 300f);
        }
        if (aiming)
            return PointIn(weapon.rectTransform, Look.aimingNozzle);
        if (weapon == null)
            return new Vector2(0f, -300f);
        var corners = new Vector3[4];
        weapon.rectTransform.GetWorldCorners(corners);
        Vector3 world = showingHeld
            ? Vector3.Lerp(Vector3.Lerp(corners[0], corners[3], Look.heldNozzle.x), Vector3.Lerp(corners[1], corners[2], Look.heldNozzle.x), Look.heldNozzle.y)
            : (corners[0] + corners[1]) * 0.5f; // side view: left edge = nozzle
        return root.InverseTransformPoint(world);
    }

    private Image theirWeapon;
    private Vector2 theirNozzle;
    private bool aiming;

    private Vector2 PointIn(RectTransform rt, Vector2 at)
    {
        var c = new Vector3[4];
        rt.GetWorldCorners(c);
        Vector3 world = Vector3.Lerp(Vector3.Lerp(c[0], c[3], at.x), Vector3.Lerp(c[1], c[2], at.x), at.y);
        return root.InverseTransformPoint(world);
    }

    private void RestWeapon()
    {
        aiming = false;
        if (arms != null) arms.enabled = true;
        if (theirWeapon != null) theirWeapon.gameObject.SetActive(false);
        if (hands != null)
        {
            hands.anchoredPosition = Vector2.zero;
            hands.localRotation = Quaternion.identity;
        }
        if (weapon != null)
        {
            ShowWeapon(Look.heldWeapon != null);
            weapon.rectTransform.anchoredPosition = RightFist;
            weapon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, RestAngle);
            weapon.rectTransform.localScale = Vector3.one;
            // With an aiming picture the gun only shows while someone shoots; between shots just the fists.
            weapon.enabled = Look.aimingWeapon == null;
        }
    }

    private bool showingHeld;
    private float RestAngle => showingHeld ? 0f : -12f;

    // Back view in your fist, or the side view (when turning it on yourself, or if there's no back view).
    private void ShowWeapon(bool held)
    {
        if (weapon == null) return;
        held &= Look.heldWeapon != null;
        if (!held && Look.weapon == null) held = Look.heldWeapon != null;
        showingHeld = held;
        var rt = weapon.rectTransform;
        if (held)
        {
            weapon.sprite = Look.heldWeapon;
            rt.pivot = Look.heldGrip;
            rt.sizeDelta = new Vector2(Look.heldWeapon.rect.width, Look.heldWeapon.rect.height) * Look.heldScale;
        }
        else
        {
            weapon.sprite = Look.weapon;
            rt.pivot = new Vector2(0.72f, 0.22f);
            rt.sizeDelta = new Vector2(330f, 216f);
        }
    }

    // Your hands raise the gun at the professor, turn it on yourself, or drop out of view on his turn.
    private IEnumerator Aim(RouletteGame.Side shooter, RouletteGame.Side target)
    {
        if (hands == null || Instant) yield break;
        bool mine = shooter == RouletteGame.Side.Player;
        bool atMe = target == RouletteGame.Side.Player;
        if (mine && !atMe && Look.aimingWeapon != null && weapon != null)
        {
            yield return RaiseAimingWeapon();
            yield break;
        }
        if (!mine)
            StartCoroutine(OpponentRaisesWeapon(atMe));
        Vector2 to = !mine ? new Vector2(0f, -420f) : atMe ? new Vector2(-40f, 60f) : new Vector2(-60f, 70f);
        float handsTilt = mine && !atMe ? 6f : 0f;
        if (mine && atMe)
            ShowWeapon(false); // turn it around: now you see it from the side
        if (weapon != null)
            weapon.enabled = mine;
        float startAngle = RestAngle;
        float gunAngle = mine ? (atMe ? 160f : (showingHeld ? 0f : -24f)) : RestAngle;
        float gunScale = mine && atMe ? 1.35f : 1f;
        Vector2 from = hands.anchoredPosition;
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.35f);
            hands.anchoredPosition = Vector2.Lerp(from, to, k);
            hands.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, handsTilt, k));
            if (weapon != null)
            {
                weapon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startAngle, gunAngle, k));
                weapon.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, gunScale, k);
            }
            yield return null;
        }
    }

    // Your hand comes up from the bottom of the screen pointing the gun at the opponent.
    private IEnumerator RaiseAimingWeapon()
    {
        aiming = true;
        showingHeld = false;
        weapon.enabled = true;
        if (arms != null) arms.enabled = false;
        var rt = weapon.rectTransform;
        var sprite = Look.aimingWeapon;
        weapon.sprite = sprite;
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(sprite.rect.width / sprite.rect.height * Look.aimingHeight, Look.aimingHeight);
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
        hands.anchoredPosition = Vector2.zero;
        hands.localRotation = Quaternion.identity;
        Vector2 down = new Vector2(150f, -540f - Look.aimingHeight), up = new Vector2(90f, -560f);
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            rt.anchoredPosition = Vector2.Lerp(down, up, Mathf.SmoothStep(0f, 1f, t / 0.35f));
            yield return null;
        }
        rt.anchoredPosition = up;
    }

    // On the opponent's turn the gun appears in front of them: pointed at you, or turned on themselves.
    private IEnumerator OpponentRaisesWeapon(bool atYou)
    {
        if (theirWeapon == null) yield break;
        var rt = theirWeapon.rectTransform;
        Sprite sprite = atYou || Look.weapon == null ? Look.opponentWeapon : Look.weapon;
        theirWeapon.sprite = sprite;
        float height = atYou ? Look.opponentWeaponHeight : Look.opponentWeaponHeight * 0.6f;
        rt.sizeDelta = new Vector2(sprite.rect.width / sprite.rect.height * height, height);
        rt.pivot = new Vector2(0.5f, 0.5f);
        theirNozzle = atYou || sprite == Look.opponentWeapon ? Look.opponentWeaponNozzle : new Vector2(0f, 0.5f);
        Vector2 at = Look.opponentPosition + (atYou ? Look.opponentWeaponPosition
            : new Vector2(Look.opponentSize.x * 0.28f, Look.opponentSize.y * 0.18f));
        rt.localRotation = Quaternion.Euler(0f, 0f, atYou ? 0f : -150f);
        theirWeapon.transform.SetSiblingIndex(opponentImage != null ? opponentImage.transform.GetSiblingIndex() + 1 : 0);
        theirWeapon.gameObject.SetActive(true);
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.3f);
            rt.anchoredPosition = at + Vector2.down * (1f - k) * 120f;
            rt.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, k);
            yield return null;
        }
        rt.anchoredPosition = at;
        rt.localScale = Vector3.one;
    }

    // Water (or a dry puff) flying from the nozzle to the target's face.
    private IEnumerator Spray(RouletteGame.Side shooter, RouletteGame.Side target, bool live)
    {
        if (Instant) yield break;
        Vector2 from = Nozzle(shooter);
        Vector2 to = FaceOf(target);
        Color water = Look != null ? Look.hitColor : LiveColor;
        int count = live ? 28 : 5;
        var drops = new List<Image>();
        for (int i = 0; i < count; i++)
        {
            var d = NewImage("Drop", root, live ? water : new Color(0.85f, 0.9f, 1f, 0.7f));
            float size = live ? UnityEngine.Random.Range(14f, 34f) : 10f;
            d.rectTransform.sizeDelta = new Vector2(size, size);
            drops.Add(d);
        }
        float travel = 0.25f, life = live ? 0.9f : 0.35f;
        var offsets = new List<Vector2>();
        foreach (var _ in drops)
            offsets.Add(UnityEngine.Random.insideUnitCircle * (live ? 170f : 30f));
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            for (int i = 0; i < drops.Count; i++)
            {
                float delay = i / (float)drops.Count * 0.15f;
                float k = Mathf.Clamp01((t - delay) / travel);
                Vector2 end = live ? to + offsets[i] + Vector2.down * Mathf.Max(0f, t - travel) * 260f : from + offsets[i] + Vector2.left * 60f;
                drops[i].rectTransform.anchoredPosition = Vector2.Lerp(from, end, k);
                var c = drops[i].color;
                c.a = (live ? 0.9f : 0.7f) * (1f - Mathf.Clamp01((t - travel) / (life - travel)));
                drops[i].color = c;
            }
            yield return null;
        }
        foreach (var d in drops)
            Destroy(d.gameObject);
    }

    // The opponent pulls a face for a moment.
    private IEnumerator React(Sprite face)
    {
        if (opponentImage == null || face == null) yield break;
        int token = ++reactionToken;
        opponentImage.sprite = face;
        if (!Instant)
            yield return new WaitForSeconds(1.6f);
        if (token == reactionToken && opponentImage != null)
            opponentImage.sprite = Look.opponent;
    }

    private IEnumerator Flash(Color color)
    {
        if (Instant) yield break;
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            flash.color = new Color(color.r, color.g, color.b, 0.6f * (1f - t / 0.4f));
            yield return null;
        }
        flash.color = Color.clear;
    }

    private IEnumerator Shake(float time, float strength)
    {
        if (Instant) yield break;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            root.anchoredPosition = UnityEngine.Random.insideUnitCircle * strength * (1f - t / time);
            yield return null;
        }
        root.anchoredPosition = Vector2.zero;
    }

    private RectTransform Rect(string name, float x, float y, float w, float h, Color color)
    {
        var image = NewImage(name, root, color);
        image.rectTransform.sizeDelta = new Vector2(w, h);
        image.rectTransform.anchoredPosition = new Vector2(x, y);
        return image.rectTransform;
    }

    private Text Label(RectTransform parent, string text, float x, float y, float w, float h, int size, Color color, TextAnchor anchor)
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
        t.rectTransform.sizeDelta = new Vector2(w, h);
        t.rectTransform.anchoredPosition = new Vector2(x, y);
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

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // ---------- sounds made in code ----------

    private void Beep(float hz, float seconds)
    {
        if (Instant) return;
        const int rate = 44100;
        int n = (int)(rate * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++)
            data[i] = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * hz * i / rate)) * 0.15f * (1f - i / (float)n);
        Play(data, rate);
    }

    private void Boom()
    {
        if (Instant) return;
        const int rate = 44100;
        int n = (int)(rate * 0.6f);
        var data = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            lp += (UnityEngine.Random.Range(-1f, 1f) - lp) * 0.15f;
            data[i] = Mathf.Clamp((lp * 2.5f + Mathf.Sin(2f * Mathf.PI * 55f * t)) * Mathf.Exp(-t * 6f) * 0.6f, -1f, 1f);
        }
        Play(data, rate);
    }

    private void Play(float[] data, int rate)
    {
        var clip = AudioClip.Create("Sfx", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        audioSource.PlayOneShot(clip);
    }
}
