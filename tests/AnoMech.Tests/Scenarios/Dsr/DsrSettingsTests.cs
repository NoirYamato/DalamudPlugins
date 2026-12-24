using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using AnoMech.Scenarios.Dsr.P4Eyes;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class DsrSettingsTests
{
    // A multiplayer test can leave a hosting session installed, which would make every pick a seat's.
    [SetUp]
    public void PlaySolo()
    {
        PerRole.ForceSeats = false;
        SettingsGrid.YourSeat = () => null;
    }

    [TearDown]
    public void PlaySoloAgain() => PlaySolo();

    [TestCase(OffTank, true)]
    [TestCase(CasterDps, false)]
    [TestCase(null, false)]
    public void OnlyATankLosesAPickNoTankIsGiven(PartyRole? you, bool loses)
    {
        SettingsGrid.YourSeat = () => you;
        var pick = new PerRoleSetting<bool> { Mine = true };

        Assert.Multiple(() =>
        {
            Assert.That(DsrSettings.DropsATanksPick(pick, MainTank), Is.EqualTo(loses));
            Assert.That(pick.Mine, Is.EqualTo(loses ? null : (bool?)true));
        });
    }

    [Test]
    public void AHostsPicksGoByTheSeatTheyAreFor()
    {
        PerRole.ForceSeats = true;
        SettingsGrid.YourSeat = () => MainTank;
        var picks = new PerRoleSetting<bool> { [OffTank] = true, [CasterDps] = true };

        Assert.Multiple(() =>
        {
            Assert.That(DsrSettings.DropsATanksPick(picks, CasterDps), Is.False);
            Assert.That(DsrSettings.DropsATanksPick(picks, OffTank), Is.True);
            Assert.That((picks[OffTank], picks[CasterDps]), Is.EqualTo(((bool?)null, (bool?)true)));
        });
    }

    // Where a run starts is not a roll.
    [Test]
    public void TheAutoButtonKeepsWhereARunStarts()
    {
        var third = new DsrP3NidhoggSettingsWindow { Overrides = { StartFrom = DsrP3NidhoggPart.LastStand, FirstOutFirst = true } };
        var fourth = new DsrP4EyesSettingsWindow { Overrides = { StartFrom = DsrP4EyesPart.MirageDive } };
        var fifth = new DsrP5KingThordanSettingsWindow { Overrides = { StartFrom = DsrP5KingThordanPart.Death } };
        third.ResetAll();
        fourth.ResetAll();
        fifth.ResetAll();

        Assert.Multiple(() =>
        {
            Assert.That((third.Overrides.StartFrom, third.Overrides.FirstOutFirst), Is.EqualTo(((DsrP3NidhoggPart?)DsrP3NidhoggPart.LastStand, (bool?)null)));
            Assert.That(fourth.Overrides.StartFrom, Is.EqualTo(DsrP4EyesPart.MirageDive));
            Assert.That(fifth.Overrides.StartFrom, Is.EqualTo(DsrP5KingThordanPart.Death));
        });
    }
}
