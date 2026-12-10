using NUnit.Framework;

public class GameTimerTests
{
    private int completedCount;

    private GameTimer Create(float duration, bool repeating = false)
    {
        completedCount = 0;
        var timer = new GameTimer(duration, repeating);
        timer.Completed += () => completedCount++;
        return timer;
    }

    [Test]
    public void Tick_BeforeDuration_DoesNotComplete()
    {
        GameTimer timer = Create(2f);
        timer.Start();

        timer.Tick(1.9f);

        Assert.AreEqual(0, completedCount);
        Assert.IsTrue(timer.IsRunning);
        Assert.AreEqual(0.1f, timer.Remaining, 0.0001f);
    }

    [Test]
    public void Tick_ReachingDuration_CompletesOnce()
    {
        GameTimer timer = Create(2f);
        timer.Start();

        timer.Tick(2f);
        timer.Tick(5f);

        Assert.AreEqual(1, completedCount);
        Assert.IsFalse(timer.IsRunning);
        Assert.AreEqual(0f, timer.Remaining);
        Assert.AreEqual(1f, timer.Progress);
    }

    [Test]
    public void Tick_WhenNotStarted_DoesNothing()
    {
        GameTimer timer = Create(2f);

        timer.Tick(10f);

        Assert.AreEqual(0, completedCount);
        Assert.AreEqual(2f, timer.Remaining);
    }

    [Test]
    public void Stop_FreezesElapsed()
    {
        GameTimer timer = Create(2f);
        timer.Start();
        timer.Tick(1f);

        timer.Stop();
        timer.Tick(5f);

        Assert.AreEqual(0, completedCount);
        Assert.AreEqual(1f, timer.Remaining, 0.0001f);
        Assert.IsFalse(timer.IsRunning);
    }

    [Test]
    public void Stop_BeforeFinalTick_NeverCompletes()
    {
        GameTimer timer = Create(2f);
        timer.Start();
        timer.Tick(1.99f);

        timer.Stop();
        timer.Tick(1f);

        Assert.AreEqual(0, completedCount);
    }

    [Test]
    public void Start_AfterStop_RestartsFromZero()
    {
        GameTimer timer = Create(2f);
        timer.Start();
        timer.Tick(1f);
        timer.Stop();

        timer.Start();

        Assert.AreEqual(2f, timer.Remaining, 0.0001f);
        Assert.IsTrue(timer.IsRunning);
    }

    [Test]
    public void Reset_ClearsElapsedAndStops()
    {
        GameTimer timer = Create(2f);
        timer.Start();
        timer.Tick(1f);

        timer.Reset();

        Assert.IsFalse(timer.IsRunning);
        Assert.AreEqual(2f, timer.Remaining, 0.0001f);
        Assert.AreEqual(0f, timer.Progress);
    }

    [Test]
    public void Completed_HandlerCanStartAgain()
    {
        var timer = new GameTimer(1f);
        int count = 0;
        timer.Completed += () => { count++; if (count == 1) timer.Start(); };
        timer.Start();

        timer.Tick(1f);

        Assert.IsTrue(timer.IsRunning);
        Assert.AreEqual(1f, timer.Remaining, 0.0001f);
    }

    [Test]
    public void ZeroDuration_CompletesOnFirstTick()
    {
        GameTimer timer = Create(0f);
        timer.Start();

        timer.Tick(0f);

        Assert.AreEqual(1, completedCount);
        Assert.IsFalse(timer.IsRunning);
        Assert.AreEqual(1f, timer.Progress);
    }

    [Test]
    public void NegativeDuration_BehavesAsZero()
    {
        GameTimer timer = Create(-3f);
        timer.Start();

        timer.Tick(0.1f);

        Assert.AreEqual(0f, timer.Duration);
        Assert.AreEqual(1, completedCount);
    }

    [Test]
    public void Repeating_CompletesEachCycle()
    {
        GameTimer timer = Create(1f, repeating: true);
        timer.Start();

        timer.Tick(2.5f);

        Assert.AreEqual(2, completedCount);
        Assert.IsTrue(timer.IsRunning);
        Assert.AreEqual(0.5f, timer.Remaining, 0.0001f);
    }

    [Test]
    public void Repeating_ZeroDuration_CompletesOncePerTick()
    {
        GameTimer timer = Create(0f, repeating: true);
        timer.Start();

        timer.Tick(0.1f);
        timer.Tick(0.1f);
        timer.Tick(0.1f);

        Assert.AreEqual(3, completedCount);
        Assert.IsTrue(timer.IsRunning);
    }
}
