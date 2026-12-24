using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The seats a duty is played with: all eight, or a light party's tank, healer, melee and ranged.
public class PartySeatsTests
{
    [TestCase(MainTank, MainTank)]
    [TestCase(OffTank, MainTank)]
    [TestCase(RegenHealer, RegenHealer)]
    [TestCase(ShieldHealer, RegenHealer)]
    [TestCase(MeleeDpsA, MeleeDpsA)]
    [TestCase(MeleeDpsB, MeleeDpsA)]
    [TestCase(PhysRangedDps, PhysRangedDps)]
    [TestCase(CasterDps, PhysRangedDps)]
    public void ALightPartySeatsARolesPairInItsFirstSeat(PartyRole role, PartyRole seat)
    {
        Assert.That(PartySeats.Light.Fold(role), Is.EqualTo(seat));
        Assert.That(PartySeats.Full.Fold(role), Is.EqualTo(role));
    }

    // Whatever the job, picked or not: four seats filled, the player in one of them.
    [Test]
    public void ALightRosterFillsItsFourSeatsForEveryJobAndPick([Values] PartyRole job, [Values] bool picked)
    {
        var provider = new LocalPartyProvider { RoleOverride = picked ? job : null };
        var roster = provider.Roster(PartyPresets.Standard[(int)job].ClassJob, PartySeats.Light);

        Assert.That(roster, Has.Count.EqualTo(8));
        Assert.That(PerRole.All.Where(role => roster[(int)role] is not null), Is.EqualTo(PartySeats.Light.Roles));
        Assert.That(PerRole.All.Where(role => roster[(int)role] is PlayerSlot), Is.EqualTo(new[] { PartySeats.Light.Fold(job) }));
    }

    [Test]
    public void SoloFillsOnlyThePlayersSeat()
    {
        var roster = new LocalPartyProvider { RoleOverride = CasterDps, Solo = true }.Roster(0, PartySeats.Light);
        Assert.That(PerRole.All.Where(role => roster[(int)role] is not null), Is.EqualTo(new[] { PhysRangedDps }));
    }
}
