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

    [Test]
    public void TheFangsDoNotOpenTheBites()
    {
        using var client = new OwnActionsClient(JobId.Viper);
        client.Press(34607);

        Assert.That(PlayerCombo.IsActiveContinuation(34616), Is.False);
    }
}
