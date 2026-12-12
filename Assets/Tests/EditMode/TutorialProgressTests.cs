using EachOneCoin.Gameplay.Tutorial;
using NUnit.Framework;

public sealed class TutorialProgressTests
{
    [Test]
    public void Complete_RejectsOutOfOrderAndDuplicateEvents()
    {
        var progress = new TutorialProgress();
        Assert.That(progress.Complete(TutorialStep.Attack), Is.False);
        foreach (var step in new[]
        {
            TutorialStep.Introduction, TutorialStep.Movement, TutorialStep.ConnectedPaint, TutorialStep.DelayedPaint,
            TutorialStep.MineWarning, TutorialStep.Pickup, TutorialStep.Sprint, TutorialStep.Recovery,
            TutorialStep.Attack, TutorialStep.ChargedAttack, TutorialStep.RouteChoice
        })
        {
            Assert.That(progress.Step, Is.EqualTo(step));
            Assert.That(progress.Complete(step), Is.True);
            Assert.That(progress.Complete(step), Is.False);
        }
        Assert.That(progress.Step, Is.EqualTo(TutorialStep.Complete));
        Assert.That(progress.Complete(TutorialStep.Complete), Is.False);
    }

    [Test]
    public void Retry_ClearsOnlyTheCurrentExercise()
    {
        var progress = new TutorialProgress();
        progress.PassFork();
        progress.AddSprintDistance(3);
        Assert.That(progress.PassedFork, Is.False);
        Assert.That(progress.SprintDistance, Is.Zero);
        while (progress.Step != TutorialStep.Sprint) Assert.That(progress.Complete(progress.Step), Is.True);
        progress.AddSprintDistance(2);
        progress.AddSprintDistance(-1);
        Assert.That(progress.SprintDistance, Is.EqualTo(2f));
        progress.ResetExercise();
        Assert.That(progress.Step, Is.EqualTo(TutorialStep.Sprint));
        Assert.That(progress.SprintDistance, Is.Zero);
        while (progress.Step != TutorialStep.RouteChoice) Assert.That(progress.Complete(progress.Step), Is.True);
        progress.PassFork();
        Assert.That(progress.PassedFork, Is.True);
        progress.ResetExercise();
        Assert.That(progress.PassedFork, Is.False);
        Assert.That(progress.Step, Is.EqualTo(TutorialStep.RouteChoice));
    }
}
