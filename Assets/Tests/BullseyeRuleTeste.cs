using NUnit.Framework;

public class BullseyeRuleTests
{
    // Alvo de raio 1, centro de raio 0,2, velocidade mínima 6

    [Test]
    public void Evaluate_DeadCenterWithEnoughSpeed_IsCenter()
    {
        Assert.AreEqual(BullseyeZone.Center, BullseyeRule.Evaluate(0f, 0.2f, 1f, 8f, 6f));
    }

    [Test]
    public void Evaluate_ExactlyOnCenterRadius_IsCenter()
    {
        Assert.AreEqual(BullseyeZone.Center, BullseyeRule.Evaluate(0.2f, 0.2f, 1f, 8f, 6f));
    }

    [Test]
    public void Evaluate_OutsideCenterButInsideTarget_IsOuter()
    {
        Assert.AreEqual(BullseyeZone.Outer, BullseyeRule.Evaluate(0.5f, 0.2f, 1f, 8f, 6f));
    }

    [Test]
    public void Evaluate_OutsideTarget_IsMiss()
    {
        Assert.AreEqual(BullseyeZone.Miss, BullseyeRule.Evaluate(1.5f, 0.2f, 1f, 8f, 6f));
    }

    [Test]
    public void Evaluate_TooSlow_IsMissEvenInTheCenter()
    {
        Assert.AreEqual(BullseyeZone.Miss, BullseyeRule.Evaluate(0f, 0.2f, 1f, 3f, 6f));
    }

    [Test]
    public void Evaluate_ExactlyMinimumSpeed_Counts()
    {
        Assert.AreEqual(BullseyeZone.Center, BullseyeRule.Evaluate(0f, 0.2f, 1f, 6f, 6f));
    }
}