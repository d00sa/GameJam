using NUnit.Framework;

public class StageRunTests
{
    [Test]
    public void DirectBusIsUnlockedForTheCurrentRunOnly()
    {
        var run = new StageRun();
        run.Start(0d);
        Assert.IsFalse(run.DirectBus);
        run.ConnectBusRoute();
        Assert.IsTrue(run.DirectBus);
        run.Start(10d);
        Assert.IsFalse(run.DirectBus);
    }

    [Test]
    public void ClearAwardsRemainingTimeOnceAndTheNextStageGetsItsOwnDeadline()
    {
        var run = new StageRun();
        run.Start(10d);

        Assert.IsTrue(run.ClearStage(1, 40d));
        Assert.AreEqual(1500, run.ScoreFor(1));
        Assert.AreEqual(150d, run.RemainingSeconds(80d));
        Assert.IsFalse(run.ClearStage(1, 80d));
        Assert.IsFalse(run.AdvanceTo(3, 80d));

        Assert.IsTrue(run.AdvanceTo(2, 80d));
        Assert.AreEqual(300d, run.RemainingSeconds(80d));
        Assert.AreEqual(225d, run.RemainingSeconds(155d));
        Assert.IsTrue(run.ClearStage(2, 155d));
        Assert.AreEqual(3750, run.TotalScore);
    }

    [Test]
    public void DeadlineBlocksClearAndStartingOverResetsTheScore()
    {
        var run = new StageRun();
        run.Start(0d);
        Assert.IsTrue(run.ClearStage(1, 30d));
        Assert.IsTrue(run.AdvanceTo(2, 35d));

        Assert.IsFalse(run.ClearStage(2, 335d));
        Assert.AreEqual(StageRun.Status.TimedOut, run.State);
        Assert.AreEqual(0d, run.RemainingSeconds(335d));
        Assert.IsFalse(run.AdvanceTo(3, 335d));

        run.Start(400d);
        Assert.AreEqual(1, run.Stage);
        Assert.AreEqual(0, run.TotalScore);
        Assert.AreEqual(180d, run.RemainingSeconds(400d));
    }

    [Test]
    public void ClearingTheThirdStageFinishesTheRun()
    {
        var run = new StageRun();
        run.Start(0d);
        Assert.IsTrue(run.ClearStage(1, 10d));
        Assert.IsTrue(run.AdvanceTo(2, 12d));
        Assert.IsTrue(run.ClearStage(2, 22d));
        Assert.IsTrue(run.AdvanceTo(3, 24d));

        Assert.IsTrue(run.ClearStage(3, 34d));
        Assert.IsTrue(run.IsFinished);
        Assert.AreEqual(6300, run.TotalScore);
        Assert.IsFalse(run.AdvanceTo(4, 35d));
    }
}
