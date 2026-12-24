using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amr.Shishio.AmrShishioConstants;

namespace AnoMech.Scenarios.Amr.Shishio;

public abstract partial class AmrShishioPartyFinderAi : IScenarioAi<AmrShishioState>
{
    public string Name => "Party finder";
    public abstract string? Group { get; }

    protected abstract (float Turned, float Out) WailSpread(PartyRole role);
    protected abstract float WailStack(PartyRole role);
    protected abstract float FixedSpread(PartyRole role);
    protected abstract float FixedStack(PartyRole role);

    private const float LooksEvery = 0.1f;
    private const float TakesNoticeAfter = 0.4f;
    private const float WaitsForLines = 10f, NearTheWall = 12f;
    private const float StacksOut = 10.7f;
    private const float In = 6.3f, Out = 17.5f;
    private const float CloseTogether = 0.5f;

    protected AmrShishioState State { get; private set; } = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;
    private AiLooks looks = null!;

    public void Run(AmrShishioState state, SimWorld w)
    {
        State = state;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);
        looks = new AiLooks(world);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 4f), healer: new(-1.5f, 11f), melee: new(2f, 8f), ranged: new(1.5f, 12f)));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));

        moves.Move(0.3f, () => AiMove.Light(tank: new(0f, 3f), healer: new(-4f, 8f), melee: new(3.5f, 4f), ranged: new(4f, 8f)));
        moves.Move(13.7f, RoundTheMiddle);
        moves.Move(15.0f, RoundTheMiddle);
        Clouds(26.2f, 43.0f, state.FirstClouds);
        SplittingCryAndSlither(43.2f, 55.9f);
        moves.Move(56.4f, InTheMiddle);
        moves.Move(64.1f, BesideNoblePursuit);
        moves.Move(77.4f, BackToHim);
        moves.Move(83.6f, RoundTheMiddle);

        moves.Move(97.2f, () => Wailing(State.Thralls[0], spread: State.FirstWail.Order == AmrWail.SpreadFirst));
        moves.Move(107.6f, () => Wailing(State.Thralls[1], spread: State.FirstWail.Order == AmrWail.StackFirst));
        moves.Move(114.7f, RoundTheMiddle);
        Lines(135.4f, 154.6f);
        moves.Move(154.8f, RoundTheMiddle);

        Vortex(164.0f, () => State.SecondWail, () => State.SecondVortex);
        moves.Move(173.6f, RoundTheMiddle);

        GhostsAndSouls();
        moves.Move(212.6f, RoundTheMiddle);
        SplittingCryAndSlither(219.7f, 230.8f);
        moves.Move(231.3f, RoundTheMiddle);
        Clouds(247.8f, 264.6f, state.LastClouds);
        moves.Move(264.8f, RoundTheMiddle);
        Lines(286.0f, 309.4f);
        moves.Move(309.6f, RoundTheMiddle);

        Vortex(315.6f, () => State.LastWail, () => State.LastVortex);
        moves.Move(325.0f, RoundTheMiddle);
    }

    protected static Vector2 Bearing(float degrees) => AmrRevel.Bearing(degrees);

    private Vector2 Him => State.Shishio?.Position.Flat() ?? Vector2.Zero;

    private float WayHeFaces => 180f - (State.Shishio?.Rotation ?? MathF.PI) * 180f / MathF.PI;

    private IAiMove Spots(Func<PartyRole, Vector2?> spot) => AiMove.BySeat(role => world.Party.Seats.Contains(role) ? spot(role) : null);

    private static IAiMove RoundTheMiddle() => AiMove.Light(tank: new(0f, -6f), healer: new(-3.5f, 5.5f), melee: new(2.5f, 3.5f), ranged: new(3.5f, 5.5f));

    private static IAiMove InTheMiddle() => AiMove.Light(tank: new(-1f, -2f), healer: new(-1f, 1.5f), melee: new(1f, -1.5f), ranged: new(1f, 2f));

    private static Vector2 AStepApart(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(-CloseTogether, -CloseTogether),
        PartyRole.MeleeDpsA => new(CloseTogether, -CloseTogether),
        PartyRole.RegenHealer => new(-CloseTogether, CloseTogether),
        _ => new(CloseTogether, CloseTogether),
    };

    private void EveryBotRuns(WalkPlan plan)
    {
        foreach (var role in world.Party.Seats.Roles)
        {
            if (!world.Party.IsBotDriven(role) || world.Party.Living(role) is not { } bot) continue;
            var to = plan.Toward(bot.Position.Flat(), clock.Now);
            if (Vector2.Distance(to, bot.Position.Flat()) > 0.3f) bot.MoveTo(to.OnTheFloor(), AiManager.RunSpeed);
        }
    }

    private const float LineBarLasts = 7.7f;

    private void Clouds(float from, float until, AmrRevel revel)
    {
        WalkPlan? plan = null;
        var linesSeen = 0;
        clock.Every(LooksEvery, from, until, () =>
        {
            var seen = revel.Lines.Where((_, line) => clock.Now >= revel.FirstLineAt + line * AmrRevel.LinesApart - LineBarLasts + TakesNoticeAfter).ToList();
            if (seen.Count == 0) return;
            if (seen.Count > linesSeen)
            {
                linesSeen = seen.Count;
                plan = new WalkPlan(GoOff(revel, seen), new CircleArena(Geometry.Wall), Geometry.Wall, clock.Now, spot => Vector2.Distance(spot, new(0f, 1f)));
            }
            EveryBotRuns(plan!);
        });
    }

    private static List<Danger> GoOff(AmrRevel revel, List<float> lines) =>
    [
        .. lines.Select((bearing, line) => Danger.Lane(revel.FirstLineAt + line * AmrRevel.LinesApart,
            new Placement(Vector3.Zero, MathF.PI - bearing * MathF.PI / 180f), Geometry.RevelIsWide)),
        .. revel.Blasts.Select(blast => Danger.Circle(revel.FirstLineAt + blast.At, blast.Stands, Geometry.LevinReaches[revel.Breaths])),
    ];

    private void Lines(float from, float until)
    {
        WalkPlan? plan = null;
        var aimsSeen = 0;
        var known = new List<Danger>();
        clock.Every(LooksEvery, from, until, () =>
        {
            if (plan is null || aimsSeen < State.Aims.Count)
            {
                for (; aimsSeen < State.Aims.Count; aimsSeen++)
                    known.Add(Danger.Lane(State.Aims[aimsSeen].At, State.Aims[aimsSeen].From, State.Aims[aimsSeen].Wide));
                known.RemoveAll(danger => danger.At < clock.Now);
                plan = new WalkPlan(known, new CircleArena(Geometry.Wall), Geometry.Wall, clock.Now,
                    wish: spot => MathF.Abs(spot.Length() - WaitsForLines) * 0.3f, rather: spot => MathF.Max(0f, spot.Length() - NearTheWall));
            }
            EveryBotRuns(plan);
        });
    }

    private void SplittingCryAndSlither(float from, float until) => clock.Every(0.5f, from, until, () => looks.Send(Spots(role => role switch
    {
        PartyRole.MainTank => Him + new Vector2(0f, -8.4f),
        PartyRole.MeleeDpsA => Him + Bearing(WayHeFaces + 95f) * 8.8f,
        PartyRole.RegenHealer => Him + Bearing(WayHeFaces - 102f) * 9.3f,
        _ => Him + Bearing(WayHeFaces + 107f) * 9.6f,
    })));

    private IAiMove BesideNoblePursuit()
    {
        var turns = State.NoblePursuit[2];
        var side = MathF.Sign(turns.From.X);
        var goesUp = turns.To.X == turns.From.X;
        return Spots(role => new Vector2(-9f * side, goesUp ? -5f : 5f) + AStepApart(role));
    }

    private IAiMove BackToHim()
    {
        var there = State.NoblePursuit[^1].To;
        return AiMove.Light(tank: there * 0.65f, healer: new(-3.5f, 5.5f), melee: there * 0.7f + new Vector2(MathF.Sign(there.X) * -3f, 1f), ranged: new(3.5f, 5.5f));
    }

    private IAiMove Wailing(AmrThrallSet set, bool spread) => Spots(role =>
    {
        if (!spread) return Bearing(set.Safe + WailStack(role)) * StacksOut + AStepApart(role) * 0.7f;
        var (turned, far) = WailSpread(role);
        return Bearing(set.Safe + turned) * far;
    });

    private void Vortex(float at, Func<AmrWailing> wail, Func<AmrVortex> vortex)
    {
        moves.Move(at, () => InOrOut(spread: wail().Order == AmrWail.SpreadFirst, far: vortex() == AmrVortex.OutThenIn));
        moves.Move(at + 5.5f, () => InOrOut(spread: wail().Order == AmrWail.StackFirst, far: vortex() == AmrVortex.InThenOut));
    }

    private IAiMove InOrOut(bool spread, bool far) => Spots(role =>
        Bearing(spread ? FixedSpread(role) : FixedStack(role)) * (far ? Out : In) + (spread ? Vector2.Zero : AStepApart(role) * 0.7f));
}
