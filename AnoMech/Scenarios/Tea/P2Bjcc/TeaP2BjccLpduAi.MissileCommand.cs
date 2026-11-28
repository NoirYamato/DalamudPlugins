using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Order = AnoMech.Core.Game.Ai.ContactTraffic.Order;
using Stack = AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPlan.Stack;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

public partial class TeaP2BjccLpduAi
{
    private const float TheWaterAndLightningWentOffBeforeMissileCommandBy = 2.3f;
    private const float TheFirstPassCopiesHaveLeftAtMissileCommand = 19.7f;
    private const float AHumanPhysicalRangedHasWalkedFromItsLightningBy = 13.8f;

    private const float TheMissilesAreCastAt = 6.16f;
    private const float TheMissilesAreReadAt = TheMissilesAreCastAt - P2Duration.EarthMissilesAreReadBeforeTheirCast;
    private const float TheMissilesAreDecidedAt = 8.86f;
    private const float TheMinefieldIsCastAt = 8.17f;
    private const float TheMinefieldIsReadAt = TheMinefieldIsCastAt - P2Duration.TheMinefieldIsReadBeforeItsCast;
    private const float TheMinefieldIsDecidedAt = 10.87f;
    private const float TheMinesLieAt = 11.17f;
    private const float TheSludgeLiesAt = 10.06f;
    private const float TheSludgeLeavesAt = 21.76f;
    private const float EnumerationGoesOffAt = 13.2f;
    private const float TheSmallIceSettlesAt = 14.0f;
    private const float TheIceTankIsOutOfTheSmallIceBy = 16.0f;
    private const float TheSmallIceLeavesAt = 20.95f;
    private const float TheIceGrowsAt = 18.0f;
    private const float TheGrownIceLeavesAt = 23.8f;
    private const float MissileCommandEndsAt = 22.9f;

    private const float TheBaitsAreTakenAt = 0.1f;
    private const float TheBaitersAreOnTheirBaitsBy = 5.8f;
    private const float TheOthersAreByTheStacksBy = 7.8f;
    private const float TheBaitersStepNorthAt = 6.2f;
    private const float TheBaitersHaveSteppedNorthBy = 7.8f;
    private const float TheMarkersShowAt = 8.08f;
    private const float TheTriosFormAt = 8.2f;
    private const float TheTriosAreFormedBy = 11.6f;
    private const float TheTriosAreFirstWatchedAt = 8.45f;
    private const float TheTriosAreLastWatchedAt = 12.45f;
    private const float TheLooksAfterEnumerationBeginAt = 13.3f;
    private const float TheMinesAndThePassesAreLastLookedForAt = 19.55f;
    private const float EveryPairGoesToItsStackSpotsAtTheLatest = 19.75f;
    private const float WhoeverStandsWhereTheIceWillGrowLeavesItAt = 16.5f;
    private const float MissileCommandLooksEvery = 0.25f;
    private const float APassIsDueAfter = 4f;
    private const float AStackSpotIsDueAfter = 5f;
    private const float EveryStackSpotIsDueBy = 22f;

    private const float AMissileReaches = 5f;
    private const float ACircleIsKeptOutOfBy = 0.2f;
    private const float AMinesBlastReaches = 8f;
    private const float AMinesBlastIsKeptOutOfBy = 0.5f;
    private const float TheIceMissileReaches = 6f;
    private const float TheIceMissileIsKeptOutOfBy = 0.3f;
    private const float AnEnumerationIsKeptOutOfBy = 0.4f;
    private const float AStackIsKeptOutOfFromBeforeItGoesOff = 0.5f;
    private const float AStackIsKeptOutOfUntilAfterItGoesOff = 0.05f;
    private const float APuddleIsKeptOutOfBy = 0.55f;
    private const float ABotIsOutOfATornadoBeforeItsFirstCheckBy = 0.3f;

    private static readonly Vector2 TheOffTanksMissileBait = new(-4.5f, 16.9f);
    private static readonly Vector2 ThePhysicalRangedsMissileBait = new(3.2f, 17.3f);
    private const float TheBaitersStepNorthBy = 6.5f;
    private const float TheOffTankWaitsWestOfItsMineBy = 6.5f;
    private const float TheIceIsDroppedFromTheTornadoBy = 8.8f;
    private const float TheMainTankDropsTheIceOnBearing = 22f;
    private const float TheOffTankDropsTheIceOnBearing = 173f;
    private static readonly Vector2 TheRegenHealerWaitsAsTheMissilesAreBaitedOn = new(-5.00f, -0.92f);
    private static readonly Vector2 TheShieldHealerWaitsAsTheMissilesAreBaitedOn = new(9.80f, -5.85f);
    private static readonly Vector2 TheCasterWaitsAsTheMissilesAreBaitedOn = new(7.12f, -1.76f);
    private static readonly Vector2 MeleeOneWaitsAsTheMissilesAreBaitedOn = new(3.52f, -5.29f);
    private static readonly Vector2 MeleeTwoWaitsAsTheMissilesAreBaitedOn = new(-4.09f, -5.22f);
    private static readonly Vector2 TheLeftStacksCentre = new(-3.3f, -4.0f);
    private static readonly Vector2 TheRightStacksCentre = new(6.9f, -3.8f);
    private const float AStackSpotIsOutFromItsCentreBy = 3.2f;
    private const float TheLeftFlexerStandsOutFromItsCentreBy = 2.89f, TheRightFlexerStandsOutFromItsCentreBy = 2.8f;
    private const float TheLeftHealerStandsOnBearing = 218f, TheLeftFlexerStandsOnBearing = 86f, TheLeftPartnerStandsOnBearing = 150f;
    private const float TheRightHealerStandsOnBearing = 42f, TheRightFlexerStandsOnBearing = 237f, TheRightPartnerStandsOnBearing = 110f;
    private static readonly Vector2 ThePhysicalRangedWaitsClearOfTheMinesOn = new(11.0f, 4.5f);
    private static readonly Vector2 MeleeOneWaitsForAnIcedMainTankOn = new(3.9f, -10.3f);
    private static readonly Vector2 TheMainTanksSpotAtTheNorthWallAfterItsIce = new(-0.21f, -14.87f);
    private static readonly Vector2 TheOffTanksSpotForTheSecondPass = new(8.0f, 11.1f);
    private static readonly Vector2 B = new(12.8f, -8.6f);
    private static readonly Vector2 TheSecondWatersWestSlot = B + new Vector2(-2.9f, 3.3f);
    private static readonly Vector2 TheSecondWatersEastSlot = B + new Vector2(1.6f, 3.9f);
    private static readonly Vector2 MeleeOnesSpotOutOfBothStacks = new(-0.56f, -3.95f);
    private static readonly Vector2 MeleeTwosSpotOutOfBothStacks = new(-2.11f, -2.04f);
    private const float TheMeleeKeepFromWhereTheIceLandedBy = P2Geometry.GrownIceRadius + APuddleIsKeptOutOfBy + WallJitter;
    private const float TheFirstWatersHealerStandsBesideTheMainTankBy = 4.3f;
    private const float TheFirstWatersHealerKeepsFromBBy = 9f;
    private const float TheFirstWatersHealerStandsNoFurtherOutThan = 18f;
    private const float MeleeTwoKeepsFromALiveMineBy = 9f;
    private const float MeleeTwosSpotHasMovedBeyond = 0.3f;

    private const float TheOffTankHoldsFromAMinesCentreBy = 5.5f;
    private const float TheOffTankWalksInOnlyWithNobodyElseWithin = 8.5f;
    private const float TheOffTankIsThroughTheMinesBeforeItsPassBy = 17.5f;
    private const float TheOffTankIsThroughTheMinesBeforeTheyAreLeftBy = 19.5f;
    private const float TheOffTankHasReachedItsHoldPointWithin = 0.3f;
    private const float TheOffTanksWalkingSpeed = 6.5f;
    private const float TheOffTankWalksIntoAMinePastItsEdgeBy = 1f;
    private const float AMineGoesOffWithin = 5f;
    private const float AMineIsNoLongerWhereItLayBeyond = 0.5f;

    private const float ADamageDealerFollowsItsSupportWithin = 3f;
    private const float ASupportHasMovedBeyond = 0.5f;
    private const float AMainTankStandsStillWithin = 0.1f;
    private const float AnIcedMainTankHasSettledOnceStillFor = 0.5f;
    private const float AnIcedMainTankHasSettledAtTheLatest = 16.0f;
    private const float AHumanMarkedPlayerIsFollowedWithin = 2.5f;
    private const float AHumanMarkedPlayerIsReadOnceStillFor = 0.5f;
    private const float AMarkedPlayerHasMovedBeyond = 0.5f;
    private const float ABotStepsOutOfAnEnumerationTo = 5.5f;
    private const float ABotStaysInAnEnumerationRatherThanStandWithin = 2f;
    private const float AHumanTakesASpotWithin = 2f;
    private const float AHumanHasTakenASpotOnceStillFor = 1f;
    private const float TwoCopiesOfOneColourRunOutApartBy = 1f;
    private const float AHumanHasLeftWhereItPassedBeyond = 2f;

    private static readonly PartyRole[] TheBaiters = [OffTank, PhysRangedDps];
    private static readonly PartyRole[] TheSixOfTheStacks = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static readonly IReadOnlyDictionary<TeaP2ChakramAxis, (Vector2 BruteJustice, Vector2 CruiseChaser, Vector2 M1, Vector2 M2)> WhereTheFirstWaterLeftThem =
        new Dictionary<TeaP2ChakramAxis, (Vector2, Vector2, Vector2, Vector2)>
        {
            [TeaP2ChakramAxis.NorthSouth] = (new(4.4f, -9.3f), new(-7.3f, 6.9f), new(7.4f, -5.0f), new(10.0f, -9.6f)),
            [TeaP2ChakramAxis.NortheastSouthwest] = (new(-2.6f, -9.2f), new(0.8f, 10.0f), new(1.2f, -5.4f), new(-6.3f, -5.4f)),
            [TeaP2ChakramAxis.EastWest] = (new(0f, -9.6f), new(0f, 10.0f), new(3.8f, -5.8f), new(-3.8f, -5.8f)),
            [TeaP2ChakramAxis.SoutheastNorthwest] = (new(2.6f, -9.2f), new(-2.7f, 9.6f), new(5.3f, -4.7f), new(7.9f, -9.2f)),
        };

    private float missileCommandStart;
    private Vector2? theOffTanksOwnMine;
    private List<Vector3>? theOffTanksMinesInTurn;
    private bool theOffTankWalksStraightIntoItsOwnMine;
    private (Vector3 Mine, Vector2 Spot)? theOffTankHoldsFor;
    private (Vector3 Mine, Vector2 Spot)? theOffTankWalksInto;
    private Vector2? theOffTankIsSentTo;
    private bool theMainTankHasSettled;
    private Vector2? theMainTankStoodOn;
    private float theMainTankStoodStillSince;
    private Vector2? theHumansStackWasLastCentredOn;
    private readonly Dictionary<PartyRole, (Vector2 For, Vector2 ItsSpot)> eachBotSteppedOutOfAnEnumerationFor = [];
    private readonly Dictionary<PartyRole, PartyRole> eachDamageDealerMeets = [];
    private readonly Dictionary<PartyRole, (PartyRole Support, Vector2 For, bool Follows)> eachDamageDealerWasSentToMeet = [];
    private readonly HashSet<PartyRole> sentToTheirStackSpots = [];
    private Dictionary<PartyRole, Vector2>? theSecondWatersSlots;
    private Vector2 theSecondLightningWasTakenBesideTheMainTankOn;
    private bool theSecondLightningWasTakenOnceTheMainTankSettled;
    private Vector2 theFirstWatersHealersSpotWasSentAs;
    private Vector2? meleeTwosSpotWasSentAs;
    private bool theWaitsAfterEnumerationWereTaken;
    private Vector2? theHumanPassedOn;

    private void ForgetTheMissileCommandPart()
    {
        theOffTanksOwnMine = null;
        theOffTanksMinesInTurn = null;
        theOffTankWalksStraightIntoItsOwnMine = false;
        theOffTankHoldsFor = null;
        theOffTankWalksInto = null;
        theOffTankIsSentTo = null;
        theMainTankHasSettled = false;
        theMainTankStoodOn = null;
        theHumansStackWasLastCentredOn = null;
        eachBotSteppedOutOfAnEnumerationFor.Clear();
        eachDamageDealerMeets.Clear();
        eachDamageDealerWasSentToMeet.Clear();
        sentToTheirStackSpots.Clear();
        theSecondWatersSlots = null;
        theSecondLightningWasTakenOnceTheMainTankSettled = false;
        meleeTwosSpotWasSentAs = null;
        theWaitsAfterEnumerationWereTaken = false;
        theHumanPassedOn = null;
    }

    private void StartWhereTheFirstWaterLeftEveryone()
    {
        var left = WhereTheFirstWaterLeftThem[state.Chakrams];
        var offTank = TheOffTanksSpotBesideCruiseChaserAtTheFirstWater(left.CruiseChaser);
        fight.Stand(TeaP2Boss.BruteJustice, new Placement(OnTheFloor(left.BruteJustice), 0f).Face(OnTheFloor(TheMainTanksSpotAtTheNorthWall)));
        fight.Stand(TeaP2Boss.CruiseChaser, new Placement(OnTheFloor(left.CruiseChaser), 0f).Face(OnTheFloor(offTank)));
        world.Events.Add(0f, () =>
        {
            EveryoneStandsWhereTheFirstWaterLeftThem(left, offTank);
            TheFightStandsAsTheFirstWaterLeftIt();
        });
    }

    private static Vector2 TheOffTanksSpotBesideCruiseChaserAtTheFirstWater(Vector2 cruiseChaser)
        => Off(cruiseChaser, TheOffTankStandsFromCruiseChaserBy, 180f - TheOffTankStepsOffHisFacingByDegrees);

    private void EveryoneStandsWhereTheFirstWaterLeftThem((Vector2 BruteJustice, Vector2 CruiseChaser, Vector2 M1, Vector2 M2) left, Vector2 offTank)
    {
        var firstWater = state.FirstWater[0];
        var lightning = state.FirstLightning[0];
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = TheMainTanksSpotAtTheNorthWall, [OffTank] = offTank,
            [firstWater] = Off(D, EveryoneLeavesTheWaterTo, TheWatersCarrierLeavesAlongBearing),
            [firstWater == RegenHealer ? ShieldHealer : RegenHealer] = Off(D, EveryoneLeavesTheWaterTo, 0f),
            [PhysRangedDps] = Off(D, EveryoneLeavesTheWaterTo, 180f), [CasterDps] = Off(D, EveryoneLeavesTheWaterTo, 130f),
            [MeleeDpsA] = left.M1, [MeleeDpsB] = left.M2,
        };
        var beside = TheEdgeBeside(TheMainTanksSpotAtTheNorthWall).OrderBy(spot => spot.X).ToList();
        var east = state.Chakrams is TeaP2ChakramAxis.NortheastSouthwest or TeaP2ChakramAxis.EastWest && lightning is MeleeDpsA or CasterDps;
        spots[lightning] = east ? beside[^1] : beside[0];
        var faces = PerRole.All.ToDictionary(seat => seat, _ => Vector2.Zero);
        if (lightning == PhysRangedDps && !IsABot(PhysRangedDps))
        {
            var from = spots[PhysRangedDps];
            spots[PhysRangedDps] = from + Vector2.Normalize(ThePhysicalRangedsMissileBait - from) * AHumanPhysicalRangedHasWalkedFromItsLightningBy;
            faces[PhysRangedDps] = ThePhysicalRangedsMissileBait;
        }
        foreach (var (seat, spot) in spots)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            member.StopMoving();
            member.SetPosition(new Placement(OnTheFloor(spot), 0f).Face(OnTheFloor(faces[seat])));
        }
    }

    private void TheFightStandsAsTheFirstWaterLeftIt()
    {
        var wentOffAt = -TheWaterAndLightningWentOffBeforeMissileCommandBy;
        fight.TornadoRises(OnTheFloor(D), roseAt: wentOffAt + P2Duration.TornadoRisesAfterTheWater);
        foreach (var (seat, colour) in state.FirstNisi)
            if (world.Party.Get(TeaP2BjccPlan.PassPartner(seat)) is { } copy) fight.Nisi.Give(copy, colour, TheFirstPassCopiesHaveLeftAtMissileCommand);
        var compressedLeft = wentOffAt + P2Duration.CompressedMovesAfterItGoesOff + P2Duration.CompressedAfterItMoves;
        if (world.Party.Get(TheSecondWatersCarrierAsTheFirstWaterLeftIt()) is { } water) fight.Compressed.Land(TeaP2Element.Water, water, compressedLeft);
        if (world.Party.Get(MainTank) is { } mainTank) fight.Compressed.Land(TeaP2Element.Lightning, mainTank, compressedLeft);
        var resistanceDownLeft = wentOffAt + P2Duration.ResistanceDownAfterItGoesOff + P2Duration.ResistanceDown;
        if (world.Party.Get(state.FirstWater[0]) is { } healer) fight.Compressed.GiveResistanceDown(healer, TeaP2Element.Water, resistanceDownLeft);
        if (world.Party.Get(state.FirstLightning[0]) is { } damageDealer) fight.Compressed.GiveResistanceDown(damageDealer, TeaP2Element.Lightning, resistanceDownLeft);
    }

    private PartyRole TheSecondWatersCarrierAsTheFirstWaterLeftIt()
    {
        var firstWater = state.FirstWater[0];
        var inIt = new[] { RegenHealer, ShieldHealer, PhysRangedDps, CasterDps }.Where(seat => seat != state.FirstLightning[0]).ToList();
        return state.FirstWaterMovesTo.First(seat => inIt.Contains(seat) && seat != firstWater);
    }

    private void MissileCommandIntoVerdict(float start)
    {
        missileCommandStart = start;
        var rules = new ContactRules("P2 Missile Command", NoTwoWhoseTouchWouldHandOnANisiTooSoonMeet, BotsKeepFromEachOther, BotsKeepFromTheHuman,
            P2Geometry.NisiContact, TeaConstants.Geometry.ArenaRadius, WhereNobodyMayStandInMissileCommand);
        if (traffic is { } chakrams) world.Events.Add(start, () => chakrams.GoesOnUnder(rules));
        else traffic = new ContactTraffic(world, rules);
        var planner = traffic;
        planner.Hold(start + TheMissilesAreReadAt, TheBaiters);
        planner.Hold(start + TheMinefieldIsReadAt, TheBaiters);
        planner.Hold(start + EnumerationGoesOffAt, PerRole.All.Where(seat => seat != (state.IceOn == MainTank ? OffTank : MainTank)));
        planner.Hold(start + MissileCommandEndsAt, PerRole.All);

        EveryLook(TheHumanIsWatchedEvery, start, start + MissileCommandEndsAt, at => world.Events.Add(at, planner.KeepWatchingTheHuman));
        world.Events.Add(start + TheBaitsAreTakenAt, TheBaitersTakeTheSouthWallAndTheOthersWaitOnTheirSpotsAsDrawn);
        world.Events.Add(start + TheBaitersStepNorthAt, TheTwoBaitersStepNorthOutOfTheirMissiles);
        world.Events.Add(start + TheTriosFormAt, EachTrioFormsRoundItsMarkedPlayerAndTheIceTankTakesTheIce);
        EveryLook(MissileCommandLooksEvery, start + TheTriosAreFirstWatchedAt, start + TheTriosAreLastWatchedAt, at => world.Events.Add(at, () =>
        {
            EachTrioCentresOnAHumanMarkedPlayerOffItsSpot();
            EachBotStepsOutOfAnEnumerationItIsNotIn();
        }));
        EveryLook(MissileCommandLooksEvery, start + TheLooksAfterEnumerationBeginAt, start + MissileCommandEndsAt, at => world.Events.Add(at, () =>
        {
            TheMainTankSettlesOnceItHasStoodStillOutOfTheIce();
            if (at <= start + TheMinesAndThePassesAreLastLookedForAt + 0.001f)
            {
                TheOffTankSetsOffBothMinesTheNearerFirst();
                TheIceTankComesBackAndEachDamageDealerMeetsItsSupportAgain();
            }
            EachPairThatSharesItsColourTakesItsStackSpots();
            TheFirstWatersHealerStaysBesideTheMainTank();
            TheMeleeTwoKeepsNineYalmsFromALiveMine();
            TheWaterSlotsGoToWhoeverStandsOnThem();
        }));
        if (!state.Parts.Plays(TeaP2BjccPart.Verdict)) world.Events.Add(start + MissileCommandEndsAt, planner.StandDown);
    }

    private bool NoTwoWhoseTouchWouldHandOnANisiTooSoonMeet(SimCharacter a, SimCharacter b)
        => fight.Nisi.MustNotMeet(a, b) || fight.Nisi.Held(a) is not null && OneOfTheTwoCopiesRunsOutFirst(a, b);

    private bool OneOfTheTwoCopiesRunsOutFirst(SimCharacter a, SimCharacter b)
        => MathF.Abs(fight.Nisi.SecondsLeft(a) - fight.Nisi.SecondsLeft(b)) > TwoCopiesOfOneColourRunOutApartBy;

    private float Elapsed(float time) => missileCommandStart + time;

    private IReadOnlyList<TrafficHazard> WhereNobodyMayStandInMissileCommand()
    {
        var hazards = new List<TrafficHazard>();
        foreach (var tornado in fight.Tornadoes.Where(tornado => !tornado.Gone))
        {
            var round = tornado.Rage.BotsWalkRound + TheBotsKeepOutOfATornadoBy;
            hazards.Add(TrafficHazard.Circle(Flat(tornado.Centre), round, 0f, float.PositiveInfinity));
            if (!tornado.Frozen)
                hazards.Add(TrafficHazard.Circle(Flat(tornado.Centre), round, tornado.FirstChecksAt - ABotIsOutOfATornadoBeforeItsFirstCheckBy, float.PositiveInfinity));
        }
        TheCirclesCastUnderTheTwoFarthest(hazards, fight.EarthMissileSpots, Elapsed(TheMissilesAreCastAt), Elapsed(TheMissilesAreDecidedAt));
        foreach (var spot in fight.EarthMissileSpots)
            hazards.Add(TrafficHazard.Circle(Flat(spot), P2Geometry.SludgeRadius + APuddleIsKeptOutOfBy, Elapsed(TheSludgeLiesAt), Elapsed(TheSludgeLeavesAt)));
        TheCirclesCastUnderTheTwoFarthest(hazards, fight.MinefieldSpots, Elapsed(TheMinefieldIsCastAt), Elapsed(TheMinefieldIsDecidedAt));
        foreach (var mine in TheMinesStillToGoOff())
        {
            hazards.Add(TrafficHazard.Circle(Flat(mine), AMineGoesOffWithin + ACircleIsKeptOutOfBy, Elapsed(TheMinefieldIsCastAt), float.PositiveInfinity, spares: [OffTank]));
            hazards.Add(TrafficHazard.Circle(Flat(mine), AMinesBlastReaches + AMinesBlastIsKeptOutOfBy, Elapsed(TheMinesLieAt), float.PositiveInfinity, spares: [OffTank]));
        }
        var (stackFrom, stackUntil) = (Elapsed(EnumerationGoesOffAt) - AStackIsKeptOutOfFromBeforeItGoesOff, Elapsed(EnumerationGoesOffAt) + AStackIsKeptOutOfUntilAfterItGoesOff);
        if (Seat(fight.IceTank) is { } iceTank && fight.IceTank.IsAlive())
            hazards.Add(TrafficHazard.Circle(WhereTheIceTankTakesTheIce(iceTank), TheIceMissileReaches + TheIceMissileIsKeptOutOfBy, stackFrom, stackUntil, spares: [iceTank]));
        var marked = state.EnumerationOn;
        foreach (var member in fight.Enumerations.Marked.Where(member => member.IsAlive()))
            if (Seat(member) is { } seat && TeaP2BjccPlan.TrioOf(seat, marked) is { } stack)
                hazards.Add(TrafficHazard.Circle(WhereTheMarkedOneStands(seat, stack), P2Geometry.EnumerationRadius + AnEnumerationIsKeptOutOfBy, stackFrom, stackUntil,
                    spares: TheSixOfTheStacks.Where(each => TeaP2BjccPlan.TrioOf(each, marked) == stack).ToList()));
        if (fight.Ice.LandedOn is { } ice)
        {
            var small = P2Geometry.SmallIceRadius + APuddleIsKeptOutOfBy;
            var theIceTank = Seat(fight.IceTank) is { } iceTankSeat ? new[] { iceTankSeat } : [];
            hazards.Add(TrafficHazard.Circle(Flat(ice), small, Elapsed(TheSmallIceSettlesAt), Elapsed(TheSmallIceLeavesAt), spares: theIceTank));
            var theOffTankWhileItSetsOffTheMines = fight.Mines.AnyLive ? new[] { OffTank } : [];
            hazards.Add(TrafficHazard.Circle(Flat(ice), small, Elapsed(TheIceTankIsOutOfTheSmallIceBy), Elapsed(TheSmallIceLeavesAt), spares: theOffTankWhileItSetsOffTheMines));
            if (world.Events.Elapsed >= Elapsed(WhoeverStandsWhereTheIceWillGrowLeavesItAt) - 0.001f)
                hazards.Add(TrafficHazard.Circle(Flat(ice), P2Geometry.GrownIceRadius + APuddleIsKeptOutOfBy, Elapsed(TheIceGrowsAt), Elapsed(TheGrownIceLeavesAt),
                    spares: theOffTankWhileItSetsOffTheMines));
        }
        return hazards;
    }

    private static void TheCirclesCastUnderTheTwoFarthest(List<TrafficHazard> hazards, IEnumerable<Vector3> spots, float castAt, float decidedAt)
    {
        foreach (var spot in spots)
        {
            var reach = AMissileReaches + ACircleIsKeptOutOfBy;
            hazards.Add(TrafficHazard.Circle(Flat(spot), reach, castAt, decidedAt));
            hazards.Add(TrafficHazard.Circle(Flat(spot), reach, decidedAt - AHazardIsKeptOutOfFromBeforeItIsDecided, decidedAt));
        }
    }

    private IEnumerable<Vector3> TheMinesStillToGoOff()
        => fight.Mines.Laid.Count > 0 ? fight.Mines.Laid.Where(mine => mine.WentOffAt is null).Select(mine => mine.At) : fight.MinefieldSpots;

    private Vector2 WhereItWillStand(PartyRole seat)
        => IsABot(seat) && traffic is { } planner && planner.IsOnItsWay(seat) && planner.Destination(seat) is { } going ? going : Flat(world.Party.Get(seat)!.Position);

    private Vector2 WhereTheIceTankTakesTheIce(PartyRole iceTank)
        => !IsABot(iceTank) ? Flat(world.Party.Get(iceTank)!.Position) : iceTank == MainTank ? TheMainTanksIceDrop() : TheOffTanksIceDrop();

    private Vector2 WhereTheMarkedOneStands(PartyRole seat, Stack stack) => IsABot(seat) ? TheStacksCentre(stack) : Flat(world.Party.Get(seat)!.Position);

    private void TheBaitersTakeTheSouthWallAndTheOthersWaitOnTheirSpotsAsDrawn()
    {
        var baiters = new Dictionary<PartyRole, Order> { [OffTank] = new(TheOffTanksMissileBait, BaitJitter), [PhysRangedDps] = new(ThePhysicalRangedsMissileBait, BaitJitter) };
        var melee = new[] { MeleeDpsA, MeleeDpsB }.ToDictionary(seat => seat, seat => new Order(TheSpotItWaitsOnAsTheMissilesAreBaited(seat)!.Value, BaitJitter));
        var healersAndR2 = new[] { RegenHealer, ShieldHealer, CasterDps }.ToDictionary(seat => seat, seat => new Order(TheSpotItWaitsOnAsTheMissilesAreBaited(seat)!.Value, BaitJitter));
        var human = world.Party.PlayerRole;
        ExpectTheHumanAt(TheHumansSpotsFromTheBaits(human));
        traffic!.Send(baiters, deadline: Elapsed(TheBaitersAreOnTheirBaitsBy));
        traffic.Send(melee, deadline: Elapsed(TheOthersAreByTheStacksBy));
        traffic.Send(healersAndR2, deadline: Elapsed(TheOthersAreByTheStacksBy));
    }

    private void ThenExpectTheHumanWhereMissileCommandFirstSendsIt()
    {
        if (!state.Parts.Plays(TeaP2BjccPart.MissileCommand) || IsABot(world.Party.PlayerRole)) return;
        if (TheSpotItTakesAsMissileCommandBegins(world.Party.PlayerRole) is { } spot) traffic!.ThenExpectTheHumanToVisit([spot]);
    }

    private static Vector2? TheSpotItTakesAsMissileCommandBegins(PartyRole seat) => seat switch
    {
        OffTank => TheOffTanksMissileBait,
        PhysRangedDps => ThePhysicalRangedsMissileBait,
        MainTank => TheMainTanksSpotAtTheNorthWall,
        _ => TheSpotItWaitsOnAsTheMissilesAreBaited(seat),
    };

    private static Vector2? TheSpotItWaitsOnAsTheMissilesAreBaited(PartyRole seat) => seat switch
    {
        RegenHealer => TheRegenHealerWaitsAsTheMissilesAreBaitedOn,
        ShieldHealer => TheShieldHealerWaitsAsTheMissilesAreBaitedOn,
        CasterDps => TheCasterWaitsAsTheMissilesAreBaitedOn,
        MeleeDpsA => MeleeOneWaitsAsTheMissilesAreBaitedOn,
        MeleeDpsB => MeleeTwoWaitsAsTheMissilesAreBaitedOn,
        _ => null,
    };

    private Vector2[] TheHumansSpotsFromTheBaits(PartyRole human) => human switch
    {
        OffTank => [TheOffTanksMissileBait, Northward(TheOffTanksMissileBait), state.IceOn == OffTank ? TheOffTanksIceDrop() : Westward(Northward(TheOffTanksMissileBait))],
        PhysRangedDps => [ThePhysicalRangedsMissileBait, Northward(ThePhysicalRangedsMissileBait), TheStackSpot(PhysRangedDps, state.EnumerationOn)],
        MainTank => state.IceOn == MainTank ? [TheMainTanksSpotAtTheNorthWall, TheMainTanksIceDrop()] : [TheMainTanksSpotAtTheNorthWall],
        _ => [TheSpotItWaitsOnAsTheMissilesAreBaited(human)!.Value, TheStackSpot(human, state.EnumerationOn)],
    };

    private static Vector2 Northward(Vector2 spot) => spot - new Vector2(0f, TheBaitersStepNorthBy);

    private static Vector2 Westward(Vector2 mine) => mine - new Vector2(TheOffTankWaitsWestOfItsMineBy, 0f);

    private void TheTwoBaitersStepNorthOutOfTheirMissiles()
    {
        var orders = new Dictionary<PartyRole, Order>();
        foreach (var missile in fight.EarthMissileSpots.Select(Flat))
        {
            if (world.Party.ActiveMembers().MinBy(member => Vector2.Distance(Flat(member.Position), missile)) is not { } under
                || Seat(under) is not ({ } seat and (OffTank or PhysRangedDps)))
                continue;
            orders[seat] = new Order(Northward(missile), 0f);
        }
        var human = world.Party.PlayerRole;
        if (orders.TryGetValue(human, out var its))
            ExpectTheHumanAt(its.Destination, human == OffTank && state.IceOn != OffTank ? Westward(its.Destination) : human == OffTank ? TheOffTanksIceDrop() : TheStackSpot(human, state.EnumerationOn));
        if (orders.Count > 0) traffic!.Send(orders, deadline: Elapsed(TheBaitersHaveSteppedNorthBy));
    }

    private static Vector2 TheStacksCentre(Stack stack) => stack == Stack.Left ? TheLeftStacksCentre : TheRightStacksCentre;

    private static Vector2 TheStacksHealersSpot(Stack stack)
        => Off(TheStacksCentre(stack), AStackSpotIsOutFromItsCentreBy, stack == Stack.Left ? TheLeftHealerStandsOnBearing : TheRightHealerStandsOnBearing);

    private static Vector2 TheStacksFlexersSpot(Stack stack)
        => stack == Stack.Left
            ? Off(TheLeftStacksCentre, TheLeftFlexerStandsOutFromItsCentreBy, TheLeftFlexerStandsOnBearing)
            : Off(TheRightStacksCentre, TheRightFlexerStandsOutFromItsCentreBy, TheRightFlexerStandsOnBearing);

    private static Vector2 TheStacksPartnersSpot(Stack stack)
        => Off(TheStacksCentre(stack), AStackSpotIsOutFromItsCentreBy, stack == Stack.Left ? TheLeftPartnerStandsOnBearing : TheRightPartnerStandsOnBearing);

    private static bool FlexesBetweenTheStacks(PartyRole seat) => seat is MeleeDpsA or PhysRangedDps;

    private static Vector2 TheStackSpot(PartyRole seat, IReadOnlyList<PartyRole> marked)
    {
        if (TeaP2BjccPlan.TrioOf(seat, marked) is not { } stack) return seat == OffTank ? TheOffTanksMissileBait : TheMainTanksSpotAtTheNorthWall;
        if (seat is RegenHealer or ShieldHealer) return TheStacksHealersSpot(stack);
        if (marked.Contains(seat)) return TheStacksCentre(stack);
        return FlexesBetweenTheStacks(seat) ? TheStacksFlexersSpot(stack) : TheStacksPartnersSpot(stack);
    }

    private Vector2 TheStandingTornado() => fight.Tornadoes.FirstOrDefault(tornado => !tornado.Gone) is { } tornado ? Flat(tornado.Centre) : D;

    private Vector2 TheMainTanksIceDrop() => Off(TheStandingTornado(), TheIceIsDroppedFromTheTornadoBy, TheMainTankDropsTheIceOnBearing);

    private Vector2 TheOffTanksIceDrop() => Off(TheStandingTornado(), TheIceIsDroppedFromTheTornadoBy, TheOffTankDropsTheIceOnBearing);

    private Vector2? TheMineCastUnderTheOffTank()
        => world.Party.Get(OffTank) is { } offTank && fight.MinefieldSpots.Count > 0
            ? Flat(fight.MinefieldSpots.MinBy(spot => Vector2.Distance(Flat(spot), Flat(offTank.Position))))
            : null;

    private void EachTrioFormsRoundItsMarkedPlayerAndTheIceTankTakesTheIce()
    {
        var marked = state.EnumerationOn;
        var orders = TheSixOfTheStacks.ToDictionary(seat => seat, seat => new Order(TheStackSpot(seat, marked), BaitJitter));
        var iceTank = Seat(fight.IceTank);
        theOffTanksOwnMine = TheMineCastUnderTheOffTank();
        if (iceTank == MainTank) orders[MainTank] = new Order(TheMainTanksIceDrop(), 0f);
        if (iceTank == OffTank) orders[OffTank] = new Order(TheOffTanksIceDrop(), 0f);
        else if (theOffTanksOwnMine is { } mine) orders[OffTank] = new Order(Westward(mine), BaitJitter);
        var human = world.Party.PlayerRole;
        if (orders.TryGetValue(human, out var its)) ExpectTheHumanAt(its.Destination);
        else ExpectTheHumanAt(TheMainTanksSpotAtTheNorthWall);
        traffic!.Send(WithTheHumansSecondPassStillToCome(orders), deadline: Elapsed(TheTriosAreFormedBy));
    }

    private Dictionary<PartyRole, Order> WithTheHumansSecondPassStillToCome(Dictionary<PartyRole, Order> orders)
    {
        var human = world.Party.PlayerRole;
        if (!IsABot(human) && orders.TryGetValue(human, out var its) && !TheyCarryOneColour(human, TeaP2BjccPlan.PassPartner(human)))
            orders[human] = its with { PassesWith = TeaP2BjccPlan.PassPartner(human) };
        return orders;
    }

    private void EachTrioCentresOnAHumanMarkedPlayerOffItsSpot()
    {
        var human = world.Party.PlayerRole;
        var marked = state.EnumerationOn;
        if (IsABot(human) || !marked.Contains(human) || world.Party.Get(human) is not { } member || !member.IsAlive()) return;
        if (TeaP2BjccPlan.TrioOf(human, marked) is not { } stack) return;
        var centre = TheStacksCentre(stack);
        var at = Flat(member.Position);
        var takes = Vector2.Distance(at, centre) <= AHumanMarkedPlayerIsFollowedWithin ? at : centre;
        if (Vector2.Distance(theHumansStackWasLastCentredOn ?? centre, takes) <= AMarkedPlayerHasMovedBeyond) return;
        theHumansStackWasLastCentredOn = takes;
        var orders = TheSixOfTheStacks.Where(seat => seat != human && IsABot(seat) && TeaP2BjccPlan.TrioOf(seat, marked) == stack)
                                      .ToDictionary(seat => seat, seat => new Order(OutOfTheOtherStacksEnumeration(TheStackSpot(seat, marked) - centre + takes, human), 0f));
        if (orders.Count > 0) traffic!.Send(orders, deadline: AStackLookIsDueBy());
    }

    private Vector2 OutOfTheOtherStacksEnumeration(Vector2 spot, PartyRole human)
    {
        var keepsFrom = P2Geometry.EnumerationRadius + AnEnumerationIsKeptOutOfBy;
        foreach (var other in state.EnumerationOn.Where(seat => seat != human && world.Party.Get(seat).IsAlive()))
        {
            var there = WhereItWillStand(other);
            var apart = Vector2.Distance(spot, there);
            if (apart < keepsFrom) spot = there + (apart < 1e-3f ? Vector2.UnitY : (spot - there) / apart) * keepsFrom;
        }
        return spot;
    }

    private float AStackLookIsDueBy()
        => MathF.Max(Elapsed(TheTriosAreFormedBy), MathF.Min(world.Events.Elapsed + 1f, Elapsed(EnumerationGoesOffAt) - AStackIsKeptOutOfFromBeforeItGoesOff));

    private void EachBotStepsOutOfAnEnumerationItIsNotIn()
    {
        var marked = state.EnumerationOn;
        var orders = new Dictionary<PartyRole, Order>();
        var humansMarked = fight.Enumerations.Marked.Where(member => member.IsAlive() && Seat(member) is { } markedSeat && !IsABot(markedSeat)).ToList();
        foreach (var (seat, stepped) in eachBotSteppedOutOfAnEnumerationFor.ToList())
        {
            if (humansMarked.Any(markedOne => Vector2.Distance(Flat(markedOne.Position), stepped.ItsSpot) < ABotStepsOutOfAnEnumerationTo + AMarkedPlayerHasMovedBeyond)) continue;
            eachBotSteppedOutOfAnEnumerationFor.Remove(seat);
            if (IsABot(seat) && world.Party.Get(seat).IsAlive()) orders[seat] = new Order(stepped.ItsSpot, 0f);
        }
        var goingBack = orders.Keys.ToHashSet();
        var itHasTakenItsSpot = traffic!.TheHumanHasStoodStillFor(AHumanMarkedPlayerIsReadOnceStillFor)
                                && !traffic.TheHumanHasStoodStillFor(world.Events.Elapsed - Elapsed(TheMarkersShowAt));
        foreach (var markedOne in itHasTakenItsSpot ? humansMarked : [])
        {
            if (Seat(markedOne) is not { } markedSeat || TeaP2BjccPlan.TrioOf(markedSeat, marked) is not { } stack) continue;
            var centre = Flat(markedOne.Position);
            foreach (var seat in PerRole.All)
            {
                if (seat == markedSeat || !IsABot(seat) || goingBack.Contains(seat) || TeaP2BjccPlan.TrioOf(seat, marked) == stack || world.Party.Get(seat) is not { } bot
                    || !bot.IsAlive())
                    continue;
                var steppedBefore = eachBotSteppedOutOfAnEnumerationFor.TryGetValue(seat, out var stepped);
                var itsSpot = steppedBefore ? stepped.ItsSpot : WhereItWillStand(seat);
                if (Vector2.Distance(itsSpot, centre) >= ABotStepsOutOfAnEnumerationTo) continue;
                if (steppedBefore && Vector2.Distance(stepped.For, centre) <= AMarkedPlayerHasMovedBeyond) continue;
                eachBotSteppedOutOfAnEnumerationFor[seat] = (centre, itsSpot);
                var away = Vector2.Distance(itsSpot, centre) < 1e-3f ? Vector2.UnitY : Vector2.Normalize(itsSpot - centre);
                var to = centre + away * ABotStepsOutOfAnEnumerationTo;
                if (WouldStandBesideASeatItMustNotMeet(bot, to)) continue;
                orders[seat] = new Order(to, 0f);
            }
        }
        if (orders.Count > 0) traffic!.Send(orders, deadline: AStackLookIsDueBy());
    }

    private bool WouldStandBesideASeatItMustNotMeet(SimCharacter bot, Vector2 spot)
        => PerRole.All.Any(seat => world.Party.Get(seat) is { } other && other.IsAlive() && !ReferenceEquals(other, bot) && NoTwoWhoseTouchWouldHandOnANisiTooSoonMeet(bot, other)
                                  && Vector2.Distance(WhereItWillStand(seat), spot) < ABotStaysInAnEnumerationRatherThanStandWithin);

    private void TheIceTankComesBackAndEachDamageDealerMeetsItsSupportAgain()
    {
        var orders = new Dictionary<PartyRole, Order>();
        if (!theWaitsAfterEnumerationWereTaken) TheIceTankComesBackAndTheOthersWaitForTheirPasses(orders);
        theWaitsAfterEnumerationWereTaken = true;
        EachDamageDealerMeetsItsSupportAgain(orders);
        if (orders.Count > 0) traffic!.Send(WithTheHumansSecondPassStillToCome(orders), deadline: world.Events.Elapsed + APassIsDueAfter);
    }

    private void TheIceTankComesBackAndTheOthersWaitForTheirPasses(Dictionary<PartyRole, Order> orders)
    {
        var iceTank = Seat(fight.IceTank);
        if (iceTank == MainTank) orders[MainTank] = new Order(TheMainTanksSpotAtTheNorthWallAfterItsIce, ClockJitter);
        if (fight.Mines.AnyLive) orders[PhysRangedDps] = new Order(ThePhysicalRangedWaitsClearOfTheMinesOn, WallJitter);
        if (iceTank == MainTank) orders[MeleeDpsA] = new Order(MeleeOneWaitsForAnIcedMainTankOn, WallJitter);
        var human = world.Party.PlayerRole;
        if (orders.TryGetValue(human, out var its)) ExpectTheHumanAt(its.Destination);
        else if (TeaP2BjccPlan.DamageDealers.Contains(human)) ExpectTheHumanAt(WhereItWillStand(TeaP2BjccPlan.PassPartner(human)));
    }

    private void TheMainTankSettlesOnceItHasStoodStillOutOfTheIce()
    {
        if (theMainTankHasSettled) return;
        var now = world.Events.Elapsed;
        if (Seat(fight.IceTank) != MainTank || world.Party.Get(MainTank) is not { } mainTank || !mainTank.IsAlive()
            || now >= Elapsed(AnIcedMainTankHasSettledAtTheLatest) - 0.001f)
        {
            theMainTankHasSettled = true;
            return;
        }
        var at = Flat(mainTank.Position);
        var inTheIce = fight.Ice.LandedOn is { } ice && Vector2.Distance(at, Flat(ice)) <= P2Geometry.SmallIceRadius;
        if (inTheIce || theMainTankStoodOn is not { } stood || Vector2.Distance(at, stood) > AMainTankStandsStillWithin)
        {
            theMainTankStoodOn = at;
            theMainTankStoodStillSince = now;
            return;
        }
        if (now - theMainTankStoodStillSince >= AnIcedMainTankHasSettledOnceStillFor - 0.001f) theMainTankHasSettled = true;
    }

    private void TheOffTankSetsOffBothMinesTheNearerFirst()
    {
        if (!IsABot(OffTank) || world.Party.Get(OffTank) is not { } offTank || !offTank.IsAlive()) return;
        var at = Flat(offTank.Position);
        theOffTanksMinesInTurn ??= TheMinesTheNearerFirst(at);
        if (theOffTankWalksInto is { } walksInto && !MineStillToGoOff(walksInto.Mine) && traffic!.IsOnItsWay(OffTank)) return;
        var live = theOffTanksMinesInTurn.Where(MineStillToGoOff).ToList();
        if (live.Count == 0)
        {
            SendTheOffTankTo(TheOffTanksSpotForTheSecondPass, ClockJitter);
            return;
        }
        var next = live[0];
        var deadline = Elapsed(TheyCarryOneColour(PhysRangedDps, OffTank) ? TheOffTankIsThroughTheMinesBeforeTheyAreLeftBy : TheOffTankIsThroughTheMinesBeforeItsPassBy);
        var regardless = world.Events.Elapsed + TheWalkStillAheadOverTheMines(at, live) / TheOffTanksWalkingSpeed > deadline - MissileCommandLooksEvery;
        var straightIntoItsOwn = theOffTankWalksStraightIntoItsOwnMine && next == theOffTanksMinesInTurn[0];
        if (regardless || straightIntoItsOwn)
        {
            SendTheOffTankTo(TheOffTanksWayInto(next, at), 0f);
            return;
        }
        if (theOffTankHoldsFor is not { } holds || holds.Mine != next)
        {
            var away = Vector2.Distance(at, Flat(next)) < 1e-3f ? -Vector2.UnitX : Vector2.Normalize(at - Flat(next));
            holds = (next, Flat(next) + away * TheOffTankHoldsFromAMinesCentreBy);
            theOffTankHoldsFor = holds;
            SendTheOffTankTo(holds.Spot, 0f);
            return;
        }
        if (traffic!.IsOnItsWay(OffTank) || Vector2.Distance(at, holds.Spot) > TheOffTankHasReachedItsHoldPointWithin) return;
        if (NobodyElseStandsNear(offTank, next)) SendTheOffTankTo(TheOffTanksWayInto(next, at), 0f);
    }

    private Vector2 TheOffTanksWayInto(Vector3 mine, Vector2 from)
    {
        if (theOffTankWalksInto is { } walks && walks.Mine == mine) return walks.Spot;
        var spot = APastTheEdgeOf(mine, from);
        theOffTankWalksInto = (mine, spot);
        return spot;
    }

    private static Vector2 APastTheEdgeOf(Vector3 mine, Vector2 from)
    {
        var away = Vector2.Distance(from, Flat(mine)) < 1e-3f ? -Vector2.UnitX : Vector2.Normalize(from - Flat(mine));
        return Flat(mine) + away * (AMineGoesOffWithin - TheOffTankWalksIntoAMinePastItsEdgeBy);
    }

    private List<Vector3> TheMinesTheNearerFirst(Vector2 at)
    {
        theOffTankWalksStraightIntoItsOwnMine = Seat(fight.IceTank) == OffTank;
        var mines = fight.Mines.Laid.Where(mine => mine.WentOffAt is null).Select(mine => mine.At).OrderBy(mine => Vector2.Distance(at, Flat(mine))).ToList();
        if (theOffTankWalksStraightIntoItsOwnMine && theOffTanksOwnMine is { } own)
            mines = mines.OrderBy(mine => Vector2.Distance(Flat(mine), own)).ToList();
        return mines;
    }

    private bool MineStillToGoOff(Vector3 mine)
        => fight.Mines.Laid.Any(laid => laid.WentOffAt is null && Vector3.Distance(laid.At, mine) <= AMineIsNoLongerWhereItLayBeyond);

    private static float TheWalkStillAheadOverTheMines(Vector2 from, IEnumerable<Vector3> mines)
    {
        var ahead = 0f;
        foreach (var mine in mines.Select(Flat))
        {
            var apart = Vector2.Distance(from, mine);
            if (apart <= AMineGoesOffWithin) continue;
            ahead += apart - AMineGoesOffWithin;
            from = mine + Vector2.Normalize(from - mine) * AMineGoesOffWithin;
        }
        return ahead;
    }

    private bool NobodyElseStandsNear(SimCharacter offTank, Vector3 mine)
        => world.Party.ActiveMembers().All(member => ReferenceEquals(member, offTank) || Vector2.Distance(Flat(member.Position), Flat(mine)) > TheOffTankWalksInOnlyWithNobodyElseWithin);

    private void SendTheOffTankTo(Vector2 spot, float jitter)
    {
        if (theOffTankIsSentTo is { } sent && Vector2.Distance(sent, spot) < 0.01f) return;
        theOffTankIsSentTo = spot;
        traffic!.Send(new Dictionary<PartyRole, Order> { [OffTank] = new(spot, jitter) },
            deadline: MathF.Max(world.Events.Elapsed + MissileCommandLooksEvery, Elapsed(TheOffTankIsThroughTheMinesBeforeItsPassBy)));
    }

    private bool TheOffTankIsStillAmongTheMines => fight.Mines.AnyLive || fight.Mines.Laid.Count == 0;

    private void EachDamageDealerMeetsItsSupportAgain(Dictionary<PartyRole, Order> orders)
    {
        foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
        {
            if (!IsABot(damageDealer) || sentToTheirStackSpots.Contains(damageDealer) || world.Party.Get(damageDealer) is not { } member || !member.IsAlive()) continue;
            if (HasPassedItsColour(damageDealer)) continue;
            if (damageDealer == PhysRangedDps && TheOffTankIsStillAmongTheMines) continue;
            if (damageDealer == MeleeDpsA && !theMainTankHasSettled) continue;
            var takenByOthers = eachDamageDealerMeets.Where(pair => pair.Key != damageDealer && IsABot(pair.Key)).Select(pair => pair.Value).ToHashSet();
            if (WhomItWalksOnto(damageDealer, takenByOthers) is not { } support || support == OffTank && TheOffTankIsStillAmongTheMines) continue;
            eachDamageDealerMeets[damageDealer] = support;
            var at = Flat(member.Position);
            var supportStands = WhereItWillStand(support);
            var follows = Vector2.Distance(at, supportStands) <= ADamageDealerFollowsItsSupportWithin;
            if (eachDamageDealerWasSentToMeet.TryGetValue(damageDealer, out var sent) && sent.Support == support && sent.Follows == follows
                && (follows || Vector2.Distance(sent.For, supportStands) <= ASupportHasMovedBeyond))
                continue;
            eachDamageDealerWasSentToMeet[damageDealer] = (support, supportStands, follows);
            var away = Vector2.Distance(at, supportStands) < 1e-3f ? Vector2.UnitY : Vector2.Normalize(at - supportStands);
            orders[damageDealer] = follows
                ? new Order(Flat(world.Party.Get(support)!.Position), Follows: support)
                : new Order(supportStands + away * (P2Geometry.NisiContact / 2f), 0f, PassesWith: support);
        }
    }

    private void EachPairThatSharesItsColourTakesItsStackSpots()
    {
        var now = world.Events.Elapsed;
        var going = new List<PartyRole>();
        var human = world.Party.PlayerRole;
        foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
        {
            if (TheSupportItSharesItsColourWith(damageDealer) is not { } support) continue;
            going.AddRange([damageDealer, support]);
            if ((human == damageDealer || human == support) && world.Party.Get(human) is { } member) theHumanPassedOn ??= Flat(member.Position);
        }
        if (now >= Elapsed(EveryPairGoesToItsStackSpotsAtTheLatest) - 0.001f)
            going.AddRange(TheSixOfTheStacks.Where(seat => seat != PhysRangedDps || !TheOffTankIsStillAmongTheMines));
        if (now >= Elapsed(WhoeverStandsWhereTheIceWillGrowLeavesItAt) - 0.001f)
            going.AddRange(TheSixOfTheStacks.Where(seat => StandsWhereTheIceWillGrow(seat) && !IsOnItsWayToItsPass(seat)));
        going = going.Where(seat => TheSixOfTheStacks.Contains(seat) && !sentToTheirStackSpots.Contains(seat) && world.Party.Get(seat).IsAlive()).Distinct().ToList();
        if (going.Count == 0) return;

        var spots = TheStackSpots();
        var leaving = going.ToHashSet();
        going = going.Where(seat => !IsABot(seat) || !ASeatStillWaitsBeside(seat, spots[seat].Destination, leaving)).ToList();
        if (going.Count == 0) return;
        var orders = new Dictionary<PartyRole, Order>();
        foreach (var seat in going)
        {
            sentToTheirStackSpots.Add(seat);
            orders[seat] = TheSecondPassItStillOwes(seat) is { } partner ? spots[seat] with { PassesWith = partner } : spots[seat];
        }
        if (TheFirstWatersHealer() is { } healer && going.Contains(healer))
        {
            theSecondLightningWasTakenBesideTheMainTankOn = TheMainTanksSpotForTheSecondLightning();
            theSecondLightningWasTakenOnceTheMainTankSettled = theMainTankHasSettled;
            theFirstWatersHealersSpotWasSentAs = spots[healer].Destination;
        }
        if (going.Contains(MeleeDpsB)) meleeTwosSpotWasSentAs = spots[MeleeDpsB].Destination;
        if (going.Contains(world.Party.PlayerRole)) ExpectTheHumanAt(spots[world.Party.PlayerRole].Destination);
        traffic!.Send(orders, deadline: TheStackSpotsAreDueBy());
    }

    private bool ASeatStillWaitsBeside(PartyRole seat, Vector2 spot, IReadOnlySet<PartyRole> leaving)
        => world.Party.Get(seat) is { } member
           && TheSixOfTheStacks.Any(other => other != seat && !leaving.Contains(other) && !sentToTheirStackSpots.Contains(other) && world.Party.Get(other) is { } waiting
                                            && waiting.IsAlive() && NoTwoWhoseTouchWouldHandOnANisiTooSoonMeet(member, waiting)
                                            && Vector2.Distance(Flat(waiting.Position), spot) < BotsKeepFromEachOther);

    private float TheStackSpotsAreDueBy() => MathF.Min(world.Events.Elapsed + AStackSpotIsDueAfter, MathF.Max(Elapsed(EveryStackSpotIsDueBy), world.Events.Elapsed + 0.5f));

    private PartyRole? TheSupportItSharesItsColourWith(PartyRole damageDealer)
    {
        if (world.Party.Get(damageDealer) is not { } member || !member.IsAlive() || fight.Nisi.Held(member) is not { } colour) return null;
        return Supports.Where(support => world.Party.Get(support) is { } other && other.IsAlive() && fight.Nisi.Held(other) == colour).Select(support => (PartyRole?)support).FirstOrDefault();
    }

    private PartyRole? TheSecondPassItStillOwes(PartyRole seat)
    {
        var partner = TeaP2BjccPlan.DamageDealers.Contains(seat)
            ? eachDamageDealerMeets.GetValueOrDefault(seat, TeaP2BjccPlan.PassPartner(seat))
            : eachDamageDealerMeets.Where(pair => pair.Value == seat).Select(pair => pair.Key).DefaultIfEmpty(TeaP2BjccPlan.PassPartner(seat)).First();
        if (world.Party.Get(seat) is not { } member || world.Party.Get(partner) is not { } other || !member.IsAlive() || !other.IsAlive()) return null;
        return (fight.Nisi.Held(member) is null) != (fight.Nisi.Held(other) is null) ? partner : null;
    }

    private bool IsOnItsWayToItsPass(PartyRole seat) => IsABot(seat) && eachDamageDealerMeets.ContainsKey(seat) && !HasPassedItsColour(seat);

    private bool StandsWhereTheIceWillGrow(PartyRole seat)
        => fight.Ice.LandedOn is { } ice && world.Party.Get(seat) is { } member && member.IsAlive()
           && Vector2.Distance(Flat(member.Position), Flat(ice)) <= P2Geometry.GrownIceRadius + APuddleIsKeptOutOfBy;

    private Dictionary<PartyRole, Order> TheStackSpots()
    {
        var spots = new Dictionary<PartyRole, Order>
        {
            [MeleeDpsA] = new(MeleeOnesSpotClearOfTheIce(), WallJitter),
            [MeleeDpsB] = new(MeleeTwosSpotClearOfTheIceAndTheLiveMines(), WallJitter),
        };
        if (TheFirstWatersHealer() is { } healer) spots[healer] = new Order(TheFirstWatersHealersSpotBeside(TheMainTanksSpotForTheSecondLightning()), BaitJitter);
        if (Seat(fight.Compressed.Carrier(TeaP2Element.Water)) is { } carrier) spots[carrier] = new Order(B, WallJitter);
        foreach (var (seat, slot) in TheSecondWatersSlots()) spots[seat] = new Order(slot, WallJitter);
        foreach (var seat in TheSixOfTheStacks.Where(seat => !spots.ContainsKey(seat))) spots[seat] = new Order(TheStackSpot(seat, []), WallJitter);
        return spots;
    }

    private PartyRole? TheFirstWatersHealer()
        => Healers.Where(healer => world.Party.Get(healer) is { } member && fight.Compressed.HasResistanceDown(member, TeaP2Element.Water))
                  .Select(healer => (PartyRole?)healer).FirstOrDefault() ?? state.FirstWater[0];

    private Dictionary<PartyRole, Vector2> TheSecondWatersSlots()
    {
        if (theSecondWatersSlots is { } kept) return kept;
        var slots = new Dictionary<PartyRole, Vector2>();
        var carrier = Seat(fight.Compressed.Carrier(TeaP2Element.Water));
        var otherHealer = TheFirstWatersHealer() == RegenHealer ? ShieldHealer : RegenHealer;
        if (otherHealer != carrier) slots[otherHealer] = TheSecondWatersWestSlot;
        if (carrier != PhysRangedDps) slots[PhysRangedDps] = TheSecondWatersEastSlot;
        var free = new[] { TheSecondWatersWestSlot, TheSecondWatersEastSlot }.Where(slot => !slots.ContainsValue(slot)).ToList();
        if (carrier != CasterDps && free.Count > 0) slots[CasterDps] = free[0];
        theSecondWatersSlots = slots;
        return slots;
    }

    private Vector2 TheMainTanksSpotForTheSecondLightning()
        => theMainTankHasSettled && world.Party.Get(MainTank) is { } mainTank && mainTank.IsAlive()
            ? Flat(mainTank.Position)
            : TheMainTanksSpotAtTheNorthWallOnceTheIceIsDown(Seat(fight.IceTank));

    private static Vector2 TheMainTanksSpotAtTheNorthWallOnceTheIceIsDown(PartyRole? iceTank)
        => iceTank == MainTank ? TheMainTanksSpotAtTheNorthWallAfterItsIce : TheMainTanksSpotAtTheNorthWall;

    private static Vector2 TheFirstWatersHealersSpotBeside(Vector2 mainTank)
    {
        var east = mainTank + new Vector2(TheFirstWatersHealerStandsBesideTheMainTankBy, 0f);
        var spot = Vector2.Distance(east, B) < TheFirstWatersHealerKeepsFromBBy || east.Length() > TheFirstWatersHealerStandsNoFurtherOutThan
            ? mainTank - new Vector2(TheFirstWatersHealerStandsBesideTheMainTankBy, 0f)
            : east;
        return spot.Length() > TheFirstWatersHealerStandsNoFurtherOutThan ? spot / spot.Length() * TheFirstWatersHealerStandsNoFurtherOutThan : spot;
    }

    private Vector2 MeleeOnesSpotClearOfTheIce() => ClearOfWhereTheIceLanded(MeleeOnesSpotOutOfBothStacks, fight.Ice.LandedOn is { } ice ? Flat(ice) : null);

    private Vector2 MeleeTwosSpotClearOfTheIceAndTheLiveMines()
    {
        var spot = ClearOfWhereTheIceLanded(MeleeTwosSpotOutOfBothStacks, fight.Ice.LandedOn is { } ice ? Flat(ice) : null);
        foreach (var mine in TheMinesStillToGoOff().Select(Flat))
            if (Vector2.Distance(spot, mine) < MeleeTwoKeepsFromALiveMineBy)
                spot = mine + Vector2.Normalize(spot - mine) * MeleeTwoKeepsFromALiveMineBy;
        return spot;
    }

    private static Vector2 ClearOfWhereTheIceLanded(Vector2 spot, Vector2? ice)
    {
        if (ice is not { } landed || Vector2.Distance(spot, landed) >= TheMeleeKeepFromWhereTheIceLandedBy) return spot;
        var away = Vector2.Distance(spot, landed) < 1e-3f ? Vector2.UnitY : Vector2.Normalize(spot - landed);
        return landed + away * TheMeleeKeepFromWhereTheIceLandedBy;
    }

    private void TheFirstWatersHealerStaysBesideTheMainTank()
    {
        if (TheFirstWatersHealer() is not { } healer || !IsABot(healer) || !sentToTheirStackSpots.Contains(healer) || !world.Party.Get(healer).IsAlive()) return;
        var mainTank = TheMainTanksSpotForTheSecondLightning();
        var settledSince = theMainTankHasSettled && !theSecondLightningWasTakenOnceTheMainTankSettled;
        if (!settledSince && Vector2.Distance(mainTank, theSecondLightningWasTakenBesideTheMainTankOn) <= TheMainTankHasMovedBeyond) return;
        theSecondLightningWasTakenBesideTheMainTankOn = mainTank;
        theSecondLightningWasTakenOnceTheMainTankSettled = theMainTankHasSettled;
        var spot = TheFirstWatersHealersSpotBeside(mainTank);
        if (Vector2.Distance(spot, theFirstWatersHealersSpotWasSentAs) <= TheMainTankHasMovedBeyond) return;
        theFirstWatersHealersSpotWasSentAs = spot;
        traffic!.Send(new Dictionary<PartyRole, Order> { [healer] = new(spot, BaitJitter) }, deadline: TheStackSpotsAreDueBy());
    }

    private void TheMeleeTwoKeepsNineYalmsFromALiveMine()
    {
        if (!IsABot(MeleeDpsB) || !sentToTheirStackSpots.Contains(MeleeDpsB) || !world.Party.Get(MeleeDpsB).IsAlive()) return;
        var spot = MeleeTwosSpotClearOfTheIceAndTheLiveMines();
        if (meleeTwosSpotWasSentAs is { } sent && Vector2.Distance(sent, spot) <= MeleeTwosSpotHasMovedBeyond) return;
        meleeTwosSpotWasSentAs = spot;
        traffic!.Send(new Dictionary<PartyRole, Order> { [MeleeDpsB] = new(spot, WallJitter) }, deadline: TheStackSpotsAreDueBy());
    }

    private void TheWaterSlotsGoToWhoeverStandsOnThem()
    {
        if (theHumanPassedOn is { } passed && world.Party.Get(world.Party.PlayerRole) is { } human && Vector2.Distance(Flat(human.Position), passed) <= AHumanHasLeftWhereItPassedBeyond)
            return;
        TheSpotsGoToWhoeverStandsOnThem(TheSecondWatersSlots(), sentToTheirStackSpots, WallJitter, TheStackSpotsAreDueBy());
    }
}
