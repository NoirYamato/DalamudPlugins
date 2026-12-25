using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Aai.Ketuduke;

public abstract class AaiKetudukePartyFinderAi : IScenarioAi<AaiKetudukeState>
{
    public string Name => "Party finder";
    public abstract string? Group { get; }

    internal readonly record struct Step(float At, float X, float Z)
    {
        public Vector2 Spot => new(X, Z);
    }

    internal abstract IReadOnlyDictionary<PartyRole, Step[]> AmongTheBubbles(AaiHydro first, AaiBlowers blowers);
    protected abstract IReadOnlyDictionary<PartyRole, AaiCardinal> AtTheSnakes(AaiSnakes snakes, IReadOnlyDictionary<PartyRole, AaiNet> nets);

    private const float OutOfTheCircle = 15.6f, InsideTheDonut = 5.8f, ClearOfTheRows = 2.2f;
    private const float BehindASnake = 12f;
    private const float LooksAgainFrom = 170f, LooksAgainUntil = 175f, LooksAgainEvery = 0.5f, IsOnItsWayOut = 9f;
    private const float BesideTheStrip = 6.3f, SpreadAtTheStrip = 8.5f;

    private static readonly PartyRole[] TheNorthernPair = [PartyRole.MainTank, PartyRole.PhysRangedDps];
    private static readonly PartyRole[] TheEasternPair = TheNorthernPair;

    private AaiKetudukeState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;

    public void Run(AaiKetudukeState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 3f), healer: new(-2f, 12f), melee: new(2.5f, 6f), ranged: new(2.5f, 12f)));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));

        moves.Move(0.3f, () => AiMove.Light(tank: new(0f, 8f), healer: new(-4f, 9f), melee: new(6f, -2f), ranged: new(4.5f, 9f)));
        moves.Move(21.8f, AroundHim);
        FlukeGale(state.FirstGale, later: 0f);
        BlowingBubbles();
        Twintides(state.FirstRows, state.FirstTides, later: 0f);
        Snakes();
        AngrySeas();
        FlukeTyphoon();
        FlukeGale(state.LastGale, later: 220.9f);
        Twintides(state.LastRows, state.LastTides, later: 181.06f);
    }

    private static IAiMove AroundHim() => AiMove.Light(tank: new(0f, -7f), healer: new(-3.5f, 8f), melee: new(2f, 5f), ranged: new(3.5f, 8f));

    private static float TheHalfOf(PartyRole role) => TheNorthernPair.Contains(role) ? -1f : 1f;

    private void FlukeGale(AaiGale gale, float later)
    {
        moves.Move(52.6f + later, () => AiMove.BySeat(role => BeforeTheWinds(gale, role)));
        moves.Move(65.4f + later, AroundHim);
    }

    private static Vector2 BeforeTheWinds(AaiGale gale, PartyRole role)
    {
        var half = TheHalfOf(role);
        return AaiKetudukeState.Of(gale.Bubbled).Contains(role)
            ? TileThatStaysClear(gale, -half, inTheFirstWind: true) + new Vector2(0f, half * AaiKetudukeConstants.Geometry.AWindBlows)
            : TileThatStaysClear(gale, half, inTheFirstWind: gale.Hydro == AaiHydro.Stacks);
    }

    private static Vector2 TileThatStaysClear(AaiGale gale, float half, bool inTheFirstWind) =>
        gale.SafeTiles.Single(tile => tile.Y * half > 0f && gale.IsInTheFirstWind(tile) == inTheFirstWind);

    private void BlowingBubbles()
    {
        foreach (var (role, steps) in AmongTheBubbles(state.BlowingBubblesFirst, state.Blowers))
            foreach (var step in steps) moves.Move(step.At, () => AiMove.Single(role, step.Spot), jitter: 0.15f);
        moves.Move(108.6f, AroundHim);
    }

    private protected static Step[] Turned(Step[] steps, Func<Vector2, Vector2> turn) =>
        steps.Select(step => turn(step.Spot) is var spot ? step with { X = spot.X, Z = spot.Y } : step).ToArray();

    protected static Vector2 AcrossTheMiddle(Vector2 spot) => -spot;

    private void Twintides(AaiStrewnBubbles rows, AaiTides tides, float later)
    {
        var outFirst = tides == AaiTides.OutThenIn;
        moves.Move(121.1f + later, () => OnTheLine(rows.First, InsideTheDonut));
        moves.Move(126.6f + later, () => OnTheLine(rows.First, outFirst ? OutOfTheCircle : InsideTheDonut));
        moves.Move(131.2f + later, () => OnTheLine(rows.Second, outFirst ? InsideTheDonut : OutOfTheCircle), jitter: 0.15f);
        moves.Move(135.2f + later, AroundHim);
    }

    private static IAiMove OnTheLine(IReadOnlyList<Placement> rows, float outBy) => AiMove.BySeat(role =>
    {
        var spot = new Vector2(ClearOfTheRows, TheHalfOf(role) * outBy);
        return rows.Any(row => AaiStrewnBubbles.GoesOffOver(row, spot)) ? spot with { X = -spot.X } : spot;
    });

    private void Snakes()
    {
        var theirs = AtTheSnakes(state.Snakes, state.SnakeNets);
        var clockwise = true;
        IAiMove Spread() => AiMove.BySeat(role => theirs.TryGetValue(role, out var cardinal) ? SpreadBeside(cardinal, clockwise) : (Vector2?)null);
        moves.Move(168.2f, Spread);
        for (var at = LooksAgainFrom; at <= LooksAgainUntil; at += LooksAgainEvery)
            moves.Move(at, () =>
            {
                if (clockwise == !AHumanWentCounterClockwise(theirs)) return AiMove.BySeat(_ => (Vector2?)null);
                clockwise = !clockwise;
                return Spread();
            });
        moves.Move(177.75f, () => AiMove.BySeat(role => theirs.TryGetValue(role, out var cardinal) ? AaiSnakes.Way(cardinal) * BehindASnake : (Vector2?)null), jitter: 0.15f);
        moves.Move(187.3f, AroundHim);
    }

    private bool AHumanWentCounterClockwise(IReadOnlyDictionary<PartyRole, AaiCardinal> theirs) => theirs.Any(seat =>
        world.Party.IsHuman(seat.Key) && world.Party.Living(seat.Key)!.Position.Flat() is var stands && stands.Length() > IsOnItsWayOut
        && SpreadBeside(seat.Value, clockwise: false) is var corner && stands.X * corner.X > 0f && stands.Y * corner.Y > 0f);

    private Vector2 SpreadBeside(AaiCardinal cardinal, bool clockwise)
    {
        var (x, z) = state.Snakes.Crystals switch
        {
            AaiSnakeCrystals.LeaveEastAndWest => (11.4f, 8.6f),
            AaiSnakeCrystals.LeaveTheCorners => (11.7f, 11.7f),
            _ => (8.6f, 11.6f),
        };
        var way = AaiSnakes.Way(cardinal);
        var beside = clockwise ? new Vector2(-way.Y, way.X) : new Vector2(way.Y, -way.X);
        return (way + beside) * new Vector2(x, z);
    }

    protected static Dictionary<PartyRole, AaiCardinal> TakeTurns(AaiSnakes snakes, IReadOnlyDictionary<PartyRole, AaiNet> nets,
        IEnumerable<(PartyRole Role, IEnumerable<AaiCardinal> From)> inOrder)
    {
        var taken = new Dictionary<PartyRole, AaiCardinal>();
        foreach (var (role, from) in inOrder)
            taken[role] = from.First(cardinal => !taken.ContainsValue(cardinal) && snakes.Bubbled.Contains(cardinal) == (nets[role] == AaiNet.Bind));
        return taken;
    }

    private static float TheSideOf(PartyRole role) => TheEasternPair.Contains(role) ? 1f : -1f;

    private static float SupportsNorth(PartyRole role) => AaiKetudukeState.Supports.Contains(role) ? -1f : 1f;

    private void AngrySeas()
    {
        var spreadsFirst = state.AngrySeasFirst == AaiHydro.Spreads;
        moves.Move(207.2f, () => AiMove.BySeat(role => new Vector2(TheSideOf(role) * BesideTheStrip, spreadsFirst ? SupportsNorth(role) * SpreadAtTheStrip : 0f)));
        if (spreadsFirst)
        {
            moves.Before(211.1f, () => AiMove.BySeat(role => new Vector2(TheSideOf(role) * 18.3f, SupportsNorth(role) * SpreadAtTheStrip)));
            moves.Move(212.9f, () => AiMove.BySeat(role => new Vector2(TheSideOf(role) * 12f, SupportsNorth(role) * 0.4f)));
            return;
        }
        moves.Kbi(208.6f, world.Party.Seats.Roles);
        moves.Move(212.9f, () => AiMove.BySeat(role => new Vector2(TheSideOf(role) * 14f, SupportsNorth(role) * 14f)));
    }

    private void FlukeTyphoon()
    {
        var orbs = state.Orbs;
        var (rider, corner) = orbs.Side == AaiSide.East
            ? (PartyRole.PhysRangedDps, PartyRole.RegenHealer)
            : (PartyRole.RegenHealer, PartyRole.PhysRangedDps);
        var (beside, across) = orbs.Side == AaiSide.East
            ? (PartyRole.MainTank, PartyRole.MeleeDpsA)
            : (PartyRole.MeleeDpsA, PartyRole.MainTank);
        IAiMove Each(Vector2? besides, Vector2? acrosses, Vector2? corners, Vector2? riders) => AiMove.BySeat(role =>
            role == beside ? besides : role == across ? acrosses : role == corner ? corners : role == rider ? riders : null);

        moves.Move(218.6f, () => Each(orbs.Turned(new(6.5f, -4.5f)), orbs.Turned(new(-9f, -4f)), orbs.Turned(new(-9f, 5f)), orbs.Turned(new(5f, -8.5f))));
        moves.Move(224.6f, () => Each(orbs.Turned(new(6.5f, -4.5f)), orbs.Turned(new(-18.5f, -6f)), orbs.Turned(new(-18.5f, 7.5f)), orbs.FreeBubble));
        moves.Move(237.4f, () => Each(orbs.Towers[0], orbs.Towers[1], orbs.Towers[2], orbs.Towers[3]), jitter: 0.15f);
        moves.Move(240.7f, AroundHim);
    }
}
