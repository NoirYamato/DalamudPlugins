using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using static AnoMech.Core.Game.Party.PartyRole;
using Human = AnoMech.Tests.DsrP5KingThordanHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat (DsrP5KingThordanHuman has how it plays) for the whole phase. Run k
// of a case pins the human's job in Wrath, whether it is Thunderstruck, its Doom, its place in the line and the sides the
// dragons, the knights, Thordan and the Eye land on, all moving on with the seat and the run; the rest is the seed's.
//
// Nobody may die and no mechanic fail wherever the human plays the strat, on its spots or a yalm off them, on time or up
// to half a second late.
public class DsrP5KingThordanLpduHumanTests
{
    private const int UsualSeeds = 6;
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    private static IEnumerable<TestCaseData> EverySeatOnTimeOrLateOnItsSpotsOrOffThem()
        => from seat in PerRole.All
           from late in new[] { 0f, 0.25f, 0.5f }
           from aside in new[] { 0f, 1f }
           select new TestCaseData(seat, late, aside).SetName($"{{m}}({seat}, {Secs(late)}s late, {Secs(aside)}y off)");

    [TestCaseSource(nameof(EverySeatOnTimeOrLateOnItsSpotsOrOffThem))]
    public void AHumanPlayingThePhaseLosesNobody(PartyRole seat, float late, float aside)
    {
        var lost = new List<string>();
        for (var k = 0; k < HumanSeeds; k++)
        {
            var turn = k;
            var play = new DsrP5HumanPlay(seat, late, aside, AsideBearing: 45f * ((k * 3 + (int)seat) % 8));
            var (run, _) = Human.Play(play, 53 * (k + 1) + (int)seat, o => Pin(o, turn, seat));
            if (!run.Passed) lost.Add($"run {k}, {Describe(k, seat)}, off toward {play.AsideBearing}: {run}");
        }
        Assert.That(lost, Is.Empty, () => string.Join(Environment.NewLine, lost));
    }

    [Test]
    public void EitherTankMayPlayEitherPlan([Values(MainTank, OffTank)] PartyRole seat, [Values] DsrP5TankPlan plan, [Values(0f, 0.5f)] float late)
    {
        var (run, human) = Human.Play(new DsrP5HumanPlay(seat, late), 7, o => o.TankPlan = plan);
        Assert.That(run.Passed, run.ToString);
        Assert.That(human.Pressed, Is.Not.Empty);
    }

    // Its invulnerability up through the Mights, he stays on it and the off tank leaves him.
    [Test]
    public void AMainTankWhoTakesTheMightsUnderItsInvulnerabilityOnASwapLivesToo()
    {
        var (run, _) = Human.Play(new DsrP5HumanPlay(MainTank, 0f, AlwaysInvulnerable: true), 7, o => o.TankPlan = DsrP5TankPlan.Swap);
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void EitherRangedTakesTheNorthMeteorsWithItsOwnLimitBreak([Values(CasterDps, PhysRangedDps)] PartyRole seat, [Values(0f, 0.5f)] float late)
    {
        var plan = seat == CasterDps ? DsrP5MeteorLimitBreak.Caster : DsrP5MeteorLimitBreak.PhysicalRanged;
        var (run, human) = Human.Play(new DsrP5HumanPlay(seat, late), 11, o =>
        {
            o.StartFrom = DsrP5KingThordanPart.Meteors;
            o.MeteorLimitBreak = plan;
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(human.Pressed, Does.Contain("limit break"));
    }

    private static DsrP5WrathJob Job(int k, PartyRole seat) => (DsrP5WrathJob)((k + (int)seat) % 6);

    private static bool Struck(int k, PartyRole seat) => Job(k, seat) != DsrP5WrathJob.LiquidHeaven && (k + (int)seat / 2) % 3 == 0;

    private static bool Doomed(int k, PartyRole seat) => (k + (int)seat) % 2 == 0;

    private static int LinePlace(int k, PartyRole seat) => (3 * k + (int)seat) % 8 + 1;

    private static void Pin(DsrP5KingThordanStateOverrides o, int k, PartyRole seat)
    {
        o.Vedrfolnir = (DsrP5Cardinal)((k + (int)seat) % 4);
        o.GrinnauxNearVedrfolnir = (k + (int)seat / 4) % 2 == 0;
        o.WrathJob[seat] = Job(k, seat);
        o.Thunderstruck[seat] = Struck(k, seat);
        o.Darkscale = (DsrP5Cardinal)((3 * k + (int)seat) % 4);
        o.GuerriqueNearDarkscale = (k / 2 + (int)seat) % 2 == 0;
        o.Thordan = (DsrP5Compass)((3 * k + (int)seat) % 8);
        o.Eye = (DsrP5Eye)((k + (int)seat) % 3);
        o.Doomed[seat] = Doomed(k, seat);
        o.LinePlace[seat] = LinePlace(k, seat);
    }

    private static string Describe(int k, PartyRole seat)
        => $"{Job(k, seat)}{(Struck(k, seat) ? ", Thunderstruck" : "")}, {(Doomed(k, seat) ? "Doom" : "no Doom")}, place {LinePlace(k, seat)}";
}
