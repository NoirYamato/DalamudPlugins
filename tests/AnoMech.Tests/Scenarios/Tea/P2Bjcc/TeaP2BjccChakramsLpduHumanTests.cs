using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Human = AnoMech.Tests.TeaP2BjccHuman;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Chakrams part with the player's seat a human from the first frame (TeaP2BjccHuman has how it plays): from the
// middle as Limit Cut leaves it, through J Kick, the clock, the chakrams and the blasts, the pass, the split, Spin
// Crusher and the first water and lightning, to the part's end.
//
// At either pace and up to half a second late, on its spots or a yalm off them toward a rule's edge, nobody may die,
// every pair must carry one colour as the first Nisi run out and the lightning must not stay on its carrier; nor where a
// seat plays the part another way the rules allow, and nor where it walks straight through the bots, which the
// planner's watch must step aside for. A mistake whose cost the fight plays later costs nobody in this part: each is its
// own test, which reads what it left at the part's end. A mistake that kills is its own test too, saying who dies of what,
// scripted a yalm or more inside the rule it shows.
public class TeaP2BjccChakramsLpduHumanTests
{
    // Each run plays the chakrams on the next axis by turns; the Nisi's group, the debuffs, the aims and whom the water
    // moves to are the seed's, each case's seeds its own. HumanSeeds asks for more, as SunnySeeds does for the soak.
    private const int UsualSeeds = 4;
    private static int SeedCount => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static readonly float[] ReactionTimes = [0f, 0.25f, 0.5f];
    private static readonly TeaP2HumanPace[] Paces = Enum.GetValues<TeaP2HumanPace>();
    private static readonly TeaP2ChakramAxis[] Axes = Enum.GetValues<TeaP2ChakramAxis>();
    private static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
    private static readonly PartyRole[] DamageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static readonly Stage ThePart = new() { First = Chakrams, Last = Chakrams };

    private const float LaneHalfWidth = 3f, BlastRadius = 10f, ConeReach = 10f, ConeHalfAngle = 45f, StackRadius = 8f, TornadoReach = 7.6f;
    private const float LanesDecidedAt = 31.9f, LanesKillAt = 33.05f, BlastsDecidedAt = 36.2f, BlastsKillAt = 37.17f, ConeDecidedAt = 48.3f, ConeKillsAt = 49.3f;
    private const float PhotonsBarEndsOnScreenAt = 38.1f, PhotonsHitsAt = 38.76f, StacksGoOffAt = 53.2f, FirstNisiRunOutAt = 54f, ThePartEndsAt = 55.5f;

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    // The runs of one case: each a seed and the axis its turn gives.
    private static IEnumerable<(int Seed, TeaP2ChakramAxis Axis)> Runs(IReadOnlyList<TeaP2ChakramAxis>? axes = null)
    {
        axes ??= Axes;
        var salt = Salt(TestContext.CurrentContext.Test.FullName);
        return Enumerable.Range(0, SeedCount).Select(i => (17 * (i + 1) + salt, axes[i % axes.Count]));
    }

    // A case's own offset to its seeds, the same on every machine.
    private static int Salt(string name)
    {
        var hash = 2166136261u;
        foreach (var c in name) hash = (hash ^ c) * 16777619u;
        return (int)(hash % 1000003u) * 1000;
    }

    // One run of the part on `axis`, its other rolls the seed's but for what `pin` sets.
    private static (ScenarioRun Run, Human Human) Play(TeaP2BjccHumanPlay play, int seed, TeaP2ChakramAxis axis, Action<TeaP2BjccStateOverrides>? pin = null,
        bool mayLose = false, Action<ScenarioProbe>? probe = null, bool? resolved = null)
        => Human.Play(play, seed, mayLose, probe, resolved: resolved, stage: ThePart, pin: o =>
        {
            o.Chakrams = axis;
            o.ChakramAims = null;
            o.FirstNisi = null;
            o.FirstWater = null;
            o.FirstLightning = null;
            o.FirstWaterMovesTo = null;
            pin?.Invoke(o);
        });

    // -- Playing the strat --

    private static IEnumerable<TestCaseData> EverySeatEitherPaceAnyReaction()
        => from seat in PerRole.All
           from pace in Paces
           from late in ReactionTimes
           from stance in Enum.GetValues<TeaP2HumanStance>()
           where stance == TeaP2HumanStance.OnItsSpot || (pace == TeaP2HumanPace.Walking && late != 0.25f)
           select new TestCaseData(seat, pace, late, stance).SetName($"{{m}}({seat}, {pace}, {Secs(late)}s late, {stance})");

    // A yalm toward a rule's edge leaves: the clock neighbours 1.98 y apart less the bots' jitter, against the touch's
    // 1.0; at the edge its own blast past its clock spot and its lane well clear; the water's members 5.3 y from its
    // carrier, against 8; the lightning's carrier 6 y from the main tank, against 8; a melee 9 y or more from the
    // lightning, against 8; the off tank 22 degrees outside Spin Crusher's edge.
    [TestCaseSource(nameof(EverySeatEitherPaceAnyReaction))]
    public void AHumanPlayingTheStratIsNeverCaught(PartyRole seat, TeaP2HumanPace pace, float late, TeaP2HumanStance stance)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, pace, late) { Stance = stance });

    private static IEnumerable<TestCaseData> EverySeatComingBackAsOpticalSightsBarEnds()
        => from seat in PerRole.All
           from late in new[] { 0.25f, 0.5f }
           from inside in new[] { 0f, 1f }
           select new TestCaseData(seat, late, inside).SetName($"{{m}}({seat}, {Secs(late)}s late, {(inside > 0f ? "a yalm inside its spot" : "on its spot")})");

    // The guides' cue to come back in, a quarter or a half second after Optical Sight's bar ends on screen, walking: the
    // lanes, decided 0.9 s after it ends, are 1.1 y clear of it from its spot at the edge and 0.4 y from a yalm inside.
    [TestCaseSource(nameof(EverySeatComingBackAsOpticalSightsBarEnds))]
    public void AHumanThatComesBackInAsOpticalSightsBarEndsIsNeverCaught(PartyRole seat, float late, float inside)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, late)
        {
            ComesBack = TeaP2HumanComesBack.AsOpticalSightsBarEnds,
            StandsInsideItsSpotAtTheEdgeBy = inside,
        });

    private static IEnumerable<TestCaseData> EverySeatAnyReaction()
        => from seat in PerRole.All
           from late in ReactionTimes
           select new TestCaseData(seat, late).SetName($"{{m}}({seat}, {Secs(late)}s late)");

    // It leaves for the edge as the chakrams appear, 2 s before their bars: its lane, if one is laid through it, was laid
    // through its clock spot, and its spot at the edge is clear of every such lane.
    [TestCaseSource(nameof(EverySeatAnyReaction))]
    public void AHumanThatLeavesForTheEdgeAsTheChakramsAppearIsNeverCaught(PartyRole seat, float late)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, late) { LeavesForTheEdgeAsTheChakramsAppear = true });

    private static IEnumerable<TestCaseData> EveryCarrierEitherPaceAndStance()
        => from seat in DamageDealers.Concat([RegenHealer, ShieldHealer])
           from pace in Paces
           from stance in Enum.GetValues<TeaP2HumanStance>()
           where stance == TeaP2HumanStance.OnItsSpot || pace == TeaP2HumanPace.Walking
           from late in new[] { 0f, 0.5f }
           select new TestCaseData(seat, pace, late, stance).SetName($"{{m}}({seat}, {pace}, {Secs(late)}s late, {stance})");

    // The first lightning on the damage dealer in the seat, or the first water on the healer, on every axis: what the
    // strat expects of a carrier, and the planner's guesses of its walks, whichever seat the roll gives it.
    [TestCaseSource(nameof(EveryCarrierEitherPaceAndStance))]
    public void AHumanCarryingTheFirstWaterOrLightningIsNeverCaught(PartyRole seat, TeaP2HumanPace pace, float late, TeaP2HumanStance stance)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, pace, late) { Stance = stance }, pin: o =>
        {
            if (seat is RegenHealer or ShieldHealer) o.FirstWater = seat;
            else o.FirstLightning = seat;
        });

    // M1, M2 and R2 pass at 47.0 and R1 at 43.0, their partners waiting for them: a healer or the main tank until 48.0,
    // the off tank until 43.5.
    [Test]
    public void ADamageDealerThatPassesLateIsNeverCaught([ValueSource(nameof(DamageDealers))] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { PassesAt = seat == PhysRangedDps ? 43f : 47f });

    // It leaves for its spot for the split as the pass begins, its partner's bot following it to pass where it stops.
    [Test]
    public void ASupportThatLeavesForItsSplitSpotBeforeItsPassHasItsPartnersBotPassWhereItStops([ValueSource(nameof(Supports))] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { LeavesForItsSplitSpotBeforeItsPass = true });

    // It stands 2 y in from its clock spot, toward the middle, from the chakrams' going off: its partner's bot comes to it
    // there.
    [Test]
    public void ASupportThatStandsTwoYalmsInFromItsClockSpotForThePassHasItsPartnersBotCome([ValueSource(nameof(Supports))] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0.25f) { StandsOffItsClockSpotForThePassBy = -2f });

    // A tank that never crosses the middle leaves its boss where he landed: 7.2 y from the main tank's clock spot and
    // 5.6 y from the off tank's, inside his set-off, so he stays off the centre.
    [Test]
    public void AHumanTankThatStaysBesideItsBossAtTheStartLeavesHimOffTheCentre([Values(MainTank, OffTank)] PartyRole seat)
    {
        var offTheCentre = new List<float>();
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { StaysBesideItsBoss = true }, probe: p =>
        {
            if (p.Crossed(10.2f)) offTheCentre.Add(Flat(Stage.Fight(p)[seat == MainTank ? TeaP2Boss.BruteJustice : TeaP2Boss.CruiseChaser].Position()).Length());
        });
        Assert.That(offTheCentre, Is.All.GreaterThan(3f), "its boss from the centre at 10.2");
    }

    private static IEnumerable<TestCaseData> MainTanksBesideItsSpot()
    {
        (string Name, Vector2 Spot)[] spots =
        [
            ("3 y west along the wall", AlongTheRim(Stage.NorthWall, -3f)), ("3 y east along the wall", AlongTheRim(Stage.NorthWall, 3f)),
            ("on A", new Vector2(0f, -13.3f)),
        ];
        return spots.Select(spot => new TestCaseData(spot.Spot).SetName($"{{m}}({spot.Name})"));
    }

    // The lightning's bot finds its side beside it, 5 y from it, and only the two of them are within 8 y of it.
    [TestCaseSource(nameof(MainTanksBesideItsSpot))]
    public void AHumanMainTankBesideItsSpotAtTheNorthWallHasTheLightningsBotFindItsSide(Vector2 spot)
    {
        var beside = new List<float>();
        NobodyDies(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { MainTankStandsAt = spot }, probe: p =>
        {
            if (p.Crossed(StacksGoOffAt - 0.05f) && Stage.Fight(p).Compressed.Carrier(TeaP2Element.Lightning) is { } carrier)
                beside.Add(Vector2.Distance(Flat(carrier.Position), Flat(p.Member(MainTank)!.Position)));
        });
        Assert.That(beside, Is.All.InRange(4.5f, 5.5f), "the lightning's carrier from the main tank as it goes off");
    }

    // A second and a half after the bar shows, a 6.2 y walk out of the cone before it is decided.
    [Test]
    public void AHumanOffTankThatStepsOutASecondAndAHalfLateIsNeverCaught()
    {
        var slides = NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { StepsOut = TeaP2HumanStepsOut.ASecondAndAHalfLate });
        Assert.That(slides, Is.All.Zero, "times it was thrown");
    }

    // It stays in the cone: a tank seat lives, thrown 3.5 y straight away from him, or held where it stands by its Arm's
    // Length pressed as the bar shows.
    [Test]
    public void AHumanOffTankThatNeverStepsOutLivesThrownOrHeldByItsArmsLength([Values] bool pressesArmsLength)
    {
        var thrown = new List<float>();
        Vector2 before = default;
        var slides = NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f)
        {
            StepsOut = TeaP2HumanStepsOut.Never,
            PressesArmsLengthForSpinCrusher = pressesArmsLength,
        }, probe: p =>
        {
            if (p.Crossed(ConeDecidedAt)) before = Flat(p.Member(OffTank)!.Position);
            if (p.Crossed(ConeDecidedAt + 1.5f)) thrown.Add(Vector2.Distance(before, Flat(p.Member(OffTank)!.Position)));
        });
        Assert.Multiple(() =>
        {
            Assert.That(slides, Is.All.EqualTo(pressesArmsLength ? 0 : 1), "times it was thrown");
            Assert.That(thrown, pressesArmsLength ? Is.All.LessThan(0.05f) : Is.All.EqualTo(3.5f).Within(0.1f), "how far it was moved");
        });
    }

    // Off the north-south axis his west side is as clear as his east.
    [Test]
    public void AHumanOffTankThatStepsToHisWestSideOffTheNorthSouthAxisIsNeverCaught()
        => NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { StepsOut = TeaP2HumanStepsOut.ToHisWestSide },
            axes: [TeaP2ChakramAxis.NortheastSouthwest, TeaP2ChakramAxis.EastWest, TeaP2ChakramAxis.SoutheastNorthwest]);

    // A human on another job in the off tank's seat stays in the cone: a tank seat lives on any job.
    [Test]
    public void AHumanOnAnotherJobInTheOffTanksSeatHitBySpinCrusherLives()
        => NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { Job = JobId.Machinist, StepsOut = TeaP2HumanStepsOut.Never });

    // It walks onto its partner, the main tank, from 48.2, as the main tank walks off to the north wall: each look aims it
    // again at it until they touch, the colour passes, and it goes for its own spot.
    [Test]
    public void AHumanWalkingOntoAPartnerThatWalksOffIsAimedAgainAtItUntilTheyTouch()
    {
        var nearest = new List<float>();
        var nearestThisRun = float.MaxValue;
        NobodyDies(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f) { PassesAt = 48.2f }, pin: o => o.CompressedDebuff[MeleeDpsA] = false, probe: p =>
        {
            if (p.Time > 48.2f && p.Time < 52f) nearestThisRun = MathF.Min(nearestThisRun, Vector2.Distance(Flat(p.Member(MeleeDpsA)!.Position), Flat(p.Member(MainTank)!.Position)));
            if (!p.Crossed(52f)) return;
            nearest.Add(nearestThisRun);
            nearestThisRun = float.MaxValue;
        });
        Assert.That(nearest, Is.All.InRange(0.9f, TeaP2Constants.P2Geometry.NisiContact + 0.01f), "the nearest it came to the main tank");
    }

    // On the north-south axis M2 goes out by the middle, (1, 1), and comes back round the north, by (-3.5, -7.5).
    [Test]
    public void TheNorthSouthM2GoesOutByTheMiddleAndComesBackRoundTheNorth([ValueSource(nameof(Paces))] TeaP2HumanPace pace)
    {
        var (byTheMiddle, roundTheNorth) = (new List<float>(), new List<float>());
        var (middle, north) = (float.MaxValue, float.MaxValue);
        NobodyDies(new TeaP2BjccHumanPlay(MeleeDpsB, pace, 0f), axes: [TeaP2ChakramAxis.NorthSouth], probe: p =>
        {
            var at = Flat(p.Member(MeleeDpsB)!.Position);
            if (p.Time is > 26f and < 31f) middle = MathF.Min(middle, Vector2.Distance(at, new Vector2(1f, 1f)));
            if (p.Time is > 32f and < 39f) north = MathF.Min(north, Vector2.Distance(at, new Vector2(-3.5f, -7.5f)));
            if (!p.Crossed(39f)) return;
            byTheMiddle.Add(middle);
            roundTheNorth.Add(north);
            (middle, north) = (float.MaxValue, float.MaxValue);
        });
        Assert.Multiple(() =>
        {
            Assert.That(byTheMiddle, Is.All.LessThan(0.05f), "from (1, 1) on the way out");
            Assert.That(roundTheNorth, Is.All.LessThan(0.05f), "from (-3.5, -7.5) on the way back");
        });
    }

    // -- What the planner's watch must meet --

    // The north-south M2 walks straight out through the main tank's and M1's clock spots as they walk out too, or
    // straight back across them as the chakrams go off, as they come back: the bots step aside.
    [Test]
    public void ANorthSouthM2ThatWalksStraightAcrossTheMainTankAndM1HasThemStepAside(
        [Values(TeaP2HumanM2Crosses.StraightOut, TeaP2HumanM2Crosses.StraightBackIn)] TeaP2HumanM2Crosses crosses, [ValueSource(nameof(Paces))] TeaP2HumanPace pace)
        => NobodyDies(new TeaP2BjccHumanPlay(MeleeDpsB, pace, 0f) { M2Crosses = crosses }, axes: [TeaP2ChakramAxis.NorthSouth]);

    // With the chakrams north and south, M2 leaves straight for its spot at the edge as the chakrams appear, before any
    // order has been given, through the main tank's and M1's clock spots, where their bots stand until the bars: the
    // planner guesses it keeping its heading, and they step aside.
    [Test]
    public void ANorthSouthM2ThatLeavesStraightOutAsTheChakramsAppearHasTheMainTankAndM1StepAside([Values] bool nisiOnTheSupports)
        => NobodyDies(new TeaP2BjccHumanPlay(MeleeDpsB, TeaP2HumanPace.Walking, 0f)
            {
                M2Crosses = TeaP2HumanM2Crosses.StraightOut,
                LeavesForTheEdgeAsTheChakramsAppear = true,
            }, pin: o => o.NisiStartOn = nisiOnTheSupports ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers,
            axes: [TeaP2ChakramAxis.NorthSouth]);

    // With the chakrams north and south, H2 leaves its clock spot for the edge a second or a second and a half after their
    // bars show, as a player finishing a cast does: M2's bot, which would go out by the middle over H2's clock spot, goes
    // straight past the main tank's and M1's, whose bots leave with it, and keeps 2 y and more from the human.
    [Test]
    public void ANorthSouthH2ThatLeavesForTheEdgeLateHasM2sBotGoStraightClearOfIt([Values(1f, 1.5f)] float late)
    {
        var nearest = new List<float>();
        var thisRun = float.MaxValue;
        NobodyDies(new TeaP2BjccHumanPlay(ShieldHealer, TeaP2HumanPace.Walking, 0f) { LeavesForTheEdgeAfterTheBarsBy = late }, axes: [TeaP2ChakramAxis.NorthSouth],
            probe: p =>
            {
                if (p.Time is > 26f and < 31.6f && p.Member(MeleeDpsB) is { } m2 && p.Member(ShieldHealer) is { } human)
                    thisRun = MathF.Min(thisRun, Vector2.Distance(Flat(m2.Position), Flat(human.Position)));
                if (!p.Crossed(31.6f)) return;
                nearest.Add(thisRun);
                thisRun = float.MaxValue;
            });
        Assert.That(nearest, Is.Not.Empty.And.All.GreaterThanOrEqualTo(2f), "M2's bot from the human on its way out");
    }

    // With the chakrams north and south, the main tank or M1 comes back two seconds or more after the chakrams' hit, about
    // the last that clears its own blast: M2's bot, which has to leave the edge by 34.4 for its own and whose way round the
    // north would cross the human's, waits east of the clock on (7, 1) until the human is back, and keeps 2 y and more from
    // it.
    [Test]
    public void ANorthSouthMainTankOrM1ThatComesBackLateHasM2sBotWaitEastOfTheClockClearOfIt([Values(MainTank, MeleeDpsA)] PartyRole seat,
        [Values(2f, 2.2f)] float late)
    {
        var (nearest, byTheEast) = (new List<float>(), new List<float>());
        var (thisRun, eastThisRun) = (float.MaxValue, float.MaxValue);
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { ComesBackAfterTheChakramsHitBy = late }, axes: [TeaP2ChakramAxis.NorthSouth],
            probe: p =>
            {
                if (p.Time is > 31.6f and < 39f && p.Member(MeleeDpsB) is { } m2 && p.Member(seat) is { } human)
                {
                    thisRun = MathF.Min(thisRun, Vector2.Distance(Flat(m2.Position), Flat(human.Position)));
                    eastThisRun = MathF.Min(eastThisRun, Vector2.Distance(Flat(m2.Position), new Vector2(7f, 1f)));
                }
                if (!p.Crossed(39f)) return;
                nearest.Add(thisRun);
                byTheEast.Add(eastThisRun);
                (thisRun, eastThisRun) = (float.MaxValue, float.MaxValue);
            });
        Assert.Multiple(() =>
        {
            Assert.That(nearest, Is.Not.Empty.And.All.GreaterThanOrEqualTo(2f), "M2's bot from the human on its way back");
            Assert.That(byTheEast, Is.All.LessThan(0.5f), "M2's bot by (7, 1)");
        });
    }

    // A damage dealer walks onto its partner as Photon's bar ends on screen or as its hits land, ahead of the strat's look
    // at 39.0: the planner has known the pair from the Nisi's landing, and the partner's bot holds its spot for it. A copy
    // from the bar's end on is the pass's.
    [Test]
    public void ADamageDealerThatPassesAheadOfTheStratsLookHasItsPartnersBotHoldItsSpot([ValueSource(nameof(DamageDealers))] PartyRole seat,
        [Values(PhotonsBarEndsOnScreenAt, PhotonsHitsAt)] float at)
    {
        var partner = TeaP2BjccPlan.PassPartner(seat);
        var asides = new List<string>();
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { PassesAt = at }, passesFrom: PhotonsBarEndsOnScreenAt, probe: p =>
        {
            if (!p.Crossed(40f)) return;
            asides.AddRange(Traffic(p).Moves.Where(move => move.Seat == partner && move.Kind == TrafficMoveKind.StepAside && move.At is > 37.5f and < 40f)
                .Select(move => $"{partner}'s bot stepped aside at {F(move.At)}"));
        });
        Assert.That(asides, Is.Empty);
    }

    // A human main tank goes to the north wall once it and M1 carry one colour, after the ranged lightning carrier's pair
    // has gone to its spots: the carrier's bot goes up its own side outside the melee, by Brute Justice's rest + 9 y out
    // on that side and 3.7 y south, never by the other side's.
    [Test]
    public void AHumanMainTankHasTheRangedLightningsBotGoUpItsOwnSideOutsideTheMelee([Values(PhysRangedDps, CasterDps)] PartyRole lightning)
    {
        var (own, other) = (new List<float>(), new List<float>());
        var walked = new List<Vector2>();
        NobodyDies(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f), pin: o => o.FirstLightning = lightning, probe: p =>
        {
            if (p.Time is > 39f and < 50f && p.Member(lightning) is { } carrier) walked.Add(Flat(carrier.Position));
            if (!p.Crossed(50f) || p.Member(lightning) is not { } at) return;
            var rest = Flat(Stage.Fight(p).BruteJustice.Position());
            var itsSide = Flat(at.Position).X >= Flat(p.Member(MainTank)!.Position).X ? 1f : -1f;
            float Nearest(float side) => walked.Min(spot => Vector2.Distance(spot, rest + new Vector2(side * 9f, 3.7f)));
            own.Add(Nearest(itsSide));
            other.Add(Nearest(-itsSide));
            walked.Clear();
        });
        Assert.Multiple(() =>
        {
            Assert.That(own, Is.Not.Empty.And.All.LessThan(1f), "the nearest it came to its own side's point");
            Assert.That(other, Is.All.GreaterThan(4f), "and to the other side's");
        });
    }

    // A ranged lightning carrier walks straight from its pass to its spot beside the main tank, through the melee's side.
    [Test]
    public void AHumanLightningCarrierThatWalksStraightFromItsPassToTheMainTankHasTheBotsStepAside([Values(PhysRangedDps, CasterDps)] PartyRole seat,
        [ValueSource(nameof(Paces))] TeaP2HumanPace pace)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, pace, 0f) { TakesTheLightningStraight = true }, pin: o => o.FirstLightning = seat);

    // One of the water's members leaves it 9 y toward the middle instead of along its own bearing, straight.
    [Test]
    public void AWaterMemberThatLeavesTowardTheMiddleHasTheBotsStepAside([Values(RegenHealer, PhysRangedDps, CasterDps)] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { LeavesTheWater = TeaP2HumanLeavesTheWater.TowardTheMiddle }, pin: o =>
        {
            o.FirstWater = ShieldHealer;
            o.FirstLightning = MeleeDpsA;
        });

    // R1 or R2 leaves the water for 1.5 y short of the other healer's exit instead of along its own bearing, and stands
    // there, beside the healer's bot as it gets there: nobody dies. The bot is home before the human has stood a
    // second, so no step back is reached here; ContactTrafficTests' bot whose spot a human stands on holds the run's end.
    [Test]
    public void AWaterMemberThatStopsBesideTheOtherHealersExitIsNeverCaught([Values(PhysRangedDps, CasterDps)] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { LeavesTheWater = TeaP2HumanLeavesTheWater.BesideTheOtherHealersExit }, pin: o =>
        {
            o.FirstWater = ShieldHealer;
            o.FirstLightning = MeleeDpsA;
        });

    // A human melee that stands where its line names its spot, by compass point at the edge of Brute Justice's target
    // circle where he will rest, in place of the strat's spot 5.3 y out on his 135, 225, 150 or 90.
    [Test]
    public void AHumanMeleeThatStandsWhereItsLineNamesItsSpotIsNeverCaught([Values(MeleeDpsA, MeleeDpsB)] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { StandsWhereItsLineNamesIt = true }, pin: o => o.CompressedDebuff[seat] = false);

    // A human M1 due east of Brute Justice, half a yalm outside his target circle, after north-south or south-east /
    // north-west chakrams, where he rests just east of the main tank's walk north and M2's bot stands due east of him too,
    // the lightning on a ranged: M2's bot keeps clear of it, and goes back for the stacks only as near as a human standing
    // still is owed.
    [Test]
    public void AHumanM1DueEastOfBruteJusticeHasM2sBotKeepClearOfIt([Values(PhysRangedDps, CasterDps)] PartyRole lightning)
        => NobodyDies(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f) { StandsOnBruteJusticesBearing = 90f }, pin: o => o.FirstLightning = lightning,
            axes: [TeaP2ChakramAxis.NorthSouth, TeaP2ChakramAxis.SoutheastNorthwest]);

    // It passes at 49.0, a second after its partner gave up waiting and went for its spot, coming at where the partner
    // stands, or is walking to, from the side away from the lightning, and walks straight back off to its own spot. M1 is
    // out of the lightning's 8 y a second before it goes off; a second later it would still be in it. A ranged's water
    // keeps three without it.
    [Test]
    public void ADamageDealerThatPassesWhereItsPartnerWentAndWalksStraightBackOffIsNeverCaught([ValueSource(nameof(DamageDealers))] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { PassesAt = 49f, ComesAtItsPartnerFromAwayFromTheLightning = true }, pin: o =>
        {
            o.CompressedDebuff[seat] = false;
            if (seat is PhysRangedDps or CasterDps) o.FirstLightning = MeleeDpsA;
        });

    // -- A mistake whose cost the fight plays later costs nobody here --
    // Nor is anything said of it in chat, from the mistake to the part's end.

    // It never walks onto its partner and goes to its spot for the split as every pair goes at the latest: its pair's
    // colour is held by its first holder alone, and by nobody from 54.0. Gavel is where that costs.
    [Test]
    public void ADamageDealerThatNeverPassesLeavesItsPairsColourToItsFirstHolderAloneForGavel([ValueSource(nameof(DamageDealers))] PartyRole seat)
    {
        var problems = new List<string>();
        foreach (var (seed, axis) in Runs())
        {
            var (aloneBefore, heldAfter) = ((PartyRole?[])[], (PartyRole?[])[]);
            TeaP2NisiColour? colour = null;
            var said = new SaidFrom(PhotonsHitsAt);
            var (run, human) = Play(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { NeverPasses = true }, seed, axis,
                pin: o => o.CompressedDebuff[seat] = false, probe: p =>
                {
                    said.See(p);
                    var nisi = Stage.Fight(p).Nisi;
                    if (p.Crossed(20f)) colour = nisi.Held(p.Member(seat)!) ?? nisi.Held(p.Member(TeaP2BjccPlan.PassPartner(seat))!);
                    if (p.Crossed(FirstNisiRunOutAt - 0.1f) && colour is { } c) aloneBefore = [.. nisi.Holders(c).Select(Seat)];
                    if (p.Crossed(ThePartEndsAt - 0.1f) && colour is { } d) heldAfter = [.. nisi.Holders(d).Select(Seat)];
                });
            var where = $"seed {seed}, {axis}";
            if (!run.Passed) problems.Add($"{where}: {run}");
            if (aloneBefore.Length != 1) problems.Add($"{where}: its pair's colour held by {string.Join(", ", aloneBefore)} at 53.9");
            if (heldAfter.Length != 0) problems.Add($"{where}: its pair's colour still held by {string.Join(", ", heldAfter)} at 55.4");
            if (said.Lines.Count > 0) problems.Add($"{where}: {said}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // With the Nisi on the supports, R1 never walks onto the off tank: it goes to its spot in the water as every pair goes,
    // and from there walks onto H1, the water's carrier on D, as every bot holds its spot for the stacks. It takes H1's
    // colour; the off tank's is never copied, and is held by nobody from 54.0.
    [Test]
    public void ADamageDealerThatPassesOntoTheWrongSupportLeavesItsPartnersColourToNobodyForGavel()
    {
        const PartyRole seat = PhysRangedDps, wrong = RegenHealer;
        var problems = new List<string>();
        foreach (var (seed, axis) in Runs())
        {
            TeaP2NisiColour? itsOwn = null, took = null, wrongs = null;
            PartyRole?[] heldAfter = [];
            var said = new SaidFrom(PhotonsHitsAt);
            var (run, _) = Play(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { PassesOnto = wrong, PassesFromItsSplitSpot = true, PassesAt = AsEveryBotHoldsForTheStacks },
                seed, axis,
                pin: o =>
                {
                    o.NisiStartOn = TeaP2NisiStartsOn.Supports;
                    o.CompressedDebuff[seat] = false;
                    o.FirstWater = wrong;
                    o.FirstLightning = MeleeDpsA;
                },
                probe: p =>
                {
                    said.See(p);
                    var nisi = Stage.Fight(p).Nisi;
                    if (p.Crossed(20f)) (itsOwn, wrongs) = (nisi.Held(p.Member(TeaP2BjccPlan.PassPartner(seat))!), nisi.Held(p.Member(wrong)!));
                    if (p.Crossed(FirstNisiRunOutAt - 0.1f)) took = nisi.Held(p.Member(seat)!);
                    if (p.Crossed(ThePartEndsAt - 0.1f) && itsOwn is { } c) heldAfter = [.. nisi.Holders(c).Select(Seat)];
                });
            var where = $"seed {seed}, {axis}";
            if (!run.Passed) problems.Add($"{where}: {run}");
            if (took is null || took != wrongs) problems.Add($"{where}: it carried {took}, not {wrong}'s {wrongs}, at 53.9");
            if (heldAfter.Length != 0) problems.Add($"{where}: its partner's colour still held by {string.Join(", ", heldAfter)} at 55.4");
            if (said.Lines.Count > 0) problems.Add($"{where}: {said}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // From here every bot holds its spot for the stacks against the human's walk, so a seat walked onto is touched, never
    // stepped aside.
    private const float AsEveryBotHoldsForTheStacks = 51.4f;

    // It walks onto its partner on the clock at 22.0: the copy has about 3 s left at the part's end, and runs out before
    // the second pass. Gavel is where that costs.
    [Test]
    public void ADamageDealerThatPassesEarlyOnTheClockHasItsCopyRunOutBeforeTheSecondPass([ValueSource(nameof(DamageDealers))] PartyRole seat)
    {
        var problems = new List<string>();
        foreach (var (seed, axis) in Runs())
        {
            var left = float.NaN;
            var said = new SaidFrom(22f);
            var (run, _) = Play(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { PassesAt = 22f }, seed, axis, probe: p =>
            {
                said.See(p);
                if (!p.Crossed(ThePartEndsAt - 0.1f)) return;
                var nisi = Stage.Fight(p).Nisi;
                var (mine, partners) = (p.Member(seat)!, p.Member(TeaP2BjccPlan.PassPartner(seat))!);
                left = MathF.Max(nisi.SecondsLeft(mine), nisi.SecondsLeft(partners));
            });
            var where = $"seed {seed}, {axis}";
            if (!run.Passed) problems.Add($"{where}: {run}");
            if (!(left is > 2.0f and < 3.6f)) problems.Add($"{where}: its pair's copy has {F(left)} s left at 55.4");
            if (said.Lines.Count > 0) problems.Add($"{where}: {said}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // R1 with the lightning stands at the edge 10 y from the main tank, past the lightning's 8 y: alone in it, it takes the
    // lightning back, with Lightning Resistance Down, and would die at its next go-off.
    [Test]
    public void AHumanR1ThatTakesTheLightningTooFarFromTheMainTankTakesItBackForItsNextGoOff()
    {
        var problems = new List<string>();
        foreach (var (seed, axis) in Runs())
        {
            var (carries, resisted, left) = (false, false, float.NaN);
            var said = new SaidFrom(PhotonsHitsAt);
            var (run, _) = Play(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { StandsFromTheMainTankWithTheLightningBy = 10f }, seed, axis,
                pin: o => o.FirstLightning = PhysRangedDps, probe: p =>
                {
                    said.See(p);
                    if (!p.Crossed(ThePartEndsAt - 0.1f)) return;
                    var (compressed, r1) = (Stage.Fight(p).Compressed, p.Member(PhysRangedDps)!);
                    carries = ReferenceEquals(compressed.Carrier(TeaP2Element.Lightning), r1);
                    resisted = compressed.HasResistanceDown(r1, TeaP2Element.Lightning);
                    left = r1.FindStatus(TeaP2Compressed.StatusOf(TeaP2Element.Lightning))?.RemainingTime ?? float.NaN;
                });
            var where = $"seed {seed}, {axis}";
            if (!run.Passed) problems.Add($"{where}: {run}");
            if (!carries || !resisted || !(left > 27f)) problems.Add($"{where}: R1 carries the lightning {carries}, its Resistance Down {resisted}, {F(left)} s left at 55.4");
            if (said.Lines.Count > 0) problems.Add($"{where}: {said}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // R1 stays on its stack spot, 4.3 y from where the water went off: the tornado that rises there first checks at
    // 57.89, in the next part.
    [Test]
    public void AHumanThatStaysOnItsStackSpotAfterTheWaterGoesOffIsLeftForTheTornadosFirstCheckInTheNextPart()
    {
        var problems = new List<string>();
        foreach (var (seed, axis) in Runs())
        {
            var (fromIt, tethered) = (float.NaN, false);
            var said = new SaidFrom(StacksGoOffAt);
            var (run, _) = Play(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { LeavesTheWater = TeaP2HumanLeavesTheWater.Never }, seed, axis,
                pin: o =>
                {
                    o.FirstLightning = MeleeDpsA;
                    o.FirstWaterMovesTo = Stage.Order(CasterDps);
                }, probe: p =>
                {
                    said.See(p);
                    var fight = Stage.Fight(p);
                    tethered |= fight.Tornadoes.Any(tornado => tornado.Tethered is not null);
                    if (p.Crossed(ThePartEndsAt - 0.1f) && fight.Tornadoes.Count == 1)
                        fromIt = Vector2.Distance(Flat(p.Member(PhysRangedDps)!.Position), Flat(fight.Tornadoes[0].Centre));
                });
            var where = $"seed {seed}, {axis}";
            if (!run.Passed) problems.Add($"{where}: {run}");
            if (!(fromIt < TornadoReach) || tethered) problems.Add($"{where}: R1 {F(fromIt)} y from the tornado at 55.4, tethered {tethered}");
            if (said.Lines.Count > 0) problems.Add($"{where}: {said}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // -- The water's carrier leaving at once --

    // The water's healer leaves D as its water goes off, along its own exit or toward the middle, 0 to 0.5 s late: the
    // tornado rises on its way, up to 3 y off D, and the water's bots that would end inside 8.5 y of it walk on to 9 y.
    [Test]
    public void AWaterCarrierThatLeavesDAsItsWaterGoesOffHasTheWatersBotsLeaveTheTornadosReach([Values(RegenHealer, ShieldHealer)] PartyRole seat,
        [ValueSource(nameof(ReactionTimes))] float late,
        [Values(TeaP2HumanLeavesTheWater.AtOnceAlongItsExit, TeaP2HumanLeavesTheWater.AtOnceTowardTheMiddle)] TeaP2HumanLeavesTheWater way)
    {
        var (offD, bots) = (new List<float>(), new List<float>());
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, late) { LeavesTheWater = way }, pin: o => o.FirstWater = seat, probe: p =>
        {
            if (!p.Crossed(ThePartEndsAt - 0.1f)) return;
            var fight = Stage.Fight(p);
            if (fight.Tornadoes.Count != 1 || fight.Compressed.WaterLastWentOffAt is not { } wentOff) return;
            var tornado = Flat(fight.Tornadoes[0].Centre);
            offD.Add(Vector2.Distance(tornado, Flat(wentOff)));
            foreach (var member in new[] { RegenHealer, ShieldHealer, PhysRangedDps, CasterDps }.Where(member => member != seat))
                if (p.Member(member) is { } bot && bot.IsAlive() && Vector2.Distance(Flat(bot.Position), Flat(wentOff)) < 10f)
                    bots.Add(Vector2.Distance(Flat(bot.Position), tornado));
        });
        TestContext.Out.WriteLine($"the tornado {F(offD.Max())} y off where the water went off at the most; the water's bots {F(bots.Min())} y from it at the least");
        Assert.That(bots, Is.All.GreaterThanOrEqualTo(8.4f), "the water's bots from the tornado at the part's end");
    }

    // The same along its exit, both ranged in the water, with one frame carrying the run's clock 0.1 s from 53.15 over the
    // go-off, as a hitch does: the tornado still takes its spot and rises on the run's clock, before the strat's look at
    // 54.25, which walks the water's bots on.
    [Test]
    public void AWaterCarrierThatLeavesDAsItsWaterGoesOffThroughALongFrameHasTheWatersBotsLeaveTheTornadosReach([Values(RegenHealer, ShieldHealer)] PartyRole seat)
    {
        var (rose, bots) = (new List<float>(), new List<float>());
        var risenAt = float.NaN;
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { LeavesTheWater = TeaP2HumanLeavesTheWater.AtOnceAlongItsExit }, pin: o =>
        {
            o.FirstWater = seat;
            o.FirstLightning = MeleeDpsA;
        }, probe: p =>
        {
            if (p.Crossed(53.15f))
            {
                risenAt = float.NaN;
                p.Fake.Frame(0.1f, p.Game.Tick);
            }
            var fight = Stage.Fight(p);
            if (float.IsNaN(risenAt) && fight.Tornadoes.Count > 0) risenAt = p.Time;
            if (!p.Crossed(ThePartEndsAt - 0.1f) || fight.Tornadoes.Count != 1 || fight.Compressed.WaterLastWentOffAt is not { } wentOff) return;
            rose.Add(risenAt);
            var tornado = Flat(fight.Tornadoes[0].Centre);
            foreach (var member in new[] { RegenHealer, ShieldHealer, PhysRangedDps, CasterDps }.Where(member => member != seat))
                if (p.Member(member) is { } bot && bot.IsAlive() && Vector2.Distance(Flat(bot.Position), Flat(wentOff)) < 10f)
                    bots.Add(Vector2.Distance(Flat(bot.Position), tornado));
        });
        Assert.Multiple(() =>
        {
            Assert.That(rose, Is.Not.Empty.And.All.InRange(54.19f, 54.24f), "when the tornado rose");
            Assert.That(bots, Is.Not.Empty.And.All.GreaterThanOrEqualTo(8.4f), "the water's bots from the tornado at the part's end");
        });
    }

    // -- Each known loss --

    // With the Nisi on the damage dealers, M2 never walks onto H1: it goes to its spot by Brute Justice as every pair goes,
    // and from there walks onto the main tank, which carries M1's colour, setting off early enough that its walk of 10 to
    // 12 y reaches it after every bot holds its spot for the stacks and before they go off. The two die of a second colour
    // as they touch; the lightning, on M1, is left to its carrier alone, which costs only at its next go-off.
    [Test]
    public void ADamageDealerThatPassesOntoASupportAlreadySharingDiesWithItOfASecondColour()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MeleeDpsB, TeaP2HumanPace.Walking, 0f) { PassesOnto = MainTank, PassesFromItsSplitSpot = true, PassesAt = 50.8f },
            [(MeleeDpsB, TeaP2Nisi.TookASecondNisi, null), (MainTank, TeaP2Nisi.TookASecondNisi, null)], pin: o =>
            {
                o.NisiStartOn = TeaP2NisiStartsOn.DamageDealers;
                o.CompressedDebuff[MeleeDpsB] = false;
                o.FirstLightning = MeleeDpsA;
            }, touchBefore: StacksGoOffAt);

    // With the Nisi on the supports, the main tank leaves the north wall after its pass and walks into M2 on Brute
    // Justice's flank, which carries H1's colour, setting off as M2's own walk onto it in the case above does: the two die
    // of a second colour as they touch, and the lightning, on R2, is left to its carrier alone.
    [Test]
    public void ASupportThatWalksIntoAnotherPairAfterItsPassDiesWithWhomItTouched()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { WalksInto = (MeleeDpsB, 50.8f) },
            [(MainTank, TeaP2Nisi.TookASecondNisi, null), (MeleeDpsB, TeaP2Nisi.TookASecondNisi, null)], pin: o =>
            {
                o.NisiStartOn = TeaP2NisiStartsOn.Supports;
                o.FirstLightning = CasterDps;
            }, touchBefore: StacksGoOffAt);

    private static readonly string OfItsBlastOrAPunishing = string.Join("|", TeaP2Actions.CaughtInAHawkBlaster, TeaP2Compressed.WaterCarrierDied, TeaP2Compressed.LightningCarrierDied);
    // The blast's deaths at 37.17 and a Punishing's 0.09 s after a carrier's.
    private const float BlastsOrPunishingsKillAt = 37.26f;

    // It goes out on its own clock bearing, which lies on the chakrams' axis, both chakrams aimed at it: it stands in the
    // lane laid through its clock spot, and dies of it alone. One that stays on its clock spot instead dies of the lane too,
    // but leaves its blast over the whole clock, where the others come back, and who of them it catches is the seed's.
    [Test]
    public void AHumanThatGoesOutOnItsClockBearingAlongTheAxisDiesOfTheLaneAlone([Values] TeaP2ChakramAxis axis)
    {
        foreach (var seat in PerRole.All.Where(seat => Stage.ClockBearing[seat] % 180f == 45f * (int)axis))
            HoldsItsLosses(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { GoesOutOnItsClockBearing = true },
                [(seat, TeaP2Actions.CaughtInAChakramsLane, LanesKillAt)], pin: o => OnlyItself(o, seat, aimedAt: seat), axes: [axis]);
    }

    // It stays at the edge: its own blast, and its neighbours', go off on it, and on nobody else.
    [Test]
    public void AHumanThatNeverComesBackInDiesOfItsOwnBlastAlone([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
        => HoldsItsLosses(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { ComesBack = TeaP2HumanComesBack.Never },
            [(seat, TeaP2Actions.CaughtInAHawkBlaster, BlastsKillAt)], pin: o => OnlyItself(o, seat));

    // A support that never comes back in dies of its own blast at 37.2, with the Nisi on the damage dealers: its damage
    // dealer's bot has nobody to give its colour to, and every other support has its own damage dealer to give it one, so
    // it keeps its colour, and no bot walks onto another pair's partner. Read at 42.0, the run freezing at 42.2.
    [Test]
    public void ASupportThatNeverComesBackInLeavesItsDamageDealerItsColourAndNoBotTakesAnotherPairsPartner([ValueSource(nameof(Supports))] PartyRole seat)
    {
        var problems = new List<string>();
        foreach (var (seed, axis) in Runs())
        {
            IReadOnlyList<TeaP2NisiPass> passes = [];
            var (run, _) = Play(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { ComesBack = TeaP2HumanComesBack.Never }, seed, axis,
                pin: o => OnlyItself(o, seat), mayLose: true, probe: p =>
                {
                    if (p.Crossed(42f)) passes = Stage.Fight(p).Nisi.Passes.ToList();
                });
            var where = $"seed {seed}, {axis}";
            problems.AddRange(Lost(run, (seat, TeaP2Actions.CaughtInAHawkBlaster, BlastsKillAt)).Select(problem => $"{where}: {problem}"));
            var copies = passes.Select(pass => (From: Seat(pass.From), To: Seat(pass.To))).ToList();
            var expected = DamageDealers.Where(dealer => TeaP2BjccPlan.PassPartner(dealer) != seat).Select(dealer => ((PartyRole?)dealer, (PartyRole?)TeaP2BjccPlan.PassPartner(dealer)));
            if (!copies.OrderBy(copy => copy.From).SequenceEqual(expected.OrderBy(copy => copy.Item1)))
                problems.Add($"{where}: the copies {string.Join(", ", copies.Select(copy => $"{copy.From} to {copy.To}"))}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // H2 with the water comes back in from the edge to 6 y out by 28.5, before Optical Sight goes out, with the chakrams
    // north and south both aimed down the axis: the blast laid under it reaches every clock spot, 9.9 y from it at the
    // most. It dies of it, and so does everyone else, or of the Punishing its death sets off, a bot the planner kept
    // outside the blast until it went off.
    [Test]
    public void AHumanSixYalmsOutAsOpticalSightGoesOutLaysABlastOverTheWholeClock()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(ShieldHealer, TeaP2HumanPace.Walking, 0f) { ComesBack = TeaP2HumanComesBack.SixYalmsOutBeforeOpticalSightEnds },
            [(ShieldHealer, TeaP2Actions.CaughtInAHawkBlaster, BlastsKillAt), .. PerRole.All.Where(seat => seat != ShieldHealer).Select(seat => (seat, OfItsBlastOrAPunishing, (float?)BlastsOrPunishingsKillAt))],
            pin: o =>
            {
                o.ChakramAims = [Stage.Order(MainTank), Stage.Order(MainTank)];
                o.FirstWater = ShieldHealer;
            }, axes: [TeaP2ChakramAxis.NorthSouth]);

    // The off tank sprints back the moment Optical Sight's bar ends, the chakrams north and south, the north one aimed at
    // H1: the lane through H1's clock spot crosses its way in 1.1 y inside as the lanes are decided, and it dies alone.
    [Test]
    public void AHumanOffTankThatSprintsBackAsOpticalSightsBarEndsRunsIntoALaneAndDiesAlone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Sprinting, 0f) { ComesBack = TeaP2HumanComesBack.AsOpticalSightsBarEnds },
            [(OffTank, TeaP2Actions.CaughtInAChakramsLane, LanesKillAt)],
            pin: o =>
            {
                o.NisiStartOn = TeaP2NisiStartsOn.DamageDealers;
                o.ChakramAims = [Stage.Order(RegenHealer), Stage.Order(MainTank)];
            }, axes: [TeaP2ChakramAxis.NorthSouth]);

    // After north-south chakrams the off tank turns Cruise Chaser toward the water, standing 5.5 y from him on his bearing
    // 260 as the bar starts, then steps to his south: the cone holds R1, 7 y from him, and not the water's carrier on D.
    // R1 alone dies; the water keeps three, the lightning being on a melee.
    [Test]
    public void AHumanOffTankThatTurnsCruiseChaserTowardTheWaterLosesR1ToSpinCrusher()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { OffTankBaitsSpinCrusherOnBearing = 260f },
            [(PhysRangedDps, TeaP2Actions.CaughtInSpinCrusher, ConeKillsAt)],
            pin: o => o.FirstLightning = MeleeDpsA, axes: [TeaP2ChakramAxis.NorthSouth]);

    // The other healer leaves the water a second before it goes off, three in it with the lightning on R2: the two left,
    // its carrier among them, die of it, and with nobody alive in it to take it, everyone else.
    [Test]
    public void AHealerThatLeavesTheWaterBeforeItGoesOffLeavesTwoInItAndLosesEveryone([Values(RegenHealer, ShieldHealer)] PartyRole seat)
    {
        var carrier = seat == RegenHealer ? ShieldHealer : RegenHealer;
        PartyRole[] leftInIt = [carrier, PhysRangedDps];
        HoldsItsLosses(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { LeavesTheWaterBeforeItGoesOff = true },
            [.. PerRole.All.Select(each => (each, leftInIt.Contains(each) ? TeaP2Compressed.WaterSharedByTooFew : TeaP2Compressed.NobodyToTakeTheWater, (float?)StacksGoOffAt))],
            pin: o =>
            {
                o.FirstWater = carrier;
                o.FirstLightning = CasterDps;
            });
    }

    // The water's healer takes it 9 y east of D after south-east / north-west chakrams, the lightning on R2: nobody else is
    // within 8 y of it, and it dies of it alone in it, everyone else of nobody alive to take it.
    [Test]
    public void AHumanWaterHealerThatTakesItNineYalmsEastOfDLosesEveryone([Values(RegenHealer, ShieldHealer)] PartyRole seat)
        => HoldsItsLosses(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { TakesTheWaterTo = Stage.Off(Stage.D, 9f, 90f) },
            [.. PerRole.All.Select(each => (each, each == seat ? TeaP2Compressed.WaterSharedByTooFew : TeaP2Compressed.NobodyToTakeTheWater, (float?)StacksGoOffAt))],
            pin: o =>
            {
                o.FirstWater = seat;
                o.FirstLightning = CasterDps;
            }, axes: [TeaP2ChakramAxis.SoutheastNorthwest]);

    // M1 stands 2 y inward of the main tank at the north wall, within 8 y of the lightning's carrier beside it: the three
    // die of it, and with nobody alive in it to take it, everyone else.
    [Test]
    public void AHumanM1ThatStandsWithTheMainTankAndTheLightningLosesEveryone()
    {
        var problems = new List<string>();
        foreach (var (seed, axis) in Runs())
        {
            PartyRole? carrier = null;
            var (run, _) = Play(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f) { StandsWithTheMainTankAndTheLightning = true }, seed, axis,
                pin: o => o.CompressedDebuff[MeleeDpsA] = false, mayLose: true, probe: p =>
                {
                    if (p.Crossed(StacksGoOffAt - 0.05f)) carrier = Seat(Stage.Fight(p).Compressed.Carrier(TeaP2Element.Lightning));
                });
            var inIt = new[] { MeleeDpsA, MainTank, carrier ?? MeleeDpsA };
            problems.AddRange(Lost(run, [.. PerRole.All.Select(each => (each, inIt.Contains(each) ? TeaP2Compressed.ThunderCaughtTooMany : TeaP2Compressed.NobodyToTakeTheLightning,
                (float?)StacksGoOffAt))]).Select(problem => $"seed {seed}, {axis}: {problem}"));
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // -- How the human looks before it crosses --

    // H2 sets off for its clock spot with a circle it keeps out of across its way until 9.0: it waits at its edge and goes
    // on once the circle has gone.
    [Test]
    public void AHumanWaitsAtTheEdgeOfACircleItKeepsOutOfAcrossItsWay()
    {
        var (inside, waited, onItsSpot) = (0, 0, float.NaN);
        var circle = new Vector2(1.5f, 1.5f);
        var (run, human) = Play(new TeaP2BjccHumanPlay(ShieldHealer, TeaP2HumanPace.Walking, 0f)
        {
            KeepsOutOf = p => p.Time < 9f ? [(circle, 1.5f)] : [],
        }, 17, TeaP2ChakramAxis.NorthSouth, probe: p =>
        {
            var at = Flat(p.Member(ShieldHealer)!.Position);
            if (p.Time < 9f && Vector2.Distance(at, circle) < 1.49f) inside++;
            if (p.Crossed(10.5f)) onItsSpot = Vector2.Distance(at, Stage.Clock[ShieldHealer]);
        });
        waited = human.FramesItWaitedOutsideACircle;
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(inside, Is.Zero, "frames it stood inside the circle");
            Assert.That(waited, Is.Positive, "frames it waited at the circle's edge");
            Assert.That(onItsSpot, Is.LessThan(0.05f), "from its clock spot at 10.5");
        });
    }

    // H2 sets off 2 s late from the Gavel line-up for its spot for the punch, past M1's spot, where M1 has come to stand.
    // Keeping clear of M1, it goes round it, 2.5 y off; keeping clear of nobody, it walks straight past.
    [Test]
    public void AHumanKeepingClearOfAStandingBotGoesRoundIt([Values] bool keepsClear)
    {
        var nearest = float.MaxValue;
        var play = new TeaP2BjccHumanPlay(ShieldHealer, TeaP2HumanPace.Walking, 2f) { KeepsClearOf = keepsClear ? [MeleeDpsA] : [] };
        var (run, human) = Human.Play(play, 17, stopAt: 6f, probe: p =>
        {
            if (p.Time > 2.5f) nearest = MathF.Min(nearest, Vector2.Distance(Flat(p.Member(ShieldHealer)!.Position), Flat(p.Member(MeleeDpsA)!.Position)));
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(nearest, keepsClear ? Is.GreaterThan(2.4f) : Is.LessThan(2f), "the nearest it came to M1");
            Assert.That(human.FramesItWentRoundSomeone, keepsClear ? Is.Positive : Is.Zero, "frames it went round someone");
        });
    }

    // -- Support --

    // Every run of a case: nobody dies, the human set off on every walk it lived to see, every pair carries one colour as
    // the first Nisi run out, the lightning moved on from its first carrier, and the Nisi went only where the split strat
    // sends them (TheCopiesOfThePairs), the pass's copies from `passesFrom` on. Returns how often the human was thrown in
    // each run.
    private static List<int> NobodyDies(TeaP2BjccHumanPlay play, Action<TeaP2BjccStateOverrides>? pin = null, Action<ScenarioProbe>? probe = null,
        IReadOnlyList<TeaP2ChakramAxis>? axes = null, float passesFrom = PhotonsHitsAt)
    {
        var runs = new TeaP1HumanRuns();
        var tightest = new Clearances();
        var slides = new List<int>();
        foreach (var (seed, axis) in Runs(axes))
        {
            var unshared = new List<string>();
            var strayCopies = new List<string>();
            var lightningStayed = false;
            var pairs = new PairsColours();
            var (run, human) = Play(play, seed, axis, pin, probe: p =>
            {
                tightest.Measure(p, play.Seat);
                pairs.See(p);
                if (p.Crossed(FirstNisiRunOutAt - 0.1f)) unshared.AddRange(PairsNotSharing(p));
                if (p.Crossed(StacksGoOffAt + 0.1f) && Stage.Fight(p).Compressed is var compressed && compressed.Next(TeaP2Element.Lightning) is { } next)
                    lightningStayed = ReferenceEquals(next, TheFirstLightningsCarrier(p));
                if (p.Crossed(ThePartEndsAt - 0.1f)) strayCopies.AddRange(TheCopiesOfThePairs(p, pairs, passesFrom));
                probe?.Invoke(p);
            });
            var faults = Faults(run, human).ToList();
            faults.AddRange(unshared.Select(pair => $"{pair} carried no one colour at 53.9"));
            faults.AddRange(strayCopies);
            if (lightningStayed) faults.Add("the lightning stayed on its first carrier");
            runs.Add($"seed {seed}, {axis}", run, faults);
            slides.Add(human.Slides);
        }
        TestContext.Out.WriteLine($"the tightest clearances: {tightest}");
        runs.AssertNoneLostBut();
        return slides;
    }

    // Each pair's colour, as the first Nisi land on one of its two.
    private sealed class PairsColours
    {
        private readonly Dictionary<PartyRole, TeaP2NisiColour> colours = [];

        public TeaP2NisiColour? Of(PartyRole seat) => colours.TryGetValue(seat, out var colour) ? colour : null;

        public void See(ScenarioProbe p)
        {
            if (!p.Crossed(20f)) return;
            var nisi = Stage.Fight(p).Nisi;
            foreach (var dealer in DamageDealers)
            {
                var partner = TeaP2BjccPlan.PassPartner(dealer);
                if (((p.Member(dealer) is { } a ? nisi.Held(a) : null) ?? (p.Member(partner) is { } b ? nisi.Held(b) : null)) is not { } colour) continue;
                colours[dealer] = colours[partner] = colour;
            }
        }
    }

    // What the pass left, at the part's end: before the first Nisi ran out, four copies, each between a damage dealer and
    // its partner and none before `passesFrom`, Photon's hits but where a case says; after it only a partner's again; and
    // every seat that holds a colour holds its own pair's. A copy anywhere else costs only at Gavel.
    private static IEnumerable<string> TheCopiesOfThePairs(ScenarioProbe p, PairsColours pairs, float passesFrom)
    {
        var nisi = Stage.Fight(p).Nisi;
        bool OfAPair(TeaP2NisiPass pass) => Seat(pass.From) is { } from && Seat(pass.To) is { } to && TeaP2BjccPlan.PassPartner(from) == to;
        string Named(TeaP2NisiPass pass) => $"{Seat(pass.From)} copied {pass.Colour} to {Seat(pass.To)} at {F(pass.At)}";
        var theFirstPass = nisi.Passes.Where(pass => pass.At < FirstNisiRunOutAt).ToList();
        if (theFirstPass.Count != 4) yield return $"{theFirstPass.Count} copies before the first Nisi ran out: {string.Join("; ", theFirstPass.Select(Named))}";
        foreach (var pass in theFirstPass.Where(pass => !OfAPair(pass) || pass.At < passesFrom)) yield return $"{Named(pass)}, not its pair's pass";
        foreach (var pass in nisi.Passes.Where(pass => pass.At >= FirstNisiRunOutAt && !OfAPair(pass))) yield return $"{Named(pass)}, after the first Nisi ran out";
        foreach (var seat in PerRole.All)
            if (p.Member(seat) is { } member && member.IsAlive() && nisi.Held(member) is { } colour && colour != pairs.Of(seat))
                yield return $"{seat} held {colour}, not its pair's {pairs.Of(seat)}, at 55.4";
    }

    // What was said in chat from `from` to the part's end but the part's own line naming the human's spot at the edge.
    private sealed class SaidFrom(float from)
    {
        private int before = -1;

        public List<string> Lines { get; } = [];

        public void See(ScenarioProbe p)
        {
            if (p.Crossed(from)) before = p.Chat.Count;
            if (before < 0 || !p.Crossed(ThePartEndsAt - 0.1f)) return;
            var state = Stage.Scenario(p).State!;
            var itsSpotAtTheEdge = state.Plan.WallSpotLine(state.Chakrams);
            Lines.AddRange(p.Chat.Skip(before).Where(line => !line.EndsWith(itsSpotAtTheEdge)));
        }

        public override string ToString() => $"said from {F(from)}: {string.Join(" | ", Lines)}";
    }

    // The pairs whose two seats don't carry one colour.
    private static IEnumerable<string> PairsNotSharing(ScenarioProbe p)
    {
        var nisi = Stage.Fight(p).Nisi;
        foreach (var dealer in DamageDealers)
        {
            var partner = TeaP2BjccPlan.PassPartner(dealer);
            if (p.Member(dealer) is not { } a || p.Member(partner) is not { } b || nisi.Held(a) is not { } colour || nisi.Held(b) != colour)
                yield return $"{dealer} and {partner}";
        }
    }

    private static SimCharacter? TheFirstLightningsCarrier(ScenarioProbe p)
        => Stage.Scenario(p).State!.FirstLightning.Select(seat => p.Member(seat)).FirstOrDefault(member => member is not null);

    private static ContactTraffic Traffic(ScenarioProbe p) => ((TeaP2BjccLpduAi)Stage.Scenario(p).AiStrats[Human.LpduStrat]).Traffic!;

    // The Nisi on the other group from `seat`'s, so its death leaves every colour held; no compressed debuff on it, and
    // the water moving off it; both chakrams aimed at `aimedAt` if given.
    private static void OnlyItself(TeaP2BjccStateOverrides o, PartyRole seat, PartyRole? aimedAt = null)
    {
        o.NisiStartOn = Supports.Contains(seat) ? TeaP2NisiStartsOn.DamageDealers : TeaP2NisiStartsOn.Supports;
        o.CompressedDebuff[seat] = false;
        o.FirstWaterMovesTo = PerRole.All.OrderBy(each => each == seat).ToList();
        if (aimedAt is { } aim) o.ChakramAims = [Stage.Order(aim), Stage.Order(aim)];
    }

    // Every run of a loss case lost `deaths` and nobody else, each of its reason, at its time when given; with no time
    // given, those die together, before `touchBefore`.
    private static void HoldsItsLosses(TeaP2BjccHumanPlay play, (PartyRole Seat, string Because, float? At)[] deaths, Action<TeaP2BjccStateOverrides>? pin = null,
        IReadOnlyList<TeaP2ChakramAxis>? axes = null, float touchBefore = float.MaxValue)
    {
        var problems = new List<string>();
        foreach (var (seed, axis) in Runs(axes))
        {
            var (run, _) = Play(play, seed, axis, pin, mayLose: true);
            problems.AddRange(Lost(run, deaths).Select(problem => $"{play.Seat}, seed {seed}, {axis}: {problem}"));
            var together = run.Deaths.Where(death => deaths.Any(d => d.Seat == death.Role && d.At is null)).Select(death => death.Time).ToList();
            if (together.Count > 0 && (together.Max() - together.Min() > 0.02f || together.Max() >= touchBefore))
                problems.Add($"{play.Seat}, seed {seed}, {axis}: the touch's deaths at {string.Join(", ", together.Select(F))}");
            TestContext.Out.WriteLine($"{play.Seat}, seed {seed}, {axis}: {string.Join("; ", run.Deaths.Select(death => $"{death.Role} at {F(death.Time)}"))}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // The run lost `deaths` and nobody else, each of its reason, at its time when given.
    private static IEnumerable<string> Lost(ScenarioRun run, params (PartyRole Seat, string Because, float? At)[] deaths)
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
        foreach (var (seat, because, at) in deaths)
        {
            var death = run.Deaths.Single(d => d.Role == seat);
            if (!because.Split('|').Any(death.Cause.Contains) || (at is { } time && MathF.Abs(death.Time - time) > 0.1f))
                yield return $"{seat} died at {F(death.Time)}{(at is { } t ? $", not {F(t)}," : "")} of {death.Cause}: {run}";
        }
    }

    // What every run is held to beside its deaths: the human set off on every walk it lived to see.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human)
    {
        if (run.Deaths.All(death => death.Role != human.Seat))
            foreach (var walk in human.WalksNeverSetOffOn) yield return $"the human never set off on its walk at {walk}";
    }

    // `yalms` along the circle `spot` stands on, clockwise.
    private static Vector2 AlongTheRim(Vector2 spot, float yalms) => Off(Vector2.Zero, spot.Length(), Bearing(Vector2.Zero, spot) + yalms / spot.Length() * 180f / MathF.PI);

    // How close anyone came to each rule, over every run of a case: two who must not meet, pass partners aside until they
    // carry one colour; the lanes as they are decided; the blasts as they are decided; Spin Crusher's edge as it is
    // decided, for whoever stands within 10.5 y of him; the water's farthest member and nearest outsider, and the
    // lightning's nearest third seat, as they go off; the tornado's reach at the part's end. The human's own are named
    // apart from the bots'.
    private sealed class Clearances
    {
        private readonly Dictionary<string, float> tightest = [];

        public void Measure(ScenarioProbe p, PartyRole human)
        {
            var fight = Stage.Fight(p);
            var living = PerRole.All.Where(seat => p.Member(seat).IsAlive()).Select(seat => (Seat: seat, Member: p.Member(seat)!, At: Flat(p.Member(seat)!.Position))).ToList();
            string Who(PartyRole seat) => seat == human ? "the human" : "a bot";

            if (p.Time >= 18f)
                foreach (var (a, first, at) in living)
                foreach (var (b, second, other) in living.Where(other => other.Seat > a))
                {
                    if (!fight.Nisi.MustNotMeet(first, second)) continue;
                    if (TeaP2BjccPlan.PassPartner(a) == b && p.Time < FirstNisiRunOutAt) continue;
                    Note($"two who must not meet ({(a == human || b == human ? "the human" : "bots")})", Vector2.Distance(at, other) - 1f);
                }
            if (p.Crossed(LanesDecidedAt))
                foreach (var (seat, member, _) in living)
                foreach (var lane in fight.ChakramLanes)
                    Note($"past the lanes ({Who(seat)})", lane.Distance(member.Position) - LaneHalfWidth);
            if (p.Crossed(BlastsDecidedAt) && fight.HawkBlasterSpots.Count > 0)
                foreach (var (seat, _, at) in living)
                    Note($"past the blasts ({Who(seat)})", fight.HawkBlasterSpots.Min(spot => Vector2.Distance(at, Flat(spot))) - BlastRadius);
            if (p.Crossed(ConeDecidedAt) && fight.SpinCrusherFiresFrom is { } from)
            {
                var apex = Flat(from.Position);
                var along = BearingOf(from.Rotation);
                foreach (var (seat, _, at) in living.Where(member => Vector2.Distance(member.At, apex) <= ConeReach + 0.5f))
                    Note($"outside Spin Crusher's edge, degrees ({Who(seat)})", MathF.Abs(Degrees(Bearing(apex, at), along)) - ConeHalfAngle);
            }
            if (p.Crossed(StacksGoOffAt - 0.05f)
                && fight.Compressed.Carrier(TeaP2Element.Water) is { } water && fight.Compressed.Carrier(TeaP2Element.Lightning) is { } lightning)
            {
                var (waterAt, lightningAt) = (Flat(water.Position), Flat(lightning.Position));
                foreach (var (seat, member, at) in living.Where(each => !ReferenceEquals(each.Member, water)))
                {
                    var apart = Vector2.Distance(at, waterAt);
                    if (apart <= StackRadius) Note($"the water's members inside it ({Who(seat)})", StackRadius - apart);
                    else Note($"the water's outsiders outside it ({Who(seat)})", apart - StackRadius);
                }
                foreach (var (seat, member, at) in living.Where(each => !ReferenceEquals(each.Member, lightning) && each.Seat != MainTank))
                    Note($"the lightning's third seats outside it ({Who(seat)})", Vector2.Distance(at, lightningAt) - StackRadius);
            }
            if (p.Crossed(ThePartEndsAt - 0.1f) && fight.Tornadoes.Count == 1)
                foreach (var (seat, _, at) in living)
                    Note($"past the tornado's reach ({Who(seat)})", Vector2.Distance(at, Flat(fight.Tornadoes[0].Centre)) - TornadoReach);
        }

        private void Note(string name, float clearance) => tightest[name] = MathF.Min(tightest.GetValueOrDefault(name, float.MaxValue), clearance);

        public override string ToString() => string.Join(", ", tightest.OrderBy(t => t.Value).Select(t => $"{t.Key} {F(t.Value)}"));
    }
}
