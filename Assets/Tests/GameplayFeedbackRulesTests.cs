using NUnit.Framework;

public class GameplayFeedbackRulesTests
{
    [Test]
    public void Format_KeyPrompt_AddsKeyBadge()
    {
        string text = PromptFormat.Format("E - Ligar alavanca", out bool blocked);
        Assert.AreEqual("<b>[E]</b> Ligar alavanca", text);
        Assert.IsFalse(blocked);
    }

    [Test]
    public void Format_BlockedPrompt_Unchanged_Blocked()
    {
        string text = PromptFormat.Format("Está escuro demais", out bool blocked);
        Assert.AreEqual("Está escuro demais", text);
        Assert.IsTrue(blocked);
    }

    [Test]
    public void Format_Null_EmptyNotBlocked()
    {
        string text = PromptFormat.Format(null, out bool blocked);
        Assert.AreEqual("", text);
        Assert.IsFalse(blocked);
    }

    [Test]
    public void Announce_Closing_False()
    {
        Assert.IsFalse(DoorAnnounceRule.ShouldAnnounce(false, 20f, false));
    }

    [Test]
    public void Announce_NearAndVisible_False()
    {
        Assert.IsFalse(DoorAnnounceRule.ShouldAnnounce(true, 5f, true));
    }

    [Test]
    public void Announce_Far_True()
    {
        Assert.IsTrue(DoorAnnounceRule.ShouldAnnounce(true, 9f, true));
    }

    [Test]
    public void Announce_NearButOffScreen_True()
    {
        Assert.IsTrue(DoorAnnounceRule.ShouldAnnounce(true, 3f, false));
    }

    [Test]
    public void Announce_VeryCloseOffScreen_False()
    {
        Assert.IsFalse(DoorAnnounceRule.ShouldAnnounce(true, 2f, false));
    }

    [Test]
    public void Announce_SameDoorWithinCooldown_False()
    {
        Assert.IsFalse(DoorAnnounceRule.ShouldAnnounce(true, 20f, false, 4f));
    }

    [Test]
    public void Announce_SameDoorAfterCooldown_True()
    {
        Assert.IsTrue(DoorAnnounceRule.ShouldAnnounce(true, 20f, false, 11f));
    }
}
