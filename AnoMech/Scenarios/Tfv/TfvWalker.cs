using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Walks a strat's bots: each to where its last beat sends it, by way of the errands that renew its Vengeance, round the pools of
// the colour it is not to take and the walls of Bounds of Sin, and not at all while it is bound or condemned.
internal sealed class TfvWalker(TfvFight fight)
{
    private const float LooksEvery = 0.1f;
    private const float AMoveWorthMaking = 0.15f;
    // How wide of a pool's rim a way round it keeps, and how far out it turns.
    private const float ClearOfAPool = 0.35f, TurnsAt = 0.75f;
    private const int TurnsRoundAPool = 10;
    private const float ClearOfARing = 1f, TurnsRoundARingAt = 1.4f;
    // The walls of Bounds of Sin, all of them as one, for whoever is out of them already.
    private const float ClearOfTheWalls = TfvBoundsRoll.Ring + TfvBounds.WallHolds + 0.2f, TurnsRoundTheWallsAt = ClearOfTheWalls + 0.6f;

    // What it walks round: what it may not come nearer than, and how far out it turns.
    private readonly record struct Round(Vector2 At, float Within, float Turns);

    private readonly record struct Beat(float At, Func<PartyRole, Vector2?> SpotOf, bool Sprints);

    private sealed record Errand(PartyRole Role, Func<TfvPuddle?> Puddle, float From, float Until);

    private readonly List<Beat> beats = [];
    private readonly List<Errand> errands = [];
    private readonly List<(PartyRole Role, float From, Func<TfvColour> Colour)> colours = [];
    private float looksAt = float.NegativeInfinity;

    // From `at` each seat stands where `spotOf` says, looked at again as long as no later beat names one for it.
    public void Go(float at, Func<PartyRole, Vector2?> spotOf, bool sprints = false) => beats.Add(new(at, spotOf, sprints));

    // The colour a seat keeps from `from` on: it walks round the other's pools.
    public void Keeps(PartyRole role, float from, Func<TfvColour> colour) => colours.Add((role, from, colour));

    // Steps into a pool between the two times, once it is newly out of it, and goes on with its beats.
    public void Takes(PartyRole role, Func<TfvPuddle?> puddle, float from, float until) => errands.Add(new(role, puddle, from, until));

    public TfvColour? ColourOf(PartyRole role) =>
        colours.Where(keeps => keeps.Role == role && keeps.From <= fight.Now).OrderBy(keeps => keeps.From).Select(keeps => (TfvColour?)keeps.Colour()).LastOrDefault();

    public Vector2? SpotOf(PartyRole role)
    {
        for (var i = beats.Count - 1; i >= 0; i--)
            if (beats[i].At <= fight.Now && beats[i].SpotOf(role) is { } spot) return spot;
        return null;
    }

    // The rings that touch whoever walks through them.
    public Func<IEnumerable<(Vector2 At, float Radius)>> Rings { get; set; } = () => [];

    // Beats may be written in any order.
    public void Begin()
    {
        var inOrder = beats.OrderBy(beat => beat.At).ToList();
        beats.Clear();
        beats.AddRange(inOrder);
    }

    public void PutEveryoneOnTheirSpots()
    {
        LastSpots.Put(fight.World, role => fight.World.Party.Seats.Contains(role) ? SpotOf(role) : null);
        looksAt = float.NegativeInfinity;
    }

    public void Tick()
    {
        if (fight.Now < looksAt) return;
        looksAt = fight.Now + LooksEvery;
        foreach (var (role, member) in fight.Living.ToList())
            if (fight.World.Party.IsBotDriven(member)) Walk(role, member);
    }

    private void Walk(PartyRole role, SimCharacter bot)
    {
        if (fight.Holds(bot))
        {
            if (bot.MoveDestination is not null) bot.StopMoving();
            return;
        }
        if (bot.ConfusedChaseHeld) return;
        var at = bot.Position.Flat();
        if ((ErrandOf(role, bot, at) ?? SpotOf(role)) is not { } goal) return;
        goal = InTheRoom(goal);
        if (Vector2.Distance(at, goal) < AMoveWorthMaking && bot.MoveDestination is null) return;
        var next = NextTurn(at, goal, ColourOf(role));
        if (bot.MoveDestination is { } going && Vector2.Distance(going.Flat(), next) < 0.05f) return;
        bot.MoveTo(next.OnTheFloor(), Sprints(role) ? AiManager.SprintSpeed : AiManager.RunSpeed);
    }

    private bool Sprints(PartyRole role) => beats.LastOrDefault(beat => beat.At <= fight.Now && beat.SpotOf(role) is not null).Sprints;

    private static Vector2 InTheRoom(Vector2 spot) =>
        new(Math.Clamp(spot.X, -Geometry.EastWall + 0.5f, Geometry.EastWall - 0.5f), Math.Clamp(spot.Y, -Geometry.SouthWall + 0.5f, Geometry.SouthWall - 0.5f));

    private Vector2? ErrandOf(PartyRole role, SimCharacter bot, Vector2 at)
    {
        foreach (var errand in errands)
        {
            if (errand.Role != role || fight.Now < errand.From || fight.Now >= errand.Until || errand.Puddle() is not { } puddle) continue;
            var given = TfvVengeance.ColourOf(bot) == puddle.Colour && TfvVengeance.Left(bot) > TfvVengeance.Lasts - (fight.Now - errand.From) - LooksEvery;
            if (given) continue;
            if (!puddle.Holds(at)) return puddle.At;
            var out_ = at == puddle.At ? Vector2.UnitY : Vector2.Normalize(at - puddle.At);
            return puddle.At + out_ * (puddle.Radius + TurnsAt);
        }
        return null;
    }

    private static bool Crosses(Vector2 from, Vector2 to, Round round)
    {
        var way = to - from;
        var along = way.LengthSquared() < 1e-4f ? 0f : Math.Clamp(Vector2.Dot(round.At - from, way) / way.LengthSquared(), 0f, 1f);
        return Vector2.Distance(from + way * along, round.At) < round.Within;
    }

    // The next turn of the shortest way round the rings, the walls and the pools of the other colour.
    private Vector2 NextTurn(Vector2 from, Vector2 to, TfvColour? keeps)
    {
        // Nearer than it would like to a pool or a ring it still goes no nearer.
        float Within(Vector2 at, float likes) => MathF.Min(likes, MathF.Min(Vector2.Distance(at, from), Vector2.Distance(at, to)) - 0.05f);
        // A pool one stands in or goes to can't be walked round.
        var rounds = TfvPuddle.All.Where(puddle => keeps is { } colour && puddle.Colour != colour && !puddle.Holds(to) && !puddle.Holds(from))
            .Select(puddle => new Round(puddle.At, Within(puddle.At, puddle.Radius + ClearOfAPool), puddle.Radius + TurnsAt))
            .Concat(Rings().Select(ring => new Round(ring.At, Within(ring.At, ring.Radius + ClearOfARing), ring.Radius + TurnsRoundARingAt)))
            .Concat(fight.Bounds.AnyStands && from.Length() > TfvBoundsRoll.Ring ? [new Round(Vector2.Zero, Within(Vector2.Zero, ClearOfTheWalls), TurnsRoundTheWallsAt)] : (Round[])[])
            .ToList();
        bool Free(Vector2 one, Vector2 other) => !rounds.Any(round => Crosses(one, other, round));
        if (Free(from, to)) return to;

        var turns = new List<Vector2> { from, to };
        foreach (var round in rounds)
            for (var i = 0; i < TurnsRoundAPool; i++)
            {
                var angle = i * MathF.Tau / TurnsRoundAPool;
                var turn = round.At + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * round.Turns;
                if (InTheRoom(turn) == turn && Vector2.Distance(turn, from) > AMoveWorthMaking && Free(turn, turn)) turns.Add(turn);
            }
        var far = Enumerable.Repeat(float.PositiveInfinity, turns.Count).ToArray();
        var next = new int[turns.Count];
        var done = new bool[turns.Count];
        far[1] = 0f;
        for (var round = 0; round < turns.Count; round++)
        {
            var nearest = -1;
            for (var i = 0; i < turns.Count; i++)
                if (!done[i] && far[i] < float.PositiveInfinity && (nearest < 0 || far[i] < far[nearest])) nearest = i;
            if (nearest is < 0 or 0) break;
            done[nearest] = true;
            for (var i = 0; i < turns.Count; i++)
            {
                var through = far[nearest] + Vector2.Distance(turns[i], turns[nearest]);
                if (done[i] || through >= far[i] || !Free(turns[i], turns[nearest])) continue;
                far[i] = through;
                next[i] = nearest;
            }
        }
        return far[0] < float.PositiveInfinity ? turns[next[0]] : to;
    }
}
