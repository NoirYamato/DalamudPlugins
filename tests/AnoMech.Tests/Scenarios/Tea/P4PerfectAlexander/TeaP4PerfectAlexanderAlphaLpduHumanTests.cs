using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using Human = AnoMech.Tests.TeaP4PerfectAlexanderHuman;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The alpha part, from a start at Alpha, with the player's seat a human from the first frame (TeaP4PerfectAlexanderHuman
// has how it plays). Run k of a case takes the safe clone and the orders by turns: the north-north-west clone on even
// runs and the north-north-east one on odd runs, and Motion then Motion, Motion then Stillness, Stillness then Motion,
// Stillness then Stillness on runs 0 to 3; the rest of each roll is the seed's, the human's own role forced where a case
// names one.
//
// Nobody may die where the human plays the strat in any seat and any role, nor where it stands where the rules leave
// room, nor where a tank plays the busters another way the rules allow. The cases a rule of the fight kills are each
// their own test and say who dies of what, and when.
public class TeaP4PerfectAlexanderAlphaLpduHumanTests
{
    // HumanSeeds asks for more, as SunnySeeds does for the soak.
    private const int UsualSeeds = 4;
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static IEnumerable<(int Seed, int Run)> Seeds => Enumerable.Range(1, HumanSeeds).Select(i => (23 * i, i - 1));
    // A yalm toward an edge: half the runs, one per safe clone.
    private static IEnumerable<(int Seed, int Run)> HalfTheSeeds => Seeds.Take(Math.Max(2, HumanSeeds / 2));

    private const float FirstOrderResolves = 39.25f, SecondOrderResolves = 43.36f;
    private const float ObloquyShows = 42.28f + TeaPlaintRules.DeathShowsAfter, SolidarityShows = 42.82f + TeaPlaintRules.DeathShowsAfter;
    private const float FirstCrossFires = 43.36f, LastCrossFires = 44.43f, ACrossShowsItsDeathAfter = 1.0f;
    private const float TheFirstHit = 60.76f, TheSecondHit = 61.83f, PunishmentDecides = 66.53f;
    private const float TheTimelineEnds = 74.96f, TheWholeRunEnds = 58.84f + TheTimelineEnds;
    private const float AtItsTime = 0.1f;

    private static readonly (TeaP4Order First, TeaP4Order Second)[] OrderPairs =
    [
        (TeaP4Order.Motion, TeaP4Order.Motion), (TeaP4Order.Motion, TeaP4Order.Stillness),
        (TeaP4Order.Stillness, TeaP4Order.Motion), (TeaP4Order.Stillness, TeaP4Order.Stillness),
    ];

    private static TeaP4SafeClone SafeCloneOf(int run) => run % 2 == 0 ? TeaP4SafeClone.NorthNorthWest : TeaP4SafeClone.NorthNorthEast;
    private static float SafeBearing(int run) => SafeCloneOf(run) == TeaP4SafeClone.NorthNorthWest ? 337.5f : 22.5f;
    private static (TeaP4Order First, TeaP4Order Second) OrdersOf(int run) => OrderPairs[run % OrderPairs.Length];

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    // -- Playing the strat --

    private static IEnumerable<TestCaseData> EverySeatInEveryRole()
        => from seat in PerRole.All
           from role in Enum.GetValues<TeaP4AlphaRole>()
           from pace in Enum.GetValues<TeaP4HumanPace>()
           from late in new[] { 0f, 0.5f }
           select new TestCaseData(seat, role, pace, late).SetName($"{{m}}({seat}, {role}, {pace}, {Secs(late)}s late)");

    [TestCaseSource(nameof(EverySeatInEveryRole))]
    public void AHumanPlayingTheStratInAnyRoleLosesNobody(PartyRole seat, TeaP4AlphaRole role, TeaP4HumanPace pace, float late)
        => NobodyDies(new TeaP4PerfectAlexanderHumanPlay(seat, pace, late), Seeds, role);

    // -- Where the rules leave room --

    private static readonly Dictionary<string, (TeaP4AlphaRole Role, Func<TeaP4AlphaSpot, Vector2> Stands)> Edges = new()
    {
        ["an Assault a yalm along the arc away from s"] = (TeaP4AlphaRole.AggravatedAssault, spot => AlongTheArc(spot.Spot, -1f)),
        ["an Assault a yalm in"] = (TeaP4AlphaRole.AggravatedAssault, spot => spot.Spot * (17f / 18f)),
        ["an Assault a yalm out"] = (TeaP4AlphaRole.AggravatedAssault, spot => spot.Spot * (19f / 18f)),
        ["the Shared Sentence a yalm along the arc away from s"] = (TeaP4AlphaRole.SharedSentence, spot => AlongTheArc(spot.Spot, 1f)),
        ["a nothing a yalm along the arc away from s"] = (TeaP4AlphaRole.Nothing, spot => AlongTheArc(spot.Spot, 1f)),
        ["an Assault half a yalm toward the other clump"] = (TeaP4AlphaRole.AggravatedAssault, spot => spot.Spot + 0.5f * Toward(spot.Spot, SharedSentencesSpot(spot))),
        ["the Shared Sentence half a yalm toward the Assaults"] = (TeaP4AlphaRole.SharedSentence, spot => spot.Spot + 0.5f * Toward(spot.Spot, AssaultsSpot(spot))),
        ["a nothing in the Assault clump"] = (TeaP4AlphaRole.Nothing, AssaultsSpot),
        ["a nothing on s"] = (TeaP4AlphaRole.Nothing, spot => Stage.OnBearing(Stage.AlphaClumpRadius, spot.PartysPoint)),
        ["the defamation a yalm toward the party"] = (TeaP4AlphaRole.Defamation, spot => spot.Spot + Toward(spot.Spot, Stage.OnBearing(Stage.AlphaClumpRadius, spot.PartysPoint))),
        ["the defamation a yalm along its arc"] = (TeaP4AlphaRole.Defamation, spot => AlongTheArc(spot.Spot, 1f)),
    };

    private static IEnumerable<TestCaseData> EverySeatAtEveryEdge()
        => from seat in PerRole.All
           from edge in Edges.Keys
           select new TestCaseData(seat, edge).SetName($"{{m}}({seat}, {edge})");

    // Walking, a quarter second late.
    [TestCaseSource(nameof(EverySeatAtEveryEdge))]
    public void AHumanAYalmTowardARulesEdgeLosesNobody(PartyRole seat, string edge)
        => NobodyDies(new TeaP4PerfectAlexanderHumanPlay(seat, TeaP4HumanPace.Walk, 0.25f) { Stance = new TeaP4HumanStance { AtAlpha = Edges[edge].Stands } },
            HalfTheSeeds, Edges[edge].Role);

    // -- The busters, another way the rules allow --

    private static readonly Dictionary<string, (PartyRole Seat, JobId? Job, TeaP4HumanStance Stance, bool? Resolved, bool Mitigation)> Busters = new()
    {
        ["an off tank a yalm farther from the main tank"] = (OffTank, null, new TeaP4HumanStance { SharesFrom = spot => spot + new Vector2(1f, 0f) }, null, true),
        ["an off tank a yalm north of its share spot"] = (OffTank, null, new TeaP4HumanStance { SharesFrom = spot => spot + new Vector2(0f, -1f) }, null, true),
        ["an off tank stepping back a second late"] = (OffTank, null, new TeaP4HumanStance { StepsBackLate = 1.0f }, null, true),
        [SteppingBackAtTheLast] = (OffTank, null, new TeaP4HumanStance { StepsBackLate = 2.5f }, null, true),
        ["an off tank Provoking 2 s late"] = (OffTank, null, new TeaP4HumanStance { ProvokesLate = 2.0f }, null, true),
        ["an off tank Provoking after the first hit and stepping back"] = (OffTank, null, new TeaP4HumanStance { ProvokesAfterTheFirstHit = true }, null, true),
        ["an off tank that never Provokes"] = (OffTank, null, new TeaP4HumanStance { NeverProvokes = true }, null, true),
        ["an off tank that never shares"] = (OffTank, null, new TeaP4HumanStance { NeverShares = true }, null, true),
        ["a main tank a yalm west"] = (MainTank, null, new TeaP4HumanStance { OnTheUptimeLayout = spot => spot + new Vector2(-1f, 0f) }, null, true),
        ["a main tank a yalm south"] = (MainTank, null, new TeaP4HumanStance { OnTheUptimeLayout = spot => spot + new Vector2(0f, 1f) }, null, true),
        ["a main tank on another job"] = (MainTank, JobId.Samurai, TeaP4HumanStance.OnItsSpots, null, true),
        ["an off tank on another job"] = (OffTank, JobId.Astrologian, TeaP4HumanStance.OnItsSpots, null, true),
        ["a main tank pressing nothing with Require tank mitigation off"] = (MainTank, null, new TeaP4HumanStance { Cooldowns = [] }, null, false),
        ["an off tank pressing nothing with Require tank mitigation off"] = (OffTank, null, new TeaP4HumanStance { Cooldowns = [] }, null, false),
        ["a main tank pressing nothing, its actions not resolved"] = (MainTank, null, new TeaP4HumanStance { Cooldowns = [] }, false, true),
        ["an off tank pressing nothing, its actions not resolved"] = (OffTank, null, new TeaP4HumanStance { Cooldowns = [] }, false, true),
    };

    // About the latest it may set off, past Punishment's 5 y round the main tank just before Punishment decides: played on
    // time only, since half a second later it is caught (AnOffTankSteppingBackThreeSecondsLate...).
    private const string SteppingBackAtTheLast = "an off tank stepping back 2.5 s late";

    // Whom he holds as the part ends, where the off tank Provokes another way or never.
    private static readonly Dictionary<string, PartyRole?> HisTargetAtTheEnd = new()
    {
        ["an off tank Provoking 2 s late"] = OffTank,
        ["an off tank Provoking after the first hit and stepping back"] = OffTank,
        ["an off tank that never Provokes"] = MainTank,
    };

    private static IEnumerable<TestCaseData> EveryWayThroughTheBusters()
        => from way in Busters.Keys
           from late in way == SteppingBackAtTheLast ? new[] { 0f } : new[] { 0f, 0.5f }
           select new TestCaseData(way, late).SetName($"{{m}}({way}, {Secs(late)}s late)");

    [TestCaseSource(nameof(EveryWayThroughTheBusters))]
    public void ATankPlayingTheBustersAnotherWayTheRulesAllowLosesNobody(string way, float late)
    {
        var (seat, job, stance, resolved, mitigation) = Busters[way];
        NobodyDies(new TeaP4PerfectAlexanderHumanPlay(seat, TeaP4HumanPace.Walk, late) { Stance = stance, Job = job }, Seeds, null, resolved,
            config => config.EnableTankMitigation = mitigation, HisTargetAtTheEnd.GetValueOrDefault(way));
    }

    // -- The whole run --

    // The Final Word part played on into alpha, the human on its spots.
    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanPlayingTheWholeRunLosesNobody(PartyRole seat)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in Seeds)
        {
            var (run, human) = Human.Play(new TeaP4PerfectAlexanderHumanPlay(seat, TeaP4HumanPace.Walk, 0f), seed, o => Pin(o, k), first: FinalWord, last: Alpha);
            runs.Add($"seed {seed}, {seat}, {Describe(k)}", run, Faults(run, human, TheWholeRunEnds, Human.EveryCue.Concat(Human.EveryAlphaCue)));
        }

        runs.AssertNoneLostBut();
    }

    // -- The Plaints --

    [Test]
    public void AnAssaultHumanInTheSharedSentenceClumpDiesAlone()
        => Loses(TeaP4AlphaRole.AggravatedAssault, new TeaP4HumanStance { AtAlpha = SharedSentencesSpot }, (who, _, _) =>
            [Died(who, TeaPlaintIds.Solidarity, TeaPlaints.AggravatedAssaultHitAgain, SolidarityShows)]);

    [Test]
    public void ASharedSentenceHumanInTheAssaultClumpTakesTheThreeAssaultsWithIt()
        => Loses(TeaP4AlphaRole.SharedSentence, new TeaP4HumanStance { AtAlpha = AssaultsSpot }, (_, dealing, _) =>
            SeatsOf(dealing, TeaP4AlphaRole.AggravatedAssault).Select(seat => Died(seat, TeaPlaintIds.Solidarity, TeaPlaints.AggravatedAssaultHitAgain, SolidarityShows)).ToArray());

    [Test]
    public void ANothingOnItsUptimeSpotDiesAloneOfTheDefamation()
        => Loses(TeaP4AlphaRole.Nothing, new TeaP4HumanStance(), (who, _, _) =>
            [Died(who, TeaPlaintIds.Obloquy, TeaPlaints.CaughtInADefamation, ObloquyShows)], stays: true);

    [Test]
    public void ADefamationOnItsUptimeSpotKillsTheSevenOthersAndDiesOfACross()
        => Loses(TeaP4AlphaRole.Defamation, new TeaP4HumanStance(), (who, _, _) =>
            [
                .. PerRole.All.Where(seat => seat != who).Select(seat => Died(seat, TeaPlaintIds.Obloquy, TeaPlaints.CaughtInADefamation, ObloquyShows)),
                Died(who, P4ActionId.Sacrament, TeaP4Actions.CaughtInASacrament, float.NaN),
            ], stays: true);

    [Test]
    public void ADefamationOnThePartysPointKillsTheSevenOthers()
        => Loses(TeaP4AlphaRole.Defamation, new TeaP4HumanStance { AtAlpha = spot => Stage.OnBearing(Stage.AlphaClumpRadius, spot.PartysPoint) }, (who, _, _) =>
            PerRole.All.Where(seat => seat != who).Select(seat => Died(seat, TeaPlaintIds.Obloquy, TeaPlaints.CaughtInADefamation, ObloquyShows)).ToArray());

    // -- The crosses --

    [Test]
    public void ADefamationInFrontOfTheOtherMiddleCloneDiesAloneOfItsCross()
        => Loses(TeaP4AlphaRole.Defamation, new TeaP4HumanStance { AtAlpha = spot => Stage.OnBearing(Stage.DefamationRadius, 360f - spot.SafeClone) }, (who, _, _) =>
            [Died(who, P4ActionId.Sacrament, TeaP4Actions.CaughtInASacrament, float.NaN)]);

    [Test]
    public void AnAssaultOnTheOtherSidesAssaultSpotDiesAloneOfACross()
        => Loses(TeaP4AlphaRole.AggravatedAssault, new TeaP4HumanStance { AtAlpha = spot => Stage.OnBearing(Stage.AlphaClumpRadius, 360f - spot.SafeClone + 180f - Stage.AlphaClumpSide) }, (who, _, _) =>
            [Died(who, P4ActionId.Sacrament, TeaP4Actions.CaughtInASacrament, float.NaN)]);

    private static IEnumerable<TestCaseData> WalksInUnderTheSecondMotion()
    {
        yield return new TestCaseData(TeaP4AlphaRole.AggravatedAssault, 6f).SetName("{m}(an Assault, 6 y)");
        yield return new TestCaseData(TeaP4AlphaRole.SharedSentence, 6f).SetName("{m}(the Shared Sentence, 6 y)");
        yield return new TestCaseData(TeaP4AlphaRole.Defamation, 7f).SetName("{m}(the defamation, 7 y)");
    }

    [TestCaseSource(nameof(WalksInUnderTheSecondMotion))]
    public void AHumanThatWalksInUnderTheSecondMotionAndStaysDiesAloneOfACross(TeaP4AlphaRole role, float walksIn)
        => Loses(role, new TeaP4HumanStance { WalksInUnderTheSecondMotion = walksIn }, (who, _, _) =>
            [Died(who, P4ActionId.Sacrament, TeaP4Actions.CaughtInASacrament, float.NaN)], second: TeaP4Order.Motion);

    // -- The orders --

    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanStandingStillUnderTheFirstMotionDiesAlone(PartyRole seat)
        => Loses(null, new TeaP4HumanStance { UnderMotion = TeaP4OrderPlay.StandsStill }, (who, _, _) =>
            [Died(who, P4ActionId.OrdainedMotionFailed, TeaP4Ordained.StoodStillUnderMotion, FirstOrderResolves)],
            first: TeaP4Order.Motion, second: TeaP4Order.Stillness, seatOf: _ => seat);

    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanStandingStillUnderTheSecondMotionDiesAlone(PartyRole seat)
        => Loses(null, new TeaP4HumanStance { UnderMotion = TeaP4OrderPlay.StandsStill }, (who, _, _) =>
            [Died(who, P4ActionId.OrdainedMotionFailed, TeaP4Ordained.StoodStillUnderMotion, SecondOrderResolves)],
            first: TeaP4Order.Stillness, second: TeaP4Order.Motion, seatOf: _ => seat);

    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanWalkingUnderTheFirstStillnessDiesAlone(PartyRole seat)
        => Loses(null, new TeaP4HumanStance { UnderStillness = TeaP4OrderPlay.Steps }, (who, _, _) =>
            [Died(who, P4ActionId.OrdainedStillnessFailed, TeaP4Ordained.MovedUnderStillness, FirstOrderResolves)],
            first: TeaP4Order.Stillness, second: TeaP4Order.Motion, seatOf: _ => seat);

    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanWalkingUnderTheSecondStillnessDiesAlone(PartyRole seat)
        => Loses(null, new TeaP4HumanStance { UnderStillness = TeaP4OrderPlay.Steps }, (who, _, _) =>
            [Died(who, P4ActionId.OrdainedStillnessFailed, TeaP4Ordained.MovedUnderStillness, SecondOrderResolves)],
            first: TeaP4Order.Motion, second: TeaP4Order.Stillness, seatOf: _ => seat);

    // -- The busters --

    [Test]
    public void AnOffTankThatNeverStepsBackDiesAloneOfOrdainedPunishment()
        => Loses(null, new TeaP4HumanStance { NeverStepsBack = true }, (who, _, _) =>
            [Died(who, P4ActionId.Punishment, TeaP4Busters.InOrdainedPunishment, PunishmentDecides)], seatOf: _ => OffTank);

    // Half a second later than the latest it may.
    [Test]
    public void AnOffTankSteppingBackThreeSecondsLateDiesAloneOfOrdainedPunishment()
        => Loses(null, new TeaP4HumanStance { StepsBackLate = 3.0f }, (who, _, _) =>
            [Died(who, P4ActionId.Punishment, TeaP4Busters.InOrdainedPunishment, PunishmentDecides)], seatOf: _ => OffTank);

    [Test]
    public void AnOffTankPressingNothingDiesAloneAtTheFirstHit()
        => Loses(null, new TeaP4HumanStance { Cooldowns = [] }, (who, _, _) =>
            [Died(who, P4ActionId.CapitalPunishmentHit, TeaP4Busters.CapitalPunishmentWithoutMitigation, TheFirstHit)], seatOf: _ => OffTank);

    [Test]
    public void AMainTankPressingNothingDiesAloneAtTheFirstHit()
        => Loses(null, new TeaP4HumanStance { Cooldowns = [] }, (who, _, _) =>
            [Died(who, P4ActionId.CapitalPunishmentHit, TeaP4Busters.CapitalPunishmentWithoutMitigation, TheFirstHit)], seatOf: _ => MainTank);

    private static IEnumerable<TestCaseData> OneCooldownAlone()
    {
        yield return new TestCaseData(JobId.DarkKnight, TopP6HumanMitigation.TheBlackestNight).SetName("{m}(a dark knight's The Blackest Night)");
        yield return new TestCaseData(JobId.Warrior, TopP6HumanMitigation.Bloodwhetting).SetName("{m}(a warrior's Bloodwhetting)");
    }

    // Pressed as the bar ends on screen, its shield holds the first hit and is spent by it, and the rest is short of the second.
    [TestCaseSource(nameof(OneCooldownAlone))]
    public void AMainTankWithOneShortCooldownDiesAloneAtTheSecondHit(JobId job, uint cooldown)
        => Loses(null, new TeaP4HumanStance { Cooldowns = [cooldown] }, (who, _, _) =>
            [Died(who, P4ActionId.CapitalPunishmentHit, TeaP4Busters.CapitalPunishmentWithoutMitigation, TheSecondHit)], seatOf: _ => MainTank, job: job);

    [Test]
    public void AnOffTankProvokingAfterTheFirstHitThatNeverStepsBackLeavesTheMainTankInOrdainedPunishment()
        => Loses(null, new TeaP4HumanStance { ProvokesAfterTheFirstHit = true, NeverStepsBack = true }, (_, _, _) =>
            [Died(MainTank, P4ActionId.Punishment, TeaP4Busters.InOrdainedPunishment, PunishmentDecides)], seatOf: _ => OffTank);

    [TestCaseSource(nameof(NonTanks))]
    public void ANonTankOnTheMainTankDiesAloneAtTheFirstHit(PartyRole seat)
        => Loses(null, new TeaP4HumanStance { StandsOnTheMainTank = true }, (who, _, _) =>
            [Died(who, P4ActionId.CapitalPunishmentHit, TeaP4Busters.NonTankInCapitalPunishment, TheFirstHit)], seatOf: _ => seat);

    private static IEnumerable<PartyRole> NonTanks() => PerRole.All.Where(seat => !seat.IsTank());

    // -- Running the cases --

    // Every other seat, then the ones between: runs 0 to 3 a tank, a healer, a melee and a ranged, and eight runs every seat.
    private static PartyRole BySeat(int run) => PerRole.All[(2 * run + run / 4) % PerRole.All.Length];

    private static string Describe(int run) => $"the {SafeCloneOf(run)} clone safe, {OrdersOf(run).First} then {OrdersOf(run).Second}";

    private static void Pin(TeaP4PerfectAlexanderStateOverrides o, int run, PartyRole? seat = null, TeaP4AlphaRole? role = null,
        TeaP4Order? first = null, TeaP4Order? second = null)
    {
        o.AlphaSafeClone = SafeCloneOf(run);
        o.AlphaFirst = first ?? OrdersOf(run).First;
        o.AlphaSecond = second ?? OrdersOf(run).Second;
        if (seat is { } its && role is { } forced) o.AlphaRole[its] = forced;
    }

    private static void NobodyDies(TeaP4PerfectAlexanderHumanPlay play, IEnumerable<(int Seed, int Run)> seeds, TeaP4AlphaRole? role,
        bool? resolved = null, Action<Configuration>? configure = null, PartyRole? endsOn = null)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in seeds)
        {
            PartyRole? held = null;
            var (run, human) = Human.Play(play, seed, o => Pin(o, k, play.Seat, role), first: Alpha, resolved: resolved, configure: configure,
                probe: p =>
                {
                    if (p.Crossed(TheTimelineEnds - 0.5f))
                        held = PerRole.All.Cast<PartyRole?>().FirstOrDefault(seat => p.Member(seat!.Value) == Stage.Fight(p).Alexander.Target);
                });
            var faults = Faults(run, human, TheTimelineEnds, Human.EveryAlphaCue).ToList();
            if (endsOn is { } holds && held != holds) faults.Add($"he held {held?.ToString() ?? "nobody"} as the part ended, not {holds}");
            if (role is { } its && human.AlphaRole != its) faults.Add($"its projection showed {human.AlphaRole}, not {its}");
            runs.Add($"seed {seed}, {play.Seat} {role}, {Describe(k)}, {play.Pace}", run, faults);
        }

        runs.AssertNoneLostBut();
    }

    private static (PartyRole Seat, uint? ActionId, string Because, float At) Died(PartyRole seat, uint actionId, string because, float at)
        => (seat, actionId, because, at);

    // Each run loses exactly the deaths `expected` names from the human's seat, the run's dealing and the run's index:
    // each of its reason, at its time (NaN: as a cross's death shows). By seat unless `seatOf` names one: a role a case
    // forces goes to each seat by turns. `stays`: the human stands on its alpha stance from the start, its uptime spot.
    private static void Loses(TeaP4AlphaRole? role, TeaP4HumanStance stance,
        Func<PartyRole, IReadOnlyList<PartyRole>, int, (PartyRole Seat, uint? ActionId, string Because, float At)[]> expected,
        TeaP4Order? first = null, TeaP4Order? second = null, Func<int, PartyRole>? seatOf = null, JobId? job = null, bool stays = false)
    {
        seatOf ??= BySeat;
        var problems = new List<string>();
        var runs = 0;
        foreach (var (seed, k) in Seeds)
        {
            var seat = seatOf(k);
            var its = stays ? stance with { AtAlpha = _ => Stage.UptimeLayout[seat] } : stance;
            IReadOnlyList<PartyRole>? dealing = null;
            var (run, human) = Human.Play(new TeaP4PerfectAlexanderHumanPlay(seat, TeaP4HumanPace.Walk, 0f) { Stance = its, Job = job }, seed,
                o => Pin(o, k, seat, role, first, second), probe: p => dealing ??= Stage.Scenario(p).State?.AlphaOrder, mayLose: true, first: Alpha);
            runs++;
            var context = $"seed {seed}, {seat}, {Describe(k)}";
            problems.AddRange(Lost(run, expected(seat, dealing!, k)).Select(problem => $"{context}: {problem}"));
            if (role is { } forced && human.AlphaRole != forced) problems.Add($"{context}: its projection showed {human.AlphaRole}, not {forced}");
        }

        TestContext.Out.WriteLine($"{runs} runs");
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    private static IEnumerable<string> Lost(ScenarioRun run, (PartyRole Seat, uint? ActionId, string Because, float At)[] deaths)
    {
        if (run.Failure is not null)
        {
            yield return run.ToString();
            yield break;
        }
        if (!run.Deaths.Select(death => death.Role).Order().SequenceEqual(deaths.Select(death => death.Seat).Order()))
        {
            yield return $"not {string.Join(", ", deaths.Select(death => death.Seat))} alone died: {run}";
            yield break;
        }
        foreach (var (seat, actionId, because, at) in deaths)
        {
            var death = run.Deaths.Single(d => d.Role == seat);
            var onTime = float.IsNaN(at)
                ? death.Time >= FirstCrossFires + ACrossShowsItsDeathAfter - AtItsTime && death.Time <= LastCrossFires + ACrossShowsItsDeathAfter + AtItsTime
                : MathF.Abs(death.Time - at) <= AtItsTime;
            if (TeaP4OrdainedTests.Reason(death.Cause) != because || !onTime || (actionId is { } id && death.ActionId != id))
                yield return $"{seat} died at {Secs(death.Time)} of {death.Cause} ({death.ActionId}), not at {Secs(at)} of {because} ({actionId}): {run}";
        }
    }

    // A human that lived must have set off on every step it meant to take, and in a run played to the end seen every cue.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human, float ends, IEnumerable<string> cues)
    {
        if (run.Deaths.Any(death => death.Role == human.Seat)) yield break;
        foreach (var step in human.StepsNeverTaken) yield return $"the human never took its step: {step}";
        if (run.Elapsed > ends)
            foreach (var cue in cues.Except(human.Seen)) yield return $"the human never saw {cue}";
    }

    private static IEnumerable<PartyRole> SeatsOf(IReadOnlyList<PartyRole> dealing, TeaP4AlphaRole role)
        => dealing.Where((_, slot) => TeaP4PerfectAlexanderState.AlphaRoleOfSlot(slot) == role);

    private static Vector2 AssaultsSpot(TeaP4AlphaSpot spot) => Stage.OnBearing(Stage.AlphaClumpRadius, spot.PartysPoint - Stage.AlphaClumpSide);

    private static Vector2 SharedSentencesSpot(TeaP4AlphaSpot spot) => Stage.OnBearing(Stage.AlphaClumpRadius, spot.PartysPoint + Stage.AlphaClumpSide);

    // A yalm along its circle round the middle, clockwise for a positive `yalms`.
    private static Vector2 AlongTheArc(Vector2 spot, float yalms)
    {
        var radius = spot.Length();
        var bearing = MathF.Atan2(spot.X, -spot.Y) * 180f / MathF.PI + yalms / radius * 180f / MathF.PI;
        return Stage.OnBearing(radius, bearing);
    }

    private static Vector2 Toward(Vector2 from, Vector2 to) => Vector2.Normalize(to - from);
}
