using NUnit.Framework;

public class MassRulesTests
{
    // --- MassRule.IsExceeded ---

    [Test]
    public void IsExceeded_NoOccupants_IsFalse()
    {
        Assert.IsFalse(MassRule.IsExceeded(0, 10f, 2f));
    }

    [Test]
    public void IsExceeded_MassBelowLimit_IsFalse()
    {
        Assert.IsFalse(MassRule.IsExceeded(1, 1f, 2f));
    }

    [Test]
    public void IsExceeded_MassEqualToLimit_IsFalse()
    {
        Assert.IsFalse(MassRule.IsExceeded(2, 2f, 2f)); // carga igual ao limite ainda é aceite
    }

    [Test]
    public void IsExceeded_MassWithinToleranceAboveLimit_IsFalse()
    {
        Assert.IsFalse(MassRule.IsExceeded(1, 2f + MassRule.Tolerance / 2f, 2f));
    }

    [Test]
    public void IsExceeded_MassAboveLimit_IsTrue()
    {
        Assert.IsTrue(MassRule.IsExceeded(1, 2.5f, 2f)); // Rob com o braço num piso de 2
    }

    // --- IMassRule: duas regras diferentes usadas pelo mesmo código ---

    private static bool Evaluate(IMassRule rule, int occupants, float mass) => rule.IsSatisfied(occupants, mass);

    [Test]
    public void Rules_ExposeTheirThreshold()
    {
        Assert.AreEqual(2f, new MinimumMassRule(2f).Threshold);
        Assert.AreEqual(4.5f, new ExceedsMassRule(4.5f).Threshold);
    }

    [Test]
    public void Rules_AtExactlyTheThreshold_BehaveDifferently()
    {
        IMassRule minimum = new MinimumMassRule(2f);
        IMassRule exceeds = new ExceedsMassRule(2f);

        Assert.IsTrue(Evaluate(minimum, 2, 2f));   // placa: chega, ativa
        Assert.IsFalse(Evaluate(exceeds, 2, 2f));  // sobrecarga: igual ainda não cede
    }

    [Test]
    public void Rules_AboveTheThreshold_BothSatisfied()
    {
        Assert.IsTrue(Evaluate(new MinimumMassRule(2f), 1, 2.5f));
        Assert.IsTrue(Evaluate(new ExceedsMassRule(2f), 1, 2.5f));
    }

    [Test]
    public void Rules_NoOccupants_NeverSatisfied()
    {
        Assert.IsFalse(Evaluate(new MinimumMassRule(0.5f), 0, 5f));
        Assert.IsFalse(Evaluate(new ExceedsMassRule(0.5f), 0, 5f));
    }

    // --- Cenários de design (valores propostos) ---

    [Test]
    public void Elevator_BothCharactersWithAllModules_FitsInCapacity()
    {
        float load = 1f + 1f + 1.5f + 0.5f; // Rob + O.T + braço + propulsor
        Assert.IsFalse(Evaluate(new ExceedsMassRule(4.5f), 2, load));
    }

    [Test]
    public void Elevator_AddingAMetalBox_IsOverloaded()
    {
        float load = 1f + 1f + 1.5f + 0.5f + 1.25f; // + caixa de metal de meio metro
        Assert.IsTrue(Evaluate(new ExceedsMassRule(4.5f), 3, load));
    }

    [Test]
    public void Floor_RobAlone_Holds_RobWithArm_Collapses()
    {
        IMassRule floor = new ExceedsMassRule(2f);

        Assert.IsFalse(Evaluate(floor, 1, 1f));    // Rob
        Assert.IsFalse(Evaluate(floor, 1, 1.5f));  // Rob com o propulsor
        Assert.IsTrue(Evaluate(floor, 1, 2.5f));   // Rob com o braço
        Assert.IsFalse(Evaluate(floor, 2, 2f));    // Rob + O.T sem módulos
    }
}
