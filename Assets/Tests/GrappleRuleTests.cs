using NUnit.Framework;

public class GrappleRuleTests
{
    [Test]
    public void Resolve_HeavierTarget_PullsUser()
    {
        Assert.AreEqual(GrappleOutcome.PullUser, GrappleRule.Resolve(1f, 2f));
    }

    [Test]
    public void Resolve_LighterTarget_PullsTarget()
    {
        Assert.AreEqual(GrappleOutcome.PullTarget, GrappleRule.Resolve(2f, 1f));
    }

    [Test]
    public void Resolve_EqualMasses_PullsTarget()
    {
        Assert.AreEqual(GrappleOutcome.PullTarget, GrappleRule.Resolve(1f, 1f)); // empate: o alvo vem ter contigo
    }

    [Test]
    public void Resolve_TargetWithinToleranceAbove_CountsAsEqual()
    {
        Assert.AreEqual(GrappleOutcome.PullTarget, GrappleRule.Resolve(1f, 1f + MassRule.Tolerance / 2f));
    }

    [Test]
    public void Resolve_TargetBeyondToleranceAbove_PullsUser()
    {
        Assert.AreEqual(GrappleOutcome.PullUser, GrappleRule.Resolve(1f, 1.001f));
    }

    [Test]
    public void Resolve_FixedPointWithInfiniteMass_AlwaysPullsUser()
    {
        Assert.AreEqual(GrappleOutcome.PullUser, GrappleRule.Resolve(1f, float.PositiveInfinity));
        Assert.AreEqual(GrappleOutcome.PullUser, GrappleRule.Resolve(500f, float.PositiveInfinity));
    }

    // --- Cenários de design (massas propostas: Rob 1, O.T 1, braço 1,5, gancho 1) ---

    [Test]
    public void Scenario_RobAlone_HooksMetalBox_IsPulledToIt()
    {
        Assert.AreEqual(GrappleOutcome.PullUser, GrappleRule.Resolve(1f + 1f, 1.25f * 2f)); // Rob + gancho vs caixa pesada
    }

    [Test]
    public void Scenario_RobHooksCardboardBox_BoxComesToRob()
    {
        Assert.AreEqual(GrappleOutcome.PullTarget, GrappleRule.Resolve(1f + 1f, 0.25f));
    }

    [Test]
    public void Scenario_RobWithArmAndHook_HooksLightPartner_PartnerComes()
    {
        Assert.AreEqual(GrappleOutcome.PullTarget, GrappleRule.Resolve(1f + 1.5f + 1f, 1f));
    }

    [Test]
    public void Scenario_RobWithHook_HooksPartnerCarryingArm_RobIsPulled()
    {
        Assert.AreEqual(GrappleOutcome.PullUser, GrappleRule.Resolve(1f + 1f, 1f + 1.5f + 1f));
    }
}
