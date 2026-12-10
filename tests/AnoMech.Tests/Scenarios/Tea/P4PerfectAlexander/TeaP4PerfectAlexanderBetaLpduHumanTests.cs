using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP4BetaRole;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using Human = AnoMech.Tests.TeaP4PerfectAlexanderHuman;
using Plan = AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPlan;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The beta part, from a start at Beta, with the player's seat a human from the first frame (TeaP4PerfectAlexanderHuman
// has how it plays). The roles are the toolbox's deal unless a case names another: MT the dark long, OT the light Shared
// Sentence, H1 the dark beacon, H2 the light short, M1 the light beacon, M2 the light long, R1 the dark short and R2 the
// dark nothing. Run k of a case takes the spread on even runs and the stack on odd ones, the north-north-west clone
// staying on runs 0 and 1 and the north-north-east one on runs 2 and 3, and the jumpers west to east by turns as the
// Radiant one, unless the case pins them.
//
// Nobody may die where the human plays the strat in any role, nor where it stands where the rules leave room. The
// cases a rule of the fight kills are each their own test and say who dies of what, and when; a death freezes the run
// 5 s later, so each lists the deaths up to then.
public class TeaP4PerfectAlexanderBetaLpduHumanTests
{
    // HumanSeeds asks for more, as SunnySeeds does for the soak.
    private const int UsualSeeds = 4;
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static IEnumerable<(int Seed, int Run)> Seeds => Enumerable.Range(1, HumanSeeds).Select(i => (29 * i, i - 1));

    private const float DarkStruck = 54.91f;
    private const float JJumpsLand = 58.29f;
    private const float Reprobation = 64.41f;
    private const float RadiantSacrament = 69.31f;
    private const float TheTimelineEnds = 75.0f;
    private const float TheWholeRunEnds = 58.84f + 74.96f + TheTimelineEnds;
    private const float AtItsTime = 0.1f;
    private const float TheMiddleWithin = 0.5f;
    private const float ARadiantDeathShowsWithin = 1.1f;
    private static float PlaintsDeathsShow => 57.30f + TeaPlaintRules.DeathShowsAfter;

    private const float NorthNorthWest = 337.5f, NorthNorthEast = 22.5f;

    private static readonly Vector2 TheDot = Plan.BetaSpotOf(LightBeacon);
    private static readonly Vector2 WaymarkTwo = Plan.BetaSpotOf(DarkBeacon);
    private static readonly Vector2 TheMiddle = Plan.BetaSpotOf(LightShort, TeaP4OpticalSightKind.Spread);
    private static readonly Vector2 TheLightStack = Plan.BetaSpotOf(LightBeacon, TeaP4OpticalSightKind.Stack);
    private static readonly Vector2 TheDarkStack = Plan.BetaSpotOf(DarkBeacon, TeaP4OpticalSightKind.Stack);

    internal static readonly IReadOnlyDictionary<TeaP4BetaRole, PartyRole> TheToolboxsDeal = new Dictionary<TeaP4BetaRole, PartyRole>
    {
        [DarkLong] = MainTank, [LightSharedSentence] = OffTank, [DarkBeacon] = RegenHealer, [LightShort] = ShieldHealer,
        [LightBeacon] = MeleeDpsA, [LightLong] = MeleeDpsB, [DarkShort] = PhysRangedDps, [DarkNothing] = CasterDps,
    };

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    // -- The rolls --

    private sealed record Roll(TeaP4OpticalSightKind Sight, float NorthClone, float Jumper)
    {
        public override string ToString() => $"{Sight}, the {(NorthClone == NorthNorthWest ? "NNW" : "NNE")} clone staying, Radiant from {Jumper}";
    }

    private static Roll RollOf(int run, TeaP4OpticalSightKind? sight = null, float? northClone = null, float? jumper = null)
    {
        var north = northClone ?? (run / 2 % 2 == 0 ? NorthNorthWest : NorthNorthEast);
        return new Roll(sight ?? (run % 2 == 0 ? TeaP4OpticalSightKind.Spread : TeaP4OpticalSightKind.Stack), north,
            jumper ?? TeaP4Clones.Jumpers(north)[run % 3]);
    }

    private static IReadOnlyList<PartyRole> InSlotOrder(IReadOnlyDictionary<TeaP4BetaRole, PartyRole> deal)
        => Enumerable.Range(0, PerRole.All.Length).Select(slot => deal[TeaP4PerfectAlexanderState.BetaRoleOfSlot(slot)]).ToList();

    private static void Pin(TeaP4PerfectAlexanderStateOverrides o, IReadOnlyDictionary<TeaP4BetaRole, PartyRole> deal, Roll roll)
    {
        o.BetaOrderPin = InSlotOrder(deal);
        o.BetaOpticalSight = roll.Sight;
        o.BetaNorthClone = roll.NorthClone;
        o.BetaRadiantJumper = roll.Jumper;
    }

    // -- Playing the strat --

    private static IEnumerable<TestCaseData> EveryRole()
        => from role in Enum.GetValues<TeaP4BetaRole>()
           from pace in Enum.GetValues<TeaP4HumanPace>()
           from late in new[] { 0f, 0.25f, 0.5f }
           select new TestCaseData(role, pace, late).SetName($"{{m}}({role}, {pace}, {Secs(late)}s late)");

    [TestCaseSource(nameof(EveryRole))]
    public void AHumanPlayingTheStratInAnyRoleLosesNobody(TeaP4BetaRole role, TeaP4HumanPace pace, float late)
        => NobodyDies(new TeaP4PerfectAlexanderHumanPlay(TheToolboxsDeal[role], pace, late), TheToolboxsDeal, k => RollOf(k));

    // -- The middle trade --

    // Four deals that put the light short on a seat the middle trades: the healer on the middle, and the light short it
    // trades with.
    private static readonly Dictionary<string, (IReadOnlyDictionary<TeaP4BetaRole, PartyRole> Deal, PartyRole Middle, PartyRole Traded)> Trades = new()
    {
        ["D1, a damage dealer traded"] = (new Dictionary<TeaP4BetaRole, PartyRole>
        {
            [DarkLong] = MainTank, [LightLong] = OffTank, [DarkBeacon] = RegenHealer, [LightSharedSentence] = ShieldHealer,
            [LightShort] = MeleeDpsA, [LightBeacon] = MeleeDpsB, [DarkShort] = PhysRangedDps, [DarkNothing] = CasterDps,
        }, ShieldHealer, MeleeDpsA),
        ["D2, a healer traded off"] = (new Dictionary<TeaP4BetaRole, PartyRole>
        {
            [DarkLong] = MainTank, [LightSharedSentence] = OffTank, [LightShort] = RegenHealer, [LightLong] = ShieldHealer,
            [LightBeacon] = MeleeDpsA, [DarkBeacon] = MeleeDpsB, [DarkShort] = PhysRangedDps, [DarkNothing] = CasterDps,
        }, ShieldHealer, RegenHealer),
        ["D3, the regen healer on the middle"] = (new Dictionary<TeaP4BetaRole, PartyRole>
        {
            [DarkLong] = MainTank, [LightLong] = OffTank, [LightSharedSentence] = RegenHealer, [DarkBeacon] = ShieldHealer,
            [LightBeacon] = MeleeDpsA, [DarkShort] = MeleeDpsB, [LightShort] = PhysRangedDps, [DarkNothing] = CasterDps,
        }, RegenHealer, PhysRangedDps),
        ["D4, a dark on the middle and a tank traded"] = (new Dictionary<TeaP4BetaRole, PartyRole>
        {
            [LightBeacon] = MainTank, [LightShort] = OffTank, [DarkNothing] = RegenHealer, [DarkShort] = ShieldHealer,
            [LightSharedSentence] = MeleeDpsA, [DarkBeacon] = MeleeDpsB, [DarkLong] = PhysRangedDps, [LightLong] = CasterDps,
        }, ShieldHealer, OffTank),
    };

    private static IEnumerable<TestCaseData> EveryTrade()
        => from trade in Trades.Keys
           from middle in new[] { true, false }
           from pace in Enum.GetValues<TeaP4HumanPace>()
           from late in new[] { 0f, 0.25f, 0.5f }
           select new TestCaseData(trade, middle, pace, late)
               .SetName($"{{m}}({trade}, {(middle ? "the middle" : "the traded light short")}, {pace}, {Secs(late)}s late)");

    [TestCaseSource(nameof(EveryTrade))]
    public void AHumanOnEitherSideOfTheMiddleTradeLosesNobody(string trade, bool middle, TeaP4HumanPace pace, float late)
    {
        var (deal, onTheMiddle, traded) = Trades[trade];
        Assert.That(Plan.SpreadMiddle(deal.ToDictionary(pair => pair.Value, pair => pair.Key)), Is.EqualTo(onTheMiddle));
        NobodyDies(new TeaP4PerfectAlexanderHumanPlay(middle ? onTheMiddle : traded, pace, late), deal, k => RollOf(k, TeaP4OpticalSightKind.Spread),
            onTheMiddle);
    }

    // -- Where the rules leave room --

    private static readonly float[] EightBearings = [0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f];
    private static readonly float[] FourBearings = [0f, 90f, 180f, 270f];

    private static Vector2 Off(float yalms, float bearing) => Stage.OnBearing(yalms, bearing);

    private static IEnumerable<(string Name, TeaP4BetaRole Role, TeaP4HumanStance Stance, TeaP4OpticalSightKind? Sight, float? Jumper)> Room()
    {
        foreach (var beacon in new[] { LightBeacon, DarkBeacon })
        foreach (var bearing in EightBearings)
            yield return ($"the {beacon} a yalm off its spot on {bearing}", beacon, new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + Off(1f, bearing) }, null, null);
        yield return ("the dark beacon at the east wall before the march", DarkBeacon,
            new TeaP4HumanStance { BeforeTheBetaMarch = _ => Plan.BetaBaits[DarkBeacon] }, null, null);
        foreach (var follower in new[] { LightLong, LightShort, LightSharedSentence })
        foreach (var bearing in FourBearings)
            yield return ($"the {follower} a yalm off its spot on {bearing}", follower, new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + Off(1f, bearing) }, null, null);
        foreach (var bearing in EightBearings)
            yield return ($"the dark nothing 0.6 y off its spot on {bearing}", DarkNothing, new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + Off(0.6f, bearing) }, null, null);
        foreach (var bearing in EightBearings)
            yield return ($"the dark long 0.3 y off its spot on {bearing}", DarkLong, new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + Off(0.3f, bearing) }, null, null);
        yield return ("the dark long 0.5 y off its spot on 135", DarkLong, new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + Off(0.5f, 135f) }, null, null);
        foreach (var bearing in EightBearings)
            yield return ($"the dark short 0.3 y off its spot on {bearing}", DarkShort, new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + Off(0.3f, bearing) }, null, null);
        foreach (var baiter in Plan.BetaBaits.Keys)
        {
            yield return ($"the {baiter} baiting a yalm in from its wall", baiter, new TeaP4HumanStance { AsTheBetaMarchEnds = spots => spots.Bait * (1f - 1f / spots.Bait!.Value.Length()) }, null, null);
            foreach (var along in new[] { -2f, 2f })
                yield return ($"the {baiter} baiting {along} y along its wall", baiter, new TeaP4HumanStance { AsTheBetaMarchEnds = spots => AlongTheWall(spots.Bait!.Value, along) }, null, null);
        }
        yield return ("the dark beacon staying on waymark 2 for the jumps", DarkBeacon, new TeaP4HumanStance { AsTheBetaMarchEnds = _ => null }, null, null);
        yield return ("the dark long baiting only after the Plaints", DarkLong, new TeaP4HumanStance { AfterThePlaints = true }, null, null);
        yield return ("the dark long never baiting", DarkLong, new TeaP4HumanStance { AsTheBetaMarchEnds = _ => null }, null, null);
        yield return ("the dark short in the light stack", DarkShort, new TeaP4HumanStance { AsTheJJumpsLand = _ => TheLightStack }, TeaP4OpticalSightKind.Stack, null);
        yield return ("the light Shared Sentence in the dark stack", LightSharedSentence, new TeaP4HumanStance { AsTheJJumpsLand = _ => TheDarkStack }, TeaP4OpticalSightKind.Stack, null);
        yield return ("the light beacon standing still on the dot for the stack", LightBeacon, new TeaP4HumanStance { AsTheJJumpsLand = _ => null }, TeaP4OpticalSightKind.Stack, null);
        yield return ("the dark beacon standing still at the east wall for the stack", DarkBeacon, new TeaP4HumanStance { AsTheJJumpsLand = _ => null }, TeaP4OpticalSightKind.Stack, null);
        foreach (var beacon in new[] { LightBeacon, DarkBeacon })
        {
            foreach (var setsOffLate in new[] { 0.75f, 1f, 1.5f })
                yield return ($"the {beacon} leaving for its stack {Secs(setsOffLate)} s late", beacon, new TeaP4HumanStance { SightLate = setsOffLate - 0.25f },
                    TeaP4OpticalSightKind.Stack, null);
            var away = Vector2.Normalize(Plan.BetaSpotOf(beacon, TeaP4OpticalSightKind.Stack) - Plan.BetaSpotOf(beacon == LightBeacon ? DarkBeacon : LightBeacon, TeaP4OpticalSightKind.Stack));
            foreach (var (way, step) in new[] { ("away from the other", away), ("aside", new Vector2(-away.Y, away.X)) })
                yield return ($"the {beacon} stepping 4 y off its stack {way} and back", beacon,
                    new TeaP4HumanStance { AsTheJJumpsLand = spots => spots.Stack + 4f * step, BackToItsSightSpotAfter = 2.5f }, TeaP4OpticalSightKind.Stack, null);
        }
        foreach (var south in new[] { 1.5f, 1.8f, 2f })
            yield return ($"the light beacon {Secs(south)} y south of the dot before the march", LightBeacon,
                new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + Off(south, 180f) }, null, null);
        yield return ("Radiant east, the dark beacon walking from its spread spot a quarter second late", DarkBeacon, new TeaP4HumanStance { RadiantLate = 0.25f, WalksToRadiantSacrament = true }, TeaP4OpticalSightKind.Spread, 292.5f);
        yield return ("Radiant west, the dark beacon walking from its spread spot a quarter second late", DarkBeacon, new TeaP4HumanStance { RadiantLate = 0.25f, WalksToRadiantSacrament = true }, TeaP4OpticalSightKind.Spread, 67.5f);
    }

    private static IEnumerable<TestCaseData> EveryWayTheRulesAllow()
        => Room().Select(way => new TestCaseData(way.Name).SetName($"{{m}}({way.Name})"));

    // Walking, a quarter second late, but where a case says.
    [TestCaseSource(nameof(EveryWayTheRulesAllow))]
    public void AHumanStandingWhereTheRulesLeaveRoomLosesNobody(string name)
    {
        var (_, role, stance, sight, jumper) = Room().Single(way => way.Name == name);
        var late = stance.RadiantLate > 0f ? 0f : 0.25f;
        NobodyDies(new TeaP4PerfectAlexanderHumanPlay(TheToolboxsDeal[role], TeaP4HumanPace.Walk, late) { Stance = stance }, TheToolboxsDeal,
            k => jumper is { } radiant ? RollOf(k, sight, radiant is 292.5f ? NorthNorthEast : NorthNorthWest, radiant) : RollOf(k, sight));
    }

    // Each side's jumper lands on its baiter, west, south or east.
    private static readonly Dictionary<TeaP4RadiantSide, TeaP4BetaRole> TheBaiterEachSidesJumperLandsOn = new()
    {
        [TeaP4RadiantSide.West] = DarkNothing, [TeaP4RadiantSide.South] = DarkLong, [TeaP4RadiantSide.East] = DarkBeacon,
    };

    private static Vector2 TheRadiantPointOn(TeaP4RadiantSide side)
    {
        var landed = Plan.BetaBaits[TheBaiterEachSidesJumperLandsOn[side]];
        return MathF.Min(landed.Length() - 1f, 16.5f) * Vector2.Normalize(landed);
    }

    private static IEnumerable<TestCaseData> EveryWalkToRadiantSacramentOfTwentyYalmsOrMore()
        => from side in Enum.GetValues<TeaP4RadiantSide>()
           from role in Enum.GetValues<TeaP4BetaRole>()
           from sight in Enum.GetValues<TeaP4OpticalSightKind>()
           where Vector2.Distance(Plan.BetaSpotOf(role, sight), TheRadiantPointOn(side)) >= 20f
           from late in new[] { 0f, 0.25f }
           select new TestCaseData(side, role, sight, late).SetName($"{{m}}(Radiant {side}, the {role} from its {sight} spot, {Secs(late)}s late)");

    // A human that walks where the bots sprint, from its spread or stack spot 20 y and more from the Radiant point.
    [TestCaseSource(nameof(EveryWalkToRadiantSacramentOfTwentyYalmsOrMore))]
    public void AHumanWalkingToRadiantSacramentHoweverFarLosesNobody(TeaP4RadiantSide side, TeaP4BetaRole role, TeaP4OpticalSightKind sight, float late)
    {
        var north = side == TeaP4RadiantSide.East ? NorthNorthEast : NorthNorthWest;
        NobodyDies(new TeaP4PerfectAlexanderHumanPlay(TheToolboxsDeal[role], TeaP4HumanPace.Walk, late) { Stance = new TeaP4HumanStance { WalksToRadiantSacrament = true } },
            TheToolboxsDeal, k => RollOf(k, sight, north, TeaP4PerfectAlexanderState.RadiantJumperOn(side, north)));
    }

    // The healer the middle names, the light Shared Sentence of the 11a deal, taking it.
    [Test]
    public void AHealerTheMiddleNamesTakingItLosesNobody()
        => NobodyDies(new TeaP4PerfectAlexanderHumanPlay(ShieldHealer, TeaP4HumanPace.Walk, 0.25f), TheElevenADeal, k => RollOf(k, TeaP4OpticalSightKind.Spread), ShieldHealer);

    private static readonly IReadOnlyDictionary<TeaP4BetaRole, PartyRole> TheElevenADeal = new Dictionary<TeaP4BetaRole, PartyRole>
    {
        [DarkLong] = MainTank, [LightShort] = OffTank, [DarkBeacon] = RegenHealer, [LightSharedSentence] = ShieldHealer,
        [LightBeacon] = MeleeDpsA, [LightLong] = MeleeDpsB, [DarkShort] = PhysRangedDps, [DarkNothing] = CasterDps,
    };

    // -- The whole run --

    // The Final Word and alpha played on into beta, on the seed's own rolls, the human on its spots.
    [TestCaseSource(typeof(PerRole), nameof(PerRole.All))]
    public void AHumanPlayingFromTheStartIntoBetaLosesNobody(PartyRole seat)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, _) in Seeds)
        {
            var (run, human) = Human.Play(new TeaP4PerfectAlexanderHumanPlay(seat, TeaP4HumanPace.Walk, 0f), seed, first: FinalWord, last: Beta);
            runs.Add($"seed {seed}, {seat}", run,
                Faults(run, human, TheWholeRunEnds, Human.EveryCue.Concat(Human.EveryAlphaCue).Concat(Human.EveryBetaCue)));
        }

        runs.AssertNoneLostBut();
    }

    // -- Before the march --

    // Pushed away from its beacon as the slide eases out, it crosses the rim before the strike at 54.91 would take it.
    [Test]
    public void ADarkShortWaitingOnItsUptimeSpotIsPushedPastTheRimAndTakesTheLightShortWithIt()
        => Loses(DarkShort, new TeaP4HumanStance { BeforeTheBetaMarch = _ => Stage.UptimeLayout[PhysRangedDps] },
            [PastTheRim(PhysRangedDps), HouseArrest(ShieldHealer)]);

    [Test]
    public void ALightSharedSentenceWaitingByTheMiddleMarchesIntoItsBeacon()
        => Loses(LightSharedSentence, new TeaP4HumanStance { BeforeTheBetaMarch = _ => new Vector2(-3.1f, 3.1f) }, [Touched(OffTank)]);

    // The run freezes 5 s after the dark long falls, before the baiter's death shows, so its two landings are read off the
    // clones.
    [TestCase(NorthNorthWest, CasterDps)]
    [TestCase(NorthNorthEast, RegenHealer)]
    public void ADarkLongSouthOfWaymarkTwoIsPushedPastTheRimAndLeavesTwoJJumpsOnABaiter(float northClone, PartyRole twice)
        => Loses(DarkLong, new TeaP4HumanStance { BeforeTheBetaMarch = _ => WaymarkTwo + Off(3.4f, 200f) }, [PastTheRim(MainTank)], twoLandOn: twice,
            northClone: northClone);

    // Past the rim at 53.03, walking its march, so the run freezes on the frame the light short's House Arrest death shows.
    [Test]
    public void ADarkShortNorthOfWaymarkTwoIsPushedPastTheRim()
        => Loses(DarkShort, new TeaP4HumanStance { BeforeTheBetaMarch = _ => WaymarkTwo + Off(3.4f, 0f) }, [PastTheRim(PhysRangedDps)],
            mayAlsoLose: [HouseArrest(ShieldHealer)]);

    [Test]
    public void ADarkShortWestNorthWestOfWaymarkTwoPullsHouseArrestApart()
        => Loses(DarkShort, new TeaP4HumanStance { BeforeTheBetaMarch = _ => WaymarkTwo + Off(3.4f, 290f) }, [HouseArrest(PhysRangedDps), HouseArrest(ShieldHealer)]);

    // The three falls then leave their partners judged where the three fell and the J Jumps short of a light baiter: the
    // dark long about 30 y from where the light long fell, the dark short about 5 y from where the light short did, and the
    // dark nothing or the dark beacon taking two J Jumps, each as the rolls and the bots' jitter have it.
    [Test]
    public void ALightBeaconOnWaymarkAMarchesItsThreeFollowersIntoIt()
        => Loses(LightBeacon, new TeaP4HumanStance { BeforeTheBetaMarch = _ => new Vector2(0f, -13.3f) }, [Touched(MeleeDpsB), Touched(ShieldHealer), Touched(OffTank)],
            mayAlsoLose: [RestrainingOrder(MainTank), HouseArrest(PhysRangedDps), TwoJJumps(CasterDps), TwoJJumps(RegenHealer)]);

    [Test]
    public void ADarkBeaconOnWaymarkOneThatStaysPullsHouseArrestApartAndLeavesTwoJJumpsOnTheDarkLong()
        => Loses(DarkBeacon, new TeaP4HumanStance { BeforeTheBetaMarch = _ => new Vector2(7.4f, -0.1f), AsTheBetaMarchEnds = _ => null },
            [HouseArrest(PhysRangedDps), HouseArrest(ShieldHealer), TwoJJumps(MainTank)]);

    [Test]
    public void ALightLongTwoYalmsTowardItsBeaconMarchesIntoIt()
        => Loses(LightLong, new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + 2f * Vector2.Normalize(TheDot - spot) }, [Touched(MeleeDpsB)]);

    // Past the light followers' 2 y they keep their own spots: from about 2.5 y the march takes the light Shared Sentence
    // into it, and from about 3 y the other two now and then, each as its jitter has it.
    [Test]
    public void ALightBeaconThreeYalmsSouthOfTheDotMarchesTheLightSharedSentenceIntoIt()
        => Loses(LightBeacon, new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + Off(3f, 180f) }, [Touched(OffTank)],
            mayAlsoLose: [Touched(ShieldHealer), Touched(MeleeDpsB)]);

    // The run freezes 5 s after the dark long falls, before the baiter's death shows, so its two landings are read off the
    // clones.
    [TestCase(NorthNorthWest, CasterDps)]
    [TestCase(NorthNorthEast, RegenHealer)]
    public void ADarkLongAYalmSouthEastOfItsSpotIsPushedPastTheRimAndLeavesTwoJJumpsOnABaiter(float northClone, PartyRole twice)
        => Loses(DarkLong, new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + Off(1f, 135f) }, [PastTheRim(MainTank)], twoLandOn: twice,
            northClone: northClone);

    [Test]
    public void ADarkNothingAYalmOutwardOfItsSpotIsStruckAndLeavesTwoJJumpsOnTheDarkLong()
        => Loses(DarkNothing, new TeaP4HumanStance { BeforeTheBetaMarch = spot => spot + Off(1f, 258.7f) }, [Struck(CasterDps), TwoJJumps(MainTank)]);

    // -- As the march ends --

    [Test]
    public void ADarkNothingWalkingIntoTheMiddleInsteadOfBaitingLeavesTwoJJumpsOnTheDarkLong()
        => Loses(DarkNothing, new TeaP4HumanStance { AsTheBetaMarchEnds = _ => Vector2.Zero }, [TwoJJumps(MainTank)]);

    [Test]
    public void ALightShortLeavingForTheMiddleAsTheMarchEndsPullsHouseArrestApart()
        => Loses(LightShort, new TeaP4HumanStance { AsTheBetaMarchEnds = _ => TheMiddle }, [HouseArrest(PhysRangedDps), HouseArrest(ShieldHealer)]);

    [TestCase(NorthNorthWest, CasterDps)]
    [TestCase(NorthNorthEast, RegenHealer)]
    public void ALightLongLeavingForItsSpreadSpotAsTheMarchEndsHoldsRestrainingOrderTooCloseAndLeavesTwoJJumpsOnABaiter(float northClone, PartyRole twice)
        => Loses(LightLong, new TeaP4HumanStance { AsTheBetaMarchEnds = spots => spots.Spread },
            [RestrainingOrder(MainTank), RestrainingOrder(MeleeDpsB), TwoJJumps(twice)], northClone: northClone, sight: TeaP4OpticalSightKind.Spread);

    [Test]
    public void ALightSharedSentenceLeavingForItsSpreadSpotAsTheMarchEndsTakesItAlone()
        => Loses(LightSharedSentence, new TeaP4HumanStance { AsTheBetaMarchEnds = spots => spots.Spread }, [SharedSentence(OffTank)], sight: TeaP4OpticalSightKind.Spread);

    [Test]
    public void ADarkShortLeavingForTheStackAsTheMarchEndsPullsHouseArrestApart()
        => Loses(DarkShort, new TeaP4HumanStance { AsTheBetaMarchEnds = _ => TheDarkStack }, [HouseArrest(PhysRangedDps), HouseArrest(ShieldHealer)],
            sight: TeaP4OpticalSightKind.Stack);

    // -- Optical Sight --

    [Test]
    public void AHealerTheMiddleNamesStayingOnItsOwnSpreadSpotSharesAReprobationWithTheLightShort()
        => Loses(LightSharedSentence, new TeaP4HumanStance { AsTheJJumpsLand = spots => Plan.BetaSpotOf(spots.Role, TeaP4OpticalSightKind.Spread) },
            [InAnotherSpread(ShieldHealer), InAnotherSpread(OffTank)], sight: TeaP4OpticalSightKind.Spread, deal: TheElevenADeal);

    [Test]
    public void ALightBeaconWalkingIntoTheDarkStackKillsBothStacks()
        => Loses(LightBeacon, new TeaP4HumanStance { AsTheJJumpsLand = _ => TheDarkStack },
            [InBothStacks(MeleeDpsA), InBothStacks(MainTank), InBothStacks(RegenHealer), InBothStacks(PhysRangedDps), InBothStacks(CasterDps)],
            sight: TeaP4OpticalSightKind.Stack);

    [Test]
    public void ALightSharedSentenceOnTheLightStacksSpotInASpreadSharesAReprobationWithTheLightBeacon()
        => Loses(LightSharedSentence, new TeaP4HumanStance { AsTheJJumpsLand = _ => TheLightStack }, [InAnotherSpread(OffTank), InAnotherSpread(MeleeDpsA)],
            sight: TeaP4OpticalSightKind.Spread);

    // -- Radiant Sacrament --

    [Test]
    public void ALightLongGoingToTheSouthSideWithRadiantWestDiesAlone()
        => Loses(LightLong, new TeaP4HumanStance { ForRadiantSacrament = _ => ARadiantPointOff(DarkLong) }, [OutsideRadiant(MeleeDpsB)],
            northClone: NorthNorthWest, jumper: 67.5f);

    [Test]
    public void ADarkNothingStayingOnItsSpreadSpotWithRadiantEastDiesAlone()
        => Loses(DarkNothing, new TeaP4HumanStance { ForRadiantSacrament = _ => null }, [OutsideRadiant(CasterDps)],
            sight: TeaP4OpticalSightKind.Spread, northClone: NorthNorthEast, jumper: 337.5f);

    [Test]
    public void ADarkBeaconWalkingFromItsSpreadSpotHalfASecondLateWithRadiantWestDiesAlone()
        => Loses(DarkBeacon, new TeaP4HumanStance { RadiantLate = 0.5f, WalksToRadiantSacrament = true }, [OutsideRadiant(RegenHealer)],
            sight: TeaP4OpticalSightKind.Spread, northClone: NorthNorthWest, jumper: 67.5f);

    // -- Running the cases --

    private static Vector2 ARadiantPointOff(TeaP4BetaRole baiter)
    {
        var bait = Plan.BetaBaits[baiter];
        return (bait.Length() - Stage.RadiantPointIn) * Vector2.Normalize(bait);
    }

    // `yalms` clockwise along the circle its wall spot stands on.
    private static Vector2 AlongTheWall(Vector2 spot, float yalms)
    {
        var radius = spot.Length();
        var bearing = MathF.Atan2(spot.X, -spot.Y) * 180f / MathF.PI + yalms / radius * 180f / MathF.PI;
        return Stage.OnBearing(radius, bearing);
    }

    private static void NobodyDies(TeaP4PerfectAlexanderHumanPlay play, IReadOnlyDictionary<TeaP4BetaRole, PartyRole> deal, Func<int, Roll> rollOf,
        PartyRole? onTheMiddle = null)
    {
        var runs = new TeaP1HumanRuns();
        var role = deal.Single(pair => pair.Value == play.Seat).Key;
        foreach (var (seed, k) in Seeds)
        {
            var roll = rollOf(k);
            Vector2? middle = null;
            var (run, human) = Human.Play(play, seed, o => Pin(o, deal, roll), first: Beta, probe: p =>
            {
                if (onTheMiddle is { } seat && p.Crossed(Reprobation - 0.02f) && p.Member(seat) is { } member) middle = Stage.Flat(member.Position);
            });
            var faults = Faults(run, human, TheTimelineEnds, Human.EveryBetaCue).ToList();
            if (human.BetaRole != role) faults.Add($"it read its role as {human.BetaRole?.ToString() ?? "nothing"}, not {role}");
            if (onTheMiddle is { } its && !(middle is { } stood && Vector2.Distance(stood, TheMiddle) <= TheMiddleWithin))
                faults.Add($"{its} stood on {middle?.ToString() ?? "nothing"} as Reprobation went out, not within {TheMiddleWithin} y of the middle");
            runs.Add($"seed {seed}, {play.Seat} the {role}, {roll}, {play.Pace} {Secs(play.Late)}s late", run, faults);
        }

        runs.AssertNoneLostBut();
    }

    private sealed record Expected(PartyRole Seat, uint? ActionId, string Because, float From, float Until)
    {
        public override string ToString() => $"{Seat} of {Because} ({ActionId}) at {Secs(From)} to {Secs(Until)}";
    }

    private static Expected At(PartyRole seat, uint? actionId, string because, float at) => new(seat, actionId, because, at - AtItsTime, at + AtItsTime);

    private static Expected Struck(PartyRole seat) => At(seat, P4ActionId.DivineRetributionDark, TeaP4March.TooFarFromItsDarkBeacon, DarkStruck);

    private static Expected Touched(PartyRole seat) => new(seat, P4ActionId.DivineRetributionLight, TeaP4March.TouchedItsLightBeacon, 51.19f, 55.19f);

    private static Expected PastTheRim(PartyRole seat) => new(seat, null, TeaZone.WentPastTheRim, 51.19f, 55.19f);

    private static Expected HouseArrest(PartyRole seat) => At(seat, TeaPlaintIds.Surety, TeaPlaints.HouseArrestPulledApart, PlaintsDeathsShow);

    private static Expected RestrainingOrder(PartyRole seat) => At(seat, TeaPlaintIds.Surety, TeaPlaints.RestrainingOrderHeldTooClose, PlaintsDeathsShow);

    private static Expected SharedSentence(PartyRole seat) => At(seat, TeaPlaintIds.Solidarity, TeaPlaints.SharedSentenceTooFew, PlaintsDeathsShow);

    private static Expected TwoJJumps(PartyRole seat) => At(seat, P4ActionId.JJump, TeaP4Clones.TwoJJumpsOnOne, JJumpsLand + P4Duration.JJumpDeathShowsAfter);

    private static Expected InAnotherSpread(PartyRole seat) => At(seat, P4ActionId.IndividualReprobation, TeaP4OpticalSight.InAnotherSpread, Reprobation);

    private static Expected InBothStacks(PartyRole seat) => At(seat, P4ActionId.CollectiveReprobation, TeaP4OpticalSight.InBothStacks, Reprobation);

    private static Expected OutsideRadiant(PartyRole seat)
        => new(seat, P4ActionId.RadiantSacrament, TeaP4Actions.OutsideRadiantSacrament, RadiantSacrament, RadiantSacrament + ARadiantDeathShowsWithin);

    // Each run loses exactly the deaths `expected` names, each of its reason, in its window; the human, walking on time,
    // plays the role in the deal's seat.
    private static void Loses(TeaP4BetaRole role, TeaP4HumanStance stance, Expected[] expected, TeaP4OpticalSightKind? sight = null,
        float? northClone = null, float? jumper = null, IReadOnlyDictionary<TeaP4BetaRole, PartyRole>? deal = null, Expected[]? mayAlsoLose = null,
        PartyRole? twoLandOn = null)
    {
        deal ??= TheToolboxsDeal;
        var seat = deal[role];
        var problems = new List<string>();
        var runs = 0;
        foreach (var (seed, k) in Seeds)
        {
            var roll = RollOf(k, sight, northClone, jumper);
            int? landings = null;
            var (run, human) = Human.Play(new TeaP4PerfectAlexanderHumanPlay(seat, TeaP4HumanPace.Walk, 0f) { Stance = stance }, seed,
                o => Pin(o, deal, roll), mayLose: true, first: Beta, probe: p =>
                {
                    if (twoLandOn is { } on && p.Crossed(JJumpsLand + 0.02f) && p.Member(on) is { } member)
                        landings = TeaP4Clones.Jumpers(roll.NorthClone).Count(bearing => Stage.Fight(p).Clones.On(bearing) is { } clone
                            && Vector2.Distance(Stage.Flat(clone.Position), Stage.Flat(member.Position)) < 0.1f);
                });
            runs++;
            var context = $"seed {seed}, {seat} the {role}, {roll}";
            problems.AddRange(Lost(run, expected, mayAlsoLose ?? []).Select(problem => $"{context}: {problem}"));
            if (twoLandOn is { } twice && landings != 2) problems.Add($"{context}: {landings?.ToString() ?? "no"} J Jumps landed on {twice}, not two");
            if (human.BetaRole != role) problems.Add($"{context}: it read its role as {human.BetaRole?.ToString() ?? "nothing"}, not {role}");
        }

        TestContext.Out.WriteLine($"{runs} runs");
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // Each of `deaths` must come, any of `mayAlso` may, and nobody else may die.
    private static IEnumerable<string> Lost(ScenarioRun run, Expected[] deaths, Expected[] mayAlso)
    {
        if (run.Failure is not null)
        {
            yield return run.ToString();
            yield break;
        }
        var died = string.Join("; ", run.Deaths.Select(death => $"{death.Role} at {Secs(death.Time)} of {TeaP4OrdainedTests.Reason(death.Cause)} ({death.ActionId})"));
        var seats = run.Deaths.Select(death => death.Role).ToList();
        if (seats.Count != seats.Distinct().Count() || deaths.Any(death => !seats.Contains(death.Seat))
            || seats.Any(seat => !deaths.Concat(mayAlso).Any(death => death.Seat == seat)))
        {
            var perhaps = mayAlso.Length > 0 ? $" and perhaps {string.Join(", ", mayAlso.Select(death => death.Seat))}" : "";
            yield return $"not {string.Join(", ", deaths.Select(death => death.Seat))}{perhaps} alone died: {died}";
            yield break;
        }
        foreach (var expected in deaths.Concat(mayAlso).Where(expected => seats.Contains(expected.Seat)))
        {
            var death = run.Deaths.Single(d => d.Role == expected.Seat);
            if (TeaP4OrdainedTests.Reason(death.Cause) != expected.Because || death.Time < expected.From || death.Time > expected.Until
                || (expected.ActionId is { } id && death.ActionId != id))
                yield return $"{expected.Seat} died at {Secs(death.Time)} of {TeaP4OrdainedTests.Reason(death.Cause)} ({death.ActionId}), not {expected}: {died}";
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
}
