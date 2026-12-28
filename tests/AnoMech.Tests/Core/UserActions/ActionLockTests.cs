using AnoMech.Core.UserActions;

namespace AnoMech.Tests;

public class ActionLockTests
{
    private const uint FastBlade = 9, FireIII = 152, Stardiver = 16480, Ten = 2259, PrimalRend = 25753, ShieldWall = 197, Meteor = 205;

    [TestCase(FastBlade, 0.6f)]
    [TestCase(Stardiver, 1.5f)]
    [TestCase(Ten, 0.35f)]
    [TestCase(PrimalRend, 1.15f)]
    [TestCase(ShieldWall, 1.93f)]
    public void AnInstantActionLocksForItsOwnTime(uint action, float seconds)
        => Assert.That(ActionLock.InTheEffect(action, cast: false), Is.EqualTo(seconds));

    [Test]
    public void ACastLocksOnlyAtItsEndAndBarely()
    {
        Assert.That(ActionLock.InTheEffect(FireIII, cast: true), Is.Zero);
        Assert.That(ActionLock.AfterCastBar(FireIII, running: 0f), Is.EqualTo(0.1f));
    }

    [Test]
    public void AnActionQueuedBehindACastKeepsItsOwnLock()
        => Assert.That(ActionLock.AfterCastBar(FireIII, running: 0.55f), Is.EqualTo(0.55f));

    [Test]
    public void ALimitBreakWithACastBarKeepsItsLongLock()
    {
        Assert.That(ActionLock.InTheEffect(Meteor, cast: true), Is.EqualTo(8.1f));
        Assert.That(ActionLock.AfterCastBar(Meteor, running: 0f), Is.EqualTo(8.1f));
    }

    [Test]
    public void AnItemLocksLikeAnAction()
    {
        using var client = new OwnActionsClient(JobId.Dancer);
        client.Drink(44162);

        Assert.That(client.AnimationLock, Is.EqualTo(0.6f));
    }
}
