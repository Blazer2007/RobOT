using NUnit.Framework;

public class EnergyPoolTests
{
    private EnergyPool pool;

    [SetUp]
    public void SetUp() => pool = new EnergyPool(100f);

    // --- Criação ---

    [Test]
    public void New_StartsFullByDefault()
    {
        Assert.AreEqual(100f, pool.Current);
        Assert.IsTrue(pool.IsFull);
        Assert.AreEqual(1f, pool.Normalized, 0.0001f);
    }

    [Test]
    public void New_WithStartingEnergy_UsesIt()
    {
        var p = new EnergyPool(100f, 40f);

        Assert.AreEqual(40f, p.Current);
        Assert.AreEqual(0.4f, p.Normalized, 0.0001f);
    }

    [Test]
    public void New_StartingEnergyAboveMax_IsClamped()
    {
        Assert.AreEqual(100f, new EnergyPool(100f, 500f).Current);
    }

    // --- Gastar de uma vez (por uso) ---

    [Test]
    public void TrySpend_WithEnoughEnergy_Spends()
    {
        Assert.IsTrue(pool.TrySpend(30f));
        Assert.AreEqual(70f, pool.Current);
    }

    [Test]
    public void TrySpend_WithoutEnoughEnergy_ChangesNothing()
    {
        var p = new EnergyPool(100f, 5f);

        Assert.IsFalse(p.TrySpend(10f));
        Assert.AreEqual(5f, p.Current);
    }

    [Test]
    public void TrySpend_ExactlyWhatIsLeft_Works()
    {
        var p = new EnergyPool(100f, 10f);

        Assert.IsTrue(p.TrySpend(10f));
        Assert.IsTrue(p.IsEmpty);
    }

    [Test]
    public void TrySpend_ZeroOrNegative_IsFreeAndSilent()
    {
        int changes = 0;
        pool.Changed += (_, _) => changes++;

        Assert.IsTrue(pool.TrySpend(0f));
        Assert.IsTrue(pool.TrySpend(-5f));
        Assert.AreEqual(0, changes);
        Assert.AreEqual(100f, pool.Current);
    }

    [Test]
    public void CanAfford_ZeroCost_IsAlwaysTrueEvenWhenEmpty()
    {
        var p = new EnergyPool(100f, 0f);

        Assert.IsTrue(p.CanAfford(0f));
        Assert.IsFalse(p.CanAfford(1f));
    }

    // --- Gastar por segundo ---

    [Test]
    public void Drain_SpendsAndReturnsWhatWasSpent()
    {
        Assert.AreEqual(8f, pool.Drain(8f), 0.0001f);
        Assert.AreEqual(92f, pool.Current, 0.0001f);
    }

    [Test]
    public void Drain_MoreThanAvailable_StopsAtZero()
    {
        var p = new EnergyPool(100f, 3f);

        Assert.AreEqual(3f, p.Drain(8f), 0.0001f);
        Assert.AreEqual(0f, p.Current);
        Assert.IsTrue(p.IsEmpty);
    }

    [Test]
    public void Drain_RepeatedSmallSteps_NeverGoesNegative()
    {
        var p = new EnergyPool(10f, 1f);

        for (int i = 0; i < 200; i++) p.Drain(0.08f);

        Assert.AreEqual(0f, p.Current);
    }

    // --- Recarregar ---

    [Test]
    public void Add_RaisesEnergy()
    {
        var p = new EnergyPool(100f, 10f);

        Assert.AreEqual(20f, p.Add(20f), 0.0001f);
        Assert.AreEqual(30f, p.Current, 0.0001f);
    }

    [Test]
    public void Add_PastMax_IsClampedAndReportsWhatEntered()
    {
        var p = new EnergyPool(100f, 90f);

        Assert.AreEqual(10f, p.Add(50f), 0.0001f);
        Assert.AreEqual(100f, p.Current);
    }

    [Test]
    public void Add_NegativeOrZero_Ignored()
    {
        Assert.AreEqual(0f, pool.Add(-5f));
        Assert.AreEqual(0f, pool.Add(0f));
    }

    // --- Eventos ---

    [Test]
    public void Changed_RaisedWithCurrentAndMax()
    {
        float current = -1f, max = -1f;
        pool.Changed += (c, m) => { current = c; max = m; };

        pool.TrySpend(25f);

        Assert.AreEqual(75f, current);
        Assert.AreEqual(100f, max);
    }

    [Test]
    public void Changed_NotRaisedWhenNothingChanges()
    {
        int calls = 0;
        pool.Changed += (_, _) => calls++;

        pool.Add(10f); // já está cheia

        Assert.AreEqual(0, calls);
    }

    [Test]
    public void Depleted_RaisedOnceWhenSpendingReachesZero()
    {
        var p = new EnergyPool(100f, 10f);
        int calls = 0;
        p.Depleted += () => calls++;

        p.Drain(4f);
        p.Drain(6f);
        p.Drain(5f); // já estava vazia

        Assert.AreEqual(1, calls);
    }

    [Test]
    public void Depleted_NotRaisedWhenRefundTakesItToZero()
    {
        var p = new EnergyPool(100f, 10f);
        int calls = 0;
        p.Depleted += () => calls++;

        p.Remove(10f);

        Assert.AreEqual(0, calls);
    }

    [Test]
    public void NotifyDenied_RaisesDenied()
    {
        int calls = 0;
        pool.Denied += () => calls++;

        pool.NotifyDenied();

        Assert.AreEqual(1, calls);
    }

    // --- Mínimo (reset de sala / checkpoint) ---

    [Test]
    public void EnsureMinimum_RaisesWhenBelow()
    {
        var p = new EnergyPool(100f, 5f);

        p.EnsureMinimum(30f);

        Assert.AreEqual(30f, p.Current);
    }

    [Test]
    public void EnsureMinimum_NeverLowersEnergy()
    {
        var p = new EnergyPool(100f, 80f);

        p.EnsureMinimum(30f);

        Assert.AreEqual(80f, p.Current);
    }

    [Test]
    public void EnsureMinimum_AboveMax_IsClampedToMax()
    {
        var p = new EnergyPool(100f, 5f);

        p.EnsureMinimum(500f);

        Assert.AreEqual(100f, p.Current);
    }

    // --- Cenários de design ---

    [Test]
    public void Scenario_BatteryRefundOnReset_GivesNoFreeEnergy()
    {
        var p = new EnergyPool(100f, 40f);

        float granted = p.Add(50f);   // apanha a bateria grande
        p.Remove(granted);            // reinicia: a bateria volta e leva a energia que deu

        Assert.AreEqual(40f, p.Current, 0.0001f);
    }

    [Test]
    public void Scenario_SpentAfterPickup_ThenReset_NeverGainsEnergy()
    {
        var p = new EnergyPool(100f, 40f);

        float granted = p.Add(50f);   // 90
        p.TrySpend(60f);              // 30
        p.Remove(granted);            // a bateria volta: tira até onde houver (0)
        p.EnsureMinimum(30f);         // o mínimo da sala

        Assert.AreEqual(30f, p.Current, 0.0001f);
    }

    [Test]
    public void Scenario_ArmHeldForSeconds_RunsOutAndStops()
    {
        var p = new EnergyPool(100f, 12f);
        int frames = 0;

        while (!p.IsEmpty && frames < 1000)
        {
            p.Drain(5f * 0.02f); // 5 por segundo, passo de 0,02 s
            frames++;
        }

        Assert.IsTrue(p.IsEmpty);
        Assert.AreEqual(120, frames, 2); // 12 / 5 = 2,4 s = 120 passos
    }

    [Test]
    public void Scenario_ThrusterNeedsTenPerJump_ThirdJumpFailsWithTwentyFiveLeft()
    {
        var p = new EnergyPool(100f, 25f);

        Assert.IsTrue(p.TrySpend(10f));
        Assert.IsTrue(p.TrySpend(10f));
        Assert.IsFalse(p.TrySpend(10f));
        Assert.AreEqual(5f, p.Current);
    }
}
