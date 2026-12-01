using NUnit.Framework;

public class MassRuleTests
{
    [Test]
    public void IsSatisfied_NoOccupants_IsFalse()
    {
        Assert.IsFalse(MassRule.IsSatisfied(0, 0f, 1f));
    }

    [Test]
    public void IsSatisfied_NoOccupantsEvenWithEnoughMass_IsFalse()
    {
        Assert.IsFalse(MassRule.IsSatisfied(0, 5f, 1f));
    }

    [Test]
    public void IsSatisfied_MassBelowRequired_IsFalse()
    {
        Assert.IsFalse(MassRule.IsSatisfied(1, 1f, 2f)); // Rob sozinho numa placa de 2
    }

    [Test]
    public void IsSatisfied_MassEqualToRequired_IsTrue()
    {
        Assert.IsTrue(MassRule.IsSatisfied(2, 2f, 2f)); // Rob + O.T numa placa de 2
    }

    [Test]
    public void IsSatisfied_MassAboveRequired_IsTrue()
    {
        Assert.IsTrue(MassRule.IsSatisfied(1, 2.5f, 2f)); // Rob com o braço
    }

    [Test]
    public void IsSatisfied_MassWithinTolerance_IsTrue()
    {
        Assert.IsTrue(MassRule.IsSatisfied(1, 2f - MassRule.Tolerance / 2f, 2f));
    }

    [Test]
    public void IsSatisfied_MassBeyondTolerance_IsFalse()
    {
        Assert.IsFalse(MassRule.IsSatisfied(1, 2f - 0.001f, 2f));
    }

    [Test]
    public void IsSatisfied_FloatSumOfLightBoxes_ReachesRequired()
    {
        float total = 0.1f + 0.2f; // 0.3f nem sempre dá exatamente 0.3f
        Assert.IsTrue(MassRule.IsSatisfied(2, total, 0.3f));
    }
}
