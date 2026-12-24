using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ass.ZelessGah.AssZelessGahConstants;

namespace AnoMech.Scenarios.Ass.ZelessGah;

public sealed partial class AssZelessGahPartyFinderAi : IScenarioAi<AssZelessGahState>
{
    public string Name => "Party finder";
    public string? Group => "EU/NA";

    private const float Margin = 1.3f;
    private const float HeStopsShortOfTheTank = 9.2f;

    private AssZelessGahState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;
    private AiLooks looks = null!;

    public void Run(AssZelessGahState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);
        looks = new AiLooks(world);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 7f), healer: new(-1.5f, 12f), melee: new(2f, 9f), ranged: new(1.5f, 13f)));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));

        moves.Move(0.3f, () => AiMove.Light(tank: new(0f, 5f), healer: new(-3f, 9f), melee: new(3f, 6f), ranged: new(3f, 11f)));
        moves.Move(5.0f, AroundHim);
        FirstBrand();
        SecondBrand();
        ThirdBrand();
        FourthBrand();
        FifthBrand();
    }

    private Vector2 Him => state.ZelessGah?.Position.Flat() ?? Vector2.Zero;

    private Vector2 Spot(PartyRole role) => world.Party.Get(role)?.Position.Flat() ?? Vector2.Zero;

    private static bool IsNorthern(PartyRole role) => role is PartyRole.MainTank or PartyRole.MeleeDpsA;
    private static bool IsWestern(PartyRole role) => role is PartyRole.MainTank or PartyRole.RegenHealer;
    private static bool IsADps(PartyRole role) => role is PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

    private static Vector2 Quarter(PartyRole role) => new(IsWestern(role) ? -1f : 1f, IsNorthern(role) ? -1f : 1f);

    private IAiMove Spots(Func<PartyRole, Vector2?> spot) => AiMove.BySeat(role => world.Party.Seats.Contains(role) ? spot(role) : null);

    private static IAiMove AroundHim() => AiMove.Light(tank: new(0f, -HeStopsShortOfTheTank), healer: new(-3f, 9f), melee: new(3f, 7f), ranged: new(3f, 11f));

    private void Look(float from, float until, Func<IAiMove> spots, float every = 0.5f) => clock.Every(every, from, until, () => looks.Send(spots()));

    private static Vector2 WayFromTheMiddle(Vector2 spot) => spot.Length() < 1f ? Vector2.UnitY : Vector2.Normalize(spot);

    private IAiMove HeIsBroughtToTheMiddle() => HeIsBroughtToTheMiddleFrom(WayFromTheMiddle(Him));

    private IAiMove HeIsBroughtToTheMiddleFrom(Vector2 comesFrom)
    {
        var aside = new Vector2(-comesFrom.Y, comesFrom.X);
        return Spots(role => role switch
        {
            PartyRole.MainTank => -comesFrom * HeStopsShortOfTheTank,
            PartyRole.MeleeDpsA => comesFrom * 7f + aside * 2f,
            PartyRole.RegenHealer => comesFrom * 9f - aside * 2f,
            _ => comesFrom * 10f + aside * 2f,
        });
    }

    private IAiMove OppositeTheTank() => HeIsBroughtToTheMiddleFrom(-WayFromTheMiddle(Spot(PartyRole.MainTank)));

    private AoeQuery TheFracture() => new(ActionId.FiresteelFracture, new Placement(Him.OnTheFloor(), 0f).Face(Spot(PartyRole.MainTank).OnTheFloor()));

    private IAiMove OutOfTheFracture(Func<PartyRole, Vector2> wishes, IReadOnlyList<AoeQuery>? others = null, IArenaShape? floor = null)
    {
        IReadOnlyList<AoeQuery> areas = [TheFracture(), .. others ?? []];
        return Spots(role => role == PartyRole.MainTank
            ? wishes(role)
            : new ClearFloor(areas, floor ?? AssZone.ZelessGahsRoom.Arena, wishes(role), reach: 8f, step: 1f, Margin).Nearest(wishes(role)));
    }

    private void Fracture(float bar) => Look(bar + 0.6f, bar + 4.6f, () => OutOfTheFracture(role => AroundHim()[(int)role]!.Value));

    private void FirstBrand()
    {
        moves.Move(29.5f, () => AiMove.Light(tank: new(-2f, -9f), healer: new(-3f, 9f), melee: new(3f, -11f), ranged: new(3f, 12f)));
        moves.Move(37.5f, AwayFromTheBalls);
        Beacons(state.FirstStrikes, from: 49.4f, first: 56.48f, second: 58.67f);
        moves.Move(60.1f, HeIsBroughtToTheMiddle);
        Look(64.4f, 68.5f, () => OutOfTheFracture(role => role == PartyRole.MainTank ? Spot(role) : OppositeTheTank()[(int)role]!.Value));
        moves.Move(70.0f, AroundHim);
    }

    private IAiMove AwayFromTheBalls() => Spots(role =>
    {
        var half = IsNorthern(role) ? -1f : 1f;
        var (upright, sideways) = IsNorthern(role) ? (state.BallPortals[2], state.BallPortals[3]) : (state.BallPortals[0], state.BallPortals[1]);
        var side = -MathF.Sign(upright.CarriesTo.X);
        if (IsADps(role)) return new Vector2(side * 14f, half * 11f);
        return MathF.Abs(sideways.CarriesTo.Y) < 1f ? new Vector2(side * 3f, half * 13f) : new Vector2(side * 9f, 0f);
    });

    private const float BlocksAt = 8.5f, HidesAt = 11f, StandsApart = 2.5f;
    private const float WellApart = MathF.PI * 70f / 180f, FarEnoughApart = MathF.PI * 34f / 180f;
    private const int Bearings = 36;
    private const float HumanHasSettled = 2.6f;

    private void Beacons(IReadOnlyList<PartyRole> strikes, float from, float first, float second)
    {
        Look(from, first - HumanHasSettled, () => BehindTheirBlockers(strikes, followHumans: false));
        Look(first - HumanHasSettled, second - 0.1f, () => BehindTheirBlockers(strikes, followHumans: true), every: 0.25f);
    }

    private static PartyRole Partner(PartyRole role, IReadOnlyList<PartyRole> strikes)
        => strikes.Contains(NormalPartner(role)) ? PartnerByRole(role) : NormalPartner(role);

    private static PartyRole NormalPartner(PartyRole role) => role switch
    {
        PartyRole.MainTank => PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsA => PartyRole.MainTank,
        PartyRole.RegenHealer => PartyRole.PhysRangedDps,
        _ => PartyRole.RegenHealer,
    };

    private static PartyRole PartnerByRole(PartyRole role) => role switch
    {
        PartyRole.MainTank => PartyRole.RegenHealer,
        PartyRole.RegenHealer => PartyRole.MainTank,
        PartyRole.MeleeDpsA => PartyRole.PhysRangedDps,
        _ => PartyRole.MeleeDpsA,
    };

    private IAiMove BehindTheirBlockers(IReadOnlyList<PartyRole> strikes, bool followHumans)
    {
        var pairs = strikes.Select(struck => (Struck: struck, Blocker: Partner(struck, strikes))).ToList();
        var ways = pairs.Select(pair => Ways(pair.Struck, pair.Blocker, followHumans)).ToList();
        var (one, other) = (from first in ways[0] from second in ways[1]
                orderby Walk(pairs[0], first) + Walk(pairs[1], second) + TooClose(first, second)
                select (first, second)).First();
        var spots = new Dictionary<PartyRole, Vector2>();
        foreach (var ((struck, blocker), way) in pairs.Zip([one, other]))
        {
            var (blocks, hides) = Distances(struck, blocker, followHumans);
            spots[blocker] = Him + way * blocks;
            spots[struck] = Him + way * MathF.Min(hides, Him.ToTheWall(way, 14.7f, 19.7f));
        }
        return Spots(role => spots[role]);
    }

    private (float Blocks, float Hides) Distances(PartyRole struck, PartyRole blocker, bool followHumans)
    {
        if (followHumans && world.Party.IsHuman(struck)) return (MathF.Min(BlocksAt, MathF.Max(3f, Vector2.Distance(Spot(struck), Him) - StandsApart)), HidesAt);
        if (followHumans && world.Party.IsHuman(blocker)) return (BlocksAt, MathF.Max(HidesAt, Vector2.Distance(Spot(blocker), Him) + StandsApart));
        return (BlocksAt, HidesAt);
    }

    private IEnumerable<Vector2> Ways(PartyRole struck, PartyRole blocker, bool followHumans)
    {
        PartyRole? human = world.Party.IsHuman(struck) ? struck : world.Party.IsHuman(blocker) ? blocker : null;
        if (followHumans && human is { } role && Vector2.Distance(Spot(role), Him) > 3f) return [Vector2.Normalize(Spot(role) - Him)];
        var ways = Enumerable.Range(0, Bearings).Select(turn => turn * MathF.Tau / Bearings).Select(turn => new Vector2(MathF.Sin(turn), MathF.Cos(turn))).ToList();
        var onTheFloor = ways.Where(way => Him + way * HidesAt is var spot && MathF.Abs(spot.X) <= 14.2f && MathF.Abs(spot.Y) <= 19.2f).ToList();
        return onTheFloor.Count > 0 ? onTheFloor : ways;
    }

    private float Walk((PartyRole Struck, PartyRole Blocker) pair, Vector2 way) =>
        Vector2.Distance(Spot(pair.Struck), Him + way * HidesAt) + Vector2.Distance(Spot(pair.Blocker), Him + way * BlocksAt);

    private static float TooClose(Vector2 one, Vector2 other)
    {
        var apart = MathF.Acos(Math.Clamp(Vector2.Dot(one, other), -1f, 1f));
        return apart < FarEnoughApart ? 1000f - apart : MathF.Max(0f, WellApart - apart) * 40f;
    }

    private static readonly IReadOnlyDictionary<AssOwnPortal, (Vector2 First, Vector2 Second)> Baits = new Dictionary<AssOwnPortal, (Vector2, Vector2)>
    {
        [AssOwnPortal.OuterNorth] = (new(-7.5f, -7.5f), new(-2f, -17f)),
        [AssOwnPortal.InnerNorth] = (new(-2f, -17f), new(-6.5f, -8f)),
        [AssOwnPortal.InnerSouth] = (new(2f, 17f), new(6.5f, 8f)),
        [AssOwnPortal.OuterSouth] = (new(7.5f, 7.5f), new(2f, 17f)),
    };

    private void ThirdBrand()
    {
        moves.Move(130.0f, AroundHim);
        moves.Move(159.7f, () => Spots(TheEndThatCarriesThem));
        moves.Move(170.5f, () => Spots(role => Baits[state.OwnPortals[role]].First), jitter: 0.15f);
        moves.Move(180.15f, () => Spots(role => Baits[state.OwnPortals[role]].Second), jitter: 0f);
        moves.Move(183.4f, AroundHim);
        Fracture(185.43f);
        moves.Move(191.5f, AroundHim);
    }

    private Vector2? TheEndThatCarriesThem(PartyRole role)
    {
        var own = state.OwnPortals[role];
        var north = own is AssOwnPortal.OuterNorth or AssOwnPortal.InnerNorth;
        var inward = state.FloorPortals.Single(one => one.IsInward && one.Portal.Pivot.Y < 0f == north).Portal;
        return own is AssOwnPortal.OuterNorth or AssOwnPortal.OuterSouth ? inward.Pivot : inward.CarriesTo;
    }

    private const float InsideTheTile = 1.2f;

    private void FourthBrand()
    {
        moves.Move(206.6f, () => AiMove.Light(tank: new(-5.1f, -8.6f), healer: new(-5f, 8f), melee: new(5.3f, -8.1f), ranged: new(5.4f, 8.3f)));
        moves.Move(212.2f, () => Spots(OutsideCornerOfTheirTile));
        Beacons(state.LastStrikes, from: 224.1f, first: 231.15f, second: 233.42f);
        moves.Move(234.9f, HeIsBroughtToTheMiddle);
        moves.Move(243.5f, AroundHim);
    }

    private Vector2? OutsideCornerOfTheirTile(PartyRole role)
    {
        var rows = new[] { -15f, -5f, 5f, 15f }.Where(row => state.FontPortals.Take(2).All(font => MathF.Abs(font.CarriesTo.Y - row) > 1f)).ToList();
        var columns = new[] { -10f, 0f, 10f }.Where(column => MathF.Abs(state.FontPortals[2].CarriesTo.X - column) > 1f).ToList();
        const float corner = 5f - InsideTheTile;
        return new(IsWestern(role) ? columns[0] - corner : columns[1] + corner, IsNorthern(role) ? rows[0] - corner : rows[1] + corner);
    }

    private void FifthBrand()
    {
        if (state.PlaysTheLastWires) LastWires();
        else Corners();
    }

    private void Corners()
    {
        moves.Move(262.0f, () => Spots(role => Quarter(role) * new Vector2(8.6f, 8.8f)));
        moves.Move(292.3f, () => Spots(role => Quarter(role) * new Vector2(13.7f, 14.3f)), jitter: 0.15f);
    }
}
