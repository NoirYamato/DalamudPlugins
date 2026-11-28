using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Order = AnoMech.Core.Game.Ai.ContactTraffic.Order;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

public partial class TeaP2BjccLpduAi
{
    private const float ClockJitter = 0.15f;
    private const float WallJitter = 0.3f;
    private const float TheClockRadius = 3.9f;
    private const float TheWallRadius = 17.5f;
    private const float BotsKeepFromEachOther = 2f;
    private const float BotsKeepFromTheHuman = 3f;

    private const float TheTanksCross = 0.5f;
    private const float EveryoneTakesTheClockAt = 6.0f;
    private const float TheHumanIsFirstWatchedAt = 18.0f;
    private const float TheHumanIsWatchedEvery = 0.1f;
    private const float EveryoneRunsToTheWallAt = 26.2f;
    private const float TheLanesAreDecidedAt = 31.9f;
    private const float EveryoneRunsBackInAt = 31.6f;
    private const float TheNorthSouthM2LooksEvery = 0.1f;
    private const float TheNorthSouthM2ComesBackAtTheLatest = 34.4f;
    private const float TheNorthSouthM2ComesInFromTheEastAtTheLatest = 38.9f;
    private const float TheNorthSouthM2WaitsEastForAHumanFartherFromItsClockSpotThan = 9f;
    private const float TheBlastsAreDecidedAt = 36.2f;
    private const float ThePassIsFirstLookedForAt = 39.0f;
    private const float ThePassIsLookedForEvery = 0.25f;
    private const float TheOffTankGoesAtTheLatest = 43.5f;
    private const float EveryPairGoesAtTheLatest = 48.0f;
    private const float TheLightningIsFirstLookedForAt = 42.0f;
    private const float TheLightningIsLastLookedForAt = 53.0f;
    private const float TheLightningKeepsItsSideFrom = 49.2f;
    private const float TheOffTankStepsOutAt = 45.7f;
    private const float SpinCrusherIsDecidedAt = 48.3f;
    private const float TheStacksGoOffAt = 53.2f;
    private const float EveryoneInTheWaterLeavesItAt = 53.3f;
    private const float TheTornadoRisesAt = 54.2f;
    private const float TheWatersCarrierLeavesAt = 54.25f;
    private const float ThePartEndsAt = 55.5f;

    private const float AHazardIsKeptOutOfFromBeforeItIsDecided = 0.5f;
    private const float AHazardIsKeptOutOfByAMarginOf = 0.5f;
    private const float AChakramsLaneIsWide = 3f;
    private const float AHawkBlasterIsWide = 10f;
    private const float SpinCrusherReaches = 10f;
    private const float TheBotsKeepOutOfATornadoBy = 0.35f;

    private const float AWallSpotIsClearOfALaneBy = 4.5f;
    private const float AWallSpotMovesRoundTheWallByDegrees = 12f;
    private const int AWallSpotMovesAtMostTimes = 48;
    private const float ASeatIsBackOnTheClockWithin = 1f;
    private const float AMeleeStandsFromBruteJusticeBy = 5.3f;
    private const float AMeleeKeepsOffTheMainTanksWalkBy = 3.5f;
    private const float TheLightningCarrierStandsOutTo = 18f;
    private const float TheLightningCarrierStandsFromTheMainTankBy = 5f;
    private const float AHumanMainTankStandsAtTheEdgeFrom = TheLightningCarrierStandsOutTo - TheLightningCarrierStandsFromTheMainTankBy;
    private const float TheLightningCarriersSidesTieWithin = 1f;
    private const float ALookKeepsTheLightningCarriersSideUnlessTheOtherIsRoomierBy = 2f;
    private const float Clockwise = 1f, CounterClockwise = -1f;
    private const float TheMainTankHasMovedBeyond = 1f;
    private const float TheRangedCarriersLaneIsOutBy = 9f;
    private const float TheRangedCarriersLaneIsSouthBy = 3.7f;
    private const float TheOffTankStandsSouthOfCruiseChaserBy = 5.5f;
    private const float TheOffTankStandsFromCruiseChaserBy = 4f;
    private const float TheOffTankStepsOffHisFacingByDegrees = 80f;
    private const float TheWaterIsStackedOutFromDBy = 4.3f;
    private const float EveryoneLeavesTheWaterTo = 9f;
    private const float TheWatersCarrierLeavesAlongBearing = 80f;
    private const float AWaterBotWalksOnFromATornadoWithin = 8.5f;

    private static readonly Vector2 D = new(-13.8f, 0f);
    private static readonly Vector2 TheMainTanksSpotAtTheNorthWall = new(0f, -15.9f);
    private static readonly Vector2 TheNorthSouthM2GoesOutBy = new(1f, 1f);
    private static readonly Vector2 TheNorthSouthM2ComesBackBy = new(-3.5f, -7.5f);
    private static readonly Vector2 TheNorthSouthM2WaitsEastOfTheClockOn = new(7f, 1f);
    private static readonly Vector2[] TheNorthSouthM2ComesInFromTheEastBy = [new(6.5f, -4.5f), new(2.5f, -7.5f), new(-3.5f, -7.5f), new(-5.6f, -4.6f)];

    private static readonly PartyRole[] Supports = [MainTank, OffTank, RegenHealer, ShieldHealer];
    private static readonly PartyRole[] Healers = [RegenHealer, ShieldHealer];
    private static readonly PartyRole[] TheNorthSouthM2CrossesInFrontOf = [MainTank, MeleeDpsA];

    private ContactTraffic? traffic;
    private float chakramsStart;
    private PartyRole? theFirstWatersHealer;
    private PartyRole? theFirstLightningsCarrier;
    private bool theNorthSouthM2IsBack;
    private bool theNorthSouthM2WaitsEast;
    private readonly Dictionary<PartyRole, PartyRole> eachDamageDealerWalksOnto = [];
    private readonly HashSet<PartyRole> sentToTheirSplitSpots = [];
    private Vector2 theLightningSpotWasTakenBesideTheMainTankOn;
    private Vector2 theLightningCarriersSpot;
    private float theLightningCarriersSide;
    private float theLightningCarriersSideAtTheSplit;

    public void Tick(TeaP2BjccState s, SimWorld w, float delta) => traffic?.Tick();

    internal ContactTraffic? Traffic => traffic;

    private void ForgetTheChakramsPart()
    {
        traffic = null;
        theFirstWatersHealer = theFirstLightningsCarrier = null;
        theNorthSouthM2IsBack = theNorthSouthM2WaitsEast = false;
        eachDamageDealerWalksOnto.Clear();
        sentToTheirSplitSpots.Clear();
    }

    private void StartInTheMiddleAsLimitCutLeftThem() => world.Events.Add(0f, () => PutEveryoneOn(EveryoneInTheMiddleAsLimitCutLeftThem()));

    private static IAiMove EveryoneInTheMiddleAsLimitCutLeftThem()
        => Spots(
            (MainTank, new(-3.5f, -0.5f)), (OffTank, new(3.3f, 0.1f)), (RegenHealer, new(0.1f, 0.4f)), (ShieldHealer, new(-0.9f, 3.0f)),
            (MeleeDpsA, new(-1.3f, -0.2f)), (MeleeDpsB, new(1.3f, -1.2f)), (PhysRangedDps, new(-2.1f, 1.4f)), (CasterDps, new(2.3f, 1.6f)));

    private void ChakramsIntoTheFirstWater(float start)
    {
        chakramsStart = start;
        traffic = new ContactTraffic(world, new ContactRules("P2 Chakrams", NoTwoWhoseTouchWouldHandOnANisiMeet, BotsKeepFromEachOther, BotsKeepFromTheHuman,
            P2Geometry.NisiContact, TeaConstants.Geometry.ArenaRadius, WhereNobodyMayStand));
        traffic.Hold(start + TheLanesAreDecidedAt, PerRole.All);
        traffic.Hold(start + TheBlastsAreDecidedAt, PerRole.All);
        traffic.Hold(start + SpinCrusherIsDecidedAt, [OffTank]);
        traffic.Hold(start + TheStacksGoOffAt, PerRole.All);

        ai.Move(start + TheTanksCross, EachTankCrossesTheMiddleToWhereItsBossWillStopOnIt, ClockJitter);
        ai.Move(start + EveryoneTakesTheClockAt, EveryoneTakesTheClock, ClockJitter);
        world.Events.Add(start + TheHumanIsFirstWatchedAt, TheHumanIsExpectedOnItsClockSpotPassingWithItsPartnerThenAtTheEdge);
        EveryLook(TheHumanIsWatchedEvery, start + TheHumanIsFirstWatchedAt, start + ThePartEndsAt, at => world.Events.Add(at, traffic.KeepWatchingTheHuman));
        world.Events.Add(start + EveryoneRunsToTheWallAt, EveryoneRunsToTheWallOffBothLanes);
        world.Events.Add(start + EveryoneRunsBackInAt, EveryoneRunsBackInToTheClock);
        EveryLook(TheNorthSouthM2LooksEvery, start + EveryoneRunsBackInAt, start + TheNorthSouthM2ComesBackAtTheLatest,
            at => world.Events.Add(at, TheNorthSouthM2ComesBackRoundTheNorthOnceTheMainTankAndM1AreBack));
        EveryLook(ThePassIsLookedForEvery, start + ThePassIsFirstLookedForAt, start + EveryPairGoesAtTheLatest, at => world.Events.Add(at, () =>
        {
            EachDamageDealerWalksOntoASupportUntilTheirColourIsShared();
            EachPairThatSharesItsColourTakesItsSplitSpots();
        }));
        EveryLook(ThePassIsLookedForEvery, start + TheLightningIsFirstLookedForAt, start + TheLightningIsLastLookedForAt,
            at => world.Events.Add(at, TheLightningCarrierStaysAtTheEdgeBesideTheMainTank));
        world.Events.Add(start + TheOffTankStepsOutAt, TheOffTankStepsToCruiseChasersEastSide);
        world.Events.Add(start + EveryoneInTheWaterLeavesItAt, EveryoneInTheWaterButItsCarrierLeavesItAlongItsOwnBearing);
        world.Events.Add(start + TheWatersCarrierLeavesAt, TheWatersCarrierLeavesOnceTheTornadoHasRisen);
        if (!state.Parts.Plays(TeaP2BjccPart.MissileCommand)) world.Events.Add(start + ThePartEndsAt, traffic.StandDown);
    }

    private bool NoTwoWhoseTouchWouldHandOnANisiMeet(SimCharacter a, SimCharacter b)
        => world.Events.Elapsed >= chakramsStart + EveryoneInTheWaterLeavesItAt - 0.001f || fight.Nisi.MustNotMeet(a, b);

    private IReadOnlyList<TrafficHazard> WhereNobodyMayStand()
    {
        var hazards = new List<TrafficHazard>();
        var lanes = chakramsStart + TheLanesAreDecidedAt;
        foreach (var lane in fight.ChakramLanes)
            hazards.Add(TrafficHazard.Strip(Flat(lane.From), Flat(lane.Through), AChakramsLaneIsWide + AHazardIsKeptOutOfByAMarginOf,
                lanes - AHazardIsKeptOutOfFromBeforeItIsDecided, lanes));
        var blasts = chakramsStart + TheBlastsAreDecidedAt;
        foreach (var spot in fight.HawkBlasterSpots)
            hazards.Add(TrafficHazard.Circle(Flat(spot), AHawkBlasterIsWide + AHazardIsKeptOutOfByAMarginOf, blasts - AHazardIsKeptOutOfFromBeforeItIsDecided, blasts));
        if (fight.SpinCrusherFiresFrom is { } from)
        {
            var decided = chakramsStart + SpinCrusherIsDecidedAt;
            hazards.Add(TrafficHazard.Cone(Flat(from.Position), new Vector2(MathF.Sin(from.Rotation), MathF.Cos(from.Rotation)),
                P2Geometry.SpinCrusherHalfAngle, SpinCrusherReaches + AHazardIsKeptOutOfByAMarginOf, decided - AHazardIsKeptOutOfFromBeforeItIsDecided, decided));
        }
        foreach (var tornado in fight.Tornadoes.Where(tornado => !tornado.Gone))
            hazards.Add(TrafficHazard.Circle(Flat(tornado.Centre), tornado.Rage.BotsWalkRound + TheBotsKeepOutOfATornadoBy, 0f, float.PositiveInfinity));
        return hazards;
    }

    private static IAiMove EachTankCrossesTheMiddleToWhereItsBossWillStopOnIt() => Spots((MainTank, new(7.9f, 0f)), (OffTank, new(-7.5f, 0f)));

    private static IAiMove EveryoneTakesTheClock() => Spots(PerRole.All.Select(seat => (seat, ClockSpot(seat))).ToArray());

    private static Vector2 ClockSpot(PartyRole seat) => Off(Vector2.Zero, TheClockRadius, TeaP2BjccPlan.ClockBearing(seat));

    private void EveryoneRunsToTheWallOffBothLanes()
    {
        theFirstWatersHealer = Seat(fight.Compressed.Carrier(TeaP2Element.Water));
        theFirstLightningsCarrier = Seat(fight.Compressed.Carrier(TeaP2Element.Lightning));
        if (theFirstWatersHealer is { } water) traffic!.Hold(chakramsStart + TheTornadoRisesAt, [water]);
        var axis = fight.ChakramAxis ?? state.Chakrams;
        var spots = WallSpotsOffBothLanes(axis);
        var orders = new Dictionary<PartyRole, Order>();
        foreach (var (seat, spot) in spots)
            orders[seat] = seat == MeleeDpsB && axis == TeaP2ChakramAxis.NorthSouth && TheNorthSouthM2GoesOutByTheMiddle()
                ? new Order(spot, WallJitter, Lane: [TheNorthSouthM2GoesOutBy], KeepsToItsLane: true)
                : new Order(spot, WallJitter);
        ExpectTheHumanAt(spots[world.Party.PlayerRole], ClockSpot(world.Party.PlayerRole));
        traffic!.Send(WithTheHumansPassStillToCome(orders), deadline: chakramsStart + TheLanesAreDecidedAt - AHazardIsKeptOutOfFromBeforeItIsDecided);
    }

    private void TheHumanIsExpectedOnItsClockSpotPassingWithItsPartnerThenAtTheEdge()
    {
        var human = world.Party.PlayerRole;
        if (IsABot(human)) return;
        ExpectTheHumanAt(ClockSpot(human));
        traffic!.Send(WithTheHumansPassStillToCome(new Dictionary<PartyRole, Order> { [human] = new(ClockSpot(human), ClockJitter) }), deadline: world.Events.Elapsed);
        traffic.ThenExpectTheHumanToVisit([Off(Vector2.Zero, TheWallRadius, TeaP2BjccPlan.WallBearing(human, state.Chakrams)), ClockSpot(human)]);
    }

    private Dictionary<PartyRole, Order> WithTheHumansPassStillToCome(Dictionary<PartyRole, Order> orders)
    {
        var human = world.Party.PlayerRole;
        if (!IsABot(human) && orders.TryGetValue(human, out var its)) orders[human] = its with { PassesWith = TeaP2BjccPlan.PassPartner(human) };
        return orders;
    }

    private bool TheNorthSouthM2GoesOutByTheMiddle()
        => IsABot(world.Party.PlayerRole) || world.Party.PlayerRole is MeleeDpsB || TheNorthSouthM2CrossesInFrontOf.Contains(world.Party.PlayerRole);

    private Dictionary<PartyRole, Vector2> WallSpotsOffBothLanes(TeaP2ChakramAxis axis)
    {
        var bearings = PerRole.All.ToDictionary(seat => seat, seat => TeaP2BjccPlan.WallBearing(seat, axis));
        var roundTheWall = PerRole.All.OrderBy(seat => bearings[seat]).ToList();
        var ways = new Dictionary<PartyRole, float>();
        for (var step = 0; step < AWallSpotMovesAtMostTimes; step++)
        {
            if (roundTheWall.Where(seat => IsABot(seat) && Clearance(bearings[seat]) < AWallSpotIsClearOfALaneBy).Select(seat => (PartyRole?)seat).FirstOrDefault()
                is not { } inALane)
                break;
            var way = ways.TryGetValue(inALane, out var kept) ? kept
                : Clearance(bearings[inALane] + AWallSpotMovesRoundTheWallByDegrees) >= Clearance(bearings[inALane] - AWallSpotMovesRoundTheWallByDegrees) ? 1f : -1f;
            if (!MovesRoundTheWallPushingWhomItCrowds(inALane, way, bearings, roundTheWall, ways)
                && !MovesRoundTheWallPushingWhomItCrowds(inALane, -way, bearings, roundTheWall, ways))
                break;
        }
        return bearings.ToDictionary(pair => pair.Key, pair => Off(Vector2.Zero, TheWallRadius, pair.Value));
    }

    private bool MovesRoundTheWallPushingWhomItCrowds(PartyRole seat, float way, Dictionary<PartyRole, float> bearings, List<PartyRole> roundTheWall,
        Dictionary<PartyRole, float> ways)
    {
        var moved = new Dictionary<PartyRole, float> { [seat] = bearings[seat] + way * AWallSpotMovesRoundTheWallByDegrees };
        var behind = seat;
        var at = roundTheWall.IndexOf(seat);
        for (var i = 1; i < roundTheWall.Count; i++)
        {
            var next = roundTheWall[((at + (int)way * i) % roundTheWall.Count + roundTheWall.Count) % roundTheWall.Count];
            var gap = Wrap(way * (bearings[next] - moved[behind]));
            if (gap >= 360f - 0.01f) gap = 0f;
            if (gap >= AWallSpotMovesRoundTheWallByDegrees - 0.01f) break;
            if (!IsABot(next)) return false;
            moved[next] = moved[behind] + way * AWallSpotMovesRoundTheWallByDegrees;
            behind = next;
        }
        foreach (var (each, bearing) in moved)
        {
            bearings[each] = bearing;
            ways[each] = way;
        }
        return true;
    }

    private float Clearance(float wallBearing)
    {
        var spot = OnTheFloor(Off(Vector2.Zero, TheWallRadius, wallBearing));
        return fight.ChakramLanes.Select(lane => lane.Distance(spot)).DefaultIfEmpty(float.MaxValue).Min();
    }

    private void EveryoneRunsBackInToTheClock()
    {
        var axis = fight.ChakramAxis ?? state.Chakrams;
        var orders = PerRole.All.Where(seat => !(seat == MeleeDpsB && axis == TeaP2ChakramAxis.NorthSouth))
                                .ToDictionary(seat => seat, seat => new Order(ClockSpot(seat), ClockJitter));
        theNorthSouthM2IsBack = axis != TeaP2ChakramAxis.NorthSouth;
        var human = world.Party.PlayerRole;
        if (human == MeleeDpsB && !theNorthSouthM2IsBack) ExpectTheHumanAt(TheNorthSouthM2ComesBackBy, ClockSpot(human));
        else ExpectTheHumanAt(ClockSpot(human));
        traffic!.Send(WithTheHumansPassStillToCome(orders), deadline: chakramsStart + TheBlastsAreDecidedAt - AHazardIsKeptOutOfFromBeforeItIsDecided);
    }

    private void TheNorthSouthM2ComesBackRoundTheNorthOnceTheMainTankAndM1AreBack()
    {
        if (theNorthSouthM2IsBack || theNorthSouthM2WaitsEast) return;
        var late = world.Events.Elapsed >= chakramsStart + TheNorthSouthM2ComesBackAtTheLatest - 0.001f;
        if (!late && !TheNorthSouthM2CrossesInFrontOf.All(BackOnItsClockSpot)) return;
        if (TheNorthSouthM2CrossesInFrontOf.Any(AHumanStillFarOutOnItsWayIn))
        {
            TheNorthSouthM2WaitsEastOfTheClockUntilTheMainTankAndM1AreBack();
            return;
        }
        theNorthSouthM2IsBack = true;
        traffic!.Send(WithTheHumansPassStillToCome(new Dictionary<PartyRole, Order>
        {
            [MeleeDpsB] = new(ClockSpot(MeleeDpsB), ClockJitter, Lane: [TheNorthSouthM2ComesBackBy], KeepsToItsLane: true, Sprint: true),
        }), deadline: chakramsStart + ThePassIsFirstLookedForAt - 1.5f);
    }

    private bool AHumanStillFarOutOnItsWayIn(PartyRole seat)
        => !IsABot(seat) && world.Party.Get(seat) is { } member && member.IsAlive()
           && Vector2.Distance(Flat(member.Position), ClockSpot(seat)) > TheNorthSouthM2WaitsEastForAHumanFartherFromItsClockSpotThan;

    private void TheNorthSouthM2WaitsEastOfTheClockUntilTheMainTankAndM1AreBack()
    {
        theNorthSouthM2WaitsEast = true;
        traffic!.Send(new Dictionary<PartyRole, Order> { [MeleeDpsB] = new(TheNorthSouthM2WaitsEastOfTheClockOn, ClockJitter, Sprint: true) },
            deadline: chakramsStart + TheBlastsAreDecidedAt);
        EveryLook(TheNorthSouthM2LooksEvery, world.Events.Elapsed + TheNorthSouthM2LooksEvery, chakramsStart + TheNorthSouthM2ComesInFromTheEastAtTheLatest,
            at => world.Events.Add(at - world.Events.Elapsed, TheNorthSouthM2ComesInFromTheEastRoundTheNorthOnceTheMainTankAndM1AreBack));
    }

    private void TheNorthSouthM2ComesInFromTheEastRoundTheNorthOnceTheMainTankAndM1AreBack()
    {
        if (theNorthSouthM2IsBack) return;
        var late = world.Events.Elapsed >= chakramsStart + TheNorthSouthM2ComesInFromTheEastAtTheLatest - 0.001f;
        if (!late && !TheNorthSouthM2CrossesInFrontOf.All(BackOnItsClockSpot)) return;
        theNorthSouthM2IsBack = true;
        traffic!.Send(new Dictionary<PartyRole, Order>
        {
            [MeleeDpsB] = new(ClockSpot(MeleeDpsB), ClockJitter, Lane: TheNorthSouthM2ComesInFromTheEastBy, KeepsToItsLane: true, Sprint: true),
        }, deadline: chakramsStart + ThePassIsFirstLookedForAt);
    }

    private bool BackOnItsClockSpot(PartyRole seat)
        => world.Party.Get(seat) is not { } member || !member.IsAlive() || Vector2.Distance(Flat(member.Position), ClockSpot(seat)) <= ASeatIsBackOnTheClockWithin;

    private void EachDamageDealerWalksOntoASupportUntilTheirColourIsShared()
    {
        var orders = new Dictionary<PartyRole, Order>();
        foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
        {
            if (sentToTheirSplitSpots.Contains(damageDealer) || world.Party.Get(damageDealer) is not { } member || !member.IsAlive()) continue;
            if (HasPassedItsColour(damageDealer)) continue;
            var takenByOthers = eachDamageDealerWalksOnto.Where(pair => pair.Key != damageDealer && IsABot(pair.Key)).Select(pair => pair.Value).ToHashSet();
            if (WhomItWalksOnto(damageDealer, takenByOthers) is not { } support) continue;
            if (eachDamageDealerWalksOnto.TryGetValue(damageDealer, out var already) && already == support) continue;
            eachDamageDealerWalksOnto[damageDealer] = support;
            orders[damageDealer] = new Order(Flat(world.Party.Get(support)!.Position), Follows: support);
            if (damageDealer == world.Party.PlayerRole) ExpectTheHumanAt(Flat(world.Party.Get(support)!.Position));
        }
        if (orders.Count > 0) traffic!.Send(orders, deadline: chakramsStart + EveryPairGoesAtTheLatest);
    }

    private bool HasPassedItsColour(PartyRole damageDealer)
        => fight.Nisi.Held(world.Party.Get(damageDealer)!) is { } colour
           && Supports.Any(support => world.Party.Get(support) is { } member && member.IsAlive() && fight.Nisi.Held(member) == colour);

    private PartyRole? WhomItWalksOnto(PartyRole damageDealer, HashSet<PartyRole> takenByOthers)
    {
        var nisi = fight.Nisi;
        var holds = nisi.Held(world.Party.Get(damageDealer)!);
        var partner = TeaP2BjccPlan.PassPartner(damageDealer);
        bool Free(PartyRole support) => !takenByOthers.Contains(support) && world.Party.Get(support).IsAlive();
        TeaP2NisiColour? Colour(PartyRole seat) => world.Party.Get(seat) is { } member && member.IsAlive() ? nisi.Held(member) : null;
        bool NoDamageDealerHolds(TeaP2NisiColour colour) => TeaP2BjccPlan.DamageDealers.All(each => Colour(each) != colour);
        var nearest = Supports.Where(Free).OrderBy(support => Vector2.Distance(Flat(world.Party.Get(support)!.Position), Flat(world.Party.Get(damageDealer)!.Position)));
        if (holds is null)
        {
            if (Free(partner) && Colour(partner) is { } partnersColour && NoDamageDealerHolds(partnersColour)) return partner;
            return nearest.Where(support => Colour(support) is { } colour && NoDamageDealerHolds(colour) && !ItsOwnDamageDealerCanStillTakeIt(support, damageDealer))
                          .Select(support => (PartyRole?)support).FirstOrDefault();
        }
        if (Free(partner) && Colour(partner) is null) return partner;
        return nearest.Where(support => Colour(support) is null && ItsOwnDamageDealerHasNothingToGiveIt(support))
                      .Select(support => (PartyRole?)support).FirstOrDefault();
    }

    private bool ItsOwnDamageDealerCanStillTakeIt(PartyRole support, PartyRole besides)
    {
        var own = TeaP2BjccPlan.PassPartner(support);
        return own != besides && world.Party.Get(own) is { } member && member.IsAlive() && fight.Nisi.Held(member) is null;
    }

    private bool ItsOwnDamageDealerHasNothingToGiveIt(PartyRole support)
    {
        var own = TeaP2BjccPlan.PassPartner(support);
        return world.Party.Get(own) is not { } member || !member.IsAlive() || fight.Nisi.Held(member) is null || HasPassedItsColour(own);
    }

    private void EachPairThatSharesItsColourTakesItsSplitSpots()
    {
        var now = world.Events.Elapsed;
        var everyoneGoes = now >= chakramsStart + EveryPairGoesAtTheLatest - 0.001f;
        var theOffTankGoes = now >= chakramsStart + TheOffTankGoesAtTheLatest - 0.001f;
        var going = new List<PartyRole>();
        foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
        {
            var support = TeaP2BjccPlan.PassPartner(damageDealer);
            if (everyoneGoes || TheyCarryOneColour(damageDealer, support)) going.AddRange([damageDealer, support]);
        }
        if (theOffTankGoes) going.Add(OffTank);
        going = going.Where(seat => !sentToTheirSplitSpots.Contains(seat) && world.Party.Get(seat).IsAlive()).Distinct().ToList();
        if (going.Count == 0) return;

        var spots = TheSplitSpots();
        var orders = new Dictionary<PartyRole, Order>();
        foreach (var seat in going)
        {
            sentToTheirSplitSpots.Add(seat);
            orders[seat] = ThePassItStillOwes(seat) is { } partner ? spots[seat] with { PassesWith = partner } : spots[seat];
        }
        if (theFirstLightningsCarrier is { } carrier && going.Contains(carrier) && TeaP2BjccPlan.DamageDealers.Contains(carrier))
        {
            theLightningSpotWasTakenBesideTheMainTankOn = TheMainTanksSpotForTheLightning();
            theLightningCarriersSpot = spots[carrier].Destination;
            theLightningCarriersSide = theLightningCarriersSideAtTheSplit;
        }
        if (going.Contains(world.Party.PlayerRole))
        {
            ExpectTheHumanAt(spots[world.Party.PlayerRole].Destination);
            ThenExpectTheHumanWhereMissileCommandFirstSendsIt();
        }
        traffic!.Send(orders, deadline: chakramsStart + (orders.ContainsKey(OffTank) ? TheOffTankStepsOutAt : TheStacksGoOffAt - AHazardIsKeptOutOfFromBeforeItIsDecided));
    }

    private PartyRole? ThePassItStillOwes(PartyRole seat)
    {
        var partner = TeaP2BjccPlan.DamageDealers.Contains(seat)
            ? eachDamageDealerWalksOnto.GetValueOrDefault(seat, TeaP2BjccPlan.PassPartner(seat))
            : eachDamageDealerWalksOnto.Where(pair => pair.Value == seat).Select(pair => pair.Key).DefaultIfEmpty(TeaP2BjccPlan.PassPartner(seat)).First();
        if (world.Party.Get(seat) is not { } member || world.Party.Get(partner) is not { } other || !member.IsAlive() || !other.IsAlive()) return null;
        return (fight.Nisi.Held(member) is null) != (fight.Nisi.Held(other) is null) ? partner : null;
    }

    private bool TheyCarryOneColour(PartyRole a, PartyRole b)
        => world.Party.Get(a) is { } first && world.Party.Get(b) is { } second && first.IsAlive() && second.IsAlive()
           && fight.Nisi.Held(first) is { } colour && fight.Nisi.Held(second) == colour;

    private Dictionary<PartyRole, Order> TheSplitSpots()
    {
        var bruteJustice = WhereBruteJusticeWillRest();
        var spots = new Dictionary<PartyRole, Order>
        {
            [MainTank] = new(TheMainTanksSpotAtTheNorthWall, ClockJitter),
            [OffTank] = new(Flat(fight.CruiseChaser.Position()) + new Vector2(0f, TheOffTankStandsSouthOfCruiseChaserBy), ClockJitter),
        };
        var water = theFirstWatersHealer is { } healer && Healers.Contains(healer) ? healer : ShieldHealer;
        spots[water] = new(D, WallJitter);
        spots[water == RegenHealer ? ShieldHealer : RegenHealer] = new(Off(D, TheWaterIsStackedOutFromDBy, 0f), WallJitter);
        spots[PhysRangedDps] = new(Off(D, TheWaterIsStackedOutFromDBy, 180f), WallJitter);
        spots[CasterDps] = new(Off(D, TheWaterIsStackedOutFromDBy, 130f), WallJitter);
        var (m1, m2) = (Off(bruteJustice, AMeleeStandsFromBruteJusticeBy, 135f), Off(bruteJustice, AMeleeStandsFromBruteJusticeBy, 225f));
        if (FromTheMainTanksWalkNorth(m2) < AMeleeKeepsOffTheMainTanksWalkBy)
            (m1, m2) = (Off(bruteJustice, AMeleeStandsFromBruteJusticeBy, 150f), Off(bruteJustice, AMeleeStandsFromBruteJusticeBy, 90f));
        spots[MeleeDpsA] = new(m1, WallJitter);
        spots[MeleeDpsB] = new(m2, WallJitter);
        if (theFirstLightningsCarrier is { } carrier && TeaP2BjccPlan.DamageDealers.Contains(carrier))
        {
            var mainTank = TheMainTanksSpotForTheLightning();
            var (spot, side) = TheLightningCarriersSpotBeside(mainTank, spots.Where(pair => pair.Key != carrier && pair.Key != MainTank).Select(pair => pair.Value.Destination),
                tiesGo: carrier is MeleeDpsA or CasterDps ? Clockwise : CounterClockwise, TheLightningCarriersSidesTieWithin);
            theLightningCarriersSideAtTheSplit = side;
            spots[carrier] = TheLightningCarriersOrder(carrier, spot, side, bruteJustice);
        }
        return spots;
    }

    private static Order TheLightningCarriersOrder(PartyRole carrier, Vector2 spot, float side, Vector2 bruteJustice)
        => carrier is PhysRangedDps or CasterDps
            ? new(spot, ClockJitter, Lane: [TheRangedCarriersLanePoint(side, bruteJustice)], KeepsToItsLane: true)
            : new(spot, ClockJitter);

    private static Vector2 TheRangedCarriersLanePoint(float side, Vector2 bruteJustice)
        => bruteJustice + new Vector2(side * TheRangedCarriersLaneIsOutBy, TheRangedCarriersLaneIsSouthBy);

    private Vector2 WhereBruteJusticeWillRest()
    {
        var stands = Flat(fight.BruteJustice.Position());
        var apart = Vector2.Distance(stands, TheMainTanksSpotAtTheNorthWall);
        return apart <= fight.BruteJustice.SetsOffBeyond
            ? stands
            : TheMainTanksSpotAtTheNorthWall + fight.BruteJustice.StopsFromItsTarget * Vector2.Normalize(stands - TheMainTanksSpotAtTheNorthWall);
    }

    private static float FromTheMainTanksWalkNorth(Vector2 spot)
    {
        var (from, to) = (ClockSpot(MainTank), TheMainTanksSpotAtTheNorthWall);
        var along = Math.Clamp(Vector2.Dot(spot - from, to - from) / (to - from).LengthSquared(), 0f, 1f);
        return Vector2.Distance(spot, from + along * (to - from));
    }

    private Vector2 TheMainTanksSpotForTheLightning()
        => IsABot(MainTank) || world.Party.Get(MainTank) is not { } mainTank || !mainTank.IsAlive() || Flat(mainTank.Position).Length() < AHumanMainTankStandsAtTheEdgeFrom
            ? TheMainTanksSpotAtTheNorthWall
            : Flat(mainTank.Position);

    private static (Vector2 Spot, float Side) TheLightningCarriersSpotBeside(Vector2 mainTank, IEnumerable<Vector2> everyoneElse, float tiesGo, float sidesTieWithin)
    {
        var candidates = TheEdgeBeside(mainTank);
        if (candidates.Count == 1) return (candidates[0], tiesGo);
        var others = everyoneElse.ToList();
        float Room(Vector2 spot) => others.Select(other => Vector2.Distance(spot, other)).DefaultIfEmpty(float.MaxValue).Min();
        var (clockwise, counterClockwise) = (candidates[0], candidates[1]);
        if (MathF.Abs(Room(clockwise) - Room(counterClockwise)) <= sidesTieWithin)
            return tiesGo == Clockwise ? (clockwise, Clockwise) : (counterClockwise, CounterClockwise);
        return Room(clockwise) > Room(counterClockwise) ? (clockwise, Clockwise) : (counterClockwise, CounterClockwise);
    }

    private static List<Vector2> TheEdgeBeside(Vector2 mainTank)
    {
        var out_ = mainTank.Length();
        if (out_ < 1e-3f) return [new Vector2(0f, -TheLightningCarrierStandsOutTo)];
        var outward = mainTank / out_;
        if (out_ < TheLightningCarrierStandsOutTo - TheLightningCarrierStandsFromTheMainTankBy) return [outward * TheLightningCarrierStandsOutTo];
        var along = (TheLightningCarrierStandsOutTo * TheLightningCarrierStandsOutTo - TheLightningCarrierStandsFromTheMainTankBy * TheLightningCarrierStandsFromTheMainTankBy
                     + out_ * out_) / (2f * out_);
        var aside = MathF.Sqrt(MathF.Max(0f, TheLightningCarrierStandsOutTo * TheLightningCarrierStandsOutTo - along * along));
        var across = new Vector2(-outward.Y, outward.X);
        return [outward * along + across * aside, outward * along - across * aside];
    }

    private void TheLightningCarrierStaysAtTheEdgeBesideTheMainTank()
    {
        if (theFirstLightningsCarrier is not { } carrier || !sentToTheirSplitSpots.Contains(carrier) || !IsABot(carrier)
            || world.Party.Get(carrier) is not { } member || !member.IsAlive() || !TeaP2BjccPlan.DamageDealers.Contains(carrier))
            return;
        var mainTank = TheMainTanksSpotForTheLightning();
        var everyoneElse = PerRole.All.Where(seat => seat != carrier && seat != MainTank && world.Party.Get(seat).IsAlive())
                                      .Select(seat => traffic!.IsOnItsWay(seat) && traffic.Destination(seat) is { } going ? going : Flat(world.Party.Get(seat)!.Position));
        var (spot, side) = world.Events.Elapsed >= chakramsStart + TheLightningKeepsItsSideFrom - 0.001f
            ? TheLightningCarriersSpotNearestItsOwn(mainTank)
            : TheLightningCarriersSpotBeside(mainTank, everyoneElse, tiesGo: theLightningCarriersSide, ALookKeepsTheLightningCarriersSideUnlessTheOtherIsRoomierBy);
        if (Vector2.Distance(mainTank, theLightningSpotWasTakenBesideTheMainTankOn) <= TheMainTankHasMovedBeyond
            && Vector2.Distance(spot, theLightningCarriersSpot) <= TheMainTankHasMovedBeyond)
            return;
        theLightningSpotWasTakenBesideTheMainTankOn = mainTank;
        theLightningCarriersSpot = spot;
        theLightningCarriersSide = side;
        var order = StillShortOfItsLane(member, side) ? TheLightningCarriersOrder(carrier, spot, side, WhereBruteJusticeWillRest()) : new Order(spot, ClockJitter);
        traffic!.Send(new Dictionary<PartyRole, Order> { [carrier] = order }, deadline: chakramsStart + TheStacksGoOffAt - 0.5f);
    }

    private (Vector2 Spot, float Side) TheLightningCarriersSpotNearestItsOwn(Vector2 mainTank)
    {
        var candidates = TheEdgeBeside(mainTank);
        if (candidates.Count == 1) return (candidates[0], theLightningCarriersSide);
        return Vector2.Distance(candidates[0], theLightningCarriersSpot) <= Vector2.Distance(candidates[1], theLightningCarriersSpot)
            ? (candidates[0], Clockwise)
            : (candidates[1], CounterClockwise);
    }

    private bool StillShortOfItsLane(SimCharacter carrier, float side) => Flat(carrier.Position).Y > TheRangedCarriersLanePoint(side, WhereBruteJusticeWillRest()).Y;

    private void TheOffTankStepsToCruiseChasersEastSide()
    {
        if (fight.CruiseChaser.Enemy is not { } cruiseChaser) return;
        var facing = 180f - cruiseChaser.Rotation * 180f / MathF.PI;
        var spot = Off(Flat(cruiseChaser.Position), TheOffTankStandsFromCruiseChaserBy, facing - TheOffTankStepsOffHisFacingByDegrees);
        sentToTheirSplitSpots.Add(OffTank);
        if (world.Party.PlayerRole == OffTank)
        {
            ExpectTheHumanAt(spot);
            ThenExpectTheHumanWhereMissileCommandFirstSendsIt();
        }
        traffic!.Send(new Dictionary<PartyRole, Order> { [OffTank] = new(spot, ClockJitter) }, deadline: chakramsStart + SpinCrusherIsDecidedAt - 1f);
    }

    private void EveryoneInTheWaterButItsCarrierLeavesItAlongItsOwnBearing()
    {
        var wentOff = fight.Compressed.WaterLastWentOffAt is { } at ? Flat(at) : D;
        var orders = TheWatersMembersButItsCarrier().ToDictionary(member => member.Seat, member => new Order(Off(wentOff, EveryoneLeavesTheWaterTo, member.Bearing), WallJitter));
        if (orders.TryGetValue(world.Party.PlayerRole, out var mine))
        {
            ExpectTheHumanAt(mine.Destination);
            ThenExpectTheHumanWhereMissileCommandFirstSendsIt();
        }
        if (orders.Count > 0) traffic!.Send(orders, deadline: chakramsStart + TheTornadoRisesAt);
    }

    private IEnumerable<(PartyRole Seat, float Bearing)> TheWatersMembersButItsCarrier()
    {
        var water = theFirstWatersHealer is { } healer && Healers.Contains(healer) ? healer : ShieldHealer;
        yield return (water == RegenHealer ? ShieldHealer : RegenHealer, 0f);
        if (theFirstLightningsCarrier != PhysRangedDps) yield return (PhysRangedDps, 180f);
        if (theFirstLightningsCarrier != CasterDps) yield return (CasterDps, 130f);
    }

    private void TheWatersCarrierLeavesOnceTheTornadoHasRisen()
    {
        var wentOff = fight.Compressed.WaterLastWentOffAt is { } at ? Flat(at) : D;
        var orders = new Dictionary<PartyRole, Order>();
        if (theFirstWatersHealer is { } carrier)
            orders[carrier] = new Order(Off(wentOff, EveryoneLeavesTheWaterTo, TheWatersCarrierLeavesAlongBearing), WallJitter, Sprint: true);
        if (fight.Tornadoes.LastOrDefault(tornado => !tornado.Gone) is { } risen)
        {
            var centre = Flat(risen.Centre);
            foreach (var (seat, _) in TheWatersMembersButItsCarrier())
            {
                if (world.Party.Get(seat) is not { } member || !member.IsAlive() || !IsABot(seat)) continue;
                var stands = Flat(member.Position);
                if (Vector2.Distance(stands, centre) <= AWaterBotWalksOnFromATornadoWithin)
                    orders[seat] = new Order(Off(centre, EveryoneLeavesTheWaterTo, BearingFrom(centre, stands)), 0f);
            }
        }
        if (orders.TryGetValue(world.Party.PlayerRole, out var mine))
        {
            ExpectTheHumanAt(mine.Destination);
            ThenExpectTheHumanWhereMissileCommandFirstSendsIt();
        }
        if (orders.Count > 0) traffic!.Send(orders, deadline: chakramsStart + ThePartEndsAt);
    }

    private void ExpectTheHumanAt(params Vector2[] spots) => traffic!.ExpectTheHumanToVisit(spots);

    private bool IsABot(PartyRole seat) => world.Party.Get(seat) is { } member && world.Party.IsBotDriven(member);

    private PartyRole? Seat(SimCharacter? member) => member is ISimPartyMember partyMember ? partyMember.Role : null;

    private static float Wrap(float degrees) => (degrees % 360f + 360f) % 360f;
}
