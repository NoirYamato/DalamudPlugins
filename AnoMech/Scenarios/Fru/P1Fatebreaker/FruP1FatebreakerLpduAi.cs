using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.P1Fatebreaker.FruP1FatebreakerScenario;

namespace AnoMech.Scenarios.Fru.P1Fatebreaker;

public sealed class FruP1FatebreakerLpduAi : IScenarioAi<FruP1FatebreakerState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float UptimeRing = 6.5f;
    private const float MainTankBesideTheOffTank = -0.5f;
    private const float CyclonicRing = 6.5f;
    private const float LightningOuterBaitRing = 10f;
    private const float LightningOuterSpreadRing = 15.5f;
    private const float HalfAGap = 0.5f;
    private const float BurnMarkRing = 18f;
    private const float OffTankBurnMarkBearing = 40f;
    private const float CasterBurnMarkBearing = 90f;
    private const float RaisedSwordStepIn = 4f;
    private const float UtopianHealerRing = 13f;
    private const float UtopianOuterRing = 19.5f;
    private const float UtopianFlankEighths = 18.5f / 45f;
    private const float UtopianStackRing = 14f;
    private const float BoundOfFaithAwayFromTheLines = 12f;
    private const float BoundOfFaithLaneX = 6.5f;
    private const float BoundOfFaithLaneZ = 5.5f;
    private const float StepIntoTheNorthLine = 1.3f;
    private const float BoundOfFaithStackX = 12.5f;
    private const float CongaX = -6.5f;
    private const float CongaNorthEnd = -7f;
    private const float CongaStep = 2f;
    private const float FrontPrey = PreyFromTheMiddle;
    private const float BackPrey = 7.3f;
    private const float LightningFlank = 2f;
    private const float LightningBehind = 1.7f;
    private const float FireFirstRow = 1.6f;
    private const float FireSecondRow = 2.6f;
    private const float FireSecondRowFlank = 0.9f;
    private const float TowerStagingX = 6.5f;
    private const float BlastburnThrow = FruP1Actions.BlastburnPush;
    private const float TankLaneZ = 5.4f;
    private const float TankFireStagingX = 6f;
    private const float TankFireStepInX = 2f;
    private const float TankLightningX = 11f;
    private const float TankBurnMarkX = 6f;

    private static readonly Vector3 FatebreakerPull = new(0f, 0f, -10f);
    private static readonly PartyRole[] Conga =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    private static readonly PartyRole[] Tanks = [PartyRole.MainTank, PartyRole.OffTank];

    private FruP1FatebreakerState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;

    internal sealed record Beat(float At, Func<Vector2?[]> Spots, float Jitter = 0.3f);

    public void Run(FruP1FatebreakerState s, SimWorld w)
    {
        Bind(s, w);
        ai = new AiManager(world);
        var startsAt = state.StartsAt;
        var beats = Beats();
        if (startsAt > 0f) world.Events.Add(0f, () => PutEveryoneOn(LastSpots.Before(startsAt, beats.Select(beat => (beat.At, beat.Spots))), Vector3.Zero));
        else world.Events.Add(0f, () => PutEveryoneOn(ThePull(), FatebreakerPull));
        foreach (var beat in beats.Where(beat => beat.At >= startsAt))
            ai.Move(beat.At - startsAt, () => AiMove.Create(beat.Spots()).NaturalOrder(), beat.Jitter);
    }

    internal void Bind(FruP1FatebreakerState s, SimWorld w)
    {
        state = s;
        world = w;
    }

    internal IReadOnlyList<Beat> Beats() =>
    [
        new(5.0f, () => OnTheProteanClock(state.FirstCyclonicBreak), Jitter: 0.1f),
        new(14.9f, () => IntoTheGapsForTheElement(state.FirstCyclonicBreak), Jitter: 0.1f),
        new(17.0f, () => OnTheProteanClock(state.FirstCyclonicBreak), Jitter: 0.1f),
        new(19.0f, IntoTheGaps, Jitter: 0.1f),
        new(21.1f, UptimeWithTheOffTankHolding),
        new(32.0f, SpreadForBurnMark),
        new(41.1f, () => StepInIf(eighth => state.RaisedSwords.Contains(eighth)), Jitter: 0.1f),
        new(41.9f, () => StepInIf(eighth => state.RaisedSwords.Contains((eighth + 4) % 8)), Jitter: 0.1f),
        new(43.4f, OnTheSafeEnds, Jitter: 0.1f),
        new(51.3f, () => OnTheProteanClock(state.SecondCyclonicBreak), Jitter: 0.1f),
        new(57.0f, () => IntoTheGapsForTheElement(state.SecondCyclonicBreak), Jitter: 0.1f),
        new(59.1f, () => OnTheProteanClock(state.SecondCyclonicBreak), Jitter: 0.1f),
        new(61.1f, IntoTheGaps, Jitter: 0.1f),
        new(63.2f, OutOfTheWestLine),
        new(64.6f, TowardTheSmallHalos),
        new(67.2f, BoundOfFaithLanes, Jitter: 0.1f),
        new(71.4f, IntoTheNorthLineForTheThrow, Jitter: 0.1f),
        new(75.5f, BoundOfFaithStacks, Jitter: 0.1f),
        new(80.6f, FallOfFaithConga, Jitter: 0.1f),
        new(93.6f, () => PreyToItsSpot(0), Jitter: 0.05f),
        new(96.8f, () => PreyToItsSpot(1), Jitter: 0.05f),
        new(99.3f, () => PreyToItsSpot(2), Jitter: 0.05f),
        new(101.8f, FallOfFaithFirstLineUps, Jitter: 0.05f),
        new(108.0f, () => FallOfFaithLineUp(north: true, front: state.FallOfFaith[2], back: state.FallOfFaith[0]), Jitter: 0.05f),
        new(111.0f, () => FallOfFaithLineUp(north: false, front: state.FallOfFaith[3], back: state.FallOfFaith[1]), Jitter: 0.05f),
        new(115.4f, UptimeWithTheOffTankHolding),
        new(136.0f, TowerStaging, Jitter: 0.1f),
        new(142.5f, StepInForTheThrowIntoTheTowers, Jitter: 0.1f),
        new(144.3f, () => TanksBackForBurnMark(fire: false), Jitter: 0.1f),
        new(145.1f, () => TanksBackForBurnMark(fire: true), Jitter: 0.1f),
    ];

    private void PutEveryoneOn(Vector2?[] spots, Vector3 facing)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(facing));
        }
    }

    private static Vector2 OnTheClock(float eighths, float ring) => FruLpdu.Direction(eighths) * ring;

    private static Vector2 AtBearing(float degrees, float ring) => FruLpdu.Bearing(degrees * MathF.PI / 180f) * ring;

    private static Vector2?[] Everyone(Func<PartyRole, Vector2> spot)
    {
        var spots = new Vector2?[8];
        foreach (var seat in PerRole.All) spots[(int)seat] = spot(seat);
        return spots;
    }

    private static Vector2?[] Only(IEnumerable<(PartyRole Seat, Vector2 Spot)> those)
    {
        var spots = new Vector2?[8];
        foreach (var (seat, spot) in those) spots[(int)seat] = spot;
        return spots;
    }

    private static Vector2?[] ThePull() => Uptime();

    private static Vector2?[] Uptime() => Everyone(seat => OnTheClock(FruLpdu.Clock(seat), UptimeRing));

    private static Vector2?[] UptimeWithTheOffTankHolding() => Everyone(seat => seat switch
    {
        PartyRole.OffTank => OnTheClock(FruLpdu.Clock(PartyRole.MainTank), UptimeRing),
        PartyRole.MainTank => OnTheClock(FruLpdu.Clock(PartyRole.MainTank) + MainTankBesideTheOffTank, UptimeRing),
        _ => OnTheClock(FruLpdu.Clock(seat), UptimeRing),
    });

    private static bool Fire(FruP1Element element) => element == FruP1Element.Fire;

    private static bool StaysInMelee(PartyRole seat) => seat is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    private static Vector2?[] OnTheProteanClock(FruP1Element element) =>
        Everyone(seat => OnTheClock(FruLpdu.Clock(seat), Fire(element) || StaysInMelee(seat) ? CyclonicRing : LightningOuterBaitRing));

    private static Vector2?[] IntoTheGapsForTheElement(FruP1Element element) =>
        Everyone(seat => InItsGap(seat, Fire(element) || StaysInMelee(seat) ? CyclonicRing : LightningOuterSpreadRing));

    private static Vector2?[] IntoTheGaps() => Everyone(seat => InItsGap(seat, CyclonicRing));

    private static Vector2 InItsGap(PartyRole seat, float ring) => OnTheClock(FruLpdu.Clock(seat) + (seat.IsDps() ? HalfAGap : -HalfAGap), ring);

    private static Vector2 BurnMarkSpot(PartyRole seat) => seat switch
    {
        PartyRole.OffTank => AtBearing(OffTankBurnMarkBearing, BurnMarkRing),
        PartyRole.CasterDps => AtBearing(CasterBurnMarkBearing, BurnMarkRing),
        _ => OnTheClock(FruLpdu.Clock(seat), BurnMarkRing),
    };

    private static Vector2?[] SpreadForBurnMark() => Everyone(BurnMarkSpot);

    internal static int ImageBeside(PartyRole seat)
    {
        var spot = BurnMarkSpot(seat);
        var eighths = (int)MathF.Round(MathF.Atan2(spot.X, -spot.Y) / (MathF.PI / 4f));
        return ((eighths % 8) + 8) % 8;
    }

    private static Vector2?[] StepInIf(Func<int, bool> imageBeside) => Only(PerRole.All
        .Where(seat => imageBeside(ImageBeside(seat)))
        .Select(seat => (seat, BurnMarkSpot(seat) * ((BurnMarkRing - RaisedSwordStepIn) / BurnMarkRing))));

    private Vector2?[] OnTheSafeEnds() => Everyone(seat =>
    {
        var end = (float)(FruLpdu.InGroupOne(seat) ? state.SafeEndOfGroupOne : state.SafeEndOfGroupOne + 4);
        if (Fire(state.UtopianSky)) return OnTheClock(end, UtopianStackRing);
        return seat switch
        {
            PartyRole.RegenHealer or PartyRole.ShieldHealer => OnTheClock(end, UtopianHealerRing),
            PartyRole.MainTank or PartyRole.OffTank => OnTheClock(end, UtopianOuterRing),
            PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => OnTheClock(end + UtopianFlankEighths, UtopianOuterRing),
            _ => OnTheClock(end - UtopianFlankEighths, UtopianOuterRing),
        };
    });

    private static float NorthOrSouth(bool north) => north ? -1f : 1f;

    private static Vector2?[] OutOfTheWestLine() =>
        Everyone(seat => new Vector2(0f, NorthOrSouth(FruLpdu.InGroupOne(seat)) * BoundOfFaithAwayFromTheLines));

    private Vector2?[] TowardTheSmallHalos() =>
        Everyone(seat => new Vector2(state.SafeSide * BoundOfFaithLaneX, NorthOrSouth(FruLpdu.InGroupOne(seat)) * BoundOfFaithAwayFromTheLines));

    private Vector2?[] BoundOfFaithLanes() =>
        Everyone(seat => new Vector2(state.SafeSide * BoundOfFaithLaneX, NorthOrSouth(InTheNorthStack(seat)) * BoundOfFaithLaneZ));

    private Vector2?[] IntoTheNorthLineForTheThrow() =>
        Everyone(seat => new Vector2(state.SafeSide * StepIntoTheNorthLine, NorthOrSouth(InTheNorthStack(seat)) * BoundOfFaithLaneZ));

    private Vector2?[] BoundOfFaithStacks() =>
        Everyone(seat => new Vector2(state.SafeSide * BoundOfFaithStackX, NorthOrSouth(InTheNorthStack(seat)) * BoundOfFaithLaneZ));

    private bool InTheNorthStack(PartyRole seat) => NorthStack().Contains(seat);

    private List<PartyRole> NorthStack()
    {
        var north = FruLpdu.GroupOne.ToList();
        var south = FruLpdu.GroupTwo.ToList();
        var preys = state.BoundOfFaith;
        var (crowded, other) = preys.All(north.Contains) ? (north, south)
            : preys.All(south.Contains) ? (south, north)
            : (null, null);
        if (crowded is null || other is null) return north;
        var swaps = preys.MinBy(FruLpdu.SwapPriority);
        var tank = other.First(seat => seat.IsTank());
        crowded.Remove(swaps);
        other.Add(swaps);
        other.Remove(tank);
        crowded.Add(tank);
        return north;
    }

    private static Vector2?[] FallOfFaithConga()
    {
        var spots = new Vector2?[8];
        for (var place = 0; place < Conga.Length; place++)
            spots[(int)Conga[place]] = new Vector2(CongaX, CongaNorthEnd + place * CongaStep);
        return spots;
    }

    private static Vector2 PreySpot(int tether) => tether switch
    {
        0 => new Vector2(0f, -FrontPrey),
        1 => new Vector2(0f, FrontPrey),
        2 => new Vector2(0f, -BackPrey),
        _ => new Vector2(0f, BackPrey),
    };

    private Vector2?[] PreyToItsSpot(int tether) => Only([(state.FallOfFaith[tether], PreySpot(tether))]);

    private IReadOnlyList<PartyRole> Untethered() => Conga.Where(seat => !state.FallOfFaith.Contains(seat)).ToList();

    private Vector2?[] FallOfFaithFirstLineUps()
    {
        var north = FallOfFaithLineUp(north: true, front: state.FallOfFaith[0], back: state.FallOfFaith[2]);
        var south = FallOfFaithLineUp(north: false, front: state.FallOfFaith[1], back: state.FallOfFaith[3]);
        for (var slot = 0; slot < north.Length; slot++) north[slot] ??= south[slot];
        return north;
    }

    private Vector2?[] FallOfFaithLineUp(bool north, PartyRole front, PartyRole back)
    {
        var untethered = Untethered();
        var earlier = north ? untethered[0] : untethered[2];
        var later = north ? untethered[1] : untethered[3];
        var outward = new Vector2(0f, NorthOrSouth(north));
        var frontSpot = outward * FrontPrey;
        var earlierSide = new Vector2(north ? 1f : -1f, 0f);
        var fire = Fire(state.FallOfFaithElements[state.FallOfFaith.ToList().IndexOf(front)]);
        return fire
            ? Only([
                (front, frontSpot),
                (back, frontSpot + outward * FireFirstRow),
                (earlier, frontSpot + outward * FireSecondRow + earlierSide * FireSecondRowFlank),
                (later, frontSpot + outward * FireSecondRow - earlierSide * FireSecondRowFlank),
            ])
            : Only([
                (front, frontSpot),
                (back, frontSpot + outward * LightningBehind),
                (earlier, frontSpot + earlierSide * LightningFlank),
                (later, frontSpot - earlierSide * LightningFlank),
            ]);
    }

    private int TowerOf(PartyRole seat)
    {
        var tower = seat switch
        {
            PartyRole.RegenHealer or PartyRole.MeleeDpsA => 0,
            PartyRole.CasterDps or PartyRole.PhysRangedDps => 1,
            _ => 2,
        };
        var adjusts = seat is PartyRole.MeleeDpsA or PartyRole.PhysRangedDps or PartyRole.MeleeDpsB;
        if (!adjusts || state.TowerCounts[tower] != 1) return tower;
        return Enumerable.Range(0, state.TowerCounts.Count).First(other => state.TowerCounts[other] >= 3);
    }

    private Vector2 TowerCentre(int tower) => new(TowerSpots[tower].X * state.TowerSide, TowerSpots[tower].Y);

    private static float TankLane(PartyRole seat) => seat == PartyRole.MainTank ? -TankLaneZ : TankLaneZ;

    private Vector2?[] TowerStaging()
    {
        var fire = Fire(state.BurntStrike);
        var side = state.TowerSide;
        return Everyone(seat =>
        {
            if (seat.IsTank()) return new Vector2(-side * (fire ? TankFireStagingX : TankLightningX), TankLane(seat));
            var tower = TowerCentre(TowerOf(seat));
            return fire ? new Vector2(side * TowerStagingX, tower.Y) : tower;
        });
    }

    private Vector2?[] StepInForTheThrowIntoTheTowers()
    {
        if (!Fire(state.BurntStrike)) return new Vector2?[8];
        var side = state.TowerSide;
        return Everyone(seat =>
        {
            if (seat.IsTank()) return new Vector2(-side * TankFireStepInX, TankLane(seat));
            var tower = TowerCentre(TowerOf(seat));
            return new Vector2(tower.X - side * BlastburnThrow, tower.Y);
        });
    }

    private Vector2?[] TanksBackForBurnMark(bool fire)
    {
        if (Fire(state.BurntStrike) != fire) return new Vector2?[8];
        var side = state.TowerSide;
        return Only(Tanks.Select(tank => (tank, new Vector2(-side * TankBurnMarkX, TankLane(tank)))));
    }
}
