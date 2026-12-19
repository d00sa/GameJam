using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public sealed class GameSession : MonoBehaviour
{
    private const string FirstStage = "Stage01";
    private const string TitleScene = "Title";
    private const string EndingScene = "Ending";
    private const string GameOverScene = "GameOver";
    private const string Campus = "Stage01_5_KookminUniversity";
    private const string SecondStage = "Stage02";
    private const string ThirdStage = "Stage03";
    private const float StageClearDisplaySeconds = 2f;
    private const float FinalClearDisplaySeconds = 2f;

    private static GameSession instance;

    private StageRun run = new StageRun();
    private GameRunHud hud;
    private RunMenu menu;
    private MorningIntro intro;
    private LunchCombatHealth combatHealth;
    private string pendingScene;
    private int pendingStage;
    private double noticeUntil;
    private double endingAt;
    private bool resultShown;
    private float timeScaleBeforeResult;

    public static bool HasRun => instance != null && instance.run.State != StageRun.Status.Idle;
    internal static bool DirectBus => HasRun && instance.run.Stage == 1 && instance.run.DirectBus;

    internal static void ConnectBusRoute()
    {
        if (HasRun && !GameplayBlocked)
            instance.run.ConnectBusRoute();
    }
    public static bool GameplayBlocked => instance != null && (instance.menu.IsOpen ||
        (HasRun && (instance.run.State != StageRun.Status.Playing ||
        instance.run.RemainingSeconds(Time.unscaledTimeAsDouble) <= 0d)));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create() => GetOrCreate();

    private static GameSession GetOrCreate()
    {
        if (instance != null)
            return instance;

        var root = Instantiate(Resources.Load<GameObject>("GameSession"));
        root.name = "GameSession";
        DontDestroyOnLoad(root);
        instance = root.AddComponent<GameSession>();
        return instance;
    }

    private void Awake()
    {
        hud = gameObject.AddComponent<GameRunHud>();
        menu = new RunMenu(hud);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        // Direct Play Mode entry can skip the single-scene load callback.
        var scene = SceneManager.GetActiveScene();
        if (scene.name == TitleScene && !menu.IsOpen)
            ShowTitle();
        else if (IsResultScene(scene.name) && !menu.IsOpen)
            ShowResult(scene.name == GameOverScene);
        else if (!HasRun)
            BindScene(scene.name);
    }

    private static bool IsResultScene(string scene) => scene == EndingScene || scene == GameOverScene;

    private void ShowTitle()
    {
        RestoreTimeScale();
        pendingScene = null;
        pendingStage = 0;
        run = new StageRun();
        hud.SetVisible(false);
        hud.HideMessage();
        ReleaseCursor();
        menu.ShowTitle();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;

        if (intro != null)
        {
            Destroy(intro.gameObject);
            intro = null;
        }

        double now = Time.unscaledTimeAsDouble;
        hud.SetNotice(string.Empty);
        noticeUntil = 0d;
        if (scene.name == TitleScene)
        {
            ShowTitle();
            return;
        }
        if (IsResultScene(scene.name))
        {
            pendingScene = null;
            pendingStage = 0;
            ShowResult(scene.name == GameOverScene);
            return;
        }
        if (!resultShown)
            menu.Hide();

        if (scene.name == pendingScene)
        {
            bool newRun = pendingStage == 1;
            if (newRun)
                run.Start(now);
            else if (run.AdvanceTo(pendingStage, now))
            {
                hud.SetNotice($"스테이지 {pendingStage - 1} 클리어  +{run.ScoreFor(pendingStage - 1):N0}점");
                noticeUntil = now + 3d;
                if (pendingStage == 2)
                    GameAudio.Jingle("StageClear");
            }

            pendingScene = null;
            pendingStage = 0;
            hud.HideMessage();
        }
        else if (!scene.name.StartsWith("Stage0", StringComparison.Ordinal) && pendingScene == null)
        {
            RestoreTimeScale();
            run = new StageRun();
            hud.HideMessage();
        }

        BindScene(scene.name);
    }

    private void BindScene(string scene)
    {
        StartSceneRun(scene);
        combatHealth = FindAnyObjectByType<LunchCombatHealth>();
        hud.SetVisible(HasRun && !resultShown);
        RefreshClock(Time.unscaledTimeAsDouble);
        if (resultShown)
            ReleaseCursor();
    }

    // Direct scene entry in the editor has no pending stage transition.
    private void StartSceneRun(string scene)
    {
        int stage = scene.StartsWith("Stage01", StringComparison.Ordinal) ? 1 :
            scene.StartsWith("Stage02", StringComparison.Ordinal) ? 2 :
            scene.StartsWith("Stage03", StringComparison.Ordinal) ? 3 : 0;
        if (stage == 0 || (HasRun && run.Stage == stage && !resultShown))
            return;

        RestoreTimeScale();
        menu.Hide();
        run.Start(Time.unscaledTimeAsDouble, stage);
    }

    internal static void ArriveAtCampus()
    {
        var session = GetOrCreate();
        if (!HasRun)
            session.BindScene(FirstStage);
        if (!session.run.ClearStage(1, Time.unscaledTimeAsDouble))
            return;

        session.hud.SetNotice(string.Empty);
        GameAudio.Jingle("StageClear");
        session.hud.ShowMessage("스테이지 1 클리어", $"국민대 도착   +{session.run.ScoreFor(1):N0}점",
            "잠시 후 강의실로 이동합니다");
        session.StartCoroutine(session.ContinueAfterClear(1, Campus, SecondStage));
    }

    internal static void ShowBusProgress(int percent)
    {
        if (HasRun && instance.run.Stage == 1 && instance.run.State == StageRun.Status.Playing)
            instance.hud.SetNotice($"국민대행 버스   {percent}%");
    }

    internal static void ShowBusArrived() => ShowBusNotice("국민대 도착!   앞문에서 F를 눌러 내리세요");

    internal static void ShowBusNotice(string text)
    {
        if (HasRun && instance.run.Stage == 1 && instance.run.State == StageRun.Status.Playing)
            instance.hud.SetNotice(text);
    }

    internal static bool TryTravelToCampus()
    {
        if (GameplayBlocked || !Application.CanStreamedLevelBeLoaded(Campus))
            return false;

        return SceneManager.LoadSceneAsync(Campus) != null;
    }

    public static void CompleteLunch()
    {
        const string cafeteria = "Stage02_Cafeteria";
        if (!HasRun || instance.pendingScene != null || SceneManager.GetActiveScene().name != cafeteria ||
            !Application.CanStreamedLevelBeLoaded(ThirdStage) || !instance.run.ClearStage(2, Time.unscaledTimeAsDouble))
            return;

        var player = FindAnyObjectByType<PlayerMovement>();
        if (player != null)
            player.LockAt(player.transform.position);

        instance.hud.SetNotice(string.Empty);
        GameAudio.Jingle("StageClear");
        instance.hud.ShowMessage("스테이지 2 클리어", $"식사 완료! +{instance.run.ScoreFor(2):N0}점",
            "잠시 후 교수님 상담실로 이동합니다.");
        instance.StartCoroutine(instance.ContinueAfterClear(2, cafeteria, ThirdStage));
    }

    public static void CompleteFinalStage()
    {
        double now = Time.unscaledTimeAsDouble;
        if (!HasRun || !instance.run.ClearStage(3, now))
            return;

        instance.endingAt = now + FinalClearDisplaySeconds;
        instance.hud.ShowMessage("게임 클리어",
            $"스테이지 3   +{instance.run.ScoreFor(3):N0}점\n최종 점수   {instance.run.TotalScore:N0}점",
            "잠시 후 엔딩으로 이동합니다");
    }

    public static void FailStage(string reason)
    {
        if (HasRun && !GameplayBlocked)
            instance.run.Fail(reason, Time.unscaledTimeAsDouble);
    }

    private void Update()
    {
        if (intro != null)
        {
            if (pendingScene == null && intro.Advance())
                Restart();
            return;
        }

        if (menu.IsOpen)
        {
            if (pendingScene != null)
                return;

            switch (menu.ReadCommand())
            {
                case RunMenu.Command.Start:
                    if (SceneManager.GetActiveScene().name == TitleScene)
                        intro = MorningIntro.Create(hud);
                    else
                        Restart();
                    break;
                case RunMenu.Command.Title:
                    LoadStage(TitleScene, 0);
                    break;
            }
            return;
        }

        if (!HasRun)
            return;

        double now = Time.unscaledTimeAsDouble;
        run.Tick(now);
        RefreshClock(now);
        if (noticeUntil > 0d && now >= noticeUntil)
        {
            hud.SetNotice(string.Empty);
            noticeUntil = 0d;
        }

        if (resultShown || pendingScene != null)
            return;

        if (run.State == StageRun.Status.TimedOut || run.State == StageRun.Status.Failed)
            LoadStage(GameOverScene, 0);
        else if (run.IsFinished && now >= endingAt)
            LoadStage(EndingScene, 0);
    }

    private void LateUpdate()
    {
        if (!HasRun || menu.IsOpen)
            return;

        var roulette = RouletteScreen.Current;
        var battle = ProfessorBattle.Current;
        if (roulette != null && roulette.Game != null)
        {
            const int player = (int)RouletteGame.Side.Player;
            hud.ShowHealth(roulette.Game.Lives[player], roulette.Game.MaxLives[player]);
        }
        else if (battle != null)
            hud.ShowHealth(battle.PlayerHp, battle.PlayerMaxHp);
        else if (combatHealth != null && combatHealth.gameObject.activeInHierarchy)
            hud.ShowHealth(combatHealth.Current, combatHealth.Maximum);
        else
            hud.RestoreHealth();
    }

    private IEnumerator ContinueAfterClear(int stage, string currentScene, string nextScene)
    {
        yield return new WaitForSecondsRealtime(StageClearDisplaySeconds);
        if (run.Stage == stage && run.State == StageRun.Status.Cleared && pendingScene == null &&
            SceneManager.GetActiveScene().name == currentScene)
            LoadStage(nextScene, stage + 1);
    }

    private void RefreshClock(double now)
    {
        if (HasRun)
            hud.ShowClock(run.Stage, (int)Math.Ceiling(run.RemainingSeconds(now)), run.TotalScore);
    }

    private void ShowResult(bool lost)
    {
        resultShown = true;
        GameAudio.Jingle(lost ? "GameOver" : "Clear");
        timeScaleBeforeResult = Time.timeScale;
        if (run.State != StageRun.Status.Failed)
            Time.timeScale = 0f;
        ReleaseCursor();

        hud.SetVisible(false);
        hud.HideMessage();
        menu.ShowResult(HasRun ? run : null, lost);
    }

    private static void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Restart()
    {
        RestoreTimeScale();
        Inventory.Instance.Clear();
        CafeMap.ResetShortcut();
        FoldedCampus.ResetLanding();
        hud.SetNotice(string.Empty);
        noticeUntil = 0d;
        LoadStage(FirstStage, 1);
    }

    private void LoadStage(string scene, int stage)
    {
        pendingScene = scene;
        pendingStage = stage;
        SceneManager.LoadSceneAsync(scene);
    }

    private void RestoreTimeScale()
    {
        if (!resultShown)
            return;

        Time.timeScale = timeScaleBeforeResult;
        resultShown = false;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        RestoreTimeScale();
        if (instance == this)
            instance = null;
    }
}
