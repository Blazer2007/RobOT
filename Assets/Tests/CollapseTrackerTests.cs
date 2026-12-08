using NUnit.Framework;

public class CollapseTrackerTests
{
    private const float Step = 0.02f;

    [Test]
    public void Tick_NotOverloaded_StaysStable()
    {
        var tracker = new CollapseTracker(0.75f);

        for (int i = 0; i < 100; i++) tracker.Tick(false, Step);

        Assert.IsFalse(tracker.IsCollapsed);
        Assert.AreEqual(0f, tracker.WarningProgress);
    }

    [Test]
    public void Tick_OverloadShorterThanWarning_DoesNotCollapse()
    {
        var tracker = new CollapseTracker(1f);

        tracker.Tick(true, 0.5f);

        Assert.IsFalse(tracker.IsCollapsed);
        Assert.AreEqual(0.5f, tracker.WarningProgress, 0.0001f);
    }

    [Test]
    public void Tick_OverloadReachesWarning_Collapses()
    {
        var tracker = new CollapseTracker(1f);

        tracker.Tick(true, 0.5f);
        bool collapsed = tracker.Tick(true, 0.5f);

        Assert.IsTrue(collapsed);
        Assert.IsTrue(tracker.IsCollapsed);
    }

    [Test]
    public void Tick_LoadDropsBeforeWarningEnds_WarningRestartsFromZero()
    {
        var tracker = new CollapseTracker(1f);

        tracker.Tick(true, 0.8f);
        tracker.Tick(false, Step);   // largou o módulo a tempo
        tracker.Tick(true, 0.8f);    // volta a sobrecarregar: o aviso recomeçou

        Assert.IsFalse(tracker.IsCollapsed);
    }

    [Test]
    public void Tick_AfterCollapse_StaysCollapsedWhileOverloaded()
    {
        var tracker = new CollapseTracker(0.1f);
        tracker.Tick(true, 0.2f);

        for (int i = 0; i < 50; i++) tracker.Tick(true, Step);

        Assert.IsTrue(tracker.IsCollapsed);
    }

    [Test]
    public void Tick_AfterCollapse_RecoversWhenLoadIsRemoved()
    {
        var tracker = new CollapseTracker(0.1f);
        tracker.Tick(true, 0.2f);

        bool collapsed = tracker.Tick(false, Step);

        Assert.IsFalse(collapsed);
        Assert.IsFalse(tracker.IsCollapsed);
    }

    [Test]
    public void Tick_ZeroWarningTime_CollapsesImmediately()
    {
        var tracker = new CollapseTracker(0f);

        Assert.IsTrue(tracker.Tick(true, Step));
    }

    [Test]
    public void Reset_ClearsCollapseAndWarning()
    {
        var tracker = new CollapseTracker(0.1f);
        tracker.Tick(true, 0.2f);

        tracker.Reset();

        Assert.IsFalse(tracker.IsCollapsed);
        Assert.AreEqual(0f, tracker.WarningProgress);
    }
}
