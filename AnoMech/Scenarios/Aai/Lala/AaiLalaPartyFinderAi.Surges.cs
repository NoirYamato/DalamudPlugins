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
    private readonly record struct Route(Vector2 From, float Heading);

    private static readonly Route OverOne = new(new(-13.2f, 5.3f), Geometry.East);
    private static readonly Route OverTwoBesideTheOne = new(new(-13.2f, 2.9f), Geometry.East);
    private static readonly Route OverTwoOnTheirOwn = new(new(-15.7f, -8f), Geometry.East);
    private static readonly Route OverThree = new(new(8f, 13f), Geometry.North);

    private const float HalfwayBetweenTheTwos = -2.5f;

    private void PlanarTactics()
    {
        moves.Move(88.2f, OntoTheirRoutes, jitter: 0.1f);
        clock.Every(0.5f, 92f, 102.1f, () => looks.Send(OntoTheirRoutes()));
        clock.Every(0.3f, 92.2f, 102.4f, () => Face((_, role) =>
            MathUtil.NormalizeRotation(RouteOf(role).Heading - QuartersFromTheSouthWest * Geometry.Quarter - state.MarchSigns[role].Turn.Way())));
    }

    private int QuartersFromTheSouthWest => ((int)state.MineGap - (int)AaiLalaCorner.SouthWest + 4) % 4;

    private IAiMove OntoTheirRoutes() => AiMove.BySeat(role => state.Mines.ContainsKey(role) ? Turned(RouteOf(role).From, QuartersFromTheSouthWest) : (Vector2?)null);

    private Route RouteOf(PartyRole role) => state.Mines[role] switch
    {
        AaiLalaMines.One => OverOne,
        AaiLalaMines.Three => OverThree,
        _ => role == GoesBesideTheOne() ? OverTwoBesideTheOne : OverTwoOnTheirOwn,
    };

    private PartyRole GoesBesideTheOne()
    {
        var twos = state.Mines.Where(held => held.Value == AaiLalaMines.Two).Select(held => held.Key).Order().ToList();
        var oneIsMarked = state.MineMarkers.Contains(state.Mines.Single(held => held.Value == AaiLalaMines.One).Key);
        var markedTwos = twos.Where(state.MineMarkers.Contains).ToList();
        if (markedTwos.Count == 1) return oneIsMarked ? twos.Single(two => two != markedTwos[0]) : markedTwos[0];
        if (world.Party.FirstHuman is not { } human || !twos.Contains(human) || HumansSpot is not { } at) return twos[0];
        var humanGoesBeside = TurnedBack(at, QuartersFromTheSouthWest) is { X: < -9f, Y: var south } ? south > HalfwayBetweenTheTwos : human == twos[0];
        return humanGoesBeside ? human : twos.Single(two => two != human);
    }

    private static readonly PartyRole[] FirstPair = [PartyRole.MainTank, PartyRole.MeleeDpsA];

    private readonly record struct Quarter(bool NearTheBrightCorner, bool NearTheGolems)
    {
        public Quarter Besides => this with { NearTheGolems = !NearTheGolems };
    }

    private const float NearColumn = -2.5f, FarColumn = 10.5f;
    private const float GoesSomewhereElse = 3f;
    private const float RoomToSpare = 0.5f;

    private void SymmetricSurge()
    {
        var quarters = Quarters();
        moves.Move(210.6f, () => BySeat(quarters, OwnTile), jitter: 0.2f);
        clock.Every(0.4f, 212.8f, 222.4f, () =>
        {
            quarters = Quarters();
            looks.Send(BySeat(quarters, OwnTile));
        });
        moves.Move(222.85f, () => BySeat(quarters, OuterCorner), CloseTogether);
        List<AoeQuery> areas = [];
        clock.Add(231.7f, () => areas = WhatIsLeftToGoOff());
        moves.Move(231.8f, () => BySeat(quarters, BetweenThePair), CloseTogether);
        clock.Every(0.4f, 232.8f, 235.3f, () => looks.Send(WithAHumanPartner(quarters, areas)));
    }

    private bool TheGolemsBurnTheFirstRow => state.GolemRows == AaiLalaGolemRows.FirstAndThird;

    private Vector2 OwnTile(Quarter quarter) => new(quarter.NearTheGolems ? NearColumn : FarColumn, (quarter.NearTheBrightCorner, TheGolemsBurnTheFirstRow) switch
    {
        (true, true) => -2.8f,
        (true, false) => -5.2f,
        (false, true) => 13.2f,
        _ => 10.8f,
    });

    private Vector2 OuterCorner(Quarter quarter) => new(quarter.NearTheGolems ? -3f : 11f, (quarter.NearTheBrightCorner, TheGolemsBurnTheFirstRow) switch
    {
        (true, true) => -10.9f,
        (true, false) => -2.9f,
        (false, true) => 10.9f,
        _ => 18.8f,
    });

    private Vector2 BetweenThePair(Quarter quarter) => new(quarter.NearTheGolems ? 3.7f : 4.3f, (quarter.NearTheBrightCorner, TheGolemsBurnTheFirstRow) switch
    {
        (true, true) => -5.2f,
        (true, false) => 2.6f,
        (false, true) => 5.2f,
        _ => 13.3f,
    });

    private IAiMove BySeat(IReadOnlyDictionary<PartyRole, Quarter> quarters, Func<Quarter, Vector2> spot) =>
        AiMove.BySeat(role => quarters.TryGetValue(role, out var quarter) ? Turned(spot(quarter), state.Plot.Quarters) : (Vector2?)null);

    private Dictionary<PartyRole, Quarter> Quarters()
    {
        var quarters = world.Party.Seats.Roles.ToDictionary(role => role, role => new Quarter(FirstPair.Contains(role), NearTheGolems.Contains(role)));
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } stands || !quarters.TryGetValue(human, out var own)) return quarters;
        var at = TurnedBack(stands, state.Plot.Quarters);
        var nearest = quarters.Values.MinBy(quarter => Vector2.Distance(OwnTile(quarter), at));
        if (nearest == own || Vector2.Distance(OwnTile(nearest), at) > GoesSomewhereElse) return quarters;
        var partner = PartnerOf(human);
        var others = quarters.Keys.Where(role => role != human && role != partner).ToList();
        if (nearest.NearTheBrightCorner != own.NearTheBrightCorner)
            foreach (var role in others) quarters[role] = quarters[role] with { NearTheBrightCorner = own.NearTheBrightCorner };
        quarters[human] = nearest;
        quarters[partner] = nearest.Besides;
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

    private IAiMove WithAHumanPartner(IReadOnlyDictionary<PartyRole, Quarter> quarters, IReadOnlyList<AoeQuery> areas)
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } at) return BySeat(quarters, BetweenThePair);
        var beside = new ClearFloor(areas, AaiZone.LalasRoom.Arena, around: at, reach: 5f, step: 0.5f, RoomToSpare).Nearest(at);
        return AiMove.Single(PartnerOf(human), beside);
    }
}
