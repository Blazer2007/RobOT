using NUnit.Framework;

public class FanForceModelTests
{
    [Test]
    public void ForceAtDistance_AtTheFan_IsFullForce()
    {
        Assert.AreEqual(45f, FanForceModel.ForceAtDistance(45f, 0.75f, 0f), 0.0001f);
    }

    [Test]
    public void ForceAtDistance_DecreasesLinearlyWithDistance()
    {
        // 45 - 10 x 0,75 = 37,5
        Assert.AreEqual(37.5f, FanForceModel.ForceAtDistance(45f, 0.75f, 10f), 0.0001f);
    }

    [Test]
    public void ForceAtDistance_NeverNegative()
    {
        Assert.AreEqual(0f, FanForceModel.ForceAtDistance(10f, 1f, 100f), 0.0001f);
    }

    [Test]
    public void ForceAtDistance_WithoutFalloff_IsConstant()
    {
        Assert.AreEqual(10f, FanForceModel.ForceAtDistance(10f, 0f, 50f), 0.0001f);
    }
}
