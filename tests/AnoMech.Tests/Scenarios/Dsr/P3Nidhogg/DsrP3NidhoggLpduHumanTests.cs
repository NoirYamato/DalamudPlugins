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

    // Its tower, 14 y from its jump, then lands a yalm nearer the stack or farther from it.
    [Test]
    public void AHumanSecondWithTheUpArrowMayStandAYalmOffItsSpot([Values(0, 45, 90, 135, 180, 225, 270, 315)] int bearing)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var k in Enumerable.Range(0, 2 * HumanSeeds))
        {
            var seat = (PartyRole)(k % 8);
            var play = new DsrP3HumanPlay(seat, DsrP3HumanPace.Sprinting, 0f, 1f, bearing);
            var (run, human) = Play(play, 101 * k + 5, o =>
            {
                o.ArrowPattern = 5;
                o.Order[seat] = 2;
                o.Jump[seat] = JumpKind.Forward;
            });
            runs.Add($"{play}, seed {101 * k + 5}", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }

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
    public void AHumanTankMayTakeEitherSoulTether([Values(MainTank, OffTank)] PartyRole seat,
        [Values(DsrP3HumanSoulTether.Apart, DsrP3HumanSoulTether.Swapped)] DsrP3HumanSoulTether soulTether)
        => ATankLosesNobody(seat, soulTether, 0f, tower: null);

    // It stands in its own tower meanwhile, by the clone the other tether comes from, and has that one too by then.
    [Test]
    public void AHumanTankMayLeaveATetheredTowerLate([Values(MainTank, OffTank)] PartyRole seat,
        [Values(DsrP3HumanSoulTether.Apart, DsrP3HumanSoulTether.Swapped)] DsrP3HumanSoulTether soulTether, [Values(82f, 84f)] float from)
        => ATankLosesNobody(seat, soulTether, from, seat == MainTank ? 0 : 2);

    private static void ATankLosesNobody(PartyRole seat, DsrP3HumanSoulTether soulTether, float from, int? tower)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var pace in Enum.GetValues<DsrP3HumanPace>())
        foreach (var k in Enumerable.Range(0, 3 * HumanSeeds))
        {
            var play = new DsrP3HumanPlay(seat, pace, 0.25f * (k % 3)) { SoulTether = soulTether, TetherFrom = from };
            var (run, human) = Play(play, 101 * k + 60, o =>
            {
                o.StartFrom = DsrP3NidhoggPart.Drachenlance;
                o.TetherTower = tower ?? k % 4;
                if (tower is not null) o.CounterTowerShape = 0;
            });
            runs.Add($"{play}, seed {101 * k + 60}, tower {tower ?? k % 4}", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }

    // Its clone's line then goes at whoever waits nearest, and the bots who step out of it keep off both tanks.
    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    [TestCase(PhysRangedDps)]
    [TestCase(CasterDps)]
    public void NoBotStepsOutOfALineIntoASoulTether(PartyRole seat)
    {
        var caught = new List<string>();
        foreach (var k in Enumerable.Range(0, 6 * HumanSeeds))
        {
            var play = new DsrP3HumanPlay(seat, (DsrP3HumanPace)(k % 2), 0.25f * (k % 3)) { SkipsItsLine = true };
            var (run, _) = Play(play, 101 * k + 80, o => o.StartFrom = DsrP3NidhoggPart.Drachenlance);
            if (run.Failure is not null || run.Deaths.Any(death => death.Role != seat)) caught.Add($"{play}: {run}");
        }
        Assert.That(caught, Is.Empty, () => string.Join(Environment.NewLine, caught.Take(12)));
    }

    [Test]
    public void AHumanPlaysTheLastStandFromItsOwnStart([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
        => LosesNobody(seat, 90, _ => (o => o.StartFrom = DsrP3NidhoggPart.LastStand, DsrP3HumanSoulTether.Apart));

    private static void LosesNobody(PartyRole seat, int seeds, Func<int, (Action<DsrP3NidhoggStateOverrides> Pin, DsrP3HumanSoulTether SoulTether)> of)
    {
        var runs = new TeaP1HumanRuns();
        var played = 0;
        foreach (var late in new[] { 0f, 0.25f, 0.5f })
        foreach (var pace in Enum.GetValues<DsrP3HumanPace>())
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var seed = 101 * k + seeds;
            var (pin, soulTether) = of(k);
            var play = new DsrP3HumanPlay(seat, pace, late, k % 2, 45f * (played++ / 2), k + (int)(4 * late), 5f * (k % 3 - 1)) { SoulTether = soulTether };
            var (run, human) = Play(play, seed, pin);
            runs.Add($"{play}, seed {seed}", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }
}
