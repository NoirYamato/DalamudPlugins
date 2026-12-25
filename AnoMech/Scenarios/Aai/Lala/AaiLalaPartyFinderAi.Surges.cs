using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Lala.AaiLalaConstants;

namespace AnoMech.Scenarios.Aai.Lala;

public abstract partial class AaiLalaPartyFinderAi
{
    private readonly record struct Route(Vector2 From, float Heading)
    {
        public Route Mirrored => new(AcrossTheGapsDiagonal(From), Heading == Geometry.East ? Geometry.North : Geometry.East);
    }

    private static readonly Route OverOne = new(new(-13.2f, 5.3f), Geometry.East);
    private static readonly Route OverTwoBesideTheOne = new(new(-13.2f, 2.9f), Geometry.East);
    private static readonly Route OverTwoOnTheirOwn = new(new(-15.7f, -8f), Geometry.East);
    private static readonly Route OverThree = new(new(8f, 13f), Geometry.North);

    private const float HalfwayBetweenTheTwos = -2.5f;
    private const float HasGoneToItsStart = 5f;

    private bool routesAreMirrored;

    private void PlanarTactics()
    {
        moves.Move(88.2f, OntoTheirRoutes, jitter: 0.1f);
        clock.Every(0.5f, 92f, 102.1f, () =>
        {
            FollowAHumansLayout();
            looks.Send(OntoTheirRoutes());
        });
        clock.Every(0.3f, 92.9f, 102.4f, () => Face((_, role) =>
            MathUtil.NormalizeRotation(RouteOf(role).Heading - QuartersFromTheSouthWest * Geometry.Quarter - state.MarchSigns[role].Turn.Way())));
    }

    private static Vector2 AcrossTheGapsDiagonal(Vector2 spot) => new(-spot.Y, -spot.X);

    private int QuartersFromTheSouthWest => ((int)state.MineGap - (int)AaiLalaCorner.SouthWest + 4) % 4;

    private Vector2? HumansSpotWithTheGapSouthWest => HumansSpot is { } at ? TurnedBack(at, QuartersFromTheSouthWest) : null;

    private IAiMove OntoTheirRoutes() => AiMove.BySeat(role => state.Mines.ContainsKey(role) ? Turned(RouteOf(role).From, QuartersFromTheSouthWest) : (Vector2?)null);

    private void FollowAHumansLayout()
    {
        if (world.Party.FirstHuman is not { } human || !state.Mines.TryGetValue(human, out var mines) || HumansSpotWithTheGapSouthWest is not { } at) return;
        if (RoutesOver(mines).Any(route => Vector2.Distance(route.From, at) < HasGoneToItsStart)) routesAreMirrored = false;
        else if (RoutesOver(mines).Any(route => Vector2.Distance(route.Mirrored.From, at) < HasGoneToItsStart)) routesAreMirrored = true;
    }

    private static Route[] RoutesOver(AaiLalaMines mines) => mines switch
    {
        AaiLalaMines.One => [OverOne],
        AaiLalaMines.Three => [OverThree],
        _ => [OverTwoBesideTheOne, OverTwoOnTheirOwn],
    };

    private Route RouteOf(PartyRole role)
    {
        var route = RoutesOver(state.Mines[role]) is [var only] ? only : role == GoesBesideTheOne() ? OverTwoBesideTheOne : OverTwoOnTheirOwn;
        return routesAreMirrored ? route.Mirrored : route;
    }

    private PartyRole GoesBesideTheOne()
    {
        var twos = state.Mines.Where(held => held.Value == AaiLalaMines.Two).Select(held => held.Key).Order().ToList();
        var oneIsMarked = state.MineMarkers.Contains(state.Mines.Single(held => held.Value == AaiLalaMines.One).Key);
        var markedTwos = twos.Where(state.MineMarkers.Contains).ToList();
        if (markedTwos.Count == 1) return oneIsMarked ? twos.Single(two => two != markedTwos[0]) : markedTwos[0];
        if (world.Party.FirstHuman is not { } human || !twos.Contains(human) || HumansSpotWithTheGapSouthWest is not { } at) return twos[0];
        if (routesAreMirrored) at = AcrossTheGapsDiagonal(at);
        var humanGoesBeside = at is { X: < -9f, Y: var south } ? south > HalfwayBetweenTheTwos : human == twos[0];
        return humanGoesBeside ? human : twos.Single(two => two != human);
    }

    private static readonly PartyRole[] FirstPair = [PartyRole.MainTank, PartyRole.MeleeDpsA];

    private readonly record struct Quarter(bool NearTheBrightCorner, bool NearTheGolems)
    {
        public Quarter Besides => this with { NearTheGolems = !NearTheGolems };
    }

    private const float NearColumn = -2.5f, FarColumn = 10.5f;
    private const float North = -1f, South = 1f;
    private const float SpreadsOffTheMiddle = 2.9f, StacksOffTheMiddle = 2.7f;
    private const float StandsToOneSide = 1f;
    private const float RoomToSpare = 0.5f;

    private void SymmetricSurge()
    {
        var quarters = Quarters();
        var firstPairSpreads = FirstPairSpreadsByItsBlueTiles && TheGolemsBurnTheFirstRow ? South : North;
        var lastPairSpreads = South;
        float SpreadsToward(Quarter quarter) => quarter.NearTheBrightCorner ? firstPairSpreads : lastPairSpreads;
        IAiMove Spread() => BySeat(quarters, quarter => SpreadSpot(quarter, SpreadsToward(quarter)));
        IAiMove Stack() => BySeat(quarters, quarter => StackSpot(quarter, SpreadsToward(quarter)));

        moves.Move(210.6f, () => BySeat(quarters, OwnTile), jitter: 0.2f);
        clock.Every(0.4f, 212.8f, 222.4f, () =>
        {
            quarters = Quarters();
            looks.Send(BySeat(quarters, OwnTile));
        });
        moves.Move(222.85f, Spread, CloseTogether);
        clock.Every(0.4f, 225.2f, 230.8f, () =>
        {
            if (SideAHumanSpreadsOn(quarters) is not var (isFirstPair, side)) return;
            if (isFirstPair) firstPairSpreads = side;
            else lastPairSpreads = side;
            looks.Send(Spread());
        });
        List<AoeQuery> areas = [];
        clock.Add(231.7f, () => areas = WhatIsLeftToGoOff());
        moves.Move(231.8f, Stack, CloseTogether);
        clock.Every(0.4f, 232.8f, 235.3f, () => looks.Send(WithAHumanPartner(quarters, areas) ?? Stack()));
    }

    private (bool IsFirstPair, float Side)? SideAHumanSpreadsOn(IReadOnlyDictionary<PartyRole, Quarter> quarters)
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } stands || !quarters.TryGetValue(human, out var quarter)) return null;
        var off = TurnedBack(stands, state.Plot.Quarters).Y - MiddleOfTheRowTheGolemsBurnt(quarter);
        return MathF.Abs(off) is > StandsToOneSide and < Geometry.HalfATile ? (quarter.NearTheBrightCorner, MathF.Sign(off)) : null;
    }

    private bool TheGolemsBurnTheFirstRow => state.GolemRows == AaiLalaGolemRows.FirstAndThird;

    private Vector2 OwnTile(Quarter quarter) => new(quarter.NearTheGolems ? NearColumn : FarColumn, (quarter.NearTheBrightCorner, TheGolemsBurnTheFirstRow) switch
    {
        (true, true) => -2.8f,
        (true, false) => -5.2f,
        (false, true) => 13.2f,
        _ => 10.8f,
    });

    private float MiddleOfTheRowTheGolemsBurnt(Quarter quarter) => (quarter.NearTheBrightCorner, TheGolemsBurnTheFirstRow) switch
    {
        (true, true) => -8f,
        (true, false) => 0f,
        (false, true) => 8f,
        _ => 16f,
    };

    private Vector2 SpreadSpot(Quarter quarter, float side) =>
        new(quarter.NearTheGolems ? -3f : 11f, MiddleOfTheRowTheGolemsBurnt(quarter) + side * SpreadsOffTheMiddle);

    private Vector2 StackSpot(Quarter quarter, float side) =>
        new(quarter.NearTheGolems ? 3.7f : 4.3f, MiddleOfTheRowTheGolemsBurnt(quarter) - side * StacksOffTheMiddle);

    private IAiMove BySeat(IReadOnlyDictionary<PartyRole, Quarter> quarters, Func<Quarter, Vector2> spot) =>
        AiMove.BySeat(role => quarters.TryGetValue(role, out var quarter) ? Turned(spot(quarter), state.Plot.Quarters) : (Vector2?)null);

    private Dictionary<PartyRole, Quarter> Quarters()
    {
        var quarters = world.Party.Seats.Roles.ToDictionary(role => role, role => new Quarter(FirstPair.Contains(role), NearTheGolems.Contains(role)));
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } stands || !quarters.TryGetValue(human, out var own)) return quarters;
        var tile = AaiLalaTile.Under(TurnedBack(stands, state.Plot.Quarters));
        if (quarters.Values.Where(quarter => tile.Holds(OwnTile(quarter))).ToList() is not [var taken] || taken == own) return quarters;
        var partner = PartnerOf(human);
        var others = quarters.Keys.Where(role => role != human && role != partner).ToList();
        if (taken.NearTheBrightCorner != own.NearTheBrightCorner)
            foreach (var role in others) quarters[role] = quarters[role] with { NearTheBrightCorner = own.NearTheBrightCorner };
        quarters[human] = taken;
        quarters[partner] = taken.Besides;
        return quarters;
    }

    private static PartyRole PartnerOf(PartyRole role) => role switch
    {
        PartyRole.MainTank => PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsA => PartyRole.MainTank,
        PartyRole.RegenHealer => PartyRole.PhysRangedDps,
        _ => PartyRole.RegenHealer,
    };

    private List<AoeQuery> WhatIsLeftToGoOff() =>
    [
        .. world.Party.ActiveMembers().Where(member => member.IsAlive()).Select(member => new AoeQuery(ActionId.TelluricTheorem, new Placement(member.Position, 0f))),
        .. state.BlueTiles.Select(blue => new AoeQuery(ActionId.PowerfulLight, blue.Tile.NorthEdge, castTypeOverride: CastType.Rectangle)),
    ];

    private IAiMove? WithAHumanPartner(IReadOnlyDictionary<PartyRole, Quarter> quarters, IReadOnlyList<AoeQuery> areas)
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } at) return null;
        var beside = new ClearFloor(areas, AaiZone.LalasRoom.Arena, around: at, reach: 5f, step: 0.5f, RoomToSpare).Nearest(at);
        return AiMove.Single(PartnerOf(human), beside);
    }
}
