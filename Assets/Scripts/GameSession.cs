using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public sealed class GameSession : MonoBehaviour
{
    private const string FirstStage = "Stage01";
    private const string Campus = "Stage01_5_KookminUniversity";
    private const string SecondStage = "Stage02";
    private const string ThirdStage = "Stage03";
    private const float CampusClearDisplaySeconds = 2f;

    private static GameSession instance;

    private StageRun run = new StageRun();
    private GameRunHud hud;
    private string pendingScene;
    private int pendingStage;
    private double noticeUntil;
    private bool resultShown;
    private float timeScaleBeforeResult;

    public static bool HasRun => instance != null && instance.run.State != StageRun.Status.Idle;
    public static bool GameplayBlocked => HasRun && (instance.run.State != StageRun.Status.Playing ||
        instance.run.RemainingSeconds(Time.unscaledTimeAsDouble) <= 0d);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create() => GetOrCreate();

    private static GameSession GetOrCreate()
    {
        if (instance != null)
            return instance;

        var root = new GameObject("Game Session");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<GameSession>();
        return instance;
    }

    private void Awake()
    {
        hud = gameObject.AddComponent<GameRunHud>();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        // Also cover entering Play Mode with a Stage 1 subscene already open.
        if (IsStageOneScene(SceneManager.GetActiveScene().name))
            StartStageOneIfIdle();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;

        double now = Time.unscaledTimeAsDouble;
        if (scene.name == pendingScene)
        {
            bool newRun = pendingStage == 1;
            if (newRun)
                run.Start(now);
            else if (run.AdvanceTo(pendingStage, now))
            {
                hud.SetNotice($"스테이지 {pendingStage - 1} 클리어  +{run.ScoreFor(pendingStage - 1):N0}점");
                noticeUntil = now + 3d;
            }

            pendingScene = null;
            pendingStage = 0;
            hud.HideMessage();
        }
        else if (IsStageOneScene(scene.name))
        {
            StartStageOneIfIdle();
        }
        else if (!scene.name.StartsWith("Stage0", StringComparison.Ordinal) && pendingScene == null)
        {
            RestoreTimeScale();
            run = new StageRun();
            hud.HideMessage();
        }

        hud.SetVisible(HasRun);
        RefreshClock(now);
        if (resultShown)
            ReleaseCursor();
    }

    private static bool IsStageOneScene(string scene) =>
        scene == FirstStage || scene.StartsWith(FirstStage + "_", StringComparison.Ordinal);

    private void StartStageOneIfIdle()
    {
        if (run.State != StageRun.Status.Idle)
            return;

        double now = Time.unscaledTimeAsDouble;
        run.Start(now);
        hud.SetVisible(true);
        RefreshClock(now);
    }

    internal static void ArriveAtCampus()
    {
        var session = GetOrCreate();
        session.StartStageOneIfIdle();
        if (!session.run.ClearStage(1, Time.unscaledTimeAsDouble))
            return;

        session.hud.SetNotice(string.Empty);
        session.hud.ShowMessage("스테이지 1 클리어", $"국민대 도착   +{session.run.ScoreFor(1):N0}점",
            "잠시 후 강의실로 이동합니다", false);
        session.StartCoroutine(session.ContinueFromCampus());
    }

    internal static void ShowBusProgress(int percent)
    {
        if (HasRun && instance.run.Stage == 1 && instance.run.State == StageRun.Status.Playing)
            instance.hud.SetNotice($"국민대행 버스   {percent}%");
    }

    internal static bool TryTravelToCampus()
    {
        if (GameplayBlocked || !Application.CanStreamedLevelBeLoaded(Campus))
            return false;

        return SceneManager.LoadSceneAsync(Campus) != null;
    }

    public static void CompleteLunch()
    {
        if (HasRun && instance.pendingScene == null && instance.run.Stage == 2 &&
            SceneManager.GetActiveScene().name == "Stage02_Cafeteria" && Application.CanStreamedLevelBeLoaded(ThirdStage) &&
            instance.run.ClearStage(2, Time.unscaledTimeAsDouble))
            instance.LoadStage(ThirdStage, 3);
    }

    public static void CompleteFinalStage()
    {
        if (HasRun)
            instance.run.ClearStage(3, Time.unscaledTimeAsDouble);
    }

    private void Update()
    {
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

        if (run.State == StageRun.Status.TimedOut || run.IsFinished)
        {
            if (!resultShown && pendingScene == null)
                ShowResult();
            if (pendingScene == null && Keyboard.current?.rKey.wasPressedThisFrame == true)
                Restart();
        }
    }

    private IEnumerator ContinueFromCampus()
    {
        yield return new WaitForSecondsRealtime(CampusClearDisplaySeconds);
        if (run.Stage == 1 && run.State == StageRun.Status.Cleared && pendingScene == null &&
            SceneManager.GetActiveScene().name == Campus)
            LoadStage(SecondStage, 2);
    }

    private void RefreshClock(double now)
    {
        if (HasRun)
            hud.ShowClock(run.Stage, (int)Math.Ceiling(run.RemainingSeconds(now)), run.TotalScore);
    }

    private void ShowResult()
    {
        resultShown = true;
        timeScaleBeforeResult = Time.timeScale;
        Time.timeScale = 0f;
        ReleaseCursor();

        string detail = $"1단계 {run.ScoreFor(1):N0}점  ·  2단계 {run.ScoreFor(2):N0}점  ·  3단계 {run.ScoreFor(3):N0}점\n총 {run.TotalScore:N0}점";
        if (!run.IsFinished)
            detail = $"스테이지 {run.Stage} 시간 초과\n{detail}";

        hud.ShowMessage(run.IsFinished ? "게임 클리어" : "게임 오버", detail, "R   처음부터 다시 하기", true);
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
