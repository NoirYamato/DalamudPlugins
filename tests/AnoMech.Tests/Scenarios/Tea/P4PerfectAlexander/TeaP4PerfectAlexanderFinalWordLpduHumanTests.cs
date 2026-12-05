using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using Human = AnoMech.Tests.TeaP4PerfectAlexanderHuman;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The Final Word part with the player's seat a human from the first frame (TeaP4PerfectAlexanderHuman has how it plays).
// Run k of a case takes the orders, the Optical Sights and the pace by turns: Motion first on runs 0 and 2, the spread
// first on runs 0 and 3, walking on runs 0 and 2 and sprinting on 1 and 3; the rest of each roll is the seed's.
//
// Nobody may die where the human plays the strat in any seat as any of the four Final Words, marked for the stack beside
// any partner, at 0 to 0.5 s late, nor where it stands where the rules leave room. The cases a rule of the fight kills are
// each their own test and say who dies of what, and when.
public class TeaP4PerfectAlexanderFinalWordLpduHumanTests
{
    // HumanSeeds asks for more, as SunnySeeds does for the soak.
    private const int UsualSeeds = 4;
    private static IEnumerable<(int Seed, int Run)> Seeds => Enumerable.Range(1, TestContext.Parameters.Get("HumanSeeds", UsualSeeds)).Select(i => (17 * i, i - 1));
    private static readonly float[] ReactionTimes = [0f, 0.25f, 0.5f];

    private const float FirstOrderResolves = 23.27f, SecondOrderResolves = 34.42f;
    private const float PushStarts = 27.85f, PushEnds = 31.85f, DarkStruck = 31.57f;
    private const float FirstReprobation = 46.7f, SecondReprobation = 52.87f;
    private const float TheTimelineEnds = 58.84f;
    private const float AtItsTime = 0.1f;

    private static TeaP4Order FirstOrderOf(int run) => run % 4 is 0 or 2 ? TeaP4Order.Motion : TeaP4Order.Stillness;
    private static TeaP4OpticalSightKind FirstOpticalSightOf(int run) => run % 4 is 0 or 3 ? TeaP4OpticalSightKind.Spread : TeaP4OpticalSightKind.Stack;
    private static TeaP4HumanPace PaceOf(int run) => run % 4 is 0 or 2 ? TeaP4HumanPace.Walk : TeaP4HumanPace.Sprint;

    // When the run's spread or stack goes off.
    private static float ReprobationOf(int run, TeaP4OpticalSightKind sight) => FirstOpticalSightOf(run) == sight ? FirstReprobation : SecondReprobation;

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    // -- Playing the strat --

    private static IEnumerable<TestCaseData> EverySeatAsEveryKind()
        => from seat in PerRole.All
           from kind in Enum.GetValues<TeaP4FinalWordKind>()
           from late in ReactionTimes
           select new TestCaseData(seat, kind, late).SetName($"{{m}}({seat}, {kind}, {Secs(late)}s late)");

    [TestCaseSource(nameof(EverySeatAsEveryKind))]
    public void AHumanPlayingTheStratAsAnyFinalWordLosesNobody(PartyRole seat, TeaP4FinalWordKind kind, float late)
        => NobodyDies(run => seat, late, TeaP4HumanStance.OnItsSpots, kind);

    private static IEnumerable<TestCaseData> EverySeatMarked()
        => from seat in PerRole.All
           from late in ReactionTimes
           select new TestCaseData(seat, late).SetName($"{{m}}({seat}, {Secs(late)}s late)");

    // Its partner by turns, so that over the runs it meets the trades of both groups.
    [TestCaseSource(nameof(EverySeatMarked))]
    public void AHumanMarkedForTheStackLosesNobody(PartyRole seat, float late)
        => NobodyDies(run => seat, late, TeaP4HumanStance.OnItsSpots, marked: run => (seat, PartnerOf(seat, run)));

    // -- Where the rules leave room --

    private static IEnumerable<TestCaseData> MarchStances()
    {
        (TeaP4FinalWordKind Kind, string Name, Vector2 Spot)[] stances =
        [
            (TeaP4FinalWordKind.Light, "5 y east of the knot", new(5f, 9.6f)),
            (TeaP4FinalWordKind.Light, "just past its 21 y", new(0f, 3.5f)),
            (TeaP4FinalWordKind.Dark, "2 y east of the knot", new(2f, 9.6f)),
            (TeaP4FinalWordKind.Dark, "2.5 y from its beacon", new(-1f, 10.6f)),
            (TeaP4FinalWordKind.Dark, "half a yalm north of its beacon", new(0f, 12.4f)),
            (TeaP4FinalWordKind.LightBeacon, "3 y east along the wall", new(3f, -17.6f)),
            (TeaP4FinalWordKind.LightBeacon, "a yalm and more in from the wall", new(0.1f, -16.6f)),
            (TeaP4FinalWordKind.LightBeacon, "on (0, -12)", new(0f, -12f)),
            (TeaP4FinalWordKind.DarkBeacon, "on C", new(0f, 13.1f)),
            (TeaP4FinalWordKind.DarkBeacon, "3 y south and west", new(-0.4f, 16.1f)),
            (TeaP4FinalWordKind.DarkBeacon, "3 y east", new(3f, 12.9f)),
            (TeaP4FinalWordKind.DarkBeacon, "3 y north", new(0f, 9.9f)),
        ];
        return stances.Select(stance => new TestCaseData(stance.Kind, stance.Spot).SetName($"{{m}}({stance.Kind}, {stance.Name})"));
    }

    // A seat by turns; the bot dark followers follow a human dark beacon off its spot.
    [TestCaseSource(nameof(MarchStances))]
    public void AHumanStandingWhereTheMarchLeavesRoomLosesNobody(TeaP4FinalWordKind kind, Vector2 spot)
        => NobodyDies(BySeat, 0f, new TeaP4HumanStance { AtTheFinalWord = spot }, kind);

    // Its spread half a yalm toward its nearest neighbour's spot.
    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanSpreadingHalfAYalmTowardItsNearestNeighbourLosesNobody(PartyRole seat)
        => NobodyDies(run => seat, 0f, new TeaP4HumanStance { Spreads = spot => spot + 0.5f * Toward(spot, Stage.SpreadSpots[NearestNeighbour(seat)]) });

    // On even runs MT and OT marked, on odd runs the seat itself, its partner by turns.
    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanStackingAYalmTowardTheOtherStackLosesNobody(PartyRole seat)
        => NobodyDies(run => seat, 0f, new TeaP4HumanStance { Stacks = stack => stack.Spot + Toward(stack.Spot, stack.OtherStack) },
            marked: run => run % 2 == 0 ? (MainTank, OffTank) : (seat, PartnerOf(seat, run)));

    // Five in one stack and three in the other.
    [TestCaseSource(nameof(UnmarkedBesideMainTankAndOffTank))]
    public void AnUnmarkedHumanOnTheOtherGroupsStackLosesNobody(PartyRole seat)
        => NobodyDies(run => seat, 0f, new TeaP4HumanStance { Stacks = stack => stack.OtherStack }, marked: _ => (MainTank, OffTank));

    // Three in its own group's stack and four in the other's.
    [TestCaseSource(nameof(UnmarkedBesideMainTankAndOffTank))]
    public void AnUnmarkedHumanInNoStackLosesNobody(PartyRole seat)
        => NobodyDies(run => seat, 0f, new TeaP4HumanStance { Stacks = _ => new Vector2(-12f, 0f) }, marked: _ => (MainTank, OffTank));

    private static IEnumerable<PartyRole> UnmarkedBesideMainTankAndOffTank() => PerRole.All.Where(seat => seat is not (MainTank or OffTank));

    private static readonly Dictionary<string, Func<TeaP4StackSpot, Vector2>> MarkedStances = new()
    {
        ["2 y west"] = stack => stack.Spot + new Vector2(-2f, 0f),
        ["a yalm toward the other stack"] = stack => stack.Spot + Toward(stack.Spot, stack.OtherStack),
    };

    private static IEnumerable<TestCaseData> EverySeatMarkedOffItsSpot()
        => from seat in PerRole.All
           from stance in MarkedStances.Keys
           select new TestCaseData(seat, stance).SetName($"{{m}}({seat}, {stance})");

    // Marked, its partner by turns.
    [TestCaseSource(nameof(EverySeatMarkedOffItsSpot))]
    public void AMarkedHumanOffItsSpotLosesNobody(PartyRole seat, string stance)
        => NobodyDies(run => seat, 0f, new TeaP4HumanStance { Stacks = MarkedStances[stance] }, marked: run => (seat, PartnerOf(seat, run)));

    // Marked with H1 it trades with M1, and takes the north stack 3 y toward the other.
    [Test]
    public void AMarkedR2ThreeYalmsTowardTheOtherStackLosesNobody()
        => NobodyDies(run => CasterDps, 0f, new TeaP4HumanStance { Stacks = stack => stack.Spot + 3f * Toward(stack.Spot, stack.OtherStack) },
            marked: _ => (RegenHealer, CasterDps));

    // It stands still and casts as Motion resolves, which counts as acting.
    [Test]
    public void ACasterHardCastingThroughMotionLosesNobody([Values(0f, 0.5f)] float late)
        => NobodyDies(run => CasterDps, late, new TeaP4HumanStance { UnderMotion = TeaP4OrderPlay.HardCasts });

    // Its key from the moment the bar ends on screen, 0.3 s before the order resolves.
    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanSteppingUnderMotionJustAsTheBarEndsLosesNobody(PartyRole seat)
        => NobodyDies(run => seat, 0f, new TeaP4HumanStance { UnderMotion = TeaP4OrderPlay.StepsAsTheBarEnds });

    // -- The orders --

    [Test]
    public void AFollowerStandingStillUnderTheFirstMotionDiesAlone([Values(TeaP4FinalWordKind.Light, TeaP4FinalWordKind.Dark)] TeaP4FinalWordKind kind)
        => Loses(BySeat, new TeaP4HumanStance { UnderMotion = TeaP4OrderPlay.StandsStill }, (who, _, _) =>
            [(who, P4ActionId.OrdainedMotionFailed, TeaP4Ordained.StoodStillUnderMotion, FirstOrderResolves)], kind, first: TeaP4Order.Motion);

    [Test]
    public void ALightBeaconStandingStillUnderTheFirstMotionTakesItsFollowersWithIt()
        => Loses(BySeat, new TeaP4HumanStance { UnderMotion = TeaP4OrderPlay.StandsStill }, (who, deal, _) =>
            [
                (who, P4ActionId.OrdainedMotionFailed, TeaP4Ordained.StoodStillUnderMotion, FirstOrderResolves),
                .. Followers(deal, TeaP4Colour.Light).Select(follower => (follower, P4ActionId.DivineRetributionLight, TeaP4March.ItsBeaconFell, FirstOrderResolves)),
            ], TeaP4FinalWordKind.LightBeacon, first: TeaP4Order.Motion);

    [Test]
    public void ADarkBeaconWalkingUnderTheFirstStillnessTakesItsFollowersWithIt()
        => Loses(BySeat, new TeaP4HumanStance { UnderStillness = TeaP4OrderPlay.Steps }, (who, deal, _) =>
            [
                (who, P4ActionId.OrdainedStillnessFailed, TeaP4Ordained.MovedUnderStillness, FirstOrderResolves),
                .. Followers(deal, TeaP4Colour.Dark).Select(follower => (follower, P4ActionId.DivineRetributionDark, TeaP4March.ItsBeaconFell, FirstOrderResolves)),
            ], TeaP4FinalWordKind.DarkBeacon, first: TeaP4Order.Stillness);

    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanWalkingUnderTheSecondStillnessDiesAlone(PartyRole seat)
        => Loses(_ => seat, new TeaP4HumanStance { UnderStillness = TeaP4OrderPlay.Steps }, (who, _, _) =>
            [(who, P4ActionId.OrdainedStillnessFailed, TeaP4Ordained.MovedUnderStillness, SecondOrderResolves)], first: TeaP4Order.Motion);

    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanStandingStillUnderTheSecondMotionDiesAlone(PartyRole seat)
        => Loses(_ => seat, new TeaP4HumanStance { UnderMotion = TeaP4OrderPlay.StandsStill }, (who, _, _) =>
            [(who, P4ActionId.OrdainedMotionFailed, TeaP4Ordained.StoodStillUnderMotion, SecondOrderResolves)], first: TeaP4Order.Stillness);

    [Test]
    public void ACasterHardCastingThroughStillnessDiesAlone()
        => Loses(_ => CasterDps, new TeaP4HumanStance { UnderStillness = TeaP4OrderPlay.HardCasts }, (who, _, _) =>
            [(who, P4ActionId.OrdainedStillnessFailed, TeaP4Ordained.MovedUnderStillness, SecondOrderResolves)], first: TeaP4Order.Motion);

    [Test]
    public void AHumanAutoAttackingThroughStillnessDiesAlone([Values(MainTank, MeleeDpsA)] PartyRole seat)
        => Loses(_ => seat, new TeaP4HumanStance { AutoAttacks = true }, (who, _, _) =>
            [(who, P4ActionId.OrdainedStillnessFailed, TeaP4Ordained.MovedUnderStillness, SecondOrderResolves)], first: TeaP4Order.Motion);

    // -- The march --

    // 19.9 y from its beacon: the march carries it 20 y, and it dies as it comes within a yalm, 3.8 s into the push.
    [Test]
    public void ALightFollowerTooNearItsBeaconTouchesIt()
        => Loses(BySeat, new TeaP4HumanStance { AtTheFinalWord = new Vector2(0f, 2f) }, (who, _, _) =>
            [(who, P4ActionId.DivineRetributionLight, TeaP4March.TouchedItsLightBeacon, PushStarts + TeaP4FinalWordTests.TouchesAfter(19.9f))], TeaP4FinalWordKind.Light);

    private static IEnumerable<TestCaseData> TooFarFromItsDarkBeacon()
    {
        yield return new TestCaseData(new Vector2(0f, 7.4f)).SetName("{m}(5.5 y north of its beacon)");
        yield return new TestCaseData(new Vector2(4f, 9.6f)).SetName("{m}(4 y east of the knot)");
    }

    [TestCaseSource(nameof(TooFarFromItsDarkBeacon))]
    public void ADarkFollowerTooFarFromItsBeaconDiesAlone(Vector2 spot)
        => Loses(BySeat, new TeaP4HumanStance { AtTheFinalWord = spot }, (who, _, _) =>
            [(who, P4ActionId.DivineRetributionDark, TeaP4March.TooFarFromItsDarkBeacon, DarkStruck)], TeaP4FinalWordKind.Dark);

    // Behind its beacon the march carries it 20 y south, past the rim, on the eased slide.
    [Test]
    public void ADarkFollowerSouthOfItsBeaconIsCarriedPastTheRim()
        => Loses(BySeat, new TeaP4HumanStance { AtTheFinalWord = new Vector2(0f, 14.4f) }, (who, _, _) =>
            [(who, null, TeaZone.WentPastTheRim, float.NaN)], TeaP4FinalWordKind.Dark);

    [Test]
    public void ALightBeaconInTheMiddleHasItsFollowersTouchIt()
        => Loses(BySeat, new TeaP4HumanStance { AtTheFinalWord = Vector2.Zero }, (_, deal, _) =>
            Followers(deal, TeaP4Colour.Light).Select(follower => (follower, (uint?)P4ActionId.DivineRetributionLight, TeaP4March.TouchedItsLightBeacon, PushStarts + TeaP4FinalWordTests.TouchesAfter(9.6f))).ToArray(),
            TeaP4FinalWordKind.LightBeacon);

    [Test]
    public void ADarkBeaconAtTheSouthRimLeavesItsFollowersTooFar()
        => Loses(BySeat, new TeaP4HumanStance { AtTheFinalWord = new Vector2(0f, 17.9f) }, (_, deal, _) =>
            Followers(deal, TeaP4Colour.Dark).Select(follower => (follower, (uint?)P4ActionId.DivineRetributionDark, TeaP4March.TooFarFromItsDarkBeacon, DarkStruck)).ToArray(),
            TeaP4FinalWordKind.DarkBeacon);

    // -- Optical Sight --

    [Test]
    public void AHealerSpreadingAYalmAndAHalfTowardR1TakesItWithIt()
        => Loses(_ => RegenHealer, new TeaP4HumanStance { Spreads = spot => spot + 1.5f * Toward(spot, Stage.SpreadSpots[PhysRangedDps]) }, (_, _, run) =>
            [
                (RegenHealer, P4ActionId.IndividualReprobation, TeaP4OpticalSight.InAnotherSpread, ReprobationOf(run, TeaP4OpticalSightKind.Spread)),
                (PhysRangedDps, P4ActionId.IndividualReprobation, TeaP4OpticalSight.InAnotherSpread, ReprobationOf(run, TeaP4OpticalSightKind.Spread)),
            ]);

    [Test]
    public void AMeleeSpreadingOnTheOtherMeleesSpotTakesItWithIt()
        => Loses(_ => MeleeDpsA, new TeaP4HumanStance { Spreads = _ => Stage.SpreadSpots[MeleeDpsB] }, (_, _, run) =>
            [
                (MeleeDpsA, P4ActionId.IndividualReprobation, TeaP4OpticalSight.InAnotherSpread, ReprobationOf(run, TeaP4OpticalSightKind.Spread)),
                (MeleeDpsB, P4ActionId.IndividualReprobation, TeaP4OpticalSight.InAnotherSpread, ReprobationOf(run, TeaP4OpticalSightKind.Spread)),
            ]);

    [Test]
    public void AnR2SpreadingInTheMiddleTakesH2WithIt()
        => Loses(_ => CasterDps, new TeaP4HumanStance { Spreads = _ => Vector2.Zero }, (_, _, run) =>
            [
                (CasterDps, P4ActionId.IndividualReprobation, TeaP4OpticalSight.InAnotherSpread, ReprobationOf(run, TeaP4OpticalSightKind.Spread)),
                (ShieldHealer, P4ActionId.IndividualReprobation, TeaP4OpticalSight.InAnotherSpread, ReprobationOf(run, TeaP4OpticalSightKind.Spread)),
            ]);

    // Marked with OT, it takes the main tank's stack onto the other.
    [Test]
    public void AMarkedMainTankOnTheOffTanksSpotPutsFiveInBothStacks()
        => Loses(_ => MainTank, new TeaP4HumanStance { Stacks = _ => Stage.StackSpots[OffTank] }, (_, _, run) =>
            InBoth(run, MainTank, OffTank, RegenHealer, MeleeDpsB, PhysRangedDps), marked: _ => (MainTank, OffTank));

    [Test]
    public void AMarkedMainTankAloneTakesItsStackAloneAndEveryoneDies()
        => Loses(_ => MainTank, new TeaP4HumanStance { Stacks = _ => new Vector2(-12f, 0f) }, (_, _, run) =>
            PerRole.All.Select(seat => (seat, (uint?)P4ActionId.Faithlessness, TeaP4OpticalSight.AStackTakenAlone, ReprobationOf(run, TeaP4OpticalSightKind.Stack))).ToArray(),
            marked: _ => (MainTank, OffTank));

    private static IEnumerable<TestCaseData> MarkedSeatsThatDoNotTrade()
    {
        yield return new TestCaseData(MeleeDpsA, ShieldHealer).SetName("{m}(M1 marked with H2)");
        yield return new TestCaseData(ShieldHealer, MainTank).SetName("{m}(H2 marked with MT)");
    }

    // The plan sends it to the other group; staying north puts the two marked in one stack.
    [TestCaseSource(nameof(MarkedSeatsThatDoNotTrade))]
    public void AMarkedHumanThatDoesNotTakeItsTradePutsFiveInBothStacks(PartyRole seat, PartyRole partner)
        => Loses(_ => seat, new TeaP4HumanStance { TakesItsTrade = false }, (_, _, run) =>
            InBoth(run, MainTank, ShieldHealer, MeleeDpsA, PhysRangedDps, CasterDps), marked: _ => (seat, partner));

    // -- Running the cases --

    private static PartyRole BySeat(int run) => PerRole.All[run % PerRole.All.Length];

    private static PartyRole PartnerOf(PartyRole seat, int run)
    {
        var others = PerRole.All.Where(other => other != seat).ToList();
        return others[(run + (int)seat) % others.Count];
    }

    private static PartyRole NearestNeighbour(PartyRole seat)
        => PerRole.All.Where(other => other != seat).MinBy(other => Vector2.Distance(Stage.SpreadSpots[seat], Stage.SpreadSpots[other]));

    private static IEnumerable<PartyRole> Followers(IReadOnlyList<TeaP4MarchRole> deal, TeaP4Colour colour)
        => deal.Where(role => !role.Beacon && role.Colour == colour).Select(role => role.Seat);

    private static (PartyRole, uint?, string, float)[] InBoth(int run, params PartyRole[] seats)
        => seats.Select(seat => (seat, (uint?)P4ActionId.CollectiveReprobation, TeaP4OpticalSight.InBothStacks, ReprobationOf(run, TeaP4OpticalSightKind.Stack))).ToArray();

    private static Vector2 Toward(Vector2 from, Vector2 to) => Vector2.Normalize(to - from);

    private static void Pin(TeaP4PerfectAlexanderStateOverrides o, PartyRole seat, int run, TeaP4FinalWordKind? kind, Func<int, (PartyRole, PartyRole)>? marked, TeaP4Order? first)
    {
        o.FirstOrder = first ?? FirstOrderOf(run);
        o.FirstOpticalSight = FirstOpticalSightOf(run);
        if (kind is { } its) o.FinalWord[seat] = its;
        if (marked?.Invoke(run) is { } pair) o.StackMarked = pair;
    }

    private static void NobodyDies(Func<int, PartyRole> seatOf, float late, TeaP4HumanStance stance, TeaP4FinalWordKind? kind = null,
        Func<int, (PartyRole, PartyRole)>? marked = null)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in Seeds)
        {
            var (run, human) = Human.Play(new TeaP4PerfectAlexanderHumanPlay(seatOf(k), PaceOf(k), late) { Stance = stance }, seed,
                o => Pin(o, seatOf(k), k, kind, marked, null));
            runs.Add($"seed {seed}, {seatOf(k)}, {FirstOrderOf(k)} and the {FirstOpticalSightOf(k)} first, {PaceOf(k)}", run, Faults(run, human, kind));
        }

        runs.AssertNoneLostBut();
    }

    // Each run loses exactly the deaths `expected` names from the human's seat, the run's dealing and the run's index:
    // each of its reason, at its time (NaN: between the push's start and its end).
    private static void Loses(Func<int, PartyRole> seatOf, TeaP4HumanStance stance,
        Func<PartyRole, IReadOnlyList<TeaP4MarchRole>, int, (PartyRole Seat, uint? ActionId, string Because, float At)[]> expected,
        TeaP4FinalWordKind? kind = null, Func<int, (PartyRole, PartyRole)>? marked = null, TeaP4Order? first = null)
    {
        var problems = new List<string>();
        var runs = 0;
        foreach (var (seed, k) in Seeds)
        {
            IReadOnlyList<TeaP4MarchRole>? deal = null;
            var (run, human) = Human.Play(new TeaP4PerfectAlexanderHumanPlay(seatOf(k), PaceOf(k), 0f) { Stance = stance }, seed,
                o => Pin(o, seatOf(k), k, kind, marked, first), probe: p => deal ??= Stage.Scenario(p).State?.FinalWord, mayLose: true);
            runs++;
            var context = $"seed {seed}, {seatOf(k)}, {first ?? FirstOrderOf(k)} and the {FirstOpticalSightOf(k)} first";
            problems.AddRange(Lost(run, expected(seatOf(k), deal!, k)).Select(problem => $"{context}: {problem}"));
            if (kind is { } its && human.Kind != its) problems.Add($"{context}: the human was dealt {human.Kind}, not {its}");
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
            var onTime = float.IsNaN(at) ? death.Time >= PushStarts && death.Time <= PushEnds : MathF.Abs(death.Time - at) <= AtItsTime;
            if (TeaP4OrdainedTests.Reason(death.Cause) != because || !onTime || (actionId is { } id && death.ActionId != id))
                yield return $"{seat} died at {Secs(death.Time)} of {death.Cause} ({death.ActionId}), not at {Secs(at)} of {because} ({actionId}): {run}";
        }
    }

    // A human that lived must have set off on every step it meant to take, and in a run played to the end seen every cue.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human, TeaP4FinalWordKind? kind)
    {
        if (run.Deaths.Any(death => death.Role == human.Seat)) yield break;
        foreach (var step in human.StepsNeverTaken) yield return $"the human never took its step: {step}";
        if (run.Elapsed > TheTimelineEnds)
            foreach (var cue in Human.EveryCue.Except(human.Seen)) yield return $"the human never saw {cue}";
        if (kind is { } its && human.Kind != its) yield return $"the human was dealt {human.Kind}, not {its}";
    }
}
