using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.DsrP3NidhoggHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat, from Nidhogg's arrival to his fall (DsrP3NidhoggHuman has how it
// plays): nobody dies and no mechanic fails.
public class DsrP3NidhoggLpduHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 4);

    [Test]
    public void AHumanPlayingItRightLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values(1, 2, 3)] int number)
        => LosesNobody(seat, 1009 * number + 17, _ => (o => o.Order[seat] = number, DsrP3HumanSoulTether.Apart));

    // Nidhogg's tether on it in the even seeds, the clone's in the odd ones.
    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    [TestCase(MeleeDpsA)]
    [TestCase(MeleeDpsB)]
    [TestCase(PhysRangedDps)]
    [TestCase(CasterDps)]
    public void AHumanWhoStartsWithASoulTetherHandsItOver(PartyRole seat)
        => LosesNobody(seat, 40, k => (o =>
        {
            if (k % 2 == 0) o.NidhoggsTetherOn = seat;
            else o.ClonesTetherOn = seat;
            o.StartFrom = DsrP3NidhoggPart.Drachenlance;
        }, DsrP3HumanSoulTether.Apart));

    [TestCase(MainTank)]
    [TestCase(OffTank)]
    public void AHumanTankMayTakeItsSoulTetherInTheMiddleUnderItsInvulnerability(PartyRole seat)
        => LosesNobody(seat, 70, _ => (o => o.StartFrom = DsrP3NidhoggPart.Drachenlance, DsrP3HumanSoulTether.Invulnerable));

    [Test]
    public void AHumanPlaysTheLastStandFromItsOwnStart([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
        => LosesNobody(seat, 90, _ => (o => o.StartFrom = DsrP3NidhoggPart.LastStand, DsrP3HumanSoulTether.Apart));

    private static void LosesNobody(PartyRole seat, int seeds, Func<int, (Action<DsrP3NidhoggStateOverrides> Pin, DsrP3HumanSoulTether SoulTether)> of)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var pace in Enum.GetValues<DsrP3HumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var seed = 101 * k + seeds;
            var (pin, soulTether) = of(k);
            var play = new DsrP3HumanPlay(seat, pace, late, k % 2, 90f * k + 45f, k + (int)(4 * late), 5f * (k % 3 - 1)) { SoulTether = soulTether };
            var (run, human) = Play(play, seed, pin);
            runs.Add($"{play}, seed {seed}", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }
}
