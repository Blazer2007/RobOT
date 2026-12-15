using NUnit.Framework;
using UnityEngine;

public class TutorialProgressTests
{
    private static TutorialStep Press() => new TutorialStep { Text = "p", Key = KeyCode.C, HoldSeconds = 0f };
    private static TutorialStep Hold(float s) => new TutorialStep { Text = "h", Key = KeyCode.Mouse0, HoldSeconds = s };

    [Test]
    public void Empty_Tutorial_Is_Finished()
    {
        Assert.IsTrue(new TutorialProgress(new TutorialStep[0]).IsFinished);
    }

    [Test]
    public void Press_Step_Advances_Only_When_Pressed()
    {
        var progress = new TutorialProgress(new[] { Press(), Press() });

        Assert.IsFalse(progress.Tick(false, true, 0.1f)); // segurar não conta num passo de carregar
        Assert.AreEqual(0, progress.Index);

        Assert.IsTrue(progress.Tick(true, true, 0.1f));
        Assert.AreEqual(1, progress.Index);
        Assert.IsFalse(progress.IsFinished);

        progress.Tick(true, true, 0.1f);
        Assert.IsTrue(progress.IsFinished);
    }

    [Test]
    public void Hold_Step_Needs_Continuous_Time()
    {
        var progress = new TutorialProgress(new[] { Hold(1f) });

        progress.Tick(true, true, 0.6f);
        Assert.AreEqual(0.6f, progress.HoldProgress, 1e-4f);

        progress.Tick(false, false, 0.1f); // largou: recomeça
        Assert.AreEqual(0f, progress.HoldProgress, 1e-4f);

        progress.Tick(true, true, 0.6f);
        Assert.IsFalse(progress.IsFinished);
        progress.Tick(false, true, 0.5f);
        Assert.IsTrue(progress.IsFinished);
    }

    [Test]
    public void Skip_Finishes_And_Tick_Does_Nothing_After()
    {
        var progress = new TutorialProgress(new[] { Press(), Press() });

        progress.Skip();

        Assert.IsTrue(progress.IsFinished);
        Assert.IsFalse(progress.Tick(true, true, 1f));
    }
}
