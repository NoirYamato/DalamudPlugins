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
using Fight = AnoMech.Scenarios.Tea.TeaP2BruteJusticeAndCruiseChaser;
using Human = AnoMech.Tests.TeaP2BjccHuman;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Verdict part with the player's seat a human from the first frame (TeaP2BjccHuman has how it plays), from a start
// there, everyone where Missile Command leaves them, to the part's end at 60.1: the second stacks, the drag and the turn,
// Flarethrower and the shield, the third pass and stacks, the park, the line-up and Gavel.
//
// At either pace and up to half a second late, on its spots or a yalm off them toward a rule's edge, nobody may die; nor
// where a seat plays the part another way the rules allow. A mistake that kills is its own test, saying who dies of what,
// scripted a yalm or more inside the rule it shows. A colour an earlier part lost is paid for at Gavel and nowhere
// before: each such case plays the earlier part's mistake and this part's spots after it, and everyone dies at Gavel.
public class TeaP2BjccVerdictLpduHumanTests
{
    // Each run plays the next of the spots Missile Command leaves Brute Justice on and both groups by turns, the drag
    // rolls among the first four; the debuffs, the Final Judgments and whom the waters move to are the seed's, each case's
    // seeds its own. HumanSeeds asks for more, as SunnySeeds does for the soak.
    private const int UsualSeeds = 4;
    private static int SeedCount => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static readonly float[] ReactionTimes = [0f, 0.25f, 0.5f];
    private static readonly TeaP2HumanPace[] Paces = Enum.GetValues<TeaP2HumanPace>();
    private static readonly TeaP2ChakramAxis[] Axes = Enum.GetValues<TeaP2ChakramAxis>();
    private static readonly PartyRole[] DamageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static readonly Stage ThePart = new() { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict };

    // Where Missile Command leaves Brute Justice: the off tank's ice on each axis, two of which stand him within 12 y of
    // where the second tornado rises, and the main tank's ice on any.
    private static readonly (PartyRole IceOn, TeaP2ChakramAxis? Axis)[] BruteJusticeSpots =
    [
        (OffTank, TeaP2ChakramAxis.NorthSouth), (MainTank, null), (OffTank, TeaP2ChakramAxis.NortheastSouthwest), (OffTank, TeaP2ChakramAxis.SoutheastNorthwest),
        (OffTank, TeaP2ChakramAxis.EastWest),
    ];
    private static readonly (PartyRole, TeaP2ChakramAxis?)[] TheDragRolls = [(OffTank, TeaP2ChakramAxis.NorthSouth), (OffTank, TeaP2ChakramAxis.SoutheastNorthwest)];
    private static readonly (PartyRole, TeaP2ChakramAxis?)[] FarFromTheTornado = [(MainTank, null), (OffTank, TeaP2ChakramAxis.NortheastSouthwest)];
    private static readonly (PartyRole, TeaP2ChakramAxis?)[] NoDragRolls =
        [(MainTank, null), (OffTank, TeaP2ChakramAxis.NortheastSouthwest), (OffTank, TeaP2ChakramAxis.EastWest)];

    // The part's clock: the second stacks, tornado 2's first Drainage, the flood from an unburnt tornado, Whirlwind's end
    // with the shield standing, the third stacks, tornado 3's first two Drainages, Propeller Wind's and Gavel's bars ending,
    // the part's end.
    private const float SecondStacksAt = 4.53f, TornadoTwoDrainsAt = 9.52f, TheFloodAt = 30.26f, TheShieldWipesAt = 25.24f, ThirdStacksAt = 34.26f,
        TornadoThreeDrainsAt = 39.25f, PropellerWindAt = 52.39f, GavelAt = 54.51f, ThePartEndsAt = 60.1f;
    private const float APunishingFollowsItsCarrierBy = 0.1f;

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    private static IEnumerable<(int Index, int Seed, (PartyRole IceOn, TeaP2ChakramAxis Axis) Spot, TeaP2NisiStartsOn Group)> Runs(
        IReadOnlyList<(PartyRole IceOn, TeaP2ChakramAxis? Axis)>? spots = null, int? count = null)
    {
        spots ??= BruteJusticeSpots;
        var salt = Salt(TestContext.CurrentContext.Test.FullName);
        return Enumerable.Range(0, count ?? SeedCount).Select(i =>
        {
            var (iceOn, axis) = spots[i % spots.Count];
            return (i, 17 * (i + 1) + salt, (iceOn, axis ?? Axes[i / spots.Count % Axes.Length]), i % 2 == 0 ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers);
        });
    }

    // A case's own offset to its seeds, the same on every machine.
    private static int Salt(string name)
    {
        var hash = 2166136261u;
        foreach (var c in name) hash = (hash ^ c) * 16777619u;
        return (int)(hash % 1000003u) * 1000;
    }

    // One run of the part with Brute Justice on `spot` and the first Nisi on `group`, its other rolls the seed's but for
    // what `pin` sets.
    private static (ScenarioRun Run, Human Human) Play(TeaP2BjccHumanPlay play, int seed, (PartyRole IceOn, TeaP2ChakramAxis Axis) spot, TeaP2NisiStartsOn group,
        Action<TeaP2BjccStateOverrides>? pin = null, bool mayLose = false, Action<ScenarioProbe>? probe = null)
        => Human.Play(play, seed, mayLose, probe, stage: ThePart, pin: o =>
        {
            o.Chakrams = spot.Axis;
            o.IceTank = spot.IceOn;
            o.NisiStartOn = group;
            o.FirstNisi = null;
            o.FirstWater = null;
            o.FirstLightning = null;
            o.FirstWaterMovesTo = null;
            o.ChakramAims = null;
            o.EnumerationPair = null;
            o.VerdictColours = null;
            o.SecondWaterMovesTo = null;
            o.ThirdWaterMovesTo = null;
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

    // A yalm toward a rule's edge leaves: the second stacks' farthest member about 2 y inside their 8, and in the third
    // water M1 1.06 y inside it; the main tank 4 y from Brute Justice's centre, the melee bots then stepping out to stand
    // 1.5 y farther, and 8 y or more from tornado 2, past its 7.6; M1 and M2 1.1 y past the main tank's 3 y; the off tank's
    // turn at 64, his shield still holding three in front; 2.5 y between the supports of the line; a pass or a join stopped
    // a tenth inside the touch; a carrier 1.9 y from the next carrier; the park a yalm inside the wall, Cruise Chaser
    // still resting inside the gaol.
    [TestCaseSource(nameof(EverySeatEitherPaceAnyReaction))]
    public void AHumanPlayingTheStratIsNeverCaught(PartyRole seat, TeaP2HumanPace pace, float late, TeaP2HumanStance stance)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, pace, late) { Stance = stance });

    // -- Other ways the rules allow --

    // The main tank baits Flarethrower at the board's 4.5 y from his centre where that keeps it 8 y from the tornado, and at
    // a group's 6.3 or 6.5 y where he stands 14.3 y or more from it: the melee bots step out 1.5 y past it, and it is the pick.
    [Test]
    public void AHumanMainTankBaitingFartherOutIsStillThePick([Values(4.5f, 6.3f, 6.5f)] float by)
    {
        var picks = new List<string>();
        NobodyDies(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { BaitsFromBruteJusticesCentreBy = by }, spots: by < 5f ? NoDragRolls : FarFromTheTornado,
            probe: p =>
            {
                if (p.Crossed(13.05f) && Seat(Stage.Fight(p).FlarethrowerPick) is var pick && pick != MainTank) picks.Add($"{pick}");
            });
        Assert.That(picks, Is.Empty, "Flarethrower's picks other than the main tank");
    }

    // With Brute Justice east of A the main tank first walks to halfway between A and D, walking or sprinting, and baits him
    // once he has followed it and stopped.
    [Test]
    public void AHumanMainTankThatWalksTowardDOnADragRollBaitsOnceBruteJusticeHasFollowed([ValueSource(nameof(Paces))] TeaP2HumanPace pace)
        => NobodyDies(new TeaP2BjccHumanPlay(MainTank, pace, 0.25f), spots: TheDragRolls);

    // It stops on its way 9.5 y from him, so he walks only a little, and then baits 8 y from the tornado on his tornado side:
    // it is still the closest to him, and past the tornado's reach.
    [Test]
    public void AHumanMainTankThatStopsShortOnItsWayTowardDAndBaitsEightYalmsFromTheTornadoIsStillThePick()
        => NobodyDies(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { StopsFromBruteJusticeOnItsWalkTowardDBy = 9.5f, BaitsFromTheTornadoBy = 8f },
            spots: TheDragRolls);

    // The off tank sets off for its drag 4 s into the part at a walk, or 4.5 s in sprinting: Cruise Chaser still faces the
    // middle as Limit Cut's bar begins.
    [TestCase(TeaP2HumanPace.Walking, 4.0f)]
    [TestCase(TeaP2HumanPace.Sprinting, 4.5f)]
    public void AHumanOffTankThatDragsLateStillHasTheShieldBroken(TeaP2HumanPace pace, float at)
        => NobodyDies(new TeaP2BjccHumanPlay(OffTank, pace, 0f) { DragsCruiseChaserAt = at }, pin: o => o.IceTank = MainTank);

    // It turns him to face 15 degrees or due east: three or more still stand in front of his shield.
    [Test]
    public void AHumanOffTankThatTurnsCruiseChaserNorthOrEastBreaksTheShield([Values(15f, 90f)] float facing)
        => NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { TurnsCruiseChaserToFace = facing });

    // It parks him as a group was seen to, on to r 18.85 at 289, or straight to the strat's spot: he rests inside the gaol,
    // which hides everyone.
    [Test]
    public void AHumanOffTankThatParksCruiseChaserAnotherWayStillHasEveryoneHidden([Values(TeaP2HumanParks.AsTheGroupDid, TeaP2HumanParks.Straight)] TeaP2HumanParks parks)
        => NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { Parks = parks });

    // A support stands 2 y east of its place in the line: the damage dealer it passes with meets it where it stands.
    [Test]
    public void ASupportOffItsPlaceInTheLineIsMetWhereItStands([Values(MainTank, OffTank, RegenHealer, ShieldHealer)] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { StandsOffItsPlaceInTheLineBy = new Vector2(2f, 0f) });

    // The first water's healer leaves its place in the line for the third lightning once its partner comes within 4.25 y,
    // half a second before it would reach it: the partner's bot follows it and passes on the way.
    [Test]
    public void ASupportThatLeavesBeforeItsPartnerReachesItIsFollowedAndPassedOnTheWay([Values(RegenHealer, ShieldHealer)] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { LeavesForItsThirdStackAsItsPartnerComesWithin = 4.25f }, pin: o => o.FirstWater = seat);

    // A damage dealer passes at 15.1, after the cone and before the shield breaks, as some guides have it: its copy runs to
    // 51.1, and it takes its colour back from its line-up partner, or gives it on at the line-up.
    [Test]
    public void ADamageDealerThatPassesBeforeTheShieldBreaksIsNeverCaught([ValueSource(nameof(DamageDealers))] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { ThirdPassAt = 15.1f });

    // A damage dealer comes at its support from the other side of the line, a melee from the east and a ranged from the west.
    [Test]
    public void ADamageDealerThatComesAtItsSupportFromTheOtherSideIsNeverCaught([ValueSource(nameof(DamageDealers))] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { ComesAtItsSupportFromTheOtherSide = true });

    // A partner joins its carrier from the other side of the line, waiting 7.5 y off its carrier's place on that side from
    // the line-up's start, before the line has formed.
    [Test]
    public void APartnerThatJoinsFromTheOtherSideIsNeverCaught([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { JoinsFromTheOtherSide = true },
            pin: o => o.NisiStartOn = TeaP2BjccState.Supports.Contains(seat) ? TeaP2NisiStartsOn.Supports : TeaP2NisiStartsOn.DamageDealers);

    private static IEnumerable<TestCaseData> EverySecondWatersCarrierOnEachSpot()
        => from seat in new[] { RegenHealer, PhysRangedDps, CasterDps }
           from pace in Paces
           select new TestCaseData(seat, pace).SetName($"{{m}}({seat}, {pace})");

    // The second water's carrier leaves B as the water goes off, before its tornado has risen, for its place in the line or
    // its wait: the tornado rises up to 3.9 y along its way, the main tank's bot drags and baits off it as it rose, and the
    // bots keep out of its reach; on each spot Missile Command leaves Brute Justice on.
    [TestCaseSource(nameof(EverySecondWatersCarrierOnEachSpot))]
    public void ASecondWatersCarrierThatLeavesAsTheWaterGoesOffKeepsTheBotsOutOfItsTornado(PartyRole seat, TeaP2HumanPace pace)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, pace, 0f) { LeavesItsWaterAsItGoesOff = true }, pin: o =>
        {
            o.FirstWater = seat == RegenHealer ? ShieldHealer : RegenHealer;
            o.FirstLightning = seat == PhysRangedDps ? CasterDps : PhysRangedDps;
            o.FirstWaterMovesTo = Stage.Order(seat);
        }, seeds: Math.Max(SeedCount, BruteJusticeSpots.Length));

    // The third water's carrier leaves its spot as the water goes off, before its tornado rises under it.
    [Test]
    public void AThirdWatersCarrierThatLeavesAsTheWaterGoesOffIsNeverCaught([Values(RegenHealer, PhysRangedDps, CasterDps)] PartyRole seat)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { LeavesItsWaterAsItGoesOff = true }, pin: o =>
        {
            o.FirstWater = seat == RegenHealer ? ShieldHealer : RegenHealer;
            o.FirstLightning = MeleeDpsA;
            o.FirstWaterMovesTo = Stage.Order(seat == CasterDps ? PhysRangedDps : CasterDps);
            o.SecondWaterMovesTo = Stage.Order(seat);
        });

    // On a drag roll a melee takes its spot beside Brute Justice only as Flarethrower's bar begins, off where he stands then:
    // the main tank is the pick.
    [Test]
    public void AMeleeThatTakesItsSpotOnlyAsFlarethrowersBarBeginsLeavesThePickToTheMainTank([Values(MeleeDpsA, MeleeDpsB)] PartyRole seat)
    {
        var picks = new List<string>();
        NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { GoesBesideBruteJusticeOnlyAsFlarethrowersBarBegins = true }, spots: TheDragRolls, probe: p =>
        {
            if (p.Crossed(13.05f) && Seat(Stage.Fight(p).FlarethrowerPick) is var pick && pick != MainTank) picks.Add($"{pick}");
        });
        Assert.That(picks, Is.Empty, "Flarethrower's picks other than the main tank");
    }

    private static IEnumerable<TestCaseData> EverySpotOfASet()
    {
        yield return new TestCaseData(RegenHealer, ShieldHealer, null).SetName("{m}(H1 on H2's place in the line)");
        yield return new TestCaseData(ShieldHealer, RegenHealer, null).SetName("{m}(H2 on H1's place in the line)");
        yield return new TestCaseData(PhysRangedDps, CasterDps, null).SetName("{m}(R1 on R2's wait)");
        yield return new TestCaseData(MeleeDpsA, MeleeDpsB, null).SetName("{m}(M1 on M2's spot beside Brute Justice)");
        yield return new TestCaseData(MeleeDpsB, MeleeDpsA, null).SetName("{m}(M2 on M1's spot beside Brute Justice)");
        yield return new TestCaseData(MeleeDpsA, CasterDps, CasterDps).SetName("{m}(M1 on the third water's fourth's spot)");
        yield return new TestCaseData(OffTank, ShieldHealer, ShieldHealer).SetName("{m}(the off tank on the third lightning's healer's spot)");
    }

    // A human on another bot's spot of its own set: the bot takes the human's own spot.
    [TestCaseSource(nameof(EverySpotOfASet))]
    public void AHumanOnAnotherBotsSpotOfItsSetHasTheBotTakeItsOwn(PartyRole seat, PartyRole other, PartyRole? pinned)
        => NobodyDies(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { TakesTheSpotOf = other }, pin: o =>
        {
            if (pinned is not { } fourth) return;
            if (seat == OffTank)
            {
                o.FirstWater = fourth;
                return;
            }
            o.FirstWater = RegenHealer;
            o.FirstLightning = MeleeDpsB;
            o.FirstWaterMovesTo = Stage.Order(ShieldHealer);
            o.SecondWaterMovesTo = Stage.Order(PhysRangedDps);
        });

    // With the Nisi on the damage dealers, M1 judged the off tank's colour: from the third water it waits 7.5 y north of the
    // off tank's place until the off tank comes, out of the third tornado's reach, and joins it there.
    [Test]
    public void APartnerFromTheThirdWaterWaitingForTheOffTankIsNeverTethered()
    {
        var tethered = 0;
        NobodyDies(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f), pin: o =>
        {
            o.NisiStartOn = TeaP2NisiStartsOn.DamageDealers;
            o.VerdictColours = Stage.TheBoardsVerdict;
        }, probe: p =>
        {
            if (Stage.Fight(p).Tornadoes.Any(tornado => tornado.Tethered is { } held && Seat(held) == MeleeDpsA)) tethered++;
        });
        Assert.That(tethered, Is.Zero, "frames M1 was tethered");
    }

    // With the Nisi on the damage dealers the off tank carries green, and walks back from Cruise Chaser half a second late:
    // its partner's bot waits on its own place from 46.75 and takes the colour as the off tank arrives.
    [Test]
    public void AnOffTankCarrierThatWalksBackLateIsJoinedAsItArrives()
        => NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0.5f) { WalksBackFromCruiseChaser = true }, pin: o =>
        {
            o.NisiStartOn = TeaP2NisiStartsOn.DamageDealers;
            o.VerdictColours = Stage.TheBoardsVerdict;
        });

    // With the Nisi on the supports R2 carries blue from the third water: it comes to blue's place by its lane, along the
    // north side 4 y off the line, and steps onto it.
    [Test]
    public void ACarrierFromTheEastComesToBlueByItsLane()
        => NobodyDies(new TeaP2BjccHumanPlay(CasterDps, TeaP2HumanPace.Walking, 0f), pin: o =>
        {
            o.NisiStartOn = TeaP2NisiStartsOn.Supports;
            o.VerdictColours = Stage.TheBoardsVerdict;
            o.FirstWater = ShieldHealer;
            o.FirstWaterMovesTo = Stage.Order(PhysRangedDps);
            o.SecondWaterMovesTo = Stage.Order(RegenHealer);
        });

    // The off tank on another job: nothing in this part asks a tank's cooldown.
    [Test]
    public void AnOffTankOnAnotherJobIsNeverCaught() => NobodyDies(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { Job = JobId.Machinist });

    // -- The conga lines stand planted --

    // With the Nisi on the supports M1 walks down the line from its north end to H1 once the shield is down, through the
    // main tank and H2: the line stands planted for the third pass, as in the fight, and nobody in it steps aside for it.
    [Test]
    public void ADamageDealerThatWalksDownTheLineFindsTheLinePlanted()
        => TheLineStandsPlanted(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f) { WalksDownTheLineToItsSupport = true },
            [MainTank, OffTank, RegenHealer, ShieldHealer], TheThirdPassesLineStands, ALateThirdPassIsLastLookedFor, pin: o =>
            {
                Pinned(TeaP2ChakramAxis.NorthSouth, MainTank)(o);
                o.VerdictColours = Stage.TheBoardsVerdict;
            });

    // With the Nisi on the supports R2 carries blue from marker 4, and at 44.0, the pairs formed, walks along the line from
    // its east end to blue's place, past green's, orange's and purple's: the line-up stands planted for the fourth pass.
    [Test]
    public void ACarrierWalkingAlongTheLineFromTheEastFindsTheLineUpPlanted()
        => TheLineStandsPlanted(new TeaP2BjccHumanPlay(CasterDps, TeaP2HumanPace.Walking, 0f) { ComesAlongTheLineFromTheEast = true, LinesUpAt = 44f },
            [.. PerRole.All.Where(seat => seat != CasterDps)], TheLineUpIsReached, ThePlannerStandsDown, pin: o =>
            {
                Pinned(TeaP2ChakramAxis.NorthSouth, MainTank)(o);
                o.VerdictColours = Stage.TheBoardsVerdict;
                o.FirstWater = ShieldHealer;
                o.FirstLightning = MeleeDpsA;
                o.FirstWaterMovesTo = Stage.Order(CasterDps);
            });

    // With the Nisi on the supports H2, judged orange, comes along the line from the east to M2 once M2 stands on orange's
    // place: M1 stays planted on green's as it passes.
    [Test]
    public void APartnerAlongTheLineFromTheEastFindsTheLineUpPlanted()
        => TheLineStandsPlanted(new TeaP2BjccHumanPlay(ShieldHealer, TeaP2HumanPace.Walking, 0f) { ComesAlongTheLineFromTheEast = true },
            [.. PerRole.All.Where(seat => seat != ShieldHealer)], TheLineUpIsReached, ThePlannerStandsDown, pin: o =>
            {
                Pinned(TeaP2ChakramAxis.NorthSouth, MainTank)(o);
                o.VerdictColours = Stage.TheBoardsVerdict;
                o.FirstWater = ShieldHealer;
            });

    // The strat's own play, each damage dealer passing in the line and each seat joining on the line-up: nobody in either
    // line steps aside from the human while it stands there (who dies, if anyone, is the other suites' to hold).
    [Test]
    public void TheLinesStandPlantedBesideAHumanThatPlaysTheStrat([Values(MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, MainTank, RegenHealer, ShieldHealer)] PartyRole seat)
    {
        var asides = new List<string>();
        foreach (var (_, seed, spot, group) in Runs())
            Play(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f), seed, spot, group, mayLose: true, probe: p =>
            {
                if (p.Crossed(ThePlannerStandsDown)) asides.AddRange(StepAsidesFromTheLines(Traffic(p)).Select(aside => $"seed {seed}: {aside}"));
            });
        Assert.That(asides, Is.Empty, () => string.Join(Environment.NewLine, asides.Take(12)));
    }

    // -- Each known loss --

    // The main tank stays at the north wall: Flarethrower's cone goes at it, the closest once the melee bots have stepped
    // out past it, away from the tornado, which floods the arena 25.73 s after the wave that raised it.
    [Test]
    public void AMainTankThatNeverBaitsFlarethrowerLeavesTheTornadoToFloodTheArena()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { NeverBaitsFlarethrower = true },
            Everyone(Fight.TheTornadoWasNotBurnt, TheFloodAt), Pinned(TeaP2ChakramAxis.EastWest, OffTank));

    // On a drag roll the main tank baits him at once, 3 y toward the tornado, 5.4 y from it: the tornado drains it at its
    // first check.
    [Test]
    public void AMainTankThatBaitsWithinTheTornadosReachIsDrained()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { NeverDragsBruteJustice = true },
            [(MainTank, TeaP2Tornado.DrainedByATornado, TornadoTwoDrainsAt)], Pinned(TeaP2ChakramAxis.NorthSouth, OffTank));

    // It stops on its way toward D 9.5 y from him, and then baits 4 y from his centre toward the tornado, 6 y from it.
    [Test]
    public void AMainTankThatStopsShortOnItsWayTowardDAndBaitsTowardTheTornadoIsDrained()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f)
            { StopsFromBruteJusticeOnItsWalkTowardDBy = 9.5f, ComesWithinTheTornadosReach = true, BaitsFromBruteJusticesCentreBy = 4f },
            [(MainTank, TeaP2Tornado.DrainedByATornado, null)], Pinned(TeaP2ChakramAxis.NorthSouth, OffTank));

    // The off tank never drags Cruise Chaser, or sets off for it only 4.5 s in at a walk: his shield stands.
    [Test]
    public void AnOffTankThatNeverDragsOrDragsTooLateLeavesTheShieldStanding([Values] bool never)
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { NeverDragsCruiseChaser = never, DragsCruiseChaserAt = never ? null : 4.5f },
            Everyone(TeaP2PlasmaShield.ThePlasmaShieldStood, TheShieldWipesAt), Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // It turns him to face south: his shield stands.
    [Test]
    public void AnOffTankThatTurnsCruiseChaserSouthLeavesTheShieldStanding()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { TurnsCruiseChaserToFace = 180f },
            Everyone(TeaP2PlasmaShield.ThePlasmaShieldStood, TheShieldWipesAt), Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // With the Nisi on the supports M1 walks down the line from its north end at 18.4, while every seat holds its spot for
    // the shield and the line stands planted: M1 takes the main tank's blue as it passes, and at H2, the next in the line,
    // both die of a second colour, and with H2, the lightning's carrier, everyone else.
    [Test]
    public void ADamageDealerThatWalksDownTheLineAsTheShieldIsJudgedTakesASecondColour()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f) { WalksDownTheLineToItsSupport = true, ThirdPassAt = 18.4f },
            [(MeleeDpsA, TeaP2Nisi.TookASecondNisi, null), (ShieldHealer, TeaP2Nisi.TookASecondNisi, null), .. Others([MeleeDpsA, ShieldHealer], TeaP2Compressed.LightningCarrierDied, null)],
            Pinned(TeaP2ChakramAxis.NorthSouth, MainTank), together: true);

    // With the Nisi on the supports R1 walks onto the main tank in place of H2: it takes the main tank's blue, and its own
    // purple is held by nobody once H2's copy runs out; Gavel finds it missing.
    [Test]
    public void ADamageDealerOntoTheWrongSupportLeavesItsColourToNobodyForGavel()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { ThirdPassOnto = MainTank },
            Everyone(TeaP2Nisi.NotHeldAsJudged, GavelAt), Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // With the Nisi on the supports R2 carries blue and stands on blue's place with the main tank; at 51.0, while everyone
    // holds its spot for Propeller Wind, it walks onto purple's from the south, where R1 stands: both die of a second
    // colour, H1 just north of R1 untouched, and with
    // R1, the water's carrier since the third stacks, everyone else.
    [Test]
    public void ACarrierOnAnotherColoursPlaceTakesASecondColourWithItsCarrier()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(CasterDps, TeaP2HumanPace.Walking, 0f) { WalksOntoTheColoursPlaceAt = (TeaP2NisiColour.Gamma, 51f) },
            [(CasterDps, TeaP2Nisi.TookASecondNisi, null), (PhysRangedDps, TeaP2Nisi.TookASecondNisi, null), .. Others([CasterDps, PhysRangedDps], TeaP2Compressed.WaterCarrierDied, null)],
            Pinned(TeaP2ChakramAxis.NorthSouth, MainTank), together: true);

    // With the Nisi on the supports H2, judged orange, waits east of the line-up from 44.0 and comes along it from the east
    // at 51.0,
    // while everyone holds its spot for Propeller Wind: it takes green from M1 as it passes, then dies with M2, orange's
    // carrier, of a second.
    [Test]
    public void APartnerAlongTheLineFromTheEastAsPropellerWindIsDecidedTakesTheColourItPassesAndASecond()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(ShieldHealer, TeaP2HumanPace.Walking, 0f) { ComesAlongTheLineFromTheEast = true, JoinsAt = 51f, LinesUpAt = 44f, WaitsForTheLineUpAt = new Vector2(3f, 3f) },
            [(ShieldHealer, TeaP2Nisi.TookASecondNisi, null), (MeleeDpsB, TeaP2Nisi.TookASecondNisi, null)], Pinned(TeaP2ChakramAxis.NorthSouth, MainTank), together: true);

    // A partner never joins its carrier: Gavel finds its colour missing.
    [Test]
    public void APartnerThatNeverJoinsLeavesItsColourMissingForGavel([Values(MainTank, RegenHealer, ShieldHealer)] PartyRole seat)
        => HoldsItsLosses(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { NeverJoinsItsCarrier = true },
            Everyone(TeaP2Nisi.NotHeldAsJudged, GavelAt), Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // The off tank never parks Cruise Chaser: he stays where the drag left him and sees the whole line-up.
    [Test]
    public void AnOffTankThatNeverParksCruiseChaserLeavesTheLineUpInHisSight()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { Parks = TeaP2HumanParks.Never },
            Everyone(TeaP2GelidGaol.SeenByCruiseChaser, PropellerWindAt), Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // It stops on the wall at 250 or 265: he rests south-east of the gaol and sees the whole line-up.
    [Test]
    public void AnOffTankThatStopsShortOnTheWallLeavesTheLineUpInHisSight([Values(250f, 265f)] float bearing)
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { Parks = TeaP2HumanParks.ShortOnTheWall, ParksOnTheWallAt = bearing },
            Everyone(TeaP2GelidGaol.SeenByCruiseChaser, PropellerWindAt), Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // The third water's carrier, H1 on the board's roll, takes it to the east wall, alone: it dies of too few, and with
    // nobody to move to, everyone else.
    [Test]
    public void AThirdWatersCarrierAloneLosesItAndEveryone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(RegenHealer, TeaP2HumanPace.Walking, 0f) { TakesItsThirdStackAt = new Vector2(18f, 4f) },
            [(RegenHealer, TeaP2Compressed.WaterSharedByTooFew, ThirdStacksAt), .. Others(RegenHealer, TeaP2Compressed.NobodyToTakeTheWater, ThirdStacksAt)],
            Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // M1 takes the third lightning, beside its healer, in place of the water: the lightning holds three, all of whom die,
    // and with nobody left in it to take it, everyone else.
    [Test]
    public void AMeleeInTheThirdLightningLosesItAndEveryone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f) { TakesItsThirdStackAt = new Vector2(-14.5f, 8.5f) },
            [.. new[] { MeleeDpsA, OffTank, ShieldHealer }.Select(seat => (seat, TeaP2Compressed.ThunderCaughtTooMany, (float?)ThirdStacksAt)),
                .. Others([MeleeDpsA, OffTank, ShieldHealer], TeaP2Compressed.NobodyToTakeTheLightning, ThirdStacksAt)],
            Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // R2, the second water's carrier on the board's roll, stacks in the third water: it alone dies of the second wave.
    [Test]
    public void TheSecondWatersCarrierInTheThirdWaterDiesOfItAlone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(CasterDps, TeaP2HumanPace.Walking, 0f) { TakesItsThirdStackAt = new Vector2(10.5f, -5.5f) },
            [(CasterDps, TeaP2Compressed.SecondCrashingWave, ThirdStacksAt)], Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // The main tank stands in the third lightning: it dies of it, carrying its Resistance Down, the lightning, holding three,
    // kills the other two, and with nobody left in it to take it, everyone else.
    [Test]
    public void AMainTankInTheThirdLightningLosesItAndEveryone()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { TakesItsThirdStackAt = new Vector2(-14.5f, 8.5f) },
            [(MainTank, TeaP2Compressed.SecondCrashingThunder, ThirdStacksAt), (OffTank, TeaP2Compressed.ThunderCaughtTooMany, ThirdStacksAt),
                (ShieldHealer, TeaP2Compressed.ThunderCaughtTooMany, ThirdStacksAt), .. Others([MainTank, OffTank, ShieldHealer], TeaP2Compressed.NobodyToTakeTheLightning, ThirdStacksAt)],
            Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // The third water's carrier, H1 on the board's roll, stays on its spot until 40.5, past its tornado's first check: the
    // tornado that rose under it drains it.
    [Test]
    public void AThirdWatersCarrierThatLingersOnItsSpotIsDrained()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(RegenHealer, TeaP2HumanPace.Walking, 0f) { StaysOnItsThirdStackUntil = 40.5f, ComesWithinTheTornadosReach = true },
            [(RegenHealer, TeaP2Tornado.DrainedByATornado, TornadoThreeDrainsAt)], Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // The first water's healer, H2 on the board's roll, walks out of the second lightning as the part begins: the main tank,
    // left alone in it, takes it back, carries it into the third lightning with the off tank, and dies of it there, the
    // off tank taking it on.
    [Test]
    public void AFirstWatersHealerThatLeavesTheSecondLightningLeavesItToTheMainTank()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(ShieldHealer, TeaP2HumanPace.Walking, 0f) { WalksAtTheVerdictsStartTo = new Vector2(4.3f, -6.4f) },
            [(MainTank, TeaP2Compressed.SecondCrashingThunder, ThirdStacksAt)], Pinned(TeaP2ChakramAxis.NorthSouth, MainTank));

    // With the Nisi on the damage dealers the off tank walks onto the third lightning's healer, H2, at 33.0, while both hold
    // their spots for the third stacks: both hold colours and die of a second, and the healer's lightning wipes everyone
    // else.
    [Test]
    public void AnOffTankOntoTheThirdLightningsHealerTakesASecondColourAndTheLightningKillsEveryoneElse()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, 0f) { WalksOntoTheSeatAt = (ShieldHealer, 33f) },
            [(OffTank, TeaP2Nisi.TookASecondNisi, null), (ShieldHealer, TeaP2Nisi.TookASecondNisi, null), .. Others([OffTank, ShieldHealer], TeaP2Compressed.LightningCarrierDied, null)],
            Pinned(TeaP2ChakramAxis.NorthSouth, MainTank, onTheSupports: false));

    // With the Nisi on the supports and the third water on R1, M2 walks onto R1 at 33.0, while both hold their spots for the
    // third stacks: both carry their Final Judgments' colours and die of a second, and with R1, the water's carrier,
    // everyone else.
    [Test]
    public void AThirdWatersMemberOntoItsCarrierTakesASecondColourAndTheWaterKillsEveryoneElse()
        => HoldsItsLosses(new TeaP2BjccHumanPlay(MeleeDpsB, TeaP2HumanPace.Walking, 0f) { WalksOntoTheSeatAt = (PhysRangedDps, 33f) },
            [(MeleeDpsB, TeaP2Nisi.TookASecondNisi, null), (PhysRangedDps, TeaP2Nisi.TookASecondNisi, null), .. Others([MeleeDpsB, PhysRangedDps], TeaP2Compressed.WaterCarrierDied, null)],
            o =>
            {
                Pinned(TeaP2ChakramAxis.NorthSouth, MainTank)(o);
                o.SecondWaterMovesTo = Stage.Order(PhysRangedDps);
            });

    // -- Earlier losses, paid here --

    private static readonly Stage FromJKick = new() { First = Chakrams, Last = TeaP2BjccPart.Verdict };
    private static readonly Stage FromMissileCommand = new() { First = MissileCommand, Last = TeaP2BjccPart.Verdict };

    // In the Chakrams part a damage dealer never passes, and goes to its spot for the split as every pair goes: its pair's
    // colour is held by nobody from 54.0. Missile Command and the Verdict part play on, it on their spots, and nothing
    // kills until Gavel, which finds the colour missing. The off tank's ice keeps the melee out of where the ice grows.
    [Test]
    public void ADamageDealerThatNeverPassedInTheChakramsPartIsPaidForAtGavel([Values(MeleeDpsA, MeleeDpsB)] PartyRole seat)
        => PaidAtGavel(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { NeverPasses = true }, FromJKick, o =>
        {
            o.CompressedDebuff[seat] = false;
            o.IceTank = OffTank;
        });

    // In the Chakrams part, with the Nisi on the supports, R1 never walks onto the off tank: it goes to its spot in the water
    // as every pair goes, and from there walks onto H1, the water's carrier on D, as every bot holds its spot for the stacks.
    // It takes H1's colour, and the off tank's is held by nobody from 54.0.
    [Test]
    public void ADamageDealerOntoTheWrongSupportInTheChakramsPartIsPaidForAtGavel()
        => PaidAtGavel(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { PassesOnto = RegenHealer, PassesFromItsSplitSpot = true, PassesAt = 51.4f },
            FromJKick, o =>
            {
                o.NisiStartOn = TeaP2NisiStartsOn.Supports;
                o.CompressedDebuff[PhysRangedDps] = false;
                o.FirstWater = RegenHealer;
                o.FirstLightning = MeleeDpsA;
                o.IceTank = OffTank;
            });

    // In the Chakrams part a damage dealer passes early, on the clock at 22.0: its copy runs out before the second pass.
    [Test]
    public void ADamageDealerThatPassedEarlyInTheChakramsPartIsPaidForAtGavel([Values(MeleeDpsA, MeleeDpsB)] PartyRole seat)
        => PaidAtGavel(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { PassesAt = 22f }, FromJKick, o =>
        {
            o.CompressedDebuff[seat] = false;
            o.IceTank = OffTank;
        });

    // In the Chakrams part R1 takes the lightning 10 y from the main tank, alone in it, and takes it back; it carries it
    // through Missile Command onto its spot in the second water, as that part's spots have it: at the lightning's next
    // go-off it dies of it, carrying its Resistance Down, the lightning takes in the water's two others, who die of it with
    // it, and with nobody left in it to take it, everyone else.
    [Test]
    public void AnR1AloneWithTheFirstLightningIsPaidForAtItsNextGoOff()
        => PaidWhen(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { StandsFromTheMainTankWithTheLightningBy = 10f },
            FromJKick, o => o.FirstLightning = PhysRangedDps,
            [(PhysRangedDps, TeaP2Compressed.SecondCrashingThunder, SecondStacksAt), (RegenHealer, TeaP2Compressed.ThunderCaughtTooMany, SecondStacksAt),
                (CasterDps, TeaP2Compressed.ThunderCaughtTooMany, SecondStacksAt),
                .. Others([PhysRangedDps, RegenHealer, CasterDps], TeaP2Compressed.NobodyToTakeTheLightning, SecondStacksAt)]);

    // In Missile Command M2 walks onto H1 only at 20.0, after the first-pass copies have run out: its pair's colour is held by
    // nobody from then.
    [Test]
    public void ADamageDealerThatPassedLateInMissileCommandIsPaidForAtGavel()
        => PaidAtGavel(new TeaP2BjccHumanPlay(MeleeDpsB, TeaP2HumanPace.Walking, 0f) { SecondPassAt = 20f }, FromMissileCommand, o => o.IceTank = OffTank);

    // In Missile Command, with the Nisi on the supports, R2 walks to where H1 stood in place of onto H2: the H2-R2 colour has
    // no holder from 19.7.
    [Test]
    public void ADamageDealerOntoTheWrongSupportInMissileCommandIsPaidForAtGavel()
        => PaidAtGavel(new TeaP2BjccHumanPlay(CasterDps, TeaP2HumanPace.Walking, 0f) { SecondPassOnto = RegenHealer, SecondPassTo = Stage.LeftHealer },
            FromMissileCommand, o => o.IceTank = OffTank);

    // In Missile Command a damage dealer touches its support a second into the part: the copy runs out at 37.0, before the
    // third pass, and the colour with it.
    [Test]
    public void APassTwoTouchASecondIntoMissileCommandIsPaidForAtGavel([Values(MeleeDpsB, CasterDps)] PartyRole seat)
        => PaidAtGavel(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { SecondPassAt = 1f }, FromMissileCommand, o => o.IceTank = OffTank);

    // In Missile Command M1 stays on the main tank after its pass: the main tank's bot steps away before the older copy runs
    // out, so the pair's colour is kept, and Gavel finds every colour.
    [Test]
    public void APairThatStayedTogetherInMissileCommandKeepsItsColourForGavel()
    {
        var problems = new List<string>();
        foreach (var (_, seed, _, _) in Runs())
        {
            var (run, _) = Human.Play(new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f) { StaysWhereItPassed = true }, seed, stage: FromMissileCommand,
                pin: o => o.IceTank = OffTank);
            if (!run.Passed) problems.Add($"seed {seed}: {run}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // -- Support --

    // The windows the strat plants its lines in: the third pass's line, from when it stands to the last late pass, and the
    // Gavel line-up, from when it is reached to the planner's stand-down.
    private const float TheThirdPassesLineStands = 15f, TheThirdPassBegins = 19.9f, ALateThirdPassIsLastLookedFor = 29.6f, TheLineUpIsReached = 38.4f, ThePlannerStandsDown = 57.05f;

    private static ContactTraffic Traffic(ScenarioProbe p) => ((TeaP2BjccLpduAi)Stage.Scenario(p).AiStrats[Human.LpduStrat]).Traffic!;

    // A step aside out of the third pass's line by a support still in it (sent nowhere since the pass began), or out of
    // the line-up by a seat whose last order put it on the line-up.
    private static IEnumerable<string> StepAsidesFromTheLines(ContactTraffic traffic)
    {
        var moves = traffic.Moves;
        bool StillInTheLine(TrafficMove aside)
            => TeaP2BjccState.Supports.Contains(aside.Seat) && aside.At is >= TheThirdPassesLineStands and <= ALateThirdPassIsLastLookedFor
               && !moves.Any(move => move.Seat == aside.Seat && move.Kind == TrafficMoveKind.Order && move.At >= TheThirdPassBegins && move.At < aside.At);
        bool OnTheLineUp(TrafficMove aside)
            => aside.At is >= TheLineUpIsReached and <= ThePlannerStandsDown
               && moves.LastOrDefault(move => move.Seat == aside.Seat && move.Kind == TrafficMoveKind.Order && move.At < aside.At) is { Via.Count: > 0 } order
               && MathF.Abs(order.Via[^1].Y) <= 1f;
        return moves.Where(move => move.Kind == TrafficMoveKind.StepAside && (StillInTheLine(move) || OnTheLineUp(move)))
                    .Select(move => $"{move.Seat} stepped aside at {Secs(move.At)} to ({move.Via[^1].X:F1}, {move.Via[^1].Y:F1})");
    }

    // Every run of a case, losses or not: none of `seats` steps aside from the human between `from` and `until`.
    private static void TheLineStandsPlanted(TeaP2BjccHumanPlay play, PartyRole[] seats, float from, float until, Action<TeaP2BjccStateOverrides> pin)
    {
        var asides = new List<string>();
        foreach (var (_, seed, _, _) in Runs())
        {
            var (run, _) = Human.Play(play, seed, mayLose: true, stage: ThePart, pin: pin, probe: p =>
            {
                if (!p.Crossed(until)) return;
                asides.AddRange(Traffic(p).Moves.Where(move => move.Kind == TrafficMoveKind.StepAside && seats.Contains(move.Seat) && move.At >= from && move.At <= until)
                                              .Select(move => $"seed {seed}: {move.Seat} stepped aside at {Secs(move.At)}"));
            });
            TestContext.Out.WriteLine($"{play.Seat}, seed {seed}: {string.Join("; ", run.Deaths.Select(death => $"{death.Role} at {F(death.Time)} of {death.Cause}"))}");
        }
        Assert.That(asides, Is.Empty, () => string.Join(Environment.NewLine, asides.Take(12)));
    }


    // Every run of a case: nobody dies, and the human set off on every walk it lived to see.
    private static void NobodyDies(TeaP2BjccHumanPlay play, Action<TeaP2BjccStateOverrides>? pin = null, Action<ScenarioProbe>? probe = null,
        IReadOnlyList<(PartyRole IceOn, TeaP2ChakramAxis? Axis)>? spots = null, int? seeds = null)
    {
        var runs = new TeaP1HumanRuns();
        var tightest = new Clearances();
        foreach (var (_, seed, spot, group) in Runs(spots, seeds))
        {
            var (run, human) = Play(play, seed, spot, group, pin, probe: p =>
            {
                tightest.Measure(p, play.Seat);
                probe?.Invoke(p);
            });
            runs.Add($"seed {seed}, the ice on {spot.IceOn}, {spot.Axis}, the Nisi on the {group}", run, Faults(run, human));
        }
        TestContext.Out.WriteLine($"the tightest clearances: {tightest}");
        runs.AssertNoneLostBut();
    }

    // The board's roll, but Brute Justice where the ice on `iceOn` leaves him on `axis`, and the first Nisi on `onTheSupports`'s
    // group.
    private static Action<TeaP2BjccStateOverrides> Pinned(TeaP2ChakramAxis axis, PartyRole iceOn, bool onTheSupports = true) => o =>
    {
        o.Chakrams = axis;
        o.IceTank = iceOn;
        o.FirstNisi = onTheSupports
            ? [(MainTank, TeaP2NisiColour.Alpha), (OffTank, TeaP2NisiColour.Beta), (RegenHealer, TeaP2NisiColour.Delta), (ShieldHealer, TeaP2NisiColour.Gamma)]
            : [(MeleeDpsA, TeaP2NisiColour.Alpha), (MeleeDpsB, TeaP2NisiColour.Beta), (PhysRangedDps, TeaP2NisiColour.Gamma), (CasterDps, TeaP2NisiColour.Delta)];
    };

    private static (PartyRole Seat, string Because, float? At)[] Everyone(string because, float at) => [.. PerRole.All.Select(seat => (seat, because, (float?)at))];

    private static IEnumerable<(PartyRole Seat, string Because, float? At)> Others(PartyRole but, string because, float? at) => Others([but], because, at);

    private static IEnumerable<(PartyRole Seat, string Because, float? At)> Others(PartyRole[] but, string because, float? at)
        => PerRole.All.Where(seat => !but.Contains(seat)).Select(seat => (seat, because, at));

    // Every run of a loss case, on the stage's pins but for what `pin` sets, lost `deaths` and nobody else, each of its
    // reason, at its time when given; with `together`, those of one reason with no time given die together.
    private static void HoldsItsLosses(TeaP2BjccHumanPlay play, (PartyRole Seat, string Because, float? At)[] deaths, Action<TeaP2BjccStateOverrides> pin, bool together = false)
    {
        var problems = new List<string>();
        foreach (var (_, seed, _, _) in Runs())
        {
            var (run, _) = Human.Play(play, seed, mayLose: true, stage: ThePart, pin: pin);
            problems.AddRange(Lost(run, deaths, 0f).Select(problem => $"{play.Seat}, seed {seed}: {problem}"));
            foreach (var because in deaths.Where(d => d.At is null).Select(d => d.Because).Distinct())
            {
                var untimed = run.Deaths.Where(death => deaths.Any(d => d.Seat == death.Role && d.At is null && d.Because == because)).Select(death => death.Time).ToList();
                if (together && untimed.Count > 0 && untimed.Max() - untimed.Min() > 0.02f)
                    problems.Add($"{play.Seat}, seed {seed}: the deaths of one reason at {string.Join(", ", untimed.Select(F))}, not together");
            }
            TestContext.Out.WriteLine($"{play.Seat}, seed {seed}: {string.Join("; ", run.Deaths.Select(death => $"{death.Role} at {F(death.Time)}"))}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // A run from an earlier part, the human making that part's mistake and playing this part's spots after it: nobody dies
    // before Gavel, and everyone dies at it of a colour missing.
    private static void PaidAtGavel(TeaP2BjccHumanPlay play, Stage stage, Action<TeaP2BjccStateOverrides>? pin = null)
        => PaidWhen(play, stage, pin, Everyone(TeaP2Nisi.NotHeldAsJudged, GavelAt));

    // `deaths` on this part's clock, and nobody else, in every run of the case.
    private static void PaidWhen(TeaP2BjccHumanPlay play, Stage stage, Action<TeaP2BjccStateOverrides>? pin, (PartyRole Seat, string Because, float? At)[] deaths)
    {
        var problems = new List<string>();
        var verdict = new TeaP2BjccParts(stage.First, stage.Last).Start(TeaP2BjccPart.Verdict);
        foreach (var (_, seed, _, _) in Runs())
        {
            var (run, _) = Human.Play(play, seed, mayLose: true, stage: stage, pin: pin);
            problems.AddRange(Lost(run, deaths, verdict).Select(problem => $"{play.Seat}, seed {seed}: {problem}"));
            TestContext.Out.WriteLine($"{play.Seat}, seed {seed}: {string.Join("; ", run.Deaths.Select(death => $"{death.Role} at {F(death.Time - verdict)}"))}");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // The run lost `deaths` and nobody else, each of its reason, at its time on this part's clock, `verdict` on the run's.
    private static IEnumerable<string> Lost(ScenarioRun run, (PartyRole Seat, string Because, float? At)[] deaths, float verdict)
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
            if (!death.Cause.Contains(because) || (at is { } time && MathF.Abs(death.Time - verdict - time) > 0.1f))
                yield return $"{seat} died at {F(death.Time - verdict)}{(at is { } t ? $", not {F(t)}," : "")} of {death.Cause}: {run}";
        }
    }

    // What every run is held to beside its deaths: the human set off on every walk it lived to see.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human)
    {
        if (run.Deaths.All(death => death.Role != human.Seat))
            foreach (var walk in human.WalksNeverSetOffOn) yield return $"the human never set off on its walk at {walk}";
    }

    // How close anyone came to each rule, over every run of a case: two who must not meet, a pair aside from the third
    // pass's start, and from the line-up's, until it carries one colour; each stack's farthest member and nearest outsider
    // as it goes off; each tornado's reach while it checks; Flarethrower's next closest past its pick; the shield's count;
    // each seat past the gaol's centre from Cruise Chaser as Propeller Wind goes off; the rim. The human's own apart.
    private sealed class Clearances
    {
        private readonly Dictionary<string, float> tightest = [];

        public void Measure(ScenarioProbe p, PartyRole human)
        {
            var fight = Stage.Fight(p);
            var now = p.Time;
            var living = PerRole.All.Where(seat => p.Member(seat).IsAlive()).Select(seat => (Seat: seat, Member: p.Member(seat)!, At: Flat(p.Member(seat)!.Position))).ToList();
            string Who(PartyRole seat) => seat == human ? "the human" : "a bot";

            foreach (var (a, first, at) in living)
            foreach (var (b, second, other) in living.Where(other => other.Seat > a))
            {
                if (!fight.Nisi.MustNotMeet(first, second) || now >= 19.66f && TheyPass(p, a, b)) continue;
                Note($"two who must not meet ({(a == human || b == human ? "the human" : "bots")})", Vector2.Distance(at, other) - TeaP2Constants.P2Geometry.NisiContact);
            }
            foreach (var stacksAt in new[] { SecondStacksAt, ThirdStacksAt })
            {
                if (!p.Crossed(stacksAt - 0.02f)) continue;
                foreach (var element in new[] { TeaP2Element.Water, TeaP2Element.Lightning })
                {
                    if (fight.Compressed.Carrier(element) is not { } carrier) continue;
                    var centre = Flat(carrier.Position);
                    foreach (var (seat, member, at) in living.Where(each => !ReferenceEquals(each.Member, carrier)))
                    {
                        var apart = Vector2.Distance(at, centre);
                        Note(apart <= 8f ? $"in a stack, inside its 8 ({Who(seat)})" : $"out of a stack, past its 8 ({Who(seat)})", MathF.Abs(8f - apart));
                    }
                }
            }
            foreach (var tornado in fight.Tornadoes.Where(each => !each.Gone && !each.Frozen && now >= each.FirstChecksAt))
                foreach (var (seat, _, at) in living)
                    Note($"past a tornado's reach while it checks ({Who(seat)})", Vector2.Distance(at, Flat(tornado.Centre)) - TeaP2Constants.P2Geometry.BotsKeepOutOfATornado);
            if (p.Crossed(13.05f) && fight.FlarethrowerPick is { } pick)
            {
                var bruteJustice = Flat(fight.BruteJustice.Position());
                var picked = Vector2.Distance(Flat(pick.Position), bruteJustice);
                foreach (var (seat, member, at) in living.Where(each => !ReferenceEquals(each.Member, pick)))
                    Note("Flarethrower: the next closest past its pick", Vector2.Distance(at, bruteJustice) - picked);
            }
            if (p.Crossed(19.7f)) Note("the shield: seats in front", fight.Shield.Broke ? 3f : 0f);
            if (p.Crossed(PropellerWindAt - 0.02f))
            {
                var cruiseChaser = Flat(fight.CruiseChaser.Position());
                foreach (var (seat, _, at) in living)
                    Note($"past the gaol's centre from Cruise Chaser ({Who(seat)})", Vector2.Distance(at, cruiseChaser) - Vector2.Distance(Stage.D, cruiseChaser));
            }
            foreach (var (seat, _, at) in living) Note($"inside the rim ({Who(seat)})", 20f - at.Length());
        }

        // A third-pass pair, or a line-up pair, before it carries one colour.
        private static bool TheyPass(ScenarioProbe p, PartyRole a, PartyRole b)
        {
            var state = Stage.Scenario(p).State!;
            var judgedA = state.Verdict.First(judged => judged.Seat == a).Colour;
            var judgedB = state.Verdict.First(judged => judged.Seat == b).Colour;
            if (judgedA == judgedB) return true;
            var nisi = Stage.Fight(p).Nisi;
            return TeaP2BjccPlan.DamageDealers.Contains(a) != TeaP2BjccPlan.DamageDealers.Contains(b)
                   && (nisi.Held(p.Member(a)!) is { } held && (judgedB == held || judgedA == held) || nisi.Held(p.Member(b)!) is { } other && (judgedA == other || judgedB == other));
        }

        private void Note(string name, float clearance) => tightest[name] = MathF.Min(tightest.GetValueOrDefault(name, float.MaxValue), clearance);

        public override string ToString() => string.Join(", ", tightest.OrderBy(t => t.Value).Select(t => $"{t.Key} {F(t.Value)}"));
    }
}
