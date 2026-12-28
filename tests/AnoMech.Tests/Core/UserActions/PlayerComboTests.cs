using AnoMech.Core.UserActions;

namespace AnoMech.Tests;

public class PlayerComboTests
{
    // Viper's second row of starters opens the same combos as its first.
    [TestCase(34607u, 34608u)]    // Reaving Fangs, Hunter's Sting
    [TestCase(34607u, 34609u)]    // Swiftskin's Sting
    [TestCase(34606u, 34608u)]    // Steel Fangs
    [TestCase(34615u, 34616u)]    // Reaving Maw, Hunter's Bite
    [TestCase(34615u, 34617u)]    // Swiftskin's Bite
    [TestCase(34614u, 34616u)]    // Steel Maw
    public void AViperStarterOpensItsCombo(uint starter, uint next)
    {
        using var client = new OwnActionsClient(JobId.Viper);
        Assert.That(PlayerCombo.RoleOf(starter), Is.EqualTo(ComboRole.Starter));
        Assert.That(PlayerCombo.IsActiveContinuation(next), Is.False, "before it");

        client.Press(starter);

        Assert.That(PlayerCombo.RoleOf(next), Is.EqualTo(ComboRole.Continuation));
        Assert.That(PlayerCombo.IsActiveContinuation(next));
    }

    // Hunter's and Swiftskin's Bite each lead into both Maws.
    [Test]
    public void EitherBiteOpensEitherMaw([Values(34616u, 34617u)] uint bite, [Values(34618u, 34619u)] uint maw)
    {
        using var client = new OwnActionsClient(JobId.Viper);
        client.Press(34615);
        client.Press(bite);

        Assert.That(PlayerCombo.RoleOf(maw), Is.EqualTo(ComboRole.Continuation));
    }

    [Test]
    public void TheFangsDoNotOpenTheBites()
    {
        using var client = new OwnActionsClient(JobId.Viper);
        client.Press(34607);

        Assert.That(PlayerCombo.IsActiveContinuation(34616), Is.False);
    }

    // Vicewinder's coils and Reawaken's Generations chain on a gauge of their own.
    [Test]
    public void AViperKeepsItsComboThroughACoilRouteAndAReawaken()
    {
        using var client = new OwnActionsClient(JobId.Viper);
        client.Press(34607);
        client.Press(34609);

        foreach (var between in new uint[] { 34620, 34621, 34622, 34626, 34627, 34628, 34629, 34630, 34631 })
        {
            Assert.That(PlayerCombo.RoleOf(between), Is.EqualTo(ComboRole.None), $"{between}");
            client.Press(between);
        }

        Assert.That(PlayerCombo.RoleOf(34613), Is.EqualTo(ComboRole.Continuation));
    }

    [TestCase(JobId.Gunbreaker, 16139u, new uint[] { 16146, 16147, 16150 }, 16145u)]     // Gnashing Fang's route inside Brutal Shell's
    [TestCase(JobId.Paladin, 15u, new uint[] { 16459, 25748, 25749, 25750 }, 3539u)]     // the Blades inside Royal Authority's
    public void ARouteOnItsOwnGaugeLeavesTheComboBe(JobId job, uint step, uint[] route, uint next)
    {
        using var client = new OwnActionsClient(job);
        client.SetCombo(step);
        foreach (var between in route) client.Press(between);

        Assert.That(PlayerCombo.RoleOf(next), Is.EqualTo(ComboRole.Continuation));
    }

    [Test]
    public void ARunStartsWithoutTheLastOnesCombo()
    {
        using var client = new OwnActionsClient(JobId.Viper);
        client.Press(34607);
        client.Restart();

        Assert.That(PlayerCombo.IsActiveContinuation(34609), Is.False);
    }
}
