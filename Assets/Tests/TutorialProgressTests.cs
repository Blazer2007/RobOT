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

    private static TutorialStep ProbeStep(float hold = 0f) =>
        new TutorialStep { Text = "p", Completion = TutorialCompletion.Probe, HoldSeconds = hold };

    private static TutorialStep KeyWhileProbe() =>
        new TutorialStep { Text = "k", Completion = TutorialCompletion.KeyWhileProbe, Key = KeyCode.C };

    [Test]
    public void Probe_Step_Ignores_Keys_And_Completes_When_State_Is_True()
    {
        var progress = new TutorialProgress(new[] { ProbeStep() });

        Assert.IsFalse(progress.Tick(true, true, false, 0.1f)); // tecla sem estado não conta
        Assert.IsTrue(progress.Tick(false, false, true, 0.1f));
        Assert.IsTrue(progress.IsFinished);
    }

    [Test]
    public void Probe_Step_With_Hold_Needs_State_To_Stay_True()
    {
        var progress = new TutorialProgress(new[] { ProbeStep(1f) });

        progress.Tick(false, false, true, 0.6f);
        progress.Tick(false, false, false, 0.1f); // o estado falhou (ex.: largou o gancho): recomeça
        Assert.AreEqual(0f, progress.HoldProgress, 1e-4f);

        progress.Tick(false, false, true, 0.6f);
        Assert.IsFalse(progress.IsFinished);
        progress.Tick(false, false, true, 0.5f);
        Assert.IsTrue(progress.IsFinished);
    }

    [Test]
    public void KeyWhileProbe_Counts_Key_Only_While_State_Is_True()
    {
        var progress = new TutorialProgress(new[] { KeyWhileProbe() });

        Assert.IsFalse(progress.Tick(true, true, false, 0.1f)); // C sem o escudo levantado
        Assert.IsTrue(progress.Tick(true, true, true, 0.1f));   // C com o escudo levantado
    }

    [Test]
    public void Old_Three_Argument_Tick_Still_Works_For_Key_Steps()
    {
        var progress = new TutorialProgress(new[] { Press() });
        Assert.IsTrue(progress.Tick(true, true, 0.1f));
    }
}