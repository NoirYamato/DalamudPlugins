using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;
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

    // The long ways on foot: with four Altar Flares behind it or five Liquid Heavens, and then into Ser Grinnaux's ring.
    [TestCaseSource(nameof(EverySeatOnTimeOrLate))]
    public void AHumanWhoNeverSprintsGetsThroughWrath(PartyRole seat, float late)
        => Assert.That(Lost(
            from job in Enum.GetValues<DsrP5WrathJob>()
            from k in Enumerable.Range(0, HumanSeeds)
            let near = k % 2 == 0
            select (new DsrP5HumanPlay(seat, late, k % 3 == 0 ? 0f : 1f, 45f * ((k * 3 + (int)seat) % 8), Sprints: false), 31 * k + (int)job, (Action<DsrP5KingThordanStateOverrides>)(o =>
            {
                o.Parts = (DsrP5KingThordanPart.Wrath, DsrP5KingThordanPart.Wrath);
                (o.WrathJob[seat], o.GrinnauxNearVedrfolnir) = (job, near);
                if (job < DsrP5WrathJob.LiquidHeaven) o.AltarFlare[seat] = k / 2 % 2 == 0;
            }), $"{job}, Grinnaux {(near ? "near" : "far")}, run {k}")), Is.Empty);

    // From each cone in the east to the places behind Ser Grinnaux, past the puddles of whoever has Liquid Heaven on each other
    // cone there.
    [Test]
    public void AThunderstruckHumanWhoNeverSprintsPassesLiquidHeaven([Values(MainTank, OffTank, MeleeDpsA, MeleeDpsB)] PartyRole seat, [Values(0f, 0.5f)] float late)
        => Assert.That(Lost(
            from drops in new[] { MainTank, OffTank, MeleeDpsA, MeleeDpsB }
            where drops != seat
            from struck in new[] { MainTank, MeleeDpsA, MeleeDpsB, PhysRangedDps }
            where struck != seat && struck != drops
            from near in new[] { true, false }
            from aside in new[] { 0f, 1f }
            select (new DsrP5HumanPlay(seat, late, aside, AsideBearing: 90f, Sprints: false), 7, (Action<DsrP5KingThordanStateOverrides>)(o =>
            {
                o.Parts = (DsrP5KingThordanPart.Wrath, DsrP5KingThordanPart.Wrath);
                o.WrathPin = new DsrP5WrathOfTheHeavensState(Direction.N, near, PhysRangedDps, CasterDps, ShieldHealer, [seat, struck], RegenHealer, drops, CasterDps);
            }), $"Liquid Heaven on {drops}, {struck} Thunderstruck too, Grinnaux {(near ? "near" : "far")}, {Secs(aside)}y off")), Is.Empty);

    // Which of the two places behind Ser Grinnaux is whose nobody can always tell by eye, so either is the human's to take.
    [TestCaseSource(nameof(EverySeatOnTimeOrLate))]
    public void AThunderstruckHumanMayTakeEitherPlace(PartyRole seat, float late)
        => Assert.That(Lost(
            from job in Enum.GetValues<DsrP5WrathJob>().Where(job => job != DsrP5WrathJob.LiquidHeaven)
            from k in Enumerable.Range(0, HumanSeeds)
            let place = k / 2 % 2
            select (new DsrP5HumanPlay(seat, late, LightningPlace: place), 17 * k + (int)job, (Action<DsrP5KingThordanStateOverrides>)(o =>
            {
                o.Parts = (DsrP5KingThordanPart.Wrath, DsrP5KingThordanPart.Wrath);
                (o.WrathJob[seat], o.Thunderstruck[seat], o.GrinnauxNearVedrfolnir) = (job, true, k % 2 == 0);
            }), $"{job}, the {(place == 0 ? "west" : "east")} place, run {k}")), Is.Empty);

    // LPDU gives nobody a storm spot by role, so the bots take the three the human leaves of its four.
    [TestCaseSource(nameof(EverySeatOnTimeOrLate))]
    public void AHumanMayTakeAnyStormSpotOfItsKind(PartyRole seat, float late)
        => Assert.That(Lost(
            from place in Enumerable.Range(0, 4)
            from k in Enumerable.Range(0, HumanSeeds)
            let doom = k % 2 == 0
            select (new DsrP5HumanPlay(seat, late, StormPlace: place), 13 * k + place, (Action<DsrP5KingThordanStateOverrides>)(o =>
            {
                o.Parts = (DsrP5KingThordanPart.Death, DsrP5KingThordanPart.Doom);
                o.Doomed[seat] = doom;
            }), $"{(doom ? "Doom" : "no Doom")}, storm spot {place + 1}, run {k}")), Is.Empty);

    // With the player's own actions on: it has no invulnerability, Provoke or cooldown to press, and is asked for none.
    [Test]
    public void ATanksSeatOnAnotherJobLivesThroughEveryBuster([Values(MainTank, OffTank)] PartyRole seat, [Values] DsrP5TankPlan plan)
    {
        var (run, _) = Human.Play(new DsrP5HumanPlay(seat, 0.25f, Job: JobId.Dragoon), 7, o => (o.StartFrom, o.TankPlan) = (DsrP5KingThordanPart.Quaga, plan));
        Assert.That(run.Passed, run.ToString);
    }

    private static IEnumerable<TestCaseData> EverySeatOnTimeOrLate()
        => from seat in PerRole.All from late in new[] { 0f, 0.5f } select new TestCaseData(seat, late).SetName($"{{m}}({seat}, {Secs(late)}s late)");

    private static List<string> Lost(IEnumerable<(DsrP5HumanPlay Play, int Seed, Action<DsrP5KingThordanStateOverrides> Pin, string What)> runs)
        => runs.Select(run => (run.What, Human.Play(run.Play, run.Seed, run.Pin).Run)).Where(played => !played.Run.Passed).Select(played => $"{played.What}: {played.Run}").ToList();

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
