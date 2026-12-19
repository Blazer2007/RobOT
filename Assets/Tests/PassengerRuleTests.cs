using NUnit.Framework;

public class PassengerRuleTests
{
    [TestCase(RequiredPassengers.Rob, true, false, true)]
    [TestCase(RequiredPassengers.Rob, false, true, false)]
    [TestCase(RequiredPassengers.OT, false, true, true)]
    [TestCase(RequiredPassengers.OT, true, false, false)]
    [TestCase(RequiredPassengers.Both, true, true, true)]
    [TestCase(RequiredPassengers.Both, true, false, false)]
    [TestCase(RequiredPassengers.Any, false, true, true)]
    [TestCase(RequiredPassengers.Any, false, false, false)]
    public void Rule_Matches_Required_Passengers(RequiredPassengers required, bool rob, bool ot, bool expected) =>
        Assert.AreEqual(expected, PassengerRule.IsSatisfied(required, rob, ot));
}
