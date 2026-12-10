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

namespace AnoMech.Scenarios.Tea.P2Bjcc;

public partial class TeaP2BjccLpduAi
{
    private const float TheHealersPairsCopiesHaveLeftAtVerdict = 26.75f;
    private const float TheMainTanksPairsCopyHasLeftAtVerdictAfterItsOwnIce = 29.95f;
    private const float TheMainTanksPairsCopyHasLeftAtVerdictAfterTheOffTanksIce = 28.2f;
    private const float TheOffTanksPairsCopyHasLeftAtVerdictAfterTheMainTanksIce = 29.3f;
    private const float TheOffTanksPairsCopyHasLeftAtVerdictAfterItsOwnIce = 29.55f;
    private static readonly Vector2 CruiseChaserWhereTheMissilesLeftHim = new(0.5f, 10.5f);
    private static readonly IReadOnlyDictionary<TeaP2ChakramAxis, Vector2> BruteJusticeWhereTheMainTanksIceLeftHim = new Dictionary<TeaP2ChakramAxis, Vector2>
    {
        [TeaP2ChakramAxis.NorthSouth] = new(-2.76f, -9.93f),
        [TeaP2ChakramAxis.NortheastSouthwest] = new(-2.60f, -9.20f),
        [TeaP2ChakramAxis.EastWest] = new(-2.65f, -9.36f),
        [TeaP2ChakramAxis.SoutheastNorthwest] = new(-2.67f, -9.47f),
    };

    private const float TheSecondStacksGoOffAt = 4.53f;
    private const float TheSecondWatersCarrierIsReadAt = 4.5f;
    private const float LimitCutReadsCruiseChasersFacingAt = 9.42f;
    private const float FlarethrowerPicksAt = 13.04f;
    private const float TheShieldIsJudgedAt = 19.66f;
    private const float TheThirdStacksGoOffAt = 34.26f;
    private const float PropellerWindIsDecidedAt = 52.39f;
    private const float GavelClearsEverythingAt = 57.01f;
    private const float AHoldReachesBackBy = 1.4f;

    private const float TheOffTankDragsCruiseChaserAt = 0.1f;
    private const float TheOffTankDragsOnceItsIceHasFadedAt = 0.95f;
    private const float TheOffTankIsOnItsOvershootBy = 5f;
    private const float TheOffTankFirstLooksForCruiseChaserAtRestAt = 1.6f;
    private const float TheOffTankLastLooksForCruiseChaserAtRestAt = 6f;
    private const float CruiseChaserIsTurnedBy = 8.4f;
    private const float TheSecondStacksBreakUpAt = 4.6f;
    private const float TheFinalJudgmentsAreKnownAt = 7.25f;
    private const float TheMeleeAreBesideBruteJusticeBy = 8f;
    private const float TheHealersAreOnTheLineBy = 8f;
    private const float TheRangedAreOnTheirWaitsBy = 9f;
    private const float TheSecondWatersCarrierLeavesAt = 5.55f;
    private const float TheMainTankDragsOrBaitsAt = 5.6f;
    private const float TheMainTankIsOnItsDragOrBaitBy = 8.3f;
    private const float TheMainTankFirstLooksForBruteJusticeAtRestAt = 8.45f;
    private const float TheMainTankLastLooksForBruteJusticeAtRestAt = 10.1f;
    private const float TheMainTankIsOnItsBaitAfterADragBy = 12f;
    private const float TheMeleeRetakeTheirSpotsAt = 9.5f;
    private const float TheMeleeAreOnTheirSpotsBeforeThePickBy = 12f;
    private const float TheOffTankStepsOntoTheLineAt = 9.5f;
    private const float TheMeleeFirstKeepOutsideAHumanMainTankAt = 9.5f;
    private const float TheMeleeLastKeepOutsideAHumanMainTankAt = 12.6f;
    private const float TheMainTankTakesTheLineAt = 13.8f;
    private const float TheLineStandsBy = 15f;
    private const float TheThirdPassIsFirstLookedForAt = 19.9f;
    private const float TheThirdPassIsLastLookedForAt = 26f;
    private const float AThirdPassIsDueAfter = 2.5f;
    private const float AThirdStackSpotIsDueAfter = 10f;
    private const float EveryoneLeftTakesItsThirdStackAt = 26.1f;
    private const float ALateThirdPassIsLastLookedForAt = 29.6f;
    private const float TheLineUpBeginsAt = 34.35f;
    private const float TheThirdWatersCarrierLeavesAt = 35.3f;
    private const float TheLineUpIsReachedBy = 38.4f;
    private const float CruiseChaserIsParkedBy = 40f;
    private const float TheJoinsAreFirstLookedForAt = 35.6f;
    private const float TheJoinsAreLastSentAt = 54f;
    private const float AJoinIsDueAfter = 4f;
    private const float TheOffTankLeavesCruiseChaserAt = 46.75f;
    private const float TheOffTankAndItsPartnerAreOnTheLineUpBy = 49.5f;
    private const float AJoinGoesAtOnceFrom = 50.9f;
    private const float ThePlannerStandsDownAt = 57.05f;
    private const float TheSpotsAreFirstHandedOnAt = 4.6f;
    private const float TheLineAndTheWaitsAreLastHandedOnAt = 19.9f;
    private const float TheMeleesSpotsAreLastHandedOnAt = 13f;
    private const float TheThirdStacksSpotsAreFirstHandedOnAt = 20.5f;
    private const float TheSpotsAreLastHandedOnAt = 34f;
    private const float VerdictLooksEvery = 0.25f;

    private static readonly Vector2 WhereTheOffTankDragsCruiseChaser = new(-8.39f, 7.26f);
    private const float TheOffTankOvershootsHisRestBy = 7.5f;
    private const float TheOffTankHasReachedItsOvershootWithin = 0.6f;
    private const float TheOffTankTurnsHimFrom = 5.8f;
    private const float TheOffTankTurnsHimOnBearing = 54f;
    private const float TheOffTankStandsInFrontOfTheShieldsCentreBy = 0.6f;
    private const float TheMainTankBaitsFromBruteJusticesCentreBy = 3f;
    private const float BruteJusticeIsDraggedFromATornadoWithin = 12f;
    private const float TheDragLeavesBruteJusticeFromTheTornadoBy = 12f;
    private const float TheDragTakesBruteJusticeFartherThanHeStoodBy = 1.3f;
    private const float TheDragPointStandsNoFurtherOutThan = 18.5f;
    private const float BruteJusticeRestsWhereHeWasExpectedWithin = 0.5f;
    private const float MeleeOneStandsFromBruteJusticeBy = 5.11f, MeleeOneStandsFromBruteJusticeOnBearing = 240.3f;
    private const float MeleeTwoStandsFromBruteJusticeBy = 8.30f, MeleeTwoStandsFromBruteJusticeOnBearing = 233.0f;
    private const float TheMeleeStandFartherThanAHumanMainTankBy = 1.5f;
    private const float AMeleesSpotHasMovedBeyond = 0.3f;
    private static readonly Vector2 ThePhysicalRangedWaitsOutOfTheConeOn = new(4.09f, 5.92f);
    private static readonly Vector2 TheCasterWaitsOutOfTheConeOn = new(5.85f, 2.40f);
    private static readonly Vector2 TheMainTanksPlaceInTheLine = new(-0.56f, -5.57f);
    private static readonly Vector2 TheShieldHealersPlaceInTheLine = new(-0.49f, -1.90f);
    private static readonly Vector2 TheRegenHealersPlaceInTheLine = new(-0.56f, 1.62f);
    private const float APassComesInFromOffItsSupportBy = 2.5f;
    private const float ADamageDealerFollowsItsJudgmentsSupportWithin = 3f;
    private static readonly Vector2 TheThirdLightningsHealersSpot = new(-11.77f, 6.69f);
    private static readonly Vector2 TheOffTanksSpotInTheThirdLightning = new(-11.77f, 11.06f);
    private static readonly Vector2 TheThirdWatersCarriersSpot = new(11.70f, -9.16f);
    private static readonly Vector2 MeleeOnesSpotInTheThirdWater = new(7.33f, -13.18f);
    private static readonly Vector2 MeleeTwosSpotInTheThirdWater = new(6.06f, -7.89f);
    private static readonly Vector2 TheFourthsSpotInTheThirdWater = new(12.89f, -4.58f);
    private static readonly Vector2 MarkerFour = new(7.26f, 7.12f);
    private static readonly Vector2 TheMainTanksSpotOutOfTheThirdStacks = new(-3.10f, -11.84f);
    private static readonly Vector2 TheMainTankWaitsBesideItsPlaceBy = new(0.97f, 1.83f);
    private const float TheParkRunsAlongTheWallAt = 18.8f;
    private static readonly float[] TheParkRunsByBearings = [215f, 235f, 255f, 275f];
    private static readonly Vector2 TheOffTanksPark = new(-17.19f, -6.91f);
    private const float TheParkStaysWithin = 19f;
    private const float AJoinComesInFromOffTheLineBy = 2.5f;
    private const float ACarriersLaneRunsOffTheLineBy = 4f;
    private const float APartnerFromTheWaterWaitsNorthOfItsPlaceBy = 7.5f;
    private const float TheWatersPartnersLeaveItWithin = 9.5f;
    private const float ABotCarrierStandsOnItsPlaceWithin = 0.6f;
    private const float TheMainTankStandsBesideItsPlaceWithin = 0.6f;
    private const float AHumanCarrierIsJoinedWithin = 2.5f;
    private const float AHumanCarrierIsJoinedOnceStillFor = 0.5f;
    private const float APartnerSprintsToTheOffTanksPlaceFrom = 10f;
    private const float ABotWalksAt = 6.5f;
    private const float ACarrierLeavesItsTornadoPastItsEdgeBy = 0.65f;
    private const float ACarrierIsOutOfItsTornadoWithin = 3f;
    private const float ATornadoIsWalkedRoundPastItsReachBy = 0.2f;
    private const float AStandOnTheLineUpIsWithin = 1f;

    private float verdictStart;
    private Vector2? theOffTanksOvershoot;
    private bool theOffTankHasTurnedCruiseChaser;
    private bool theMainTankDraggedBruteJustice;
    private bool theMainTankHasBaited;
    private Vector2 whereBruteJusticeWillRest;
    private PartyRole? theSecondWatersCarrier;
    private TeaP2BjccThirdStacks? theThirdStacks;
    private Dictionary<PartyRole, Vector2>? theHealersPlacesInTheLine;
    private Dictionary<PartyRole, Vector2>? theRangedsWaits;
    private Dictionary<PartyRole, Vector2>? theMeleesSpotsBesideBruteJustice;
    private Dictionary<PartyRole, Vector2>? theThirdWatersSpots;
    private Dictionary<PartyRole, Vector2>? theThirdLightningsSpots;
    private readonly HashSet<PartyRole> sentToTheLine = [];
    private readonly HashSet<PartyRole> sentToTheWaits = [];
    private readonly HashSet<PartyRole> sentBesideBruteJustice = [];
    private readonly HashSet<PartyRole> sentToTheirThirdStacks = [];
    private readonly Dictionary<PartyRole, (PartyRole Support, Vector2 For, bool Follows)> eachDamageDealerWasSentForItsJudgment = [];
    private readonly HashSet<PartyRole> sentToTheLineUp = [];
    private readonly HashSet<PartyRole> sentToJoinTheirCarrier = [];
    private PartyRole? theOffTanksPartnerWaitsOnItsPlace;
    private Vector2? theMainTanksSpotBesideItsPlace;
    private bool theMainTankHasSteppedOntoItsPlace;
    private bool theMeleeHaveTradedSpots;
    private PartyRole? theHumansThirdPassWasSentWith;
    private PartyRole? theHumansThirdPassPartner;

    private void ForgetTheVerdictPart()
    {
        theOffTanksOvershoot = null;
        theOffTankHasTurnedCruiseChaser = theMainTankDraggedBruteJustice = theMainTankHasBaited = theMainTankHasSteppedOntoItsPlace = theMeleeHaveTradedSpots = false;
        theSecondWatersCarrier = null;
        theThirdStacks = null;
        theHealersPlacesInTheLine = theRangedsWaits = theMeleesSpotsBesideBruteJustice = theThirdWatersSpots = theThirdLightningsSpots = null;
        sentToTheLine.Clear();
        sentToTheWaits.Clear();
        sentBesideBruteJustice.Clear();
        sentToTheirThirdStacks.Clear();
        eachDamageDealerWasSentForItsJudgment.Clear();
        sentToTheLineUp.Clear();
        sentToJoinTheirCarrier.Clear();
        theOffTanksPartnerWaitsOnItsPlace = null;
        theMainTanksSpotBesideItsPlace = null;
        theHumansThirdPassWasSentWith = null;
        theHumansThirdPassPartner = null;
    }

    private void StartWhereTheMissilesLeftEveryone()
    {
        var bruteJustice = state.IceOn == MainTank ? BruteJusticeWhereTheMainTanksIceLeftHim[state.Chakrams] : WhereTheFirstWaterLeftThem[state.Chakrams].BruteJustice;
        var mainTank = TheMainTanksSpotAtTheNorthWallOnceTheIceIsDown(state.IceOn);
        fight.Stand(TeaP2Boss.BruteJustice, new Placement(OnTheFloor(bruteJustice), 0f).Face(OnTheFloor(mainTank)));
        fight.Stand(TeaP2Boss.CruiseChaser, new Placement(OnTheFloor(CruiseChaserWhereTheMissilesLeftHim), 0f).Face(OnTheFloor(TheOffTanksSpotForTheSecondPass)));
        theFirstWatersHealersSpotWasSentAs = TheFirstWatersHealersSpotBeside(mainTank);
        world.Events.Add(0f, () =>
        {
            EveryoneStandsWhereTheMissilesLeftThem();
            TheFightStandsAsTheMissilesLeftIt();
        });
    }

    private Vector2 WhereTheIceLandedAsTheMissilesLeftIt()
        => Off(D, TheIceIsDroppedFromTheTornadoBy, state.IceOn == MainTank ? TheMainTankDropsTheIceOnBearing : TheOffTankDropsTheIceOnBearing);

    private void EveryoneStandsWhereTheMissilesLeftThem()
    {
        var firstWater = state.FirstWater[0];
        var carrier = TheSecondWatersCarrierAsTheFirstWaterLeftIt();
        var mainTank = TheMainTanksSpotAtTheNorthWallOnceTheIceIsDown(state.IceOn);
        var ice = WhereTheIceLandedAsTheMissilesLeftIt();
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = mainTank, [OffTank] = TheOffTanksSpotForTheSecondPass,
            [MeleeDpsA] = ClearOfWhereTheIceLanded(MeleeOnesSpotOutOfBothStacks, ice), [MeleeDpsB] = ClearOfWhereTheIceLanded(MeleeTwosSpotOutOfBothStacks, ice),
            [firstWater] = TheFirstWatersHealersSpotBeside(mainTank), [carrier] = B,
        };
        var otherHealer = firstWater == RegenHealer ? ShieldHealer : RegenHealer;
        if (otherHealer != carrier) spots[otherHealer] = TheSecondWatersWestSlot;
        if (carrier != PhysRangedDps) spots[PhysRangedDps] = TheSecondWatersEastSlot;
        if (carrier != CasterDps) spots[CasterDps] = carrier == otherHealer ? TheSecondWatersWestSlot : TheSecondWatersEastSlot;
        foreach (var (seat, spot) in spots)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            member.StopMoving();
            member.SetPosition(new Placement(OnTheFloor(spot), 0f).Face(Vector3.Zero));
        }
        var human = world.Party.PlayerRole;
        if (!IsABot(human) && spots.TryGetValue(human, out var itsOwn)) ExpectTheHumanAt(itsOwn);
    }

    private void TheFightStandsAsTheMissilesLeftIt()
    {
        fight.Gaol.Stand(OnTheFloor(D));
        fight.Ice.LayTheGrown(OnTheFloor(WhereTheIceLandedAsTheMissilesLeftIt()), TheGrownIceLeavesAt - MissileCommandEndsAt);
        foreach (var (seat, colour) in state.FirstNisi)
            if (world.Party.Get(seat) is { } member) fight.Nisi.Give(member, colour, ThePassTwoCopyHasLeftAtVerdict(seat));
        var wentOffAt = -(P2Duration.VerdictPartStartsAt - P2Duration.MissileCommandPartStartsAt + TheWaterAndLightningWentOffBeforeMissileCommandBy);
        var compressedLeft = wentOffAt + P2Duration.CompressedMovesAfterItGoesOff + P2Duration.CompressedAfterItMoves;
        if (world.Party.Get(TheSecondWatersCarrierAsTheFirstWaterLeftIt()) is { } water) fight.Compressed.Land(TeaP2Element.Water, water, compressedLeft);
        if (world.Party.Get(MainTank) is { } mainTank) fight.Compressed.Land(TeaP2Element.Lightning, mainTank, compressedLeft);
        var resistanceDownLeft = wentOffAt + P2Duration.ResistanceDownAfterItGoesOff + P2Duration.ResistanceDown;
        if (world.Party.Get(state.FirstWater[0]) is { } healer) fight.Compressed.GiveResistanceDown(healer, TeaP2Element.Water, resistanceDownLeft);
        if (world.Party.Get(state.FirstLightning[0]) is { } damageDealer) fight.Compressed.GiveResistanceDown(damageDealer, TeaP2Element.Lightning, resistanceDownLeft);
    }

    private float ThePassTwoCopyHasLeftAtVerdict(PartyRole seat)
    {
        var pair = new[] { seat, TeaP2BjccPlan.PassPartner(seat) };
        if (pair.Contains(MainTank))
            return state.IceOn == MainTank ? TheMainTanksPairsCopyHasLeftAtVerdictAfterItsOwnIce : TheMainTanksPairsCopyHasLeftAtVerdictAfterTheOffTanksIce;
        if (pair.Contains(OffTank))
            return state.IceOn == MainTank ? TheOffTanksPairsCopyHasLeftAtVerdictAfterTheMainTanksIce : TheOffTanksPairsCopyHasLeftAtVerdictAfterItsOwnIce;
        return TheHealersPairsCopiesHaveLeftAtVerdict;
    }

    private void VerdictIntoGavel(float start)
    {
        verdictStart = start;
        var rules = new ContactRules("P2 Verdict", NoTwoWhoseTouchWouldHandOnANisiTooSoonMeet, BotsKeepFromEachOther, BotsKeepFromTheHuman,
            P2Geometry.NisiContact, TeaConstants.Geometry.ArenaRadius, WhereNobodyMayStandInTheVerdict) { KeepsApartOnceApart = true };
        if (traffic is { } earlier) world.Events.Add(start, () => earlier.GoesOnUnder(rules));
        else traffic = new ContactTraffic(world, rules);
        var planner = traffic;
        var firstWater = state.FirstWater[0];
        planner.Hold(Verdicts(TheSecondStacksGoOffAt), [MainTank, firstWater, firstWater == RegenHealer ? ShieldHealer : RegenHealer, PhysRangedDps, CasterDps]);
        planner.Hold(Verdicts(LimitCutReadsCruiseChasersFacingAt), [OffTank]);
        planner.Hold(Verdicts(FlarethrowerPicksAt), [MainTank, MeleeDpsA, MeleeDpsB]);
        planner.Hold(Verdicts(TheShieldIsJudgedAt), PerRole.All);
        planner.Hold(Verdicts(TheThirdStacksGoOffAt), PerRole.All.Where(seat => seat != MainTank));
        for (var decision = Verdicts(PropellerWindIsDecidedAt); decision < Verdicts(GavelClearsEverythingAt); decision += AHoldReachesBackBy)
            planner.Hold(decision, PerRole.All);
        planner.Hold(Verdicts(GavelClearsEverythingAt), PerRole.All);
        planner.Plant(Verdicts(TheLineStandsBy), Verdicts(ALateThirdPassIsLastLookedForAt), StandsInTheLineForTheThirdPass);
        planner.Plant(Verdicts(TheLineUpIsReachedBy), Verdicts(ThePlannerStandsDownAt), StandsOnTheLineUpForTheFourthPass);

        EveryLook(TheHumanIsWatchedEvery, start + TheHumanIsWatchedEvery, start + ThePlannerStandsDownAt - TheHumanIsWatchedEvery,
            at => world.Events.Add(at, planner.KeepWatchingTheHuman));
        EveryLook(VerdictLooksEvery, start + VerdictLooksEvery, start + TheSecondWatersCarrierIsReadAt,
            at => world.Events.Add(at, TheFirstWatersHealerStaysBesideTheMainTankForTheSecondLightning));
        world.Events.Add(start + TheSecondWatersCarrierIsReadAt, TheSecondWatersCarrierIsKnownBeforeItGoesOff);
        world.Events.Add(start + (state.IceOn == OffTank ? TheOffTankDragsOnceItsIceHasFadedAt : TheOffTankDragsCruiseChaserAt), TheOffTankDragsCruiseChaserSouthWest);
        EveryLook(VerdictLooksEvery, start + TheOffTankFirstLooksForCruiseChaserAtRestAt, start + TheOffTankLastLooksForCruiseChaserAtRestAt,
            at => world.Events.Add(at, TheOffTankTurnsCruiseChaserToTheMiddleOnceHeHasComeToRest));
        world.Events.Add(start + TheSecondStacksBreakUpAt, TheMeleeGoBesideBruteJustice);
        world.Events.Add(start + TheSecondStacksBreakUpAt, TheSecondStacksBreakUp);
        world.Events.Add(start + TheFinalJudgmentsAreKnownAt, TheHumansThirdPassPartnerIsKnown);
        world.Events.Add(start + TheSecondWatersCarrierLeavesAt, TheSecondWatersCarrierLeavesOnceTheTornadoHasRisen);
        world.Events.Add(start + TheMainTankDragsOrBaitsAt, TheMainTankDragsOrBaitsOnceTheTornadoHasRisen);
        EveryLook(VerdictLooksEvery, start + TheMainTankFirstLooksForBruteJusticeAtRestAt, start + TheMainTankLastLooksForBruteJusticeAtRestAt,
            at => world.Events.Add(at, TheMainTankBaitsFlarethrowerOnceBruteJusticeHasComeToRest));
        world.Events.Add(start + TheMeleeRetakeTheirSpotsAt, TheMeleeRetakeTheirSpotsWhereBruteJusticeRests);
        world.Events.Add(start + TheOffTankStepsOntoTheLineAt, TheOffTankStepsOntoTheLine);
        EveryLook(VerdictLooksEvery, start + TheMeleeFirstKeepOutsideAHumanMainTankAt, start + TheMeleeLastKeepOutsideAHumanMainTankAt,
            at => world.Events.Add(at, TheMeleeKeepFartherFromBruteJusticeThanTheMainTank));
        world.Events.Add(start + TheMainTankTakesTheLineAt, TheMainTankTakesTheLineAfterTheCone);
        EveryLook(VerdictLooksEvery, start + TheSpotsAreFirstHandedOnAt, start + TheSpotsAreLastHandedOnAt, at => world.Events.Add(at, TheVerdictsSpotsGoToWhoeverStandsOnThem));
        EveryLook(VerdictLooksEvery, start + TheThirdPassIsFirstLookedForAt, start + TheThirdPassIsLastLookedForAt, at => world.Events.Add(at, () =>
        {
            EachDamageDealerTakesItsJudgmentInTheLine();
            EachPairThatSharesItsJudgmentsColourSplitsToItsThirdStack();
        }));
        world.Events.Add(start + EveryoneLeftTakesItsThirdStackAt, EveryoneLeftTakesItsThirdStack);
        EveryLook(VerdictLooksEvery, start + EveryoneLeftTakesItsThirdStackAt + VerdictLooksEvery, start + ALateThirdPassIsLastLookedForAt, at => world.Events.Add(at, () =>
        {
            EachDamageDealerTakesItsJudgmentInTheLine();
            EachPairThatSharesItsJudgmentsColourSplitsToItsThirdStack();
            EveryoneLeftTakesItsThirdStack();
        }));
        world.Events.Add(start + TheLineUpBeginsAt, TheCarriersLineUpByColourAndTheMainTankBringsBruteJusticeBesideIt);
        world.Events.Add(start + TheLineUpBeginsAt, TheOffTankParksCruiseChaserBehindTheGaol);
        world.Events.Add(start + TheThirdWatersCarrierLeavesAt, TheThirdWatersCarrierLeavesOnceTheTornadoHasRisen);
        EveryLook(VerdictLooksEvery, start + TheJoinsAreFirstLookedForAt, start + TheJoinsAreLastSentAt, at => world.Events.Add(at, () =>
        {
            TheMainTankTakesItsPlaceOnceItStandsBesideIt();
            EachPartnerJoinsItsCarrierFromTheNorthOrSouth();
        }));
        world.Events.Add(start + TheOffTankLeavesCruiseChaserAt, TheOffTankLeavesCruiseChaserForItsColourAsPropellerWindsBarShows);
        world.Events.Add(start + ThePlannerStandsDownAt, planner.StandDown);
    }

    private float Verdicts(float time) => verdictStart + time;

    private bool StandsInTheLineForTheThirdPass(PartyRole seat) => TeaP2BjccState.Supports.Contains(seat) && !sentToTheirThirdStacks.Contains(seat);

    private bool StandsOnTheLineUpForTheFourthPass(PartyRole seat)
        => traffic!.Destination(seat) is { } spot
           && Vector2.Distance(spot, ThePlaceOf(TheLineUpRole(seat).JoinsCarrier ?? seat)) <= AStandOnTheLineUpIsWithin;

    private IReadOnlyList<TrafficHazard> WhereNobodyMayStandInTheVerdict()
    {
        var hazards = new List<TrafficHazard>();
        WhereTheTornadoesStandAndCheck(hazards);
        if (fight.Ice.GrownStands && fight.Ice.LandedOn is { } ice)
            hazards.Add(TrafficHazard.Circle(Flat(ice), P2Geometry.GrownIceRadius + APuddleIsKeptOutOfBy, 0f, Verdicts(TheGrownIceLeavesAt - MissileCommandEndsAt)));
        WhereATornadoWillRiseUnderTheWatersLastCarrier(hazards, TheSecondStacksGoOffAt, theSecondWatersCarrier);
        WhereATornadoWillRiseUnderTheWatersLastCarrier(hazards, TheThirdStacksGoOffAt, theThirdStacks?.ThirdWater);
        return hazards;
    }

    private void WhereATornadoWillRiseUnderTheWatersLastCarrier(List<TrafficHazard> hazards, float wentOffAt, PartyRole? carrier)
    {
        var now = world.Events.Elapsed;
        var risesAt = Verdicts(wentOffAt + P2Duration.TornadoRisesAfterTheWater);
        if (now < Verdicts(wentOffAt) - 0.001f || now >= risesAt || carrier is not { } seat || world.Party.Get(seat) is not { } member) return;
        hazards.Add(TrafficHazard.Circle(Flat(member.Position), P2Geometry.BotsKeepOutOfATornado + ATornadoIsWalkedRoundPastItsReachBy + TheBotsKeepOutOfATornadoBy,
            risesAt, float.PositiveInfinity, spares: [seat]));
    }

    private void TheFirstWatersHealerStaysBesideTheMainTankForTheSecondLightning()
    {
        var healer = state.FirstWater[0];
        if (!IsABot(healer) || !world.Party.Get(healer).IsAlive() || world.Party.Get(MainTank) is not { } mainTank || !mainTank.IsAlive()) return;
        var spot = TheFirstWatersHealersSpotBeside(IsABot(MainTank) ? TheMainTanksSpotAtTheNorthWallOnceTheIceIsDown(state.IceOn) : Flat(mainTank.Position));
        if (Vector2.Distance(spot, theFirstWatersHealersSpotWasSentAs) <= TheMainTankHasMovedBeyond) return;
        theFirstWatersHealersSpotWasSentAs = spot;
        traffic!.Send(new Dictionary<PartyRole, Order> { [healer] = new(spot, BaitJitter) },
            deadline: MathF.Max(world.Events.Elapsed + VerdictLooksEvery, Verdicts(TheSecondStacksGoOffAt) - AHazardIsKeptOutOfFromBeforeItIsDecided));
    }

    private void TheSecondWatersCarrierIsKnownBeforeItGoesOff()
        => theSecondWatersCarrier = Seat(fight.Compressed.Carrier(TeaP2Element.Water)) ?? TheSecondWatersCarrierAsTheFirstWaterLeftIt();

    private PartyRole TheSecondWatersCarrier() => theSecondWatersCarrier ?? TheSecondWatersCarrierAsTheFirstWaterLeftIt();

    private IReadOnlyList<PartyRole> TheSecondWatersTrio()
    {
        var firstWater = state.FirstWater[0];
        return [firstWater == RegenHealer ? ShieldHealer : RegenHealer, PhysRangedDps, CasterDps];
    }

    private void TheOffTankDragsCruiseChaserSouthWest()
    {
        if (fight.CruiseChaser.Enemy is not { } cruiseChaser || !cruiseChaser.IsAlive() || !world.Party.Get(OffTank).IsAlive()) return;
        var from = Flat(cruiseChaser.Position);
        var on = WhereTheOffTankDragsCruiseChaser - from;
        var overshoot = WhereTheOffTankDragsCruiseChaser + (on.LengthSquared() < 1e-6f ? -Vector2.UnitX : Vector2.Normalize(on)) * TheOffTankOvershootsHisRestBy;
        theOffTanksOvershoot = overshoot;
        var turnsHimFrom = Off(WhereTheOffTankDragsCruiseChaser, TheOffTankTurnsHimFrom, TheOffTankTurnsHimOnBearing);
        if (!IsABot(OffTank))
        {
            if (world.Party.PlayerRole == OffTank) ExpectTheHumanAt(overshoot, turnsHimFrom);
            return;
        }
        traffic!.Send(new Dictionary<PartyRole, Order> { [OffTank] = new(overshoot, BaitJitter) }, deadline: Verdicts(TheOffTankIsOnItsOvershootBy));
    }

    private void TheOffTankTurnsCruiseChaserToTheMiddleOnceHeHasComeToRest()
    {
        if (theOffTankHasTurnedCruiseChaser || !IsABot(OffTank) || world.Party.Get(OffTank) is not { } offTank || !offTank.IsAlive()
            || fight.CruiseChaser.Enemy is not { } cruiseChaser || !cruiseChaser.IsAlive() || theOffTanksOvershoot is not { } overshoot)
            return;
        var lastLook = world.Events.Elapsed >= Verdicts(TheOffTankLastLooksForCruiseChaserAtRestAt) - 0.001f;
        var atRest = !traffic!.IsOnItsWay(OffTank) && Vector2.Distance(Flat(offTank.Position), overshoot) <= TheOffTankHasReachedItsOvershootWithin
                     && cruiseChaser.MoveDestination is null;
        if (!atRest && !lastLook) return;
        theOffTankHasTurnedCruiseChaser = true;
        traffic.Send(new Dictionary<PartyRole, Order> { [OffTank] = new(Off(Flat(cruiseChaser.Position), TheOffTankTurnsHimFrom, TheOffTankTurnsHimOnBearing), BaitJitter) },
            deadline: Verdicts(CruiseChaserIsTurnedBy));
    }

    private Dictionary<PartyRole, Vector2> TheMeleesSpotsBeside(Vector2 bruteJustice, float outsideTheMainTankBy = 0f)
    {
        var meleeOne = MathF.Max(MeleeOneStandsFromBruteJusticeBy, outsideTheMainTankBy);
        var meleeTwo = meleeOne + MeleeTwoStandsFromBruteJusticeBy - MeleeOneStandsFromBruteJusticeBy;
        var (inner, outer) = (Off(bruteJustice, meleeOne, MeleeOneStandsFromBruteJusticeOnBearing), Off(bruteJustice, meleeTwo, MeleeTwoStandsFromBruteJusticeOnBearing));
        return new Dictionary<PartyRole, Vector2>
        {
            [MeleeDpsA] = theMeleeHaveTradedSpots ? outer : inner,
            [MeleeDpsB] = theMeleeHaveTradedSpots ? inner : outer,
        };
    }

    private void TheMeleeGoBesideBruteJustice()
    {
        whereBruteJusticeWillRest = Flat(fight.BruteJustice.Position());
        theMeleesSpotsBesideBruteJustice = TheMeleesSpotsBeside(whereBruteJusticeWillRest);
        SendTheMeleeBesideBruteJustice(Verdicts(TheMeleeAreBesideBruteJusticeBy));
    }

    private void SendTheMeleeBesideBruteJustice(float deadline)
    {
        var orders = new Dictionary<PartyRole, Order>();
        foreach (var (seat, spot) in theMeleesSpotsBesideBruteJustice!)
        {
            if (!world.Party.Get(seat).IsAlive()) continue;
            if (IsABot(seat)) sentBesideBruteJustice.Add(seat);
            orders[seat] = new Order(spot, BaitJitter, PassesWith: IsABot(seat) ? null : theHumansThirdPassPartner);
        }
        if (orders.Count > 0) traffic!.Send(orders, deadline);
    }

    private void TheSecondStacksBreakUp()
    {
        var carrier = TheSecondWatersCarrier();
        theHealersPlacesInTheLine = new Dictionary<PartyRole, Vector2> { [ShieldHealer] = TheShieldHealersPlaceInTheLine, [RegenHealer] = TheRegenHealersPlaceInTheLine };
        theRangedsWaits = new Dictionary<PartyRole, Vector2> { [PhysRangedDps] = ThePhysicalRangedWaitsOutOfTheConeOn, [CasterDps] = TheCasterWaitsOutOfTheConeOn };
        var healers = Healers.Where(seat => seat != carrier && world.Party.Get(seat).IsAlive())
                             .ToDictionary(seat => seat, seat => new Order(theHealersPlacesInTheLine[seat], BaitJitter));
        var ranged = new[] { PhysRangedDps, CasterDps }.Where(seat => seat != carrier && world.Party.Get(seat).IsAlive())
                                                      .ToDictionary(seat => seat, seat => new Order(theRangedsWaits[seat], WallJitter));
        sentToTheLine.UnionWith(healers.Keys.Where(IsABot));
        sentToTheWaits.UnionWith(ranged.Keys.Where(IsABot));
        ExpectTheHumanWhereTheSecondStacksBreakUpTo(carrier);
        if (healers.Count > 0) traffic!.Send(healers, deadline: Verdicts(TheHealersAreOnTheLineBy));
        if (ranged.Count > 0) traffic!.Send(ranged, deadline: Verdicts(TheRangedAreOnTheirWaitsBy));
    }

    private void ExpectTheHumanWhereTheSecondStacksBreakUpTo(PartyRole carrier)
    {
        var human = world.Party.PlayerRole;
        if (IsABot(human)) return;
        var first = human switch
        {
            MainTank => TheMainTanksSpotAtTheNorthWallOnceTheIceIsDown(state.IceOn),
            OffTank => theOffTanksOvershoot ?? Flat(world.Party.Get(OffTank)!.Position),
            MeleeDpsA or MeleeDpsB => theMeleesSpotsBesideBruteJustice![human],
            RegenHealer or ShieldHealer => theHealersPlacesInTheLine![human],
            _ => theRangedsWaits![human],
        };
        if (human == carrier) ExpectTheHumanAt(B, first);
        else ExpectTheHumanAt(first);
    }

    private void TheSecondWatersCarrierLeavesOnceTheTornadoHasRisen()
    {
        var carrier = TheSecondWatersCarrier();
        if (!IsABot(carrier) || !world.Party.Get(carrier).IsAlive()) return;
        var healer = Healers.Contains(carrier);
        var spot = healer ? theHealersPlacesInTheLine![carrier] : theRangedsWaits![carrier];
        (healer ? sentToTheLine : sentToTheWaits).Add(carrier);
        LeavesTheTornadoItRoseUnderForItsSpot(carrier, spot, BaitJitter, Verdicts(healer ? TheHealersAreOnTheLineBy : TheRangedAreOnTheirWaitsBy));
    }

    private void LeavesTheTornadoItRoseUnderForItsSpot(PartyRole carrier, Vector2 spot, float jitter, float deadline)
    {
        var planner = traffic!;
        var walkOn = new Order(spot, jitter, Sprint: true);
        if (fight.Tornadoes.LastOrDefault(tornado => !tornado.Gone) is not { } risen || world.Party.Get(carrier) is not { } member)
        {
            planner.Send(new Dictionary<PartyRole, Order> { [carrier] = walkOn }, deadline);
            return;
        }
        var centre = Flat(risen.Centre);
        var outOfIt = risen.Rage.BotsWalkRound + TheBotsKeepOutOfATornadoBy + ACarrierLeavesItsTornadoPastItsEdgeBy;
        if (Vector2.Distance(spot, centre) <= outOfIt || Vector2.Distance(Flat(member.Position), centre) > outOfIt)
        {
            planner.Send(new Dictionary<PartyRole, Order> { [carrier] = walkOn }, deadline);
            return;
        }
        var exit = TheExitClearOfWhomItMustNotMeet(member, centre, outOfIt, spot);
        planner.Send(new Dictionary<PartyRole, Order> { [carrier] = new(exit, 0f, Sprint: true) }, deadline);
        var leftAt = world.Events.Elapsed;
        EveryLook(VerdictLooksEvery, leftAt + VerdictLooksEvery, leftAt + ACarrierIsOutOfItsTornadoWithin, at => world.Events.Add(at - world.Events.Elapsed, () =>
        {
            if (!world.Party.Get(carrier).IsAlive() || planner.Destination(carrier) is not { } going || Vector2.Distance(going, exit) > 0.01f) return;
            var lastLook = world.Events.Elapsed >= leftAt + ACarrierIsOutOfItsTornadoWithin - 0.001f;
            if (!lastLook && (planner.IsOnItsWay(carrier) || Vector2.Distance(Flat(member.Position), centre) < outOfIt - TheOffTankHasReachedItsOvershootWithin)) return;
            planner.Send(new Dictionary<PartyRole, Order> { [carrier] = walkOn }, MathF.Max(deadline, world.Events.Elapsed + VerdictLooksEvery));
        }));
    }

    private static readonly float[] AnExitTurnsBy = [15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f];

    private Vector2 TheExitClearOfWhomItMustNotMeet(SimCharacter carrier, Vector2 centre, float outOfIt, Vector2 spot)
    {
        var straight = centre + Vector2.Normalize(spot - centre) * outOfIt;
        if (!SomeoneItMustNotMeetStandsBeside(carrier, straight)) return straight;
        foreach (var turn in AnExitTurnsBy)
        {
            var exit = Off(centre, outOfIt, BearingFrom(centre, spot) + turn);
            if (!SomeoneItMustNotMeetStandsBeside(carrier, exit)) return exit;
        }
        return straight;
    }

    private bool SomeoneItMustNotMeetStandsBeside(SimCharacter carrier, Vector2 spot)
        => world.Party.ActiveMembers().Any(other => !ReferenceEquals(other, carrier) && NoTwoWhoseTouchWouldHandOnANisiTooSoonMeet(carrier, other)
                                                    && Vector2.Distance(Flat(other.Position), spot) < BotsKeepFromEachOther);

    private Vector2? TheSecondTornado() => fight.Tornadoes.LastOrDefault(tornado => !tornado.Gone) is { } risen ? Flat(risen.Centre) : null;

    private static Vector2 TheMainTanksBait(Vector2 bruteJustice, Vector2 tornado)
        => Off(bruteJustice, TheMainTankBaitsFromBruteJusticesCentreBy, BearingFrom(bruteJustice, tornado));

    private void TheMainTankDragsOrBaitsOnceTheTornadoHasRisen()
    {
        var bruteJustice = Flat(fight.BruteJustice.Position());
        whereBruteJusticeWillRest = bruteJustice;
        var tornado = TheSecondTornado() ?? B;
        if (world.Party.Get(MainTank) is not { } mainTank || !mainTank.IsAlive()) return;
        if (!IsABot(MainTank))
        {
            if (world.Party.PlayerRole == MainTank) ExpectTheHumanAt(TheMainTanksBait(bruteJustice, tornado), TheMainTanksPlaceInTheLine);
            return;
        }
        var apart = Vector2.Distance(bruteJustice, tornado);
        if (apart >= BruteJusticeIsDraggedFromATornadoWithin)
        {
            theMainTankHasBaited = true;
            traffic!.Send(new Dictionary<PartyRole, Order> { [MainTank] = new(TheMainTanksBait(bruteJustice, tornado), BaitJitter) },
                deadline: Verdicts(TheMainTankIsOnItsDragOrBaitBy));
            return;
        }
        var away = apart < 1e-3f ? -Vector2.UnitY : Vector2.Normalize(bruteJustice - tornado);
        var stops = fight.BruteJustice.StopsFromItsTarget;
        var dragPoint = tornado + away * MathF.Max(apart + stops + TheDragTakesBruteJusticeFartherThanHeStoodBy, TheDragLeavesBruteJusticeFromTheTornadoBy + BaitJitter + stops);
        if (dragPoint.Length() > TheDragPointStandsNoFurtherOutThan) dragPoint *= TheDragPointStandsNoFurtherOutThan / dragPoint.Length();
        theMainTankDraggedBruteJustice = true;
        var fromTheDragPoint = Vector2.Distance(dragPoint, bruteJustice);
        if (fromTheDragPoint > fight.BruteJustice.SetsOffBeyond)
            whereBruteJusticeWillRest = dragPoint + (bruteJustice - dragPoint) / fromTheDragPoint * stops;
        theMeleesSpotsBesideBruteJustice = TheMeleesSpotsBeside(whereBruteJusticeWillRest);
        var orders = new Dictionary<PartyRole, Order> { [MainTank] = new(dragPoint, BaitJitter) };
        foreach (var (seat, spot) in theMeleesSpotsBesideBruteJustice)
            if (world.Party.Get(seat).IsAlive()) orders[seat] = new Order(spot, BaitJitter);
        traffic!.Send(orders, deadline: Verdicts(TheMainTankIsOnItsDragOrBaitBy));
    }

    private void TheMainTankBaitsFlarethrowerOnceBruteJusticeHasComeToRest()
    {
        if (!theMainTankDraggedBruteJustice || theMainTankHasBaited || !IsABot(MainTank) || world.Party.Get(MainTank) is not { } mainTank || !mainTank.IsAlive()
            || fight.BruteJustice.Enemy is not { } bruteJustice || !bruteJustice.IsAlive())
            return;
        var lastLook = world.Events.Elapsed >= Verdicts(TheMainTankLastLooksForBruteJusticeAtRestAt) - 0.001f;
        var atRest = !traffic!.IsOnItsWay(MainTank) && bruteJustice.MoveDestination is null
                     && TeaParty.Apart(bruteJustice.Position, mainTank.Position) <= fight.BruteJustice.SetsOffBeyond;
        if (!atRest && !lastLook) return;
        theMainTankHasBaited = true;
        traffic.Send(new Dictionary<PartyRole, Order> { [MainTank] = new(TheMainTanksBait(Flat(bruteJustice.Position), TheSecondTornado() ?? B), BaitJitter) },
            deadline: Verdicts(TheMainTankIsOnItsBaitAfterADragBy));
    }

    private void TheMeleeRetakeTheirSpotsWhereBruteJusticeRests()
    {
        var bruteJustice = Flat(fight.BruteJustice.Position());
        if (Vector2.Distance(bruteJustice, whereBruteJusticeWillRest) <= BruteJusticeRestsWhereHeWasExpectedWithin) return;
        whereBruteJusticeWillRest = bruteJustice;
        theMeleesSpotsBesideBruteJustice = TheMeleesSpotsBeside(bruteJustice);
        SendTheMeleeBesideBruteJustice(Verdicts(TheMeleeAreOnTheirSpotsBeforeThePickBy));
    }

    private void TheOffTankStepsOntoTheLine()
    {
        if (fight.CruiseChaser.Enemy is not { } cruiseChaser || !cruiseChaser.IsAlive() || !world.Party.Get(OffTank).IsAlive()) return;
        var facing = fight.Shield.LimitCutFacing ?? cruiseChaser.Placement();
        var spot = Flat(facing.MoveForward(P2Geometry.ShieldAhead + TheOffTankStandsInFrontOfTheShieldsCentreBy).MoveRight(P2Geometry.ShieldRight).Position);
        if (!IsABot(OffTank))
        {
            if (world.Party.PlayerRole == OffTank) ExpectTheHumanAt(spot);
            return;
        }
        traffic!.Send(new Dictionary<PartyRole, Order> { [OffTank] = new(spot, 0f) }, deadline: Verdicts(TheLineStandsBy));
    }

    private void TheMeleeKeepFartherFromBruteJusticeThanTheMainTank()
    {
        if (IsABot(MainTank) || world.Party.Get(MainTank) is not { } mainTank || !mainTank.IsAlive() || theMeleesSpotsBesideBruteJustice is not { } spots) return;
        var bruteJustice = Flat(fight.BruteJustice.Position());
        var outside = Vector2.Distance(Flat(mainTank.Position), bruteJustice) + TheMeleeStandFartherThanAHumanMainTankBy;
        if (world.Party.Get(MeleeDpsA) is { } meleeOne && meleeOne.IsAlive() && Vector2.Distance(Flat(meleeOne.Position), bruteJustice) >= outside) return;
        var wanted = TheMeleesSpotsBeside(bruteJustice, outside);
        if (wanted.All(pair => Vector2.Distance(pair.Value, spots[pair.Key]) <= AMeleesSpotHasMovedBeyond)) return;
        theMeleesSpotsBesideBruteJustice = wanted;
        var orders = wanted.Where(pair => IsABot(pair.Key) && world.Party.Get(pair.Key).IsAlive()).ToDictionary(pair => pair.Key, pair => new Order(pair.Value, BaitJitter));
        if (orders.Count > 0) traffic!.Send(orders, deadline: MathF.Max(world.Events.Elapsed + VerdictLooksEvery, Verdicts(FlarethrowerPicksAt) - AHazardIsKeptOutOfFromBeforeItIsDecided));
    }

    private void TheMainTankTakesTheLineAfterTheCone()
    {
        if (!world.Party.Get(MainTank).IsAlive()) return;
        if (!IsABot(MainTank))
        {
            if (world.Party.PlayerRole == MainTank) ExpectTheHumanAt(TheMainTanksPlaceInTheLine);
            return;
        }
        traffic!.Send(new Dictionary<PartyRole, Order> { [MainTank] = new(TheMainTanksPlaceInTheLine, BaitJitter) }, deadline: Verdicts(TheLineStandsBy));
    }

    private void TheVerdictsSpotsGoToWhoeverStandsOnThem()
    {
        var now = world.Events.Elapsed;
        var deadline = now + AThirdPassIsDueAfter;
        if (now <= Verdicts(TheLineAndTheWaitsAreLastHandedOnAt) + 0.001f)
        {
            if (theHealersPlacesInTheLine is { } line) TheSpotsGoToWhoeverStandsOnThem(line, sentToTheLine, BaitJitter, deadline);
            if (theRangedsWaits is { } waits) TheSpotsGoToWhoeverStandsOnThem(waits, sentToTheWaits, WallJitter, deadline);
        }
        if (now <= Verdicts(TheMeleesSpotsAreLastHandedOnAt) + 0.001f && theMeleesSpotsBesideBruteJustice is { } melee)
        {
            var meleeOnes = melee[MeleeDpsA];
            TheSpotsGoToWhoeverStandsOnThem(melee, sentBesideBruteJustice, BaitJitter, MathF.Max(deadline, Verdicts(TheMeleeAreBesideBruteJusticeBy)));
            if (melee[MeleeDpsA] != meleeOnes) theMeleeHaveTradedSpots = !theMeleeHaveTradedSpots;
        }
        if (now < Verdicts(TheThirdStacksSpotsAreFirstHandedOnAt) - 0.001f) return;
        if (theThirdWatersSpots is { } water) TheSpotsGoToWhoeverStandsOnThem(water, sentToTheirThirdStacks, WallJitter, now + AThirdStackSpotIsDueAfter);
        if (theThirdLightningsSpots is { } lightning) TheSpotsGoToWhoeverStandsOnThem(lightning, sentToTheirThirdStacks, BaitJitter, now + AThirdStackSpotIsDueAfter);
    }

    private TeaP2BjccThirdStacks TheThirdStacks()
    {
        if (theThirdStacks is { } known) return known;
        var secondWater = TheSecondWatersCarrier();
        var lightning = Seat(fight.Compressed.Carrier(TeaP2Element.Lightning)) ?? state.FirstWater[0];
        var water = Seat(fight.Compressed.Carrier(TeaP2Element.Water));
        theThirdStacks = new TeaP2BjccThirdStacks(lightning, secondWater, water);
        return theThirdStacks;
    }

    private TeaP2NisiColour JudgedOf(PartyRole seat) => state.Verdict.First(judged => judged.Seat == seat).Colour;

    private TeaP2NisiColour? HoldsNow(PartyRole seat) => world.Party.Get(seat) is { } member && member.IsAlive() ? fight.Nisi.Held(member) : null;

    private bool TheShieldIsDown => fight.Shield.Broke;

    private PartyRole? WhomItTakesItsJudgmentFrom(PartyRole damageDealer, IReadOnlyCollection<PartyRole> takenByOthers)
        => TeaP2BjccPlan.WhomItWalksOnto(damageDealer, state.Verdict, HoldsNow, support => !takenByOthers.Contains(support) && Lives(support));

    private PartyRole? ThirdPassPartner(PartyRole seat) => TeaP2BjccPlan.ThirdPassPartner(seat, state.Verdict, HoldsNow, Lives);

    private bool Lives(PartyRole seat) => world.Party.Get(seat).IsAlive();

    private PartyRole? TheSupportItSharesItsJudgmentsColourWith(PartyRole damageDealer)
    {
        if (HoldsNow(damageDealer) is not { } colour) return null;
        var groupAIsTheSupports = state.NisiStartOn == TeaP2NisiStartsOn.Supports;
        foreach (var support in Supports)
        {
            if (HoldsNow(support) != colour) continue;
            if (groupAIsTheSupports ? JudgedOf(damageDealer) == colour : JudgedOf(support) == colour) return support;
        }
        return null;
    }

    private void EachDamageDealerTakesItsJudgmentInTheLine()
    {
        if (!TheShieldIsDown) return;
        var orders = new Dictionary<PartyRole, Order>();
        foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
        {
            if (!IsABot(damageDealer) || sentToTheirThirdStacks.Contains(damageDealer) || world.Party.Get(damageDealer) is not { } member || !member.IsAlive()) continue;
            if (TheSupportItSharesItsJudgmentsColourWith(damageDealer) is not null) continue;
            var takenByOthers = eachDamageDealerWasSentForItsJudgment.Where(pair => pair.Key != damageDealer && IsABot(pair.Key)).Select(pair => pair.Value.Support).ToHashSet();
            if (WhomItTakesItsJudgmentFrom(damageDealer, takenByOthers) is not { } support) continue;
            var at = Flat(member.Position);
            var supportStands = Flat(world.Party.Get(support)!.Position);
            var follows = Vector2.Distance(at, supportStands) <= ADamageDealerFollowsItsJudgmentsSupportWithin;
            if (eachDamageDealerWasSentForItsJudgment.TryGetValue(damageDealer, out var sent) && sent.Support == support && sent.Follows == follows
                && (follows || Vector2.Distance(sent.For, supportStands) <= ASupportHasMovedBeyond))
                continue;
            eachDamageDealerWasSentForItsJudgment[damageDealer] = (support, supportStands, follows);
            var side = damageDealer is MeleeDpsA or MeleeDpsB ? -1f : 1f;
            orders[damageDealer] = follows
                ? new Order(supportStands, Follows: support)
                : new Order(supportStands + new Vector2(side * P2Geometry.NisiContact / 2f, 0f), 0f,
                    Lane: [supportStands + new Vector2(side * APassComesInFromOffItsSupportBy, 0f)], KeepsToItsLane: true, PassesWith: support);
        }
        WithTheHumansThirdPassStillToCome(orders);
        if (orders.Count > 0) traffic!.Send(orders, deadline: world.Events.Elapsed + AThirdPassIsDueAfter);
    }

    private void WithTheHumansThirdPassStillToCome(Dictionary<PartyRole, Order> orders)
    {
        var human = world.Party.PlayerRole;
        if (IsABot(human) || orders.ContainsKey(human) || !world.Party.Get(human).IsAlive() || sentToTheirThirdStacks.Contains(human)) return;
        if (ThirdPassPartner(human) is not { } partner || partner == theHumansThirdPassWasSentWith) return;
        if (TeaP2BjccPlan.DamageDealers.Contains(human) ? TheSupportItSharesItsJudgmentsColourWith(human) is not null : TheSupportsJudgmentIsShared(human)) return;
        theHumansThirdPassWasSentWith = partner;
        if (TeaP2BjccPlan.DamageDealers.Contains(human))
        {
            var supportStands = Flat(world.Party.Get(partner)!.Position);
            var lanePoint = supportStands + new Vector2((human is MeleeDpsA or MeleeDpsB ? -1f : 1f) * APassComesInFromOffItsSupportBy, 0f);
            ExpectTheHumanAt(lanePoint, supportStands);
            if (TheThirdStacksSpots().TryGetValue(human, out var itsOwnThirdStack)) traffic!.ThenExpectTheHumanToVisit([itsOwnThirdStack]);
            orders[human] = new Order(lanePoint, 0f, PassesWith: partner);
            return;
        }
        orders[human] = new Order(Flat(world.Party.Get(human)!.Position), 0f, PassesWith: partner);
        if (TheThirdStacksSpots().TryGetValue(human, out var itsThirdStack)) traffic!.ThenExpectTheHumanToVisit([itsThirdStack]);
    }

    private void TheHumansThirdPassPartnerIsKnown()
    {
        var human = world.Party.PlayerRole;
        if (IsABot(human) || !world.Party.Get(human).IsAlive()) return;
        if (ThirdPassPartner(human) is not { } partner) return;
        theHumansThirdPassPartner = partner;
        traffic!.TheHumanPassesWith(partner);
    }

    private bool TheSupportsJudgmentIsShared(PartyRole support)
        => TeaP2BjccPlan.DamageDealers.Any(damageDealer => TheSupportItSharesItsJudgmentsColourWith(damageDealer) == support);

    private void EachPairThatSharesItsJudgmentsColourSplitsToItsThirdStack()
    {
        var going = new List<PartyRole>();
        foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
            if (TheSupportItSharesItsJudgmentsColourWith(damageDealer) is { } support) going.AddRange([damageDealer, support]);
        SendToTheirThirdStacks(going);
    }

    private void EveryoneLeftTakesItsThirdStack() => SendToTheirThirdStacks(PerRole.All.Where(seat => !ItsThirdPassIsStillToCome(seat)));

    private bool ItsThirdPassIsStillToCome(PartyRole seat)
    {
        foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
        {
            var support = IsABot(damageDealer)
                ? eachDamageDealerWasSentForItsJudgment.TryGetValue(damageDealer, out var sent) ? sent.Support : (PartyRole?)null
                : theHumansThirdPassWasSentWith;
            if (support is not { } with || seat != damageDealer && seat != with) continue;
            if (!world.Party.Get(damageDealer).IsAlive() || !world.Party.Get(with).IsAlive() || TheSupportItSharesItsJudgmentsColourWith(damageDealer) is not null) continue;
            if (ThirdPassPartner(damageDealer) == with) return true;
        }
        return false;
    }

    private void SendToTheirThirdStacks(IEnumerable<PartyRole> seats)
    {
        var spots = TheThirdStacksSpots();
        var orders = new Dictionary<PartyRole, Order>();
        foreach (var seat in seats.Distinct())
        {
            if (sentToTheirThirdStacks.Contains(seat) || !world.Party.Get(seat).IsAlive()) continue;
            if (!spots.TryGetValue(seat, out var spot) || ATornadoLeftStandingReaches(spot))
            {
                if (IsABot(seat)) sentToTheirThirdStacks.Add(seat);
                continue;
            }
            sentToTheirThirdStacks.Add(seat);
            orders[seat] = new Order(spot, seat is OffTank || seat == TheThirdStacks().Lightning ? BaitJitter : WallJitter);
        }
        if (orders.Count == 0) return;
        if (orders.ContainsKey(world.Party.PlayerRole)) ExpectTheHumanAt([orders[world.Party.PlayerRole].Destination, .. TheHumansWayToTheLineUp(orders[world.Party.PlayerRole].Destination)]);
        traffic!.Send(orders, deadline: world.Events.Elapsed + AThirdStackSpotIsDueAfter);
    }

    private bool ATornadoLeftStandingReaches(Vector2 spot)
        => fight.Tornadoes.Any(tornado => !tornado.Gone && !tornado.Frozen
                                          && Vector2.Distance(Flat(tornado.Centre), spot) < tornado.Rage.BotsWalkRound + TheBotsKeepOutOfATornadoBy);

    private Dictionary<PartyRole, Vector2> TheThirdStacksSpots()
    {
        var stacks = TheThirdStacks();
        theThirdLightningsSpots ??= stacks.Lightning is { } healer
            ? new Dictionary<PartyRole, Vector2> { [healer] = TheThirdLightningsHealersSpot, [OffTank] = TheOffTanksSpotInTheThirdLightning }
            : new Dictionary<PartyRole, Vector2> { [OffTank] = TheOffTanksSpotInTheThirdLightning };
        theThirdWatersSpots ??= TheThirdWatersSpotsButItsCarriers(stacks);
        var spots = new Dictionary<PartyRole, Vector2> { [MainTank] = TheMainTanksSpotOutOfTheThirdStacks };
        if (stacks.SecondWater is { } secondWater) spots[secondWater] = MarkerFour;
        if (stacks.ThirdWater is { } thirdWater) spots[thirdWater] = TheThirdWatersCarriersSpot;
        foreach (var (seat, spot) in theThirdWatersSpots) spots[seat] = spot;
        foreach (var (seat, spot) in theThirdLightningsSpots) spots[seat] = spot;
        return spots;
    }

    private Dictionary<PartyRole, Vector2> TheThirdWatersSpotsButItsCarriers(TeaP2BjccThirdStacks stacks)
    {
        var spots = new Dictionary<PartyRole, Vector2>();
        var left = new List<Vector2>();
        foreach (var (melee, spot) in new[] { (MeleeDpsA, MeleeOnesSpotInTheThirdWater), (MeleeDpsB, MeleeTwosSpotInTheThirdWater) })
            if (melee != stacks.ThirdWater && melee != stacks.SecondWater) spots[melee] = spot;
            else left.Add(spot);
        left.Insert(0, TheFourthsSpotInTheThirdWater);
        foreach (var seat in TheSecondWatersTrio().Where(seat => seat != stacks.SecondWater && seat != stacks.ThirdWater && seat != stacks.Lightning))
        {
            if (left.Count == 0) break;
            spots[seat] = left[0];
            left.RemoveAt(0);
        }
        return spots;
    }

    private static float ThePlaceInTheLineUpOf(TeaP2NisiColour colour) => colour switch
    {
        TeaP2NisiColour.Alpha => -9.5f,
        TeaP2NisiColour.Gamma => -6.4f,
        TeaP2NisiColour.Beta => -3.5f,
        _ => -0.6f,
    };

    private TeaP2BjccLineUp TheLineUpRole(PartyRole seat) => TeaP2BjccPlan.LineUpRole(seat, state, TheThirdStacks());

    private Vector2 ThePlaceOf(PartyRole seat) => new(ThePlaceInTheLineUpOf(JudgedOf(seat)), 0f);

    private bool InTheThirdWater(PartyRole seat)
        => world.Party.Get(seat) is { } member && Vector2.Distance(Flat(member.Position), B) < TheWatersPartnersLeaveItWithin;

    private Vector2[] TheHumansWayToTheLineUp(Vector2 from)
    {
        var human = world.Party.PlayerRole;
        var role = TheLineUpRole(human);
        var place = ThePlaceOf(human);
        if (human == MainTank) return [place + TheMainTankWaitsBesideItsPlaceBy];
        if (human == OffTank) return [TheParkBehindTheGaol()];
        if (role.JoinsCarrier is not null)
        {
            var side = role.FromTheNorth ? -1f : 1f;
            Vector2[] join = [place + new Vector2(0f, side * AJoinComesInFromOffTheLineBy), place + new Vector2(0f, side * P2Geometry.NisiContact / 2f)];
            return Vector2.Distance(from, B) < TheWatersPartnersLeaveItWithin ? [place - new Vector2(0f, APartnerFromTheWaterWaitsNorthOfItsPlaceBy), .. join] : join;
        }
        return [place + new Vector2(0f, from.Y < 0f ? -ACarriersLaneRunsOffTheLineBy : ACarriersLaneRunsOffTheLineBy), place];
    }

    private void TheCarriersLineUpByColourAndTheMainTankBringsBruteJusticeBesideIt()
    {
        var stacks = TheThirdStacks();
        var orders = new Dictionary<PartyRole, Order>();
        foreach (var seat in PerRole.All.Where(seat => seat != OffTank && seat != stacks.ThirdWater))
        {
            if (!world.Party.Get(seat).IsAlive()) continue;
            var role = TheLineUpRole(seat);
            if (seat == MainTank)
            {
                theMainTanksSpotBesideItsPlace = ThePlaceOf(MainTank) + TheMainTankWaitsBesideItsPlaceBy;
                orders[seat] = new Order(theMainTanksSpotBesideItsPlace.Value, BaitJitter);
                continue;
            }
            if (role.JoinsCarrier is null) orders[seat] = new Order(ThePlaceOf(seat), BaitJitter);
            else if (InTheThirdWater(seat)) orders[seat] = new Order(ThePlaceOf(seat) - new Vector2(0f, APartnerFromTheWaterWaitsNorthOfItsPlaceBy), BaitJitter);
            else continue;
            sentToTheLineUp.Add(seat);
        }
        var human = world.Party.PlayerRole;
        if (!IsABot(human) && world.Party.Get(human).IsAlive()) ExpectTheHumanAt(TheHumansWayToTheLineUp(Flat(world.Party.Get(human)!.Position)));
        if (orders.Count > 0) traffic!.Send(orders, deadline: Verdicts(TheLineUpIsReachedBy));
    }

    private void TheThirdWatersCarrierLeavesOnceTheTornadoHasRisen()
    {
        if (TheThirdStacks().ThirdWater is not { } carrier || !IsABot(carrier) || !world.Party.Get(carrier).IsAlive()) return;
        var role = TheLineUpRole(carrier);
        var spot = role.JoinsCarrier is null ? ThePlaceOf(carrier) : ThePlaceOf(carrier) - new Vector2(0f, APartnerFromTheWaterWaitsNorthOfItsPlaceBy);
        sentToTheLineUp.Add(carrier);
        LeavesTheTornadoItRoseUnderForItsSpot(carrier, spot, BaitJitter, Verdicts(TheLineUpIsReachedBy));
    }

    private void TheOffTankParksCruiseChaserBehindTheGaol()
    {
        if (!IsABot(OffTank) || !world.Party.Get(OffTank).IsAlive()) return;
        var lane = TheParkRunsByBearings.Select(bearing => Off(Vector2.Zero, TheParkRunsAlongTheWallAt, bearing)).ToList();
        lane[^1] = InsideTheRim(lane[^1] + TheGaolStandsOffDBy(), TheParkRunsAlongTheWallAt);
        traffic!.Send(new Dictionary<PartyRole, Order> { [OffTank] = new(TheParkBehindTheGaol(), 0f, Lane: lane, KeepsToItsLane: true, Sprint: true) },
            deadline: Verdicts(CruiseChaserIsParkedBy));
    }

    private Vector2 TheParkBehindTheGaol() => InsideTheRim(TheOffTanksPark + TheGaolStandsOffDBy(), TheParkStaysWithin);

    private Vector2 TheGaolStandsOffDBy() => fight.Gaol.StandsOn is { } gaol ? Flat(gaol) - D : Vector2.Zero;

    private static Vector2 InsideTheRim(Vector2 spot, float within) => spot.Length() <= within ? spot : spot * (within / spot.Length());

    private void TheMainTankTakesItsPlaceOnceItStandsBesideIt()
    {
        if (theMainTankHasSteppedOntoItsPlace || !IsABot(MainTank) || world.Party.Get(MainTank) is not { } mainTank || !mainTank.IsAlive()
            || theMainTanksSpotBesideItsPlace is not { } beside || TheLineUpRole(MainTank).JoinsCarrier is not null)
            return;
        if (traffic!.IsOnItsWay(MainTank) || Vector2.Distance(Flat(mainTank.Position), beside) > TheMainTankStandsBesideItsPlaceWithin) return;
        theMainTankHasSteppedOntoItsPlace = true;
        traffic.Send(new Dictionary<PartyRole, Order> { [MainTank] = new(ThePlaceOf(MainTank), BaitJitter) }, deadline: world.Events.Elapsed + AJoinIsDueAfter);
    }

    private Vector2? WhereItsCarrierStandsStillOnItsPlace(PartyRole carrier)
    {
        if (world.Party.Get(carrier) is not { } member || !member.IsAlive()) return null;
        var place = ThePlaceOf(carrier);
        var at = Flat(member.Position);
        if (IsABot(carrier))
            return !traffic!.IsOnItsWay(carrier) && Vector2.Distance(at, place) <= ABotCarrierStandsOnItsPlaceWithin ? place : null;
        return traffic!.TheHumanHasStoodStillFor(AHumanCarrierIsJoinedOnceStillFor) && Vector2.Distance(at, place) <= AHumanCarrierIsJoinedWithin ? at : null;
    }

    private bool WaitsBesideItsPlaceForItsJoin(PartyRole seat)
        => seat != MainTank || theMainTanksSpotBesideItsPlace is { } beside && world.Party.Get(MainTank) is { } mainTank
           && !traffic!.IsOnItsWay(MainTank) && Vector2.Distance(Flat(mainTank.Position), beside) <= TheMainTankStandsBesideItsPlaceWithin;

    private void EachPartnerJoinsItsCarrierFromTheNorthOrSouth()
    {
        var now = world.Events.Elapsed;
        TheHumanMayMeetItsCarrierOnceThatStandsOnItsPlace();
        var orders = new Dictionary<PartyRole, Order>();
        foreach (var seat in PerRole.All)
        {
            var meetsTheHumanOffTankWhereItStands = seat == theOffTanksPartnerWaitsOnItsPlace && TheHumanOffTankStandsStillOffItsPlaceWithoutItsColour();
            if (!IsABot(seat) || sentToJoinTheirCarrier.Contains(seat) && !meetsTheHumanOffTankWhereItStands || !world.Party.Get(seat).IsAlive()) continue;
            if (TheLineUpRole(seat) is not { JoinsCarrier: { } carrier } role) continue;
            if (seat == OffTank && now < Verdicts(TheOffTankLeavesCruiseChaserAt) - 0.001f) continue;
            if (seat == theOffTanksPartnerWaitsOnItsPlace && !meetsTheHumanOffTankWhereItStands) continue;
            if (traffic!.IsOnItsWay(seat) || !WaitsBesideItsPlaceForItsJoin(seat) || WhereItsCarrierStandsStillOnItsPlace(carrier) is not { } stands) continue;
            if (TheyCarryOneColour(seat, carrier)) continue;
            var side = role.FromTheNorth ? -1f : 1f;
            var lanePoint = stands + new Vector2(0f, side * AJoinComesInFromOffTheLineBy);
            var spot = stands + new Vector2(0f, side * P2Geometry.NisiContact / 2f);
            if (ItsOwnColourOutlastsItsWalk(seat, carrier, Vector2.Distance(Flat(world.Party.Get(seat)!.Position), lanePoint) + Vector2.Distance(lanePoint, spot))) continue;
            if (meetsTheHumanOffTankWhereItStands) theOffTanksPartnerWaitsOnItsPlace = null;
            sentToJoinTheirCarrier.Add(seat);
            orders[seat] = new Order(spot, 0f, Lane: [lanePoint], KeepsToItsLane: true, PassesWith: carrier);
        }
        if (orders.Count == 0) return;
        WithTheHumansJoinStillToCome(orders);
        var dueAfter = now >= Verdicts(AJoinGoesAtOnceFrom) - 0.001f ? TheWalkTheyTake(orders) : AJoinIsDueAfter;
        traffic!.Send(orders, deadline: now + dueAfter);
    }

    private void TheHumanMayMeetItsCarrierOnceThatStandsOnItsPlace()
    {
        var human = world.Party.PlayerRole;
        if (IsABot(human) || !world.Party.Get(human).IsAlive() || TheLineUpRole(human) is not { JoinsCarrier: { } carrier }) return;
        if (!TheyCarryOneColour(human, carrier) && WhereItsCarrierStandsStillOnItsPlace(carrier) is not null) traffic!.TheHumanPassesWith(carrier);
    }

    private bool ItsOwnColourOutlastsItsWalk(PartyRole seat, PartyRole carrier, float walk)
        => HoldsNow(seat) is { } own && own != HoldsNow(carrier) && fight.Nisi.SecondsLeft(world.Party.Get(seat)!) > walk / ABotWalksAt;

    private float TheWalkTheyTake(Dictionary<PartyRole, Order> orders)
        => orders.Where(pair => IsABot(pair.Key)).Select(pair => (world.Party.Get(pair.Key) is { } member ? Vector2.Distance(Flat(member.Position), pair.Value.Destination) : 0f)
                                                                 / ABotWalksAt).DefaultIfEmpty(0f).Max() + VerdictLooksEvery;

    private void WithTheHumansJoinStillToCome(Dictionary<PartyRole, Order> orders)
    {
        var human = world.Party.PlayerRole;
        if (IsABot(human) || orders.ContainsKey(human) || !world.Party.Get(human).IsAlive() || TheLineUpRole(human) is not { JoinsCarrier: { } carrier }) return;
        if (TheyCarryOneColour(human, carrier) || world.Party.Get(carrier) is not { } member || !member.IsAlive()) return;
        orders[human] = new Order(Flat(member.Position), 0f, PassesWith: carrier);
    }

    private bool TheHumanOffTankStandsStillOffItsPlaceWithoutItsColour()
    {
        if (IsABot(OffTank) || world.Party.Get(OffTank) is not { } offTank || !offTank.IsAlive() || theOffTanksPartnerWaitsOnItsPlace is not { } partner) return false;
        return !TheyCarryOneColour(OffTank, partner) && traffic!.TheHumanHasStoodStillFor(AHumanCarrierIsJoinedOnceStillFor)
               && Vector2.Distance(Flat(offTank.Position), ThePlaceOf(OffTank)) is > ABotCarrierStandsOnItsPlaceWithin and <= AHumanCarrierIsJoinedWithin;
    }

    private void TheOffTankLeavesCruiseChaserForItsColourAsPropellerWindsBarShows()
    {
        if (!world.Party.Get(OffTank).IsAlive()) return;
        var role = TheLineUpRole(OffTank);
        var place = ThePlaceOf(OffTank);
        var orders = new Dictionary<PartyRole, Order>();
        if (role.JoinsCarrier is null)
        {
            var partner = PerRole.All.Where(seat => seat != OffTank && TheLineUpRole(seat).JoinsCarrier == OffTank).Select(seat => (PartyRole?)seat).FirstOrDefault();
            if (partner is { } waits && IsABot(waits) && world.Party.Get(waits) is { } member && member.IsAlive() && !sentToJoinTheirCarrier.Contains(waits))
            {
                theOffTanksPartnerWaitsOnItsPlace = waits;
                sentToJoinTheirCarrier.Add(waits);
                var side = TheLineUpRole(waits).FromTheNorth ? -1f : 1f;
                var lanePoint = place + new Vector2(0f, side * AJoinComesInFromOffTheLineBy);
                orders[waits] = new Order(place + new Vector2(0f, side * P2Geometry.NisiContact / 2f), 0f, Lane: [lanePoint], KeepsToItsLane: true,
                    Sprint: Vector2.Distance(Flat(member.Position), lanePoint) > APartnerSprintsToTheOffTanksPlaceFrom, PassesWith: OffTank);
            }
            if (IsABot(OffTank))
                orders[OffTank] = new Order(place, 0f, Lane: [place - new Vector2(0f, AJoinComesInFromOffTheLineBy)], KeepsToItsLane: true, Sprint: true,
                    PassesWith: theOffTanksPartnerWaitsOnItsPlace);
            else if (world.Party.PlayerRole == OffTank) ExpectTheHumanAt(place - new Vector2(0f, AJoinComesInFromOffTheLineBy), place);
        }
        else if (IsABot(OffTank))
            orders[OffTank] = new Order(place - new Vector2(0f, AJoinComesInFromOffTheLineBy), BaitJitter, Sprint: true);
        else if (world.Party.PlayerRole == OffTank && role.JoinsCarrier is { } carrier && world.Party.Get(carrier) is { } carrierMember)
            ExpectTheHumanAt(place - new Vector2(0f, AJoinComesInFromOffTheLineBy), Flat(carrierMember.Position));
        if (orders.Count > 0) traffic!.Send(orders, deadline: Verdicts(TheOffTankAndItsPartnerAreOnTheLineUpBy));
    }
}
