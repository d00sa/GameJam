using System;

public sealed class StageRun
{
    public enum Status { Idle, Playing, Cleared, TimedOut, Failed }

    private static readonly int[] TimeLimits = { 180, 300, 180 };
    private const int PointsPerSecond = 10;

    private readonly int[] scores = new int[TimeLimits.Length];
    private double deadline;
    private double remainingAtClear;

    public int Stage { get; private set; }
    public Status State { get; private set; }
    public int TotalScore { get; private set; }
    public bool DirectBus { get; private set; }
    public string FailureReason { get; private set; }
    public bool IsFinished => State == Status.Cleared && Stage == TimeLimits.Length;

    public int ScoreFor(int stage) => scores[stage - 1];

    public double RemainingSeconds(double now) => State switch
    {
        Status.Playing => Math.Max(0d, deadline - now),
        Status.Cleared => remainingAtClear,
        _ => 0d
    };

    public void Start(double now, int stage = 1)
    {
        Array.Clear(scores, 0, scores.Length);
        TotalScore = 0;
        DirectBus = false;
        FailureReason = null;
        StartStage(stage, now);
    }

    public void Fail(string reason, double now)
    {
        Tick(now);
        if (State != Status.Playing)
            return;

        FailureReason = reason;
        State = Status.Failed;
    }

    public void ConnectBusRoute()
    {
        if (Stage == 1 && State == Status.Playing)
            DirectBus = true;
    }

    public bool AdvanceTo(int stage, double now)
    {
        if (State != Status.Cleared || IsFinished || stage != Stage + 1)
            return false;

        StartStage(stage, now);
        return true;
    }

    public void Tick(double now)
    {
        if (State == Status.Playing && now >= deadline)
            State = Status.TimedOut;
    }

    public bool ClearStage(int stage, double now)
    {
        Tick(now);
        if (State != Status.Playing || stage != Stage)
            return false;

        remainingAtClear = RemainingSeconds(now);
        int score = (int)Math.Floor(remainingAtClear * PointsPerSecond);
        scores[Stage - 1] = score;
        TotalScore += score;
        State = Status.Cleared;
        return true;
    }

    private void StartStage(int stage, double now)
    {
        Stage = stage;
        State = Status.Playing;
        deadline = now + TimeLimits[stage - 1];
    }
}
