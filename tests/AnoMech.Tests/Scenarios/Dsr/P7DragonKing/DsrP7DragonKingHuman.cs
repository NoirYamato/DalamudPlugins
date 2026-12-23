using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P7DragonKing;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// How a scripted human plays its seat in P7: how late it reacts to what it sees, how far off its spots it stands, a yalm
// toward `AsideBearing` when `Aside` is one, whether it sprints the long runs, and which side of him it waits on for an
// Exaflare. As a tank: whether it turns him the other way about than the strat does, on which flank it stands as his
// second, whether it takes him over at all, whether it does so before the next bar has locked his facing, and where it
// holds him for the two Trinities after an Exaflare, in degrees round from the way he faced for it.
internal sealed record DsrP7HumanPlay(PartyRole Seat, float Late, float Aside = 0f, float AsideBearing = 0f, bool Sprints = true, bool WaitsWest = false,
    bool HoldsHimTheOtherWay = false, bool SecondOnHisLeft = false, bool Provokes = true, bool ProvokesEarly = false, (float First, float Second) AfterAnExaflare = default);

// The scripted human the suite seats for the whole phase. It plays LPDU's steps from what a player sees, on spots of its
// own: his bars, his sword's colour, the blasts' places and their order, and which way he faces as a bar starts.
internal sealed class DsrP7DragonKingHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsRunsOf = 10f;
    private const float SeesTheGlowAfter = 1f, TakesHimOverAfter = 0.7f, TooEarly = -0.8f;
    private const uint Provoke = 7533;

    // Exaflare's, Akh Morn's and Gigaflare's Edges as its bars start, and the hits of the two Trinities after each.
    private static readonly (char Edge, float At, float FirstHits, float SecondHits, int Towers)[] Edges =
    [
        ('E', 4.01f, 19.22f, 23.26f, 0), ('A', 25.23f, 43.70f, 47.74f, 5), ('G', 49.70f, 76.94f, 80.98f, 0),
        ('E', 82.94f, 98.16f, 102.19f, 0), ('A', 104.16f, 123.69f, 127.74f, 6), ('G', 129.70f, 156.91f, 160.95f, 0),
        ('E', 162.92f, 178.14f, 182.18f, 0), ('A', 184.14f, 204.76f, 208.79f, 7),
    ];

    private static readonly PartyRole[] Baits = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer];

    private readonly DsrP7HumanPlay play;
    private readonly HashSet<string> problems = [];
    private readonly Dictionary<int, float> facings = [];
    private readonly HashSet<int> takenOver = [];
    private DsrP7DragonKingState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;

    private DsrP7DragonKingHuman(DsrP7HumanPlay play) => this.play = play;

    public IReadOnlyCollection<string> Problems => problems;

    public static (ScenarioRun Run, DsrP7DragonKingHuman Human) Play(DsrP7HumanPlay play, int seed, Action<DsrP7DragonKingStateOverrides>? pin = null)
    {
        var human = new DsrP7DragonKingHuman(play);
        var run = ScenarioRun.Execute(typeof(DsrP7DragonKingScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = true,
            Overrides = o => pin?.Invoke((DsrP7DragonKingStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            Probe = human.Tick,
        });
        return (run, human);
    }

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((DsrP7DragonKingScenario)p.Game.ActiveScenario!).State!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        for (var i = 0; i < Edges.Length; i++)
            if (clock.Now >= Edges[i].At + 0.05f && clock.Now < Edges[i].At + 1f && state.Thordan is { } thordan) facings.TryAdd(i, thordan.Rotation);
        TakeHimOver(me);
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(p, me), delta);
    }

    // As the next Edge's bar starts, if its turn: the tanks take an Edge each.
    private void TakeHimOver(SimCharacter me)
    {
        if (!play.Provokes || !play.Seat.IsTank() || state.Thordan is not { } thordan) return;
        for (var i = 1; i < Edges.Length; i++)
        {
            if (clock.Now < Edges[i].At + (play.ProvokesEarly ? TooEarly : TakesHimOverAfter + play.Late) || clock.Now > Edges[i].At + 5f || HoldsHimAfter(i) != play.Seat || !takenOver.Add(i)) continue;
            JobActions.ApplyEffects(me, Provoke, (ulong)thordan.GameObjectId, new Random(1));
            if (thordan.Target != me) problems.Add($"its Provoke on Edge {i + 1} did not take him");
        }
    }

    private static PartyRole HoldsHimAfter(int edge) => edge % 2 == 1 ? OffTank : MainTank;

    private Vector2 Goal(ScenarioProbe p, SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        if (seen < -8.6f) return Flat(me.Position);
        var nth = Array.FindLastIndex(Edges, edge => seen >= edge.At + 0.2f);
        if (nth < 0) return Aside(BetweenEdges(0, seen, me));
        var (edge, facing) = (Edges[nth], facings.GetValueOrDefault(nth, MathF.PI));
        var after = seen - edge.At;
        var red = state.Flames[nth];
        return edge.Edge switch
        {
            'E' when after < 12.7f => Aside(Turned(Exaflare(after, red), facing), after < 6.9f ? 0.5f : after < 8.85f ? 0.3f : 1f),
            'A' when after < 8.9f + (edge.Towers - 2) * 1.07f + 0.1f => Aside(Turned(Tower(after, red), facing)),
            'G' when after < 17.05f => Aside(RoundHim(me, after, red, facing), 0.8f),
            _ => Aside(BetweenEdges(nth + 1, seen, me)),
        };
    }

    // Out or in beside the rear one, onto its start as it goes off, and straight back once the first wave has gone.
    private Vector2 Exaflare(float after, bool red)
    {
        var side = play.WaitsWest ? -1f : 1f;
        if (after < SeesTheGlowAfter) return new(6.8f * side, 5.4f);
        if (after < 6.9f) return red ? new(7.3f * side, 6.9f) : new(5.9f * side, 3.5f);
        return after < 8.85f ? new(0f, 8f) : new(0f, 13.6f);
    }

    // The left tower for group 1, the right for group 2, the rear for the tanks: its outer half for a red sword.
    private Vector2 Tower(float after, bool red)
    {
        var at = play.Seat switch
        {
            MainTank or OffTank => new Vector2(0f, 1f),
            RegenHealer or MeleeDpsA or PhysRangedDps => new(-0.866f, -0.5f),
            _ => new(0.866f, -0.5f),
        };
        return at * (after < SeesTheGlowAfter ? 8f : red ? 9.1f : 6.8f);
    }

    // Across him from each blast, on round him the way they go.
    private Vector2 RoundHim(SimCharacter me, float after, bool red, float facing)
    {
        var gigaflare = state.Gigaflares[Edges.Take(6).Count(edge => edge.Edge == 'G' && clock.Now - play.Late > edge.At) - 1];
        var way = gigaflare.Clockwise ? 1f : -1f;
        var (blast, r) = after < 9.4f ? (0, after < SeesTheGlowAfter ? 8.5f : red ? 10.4f : 7f) : after < 13.1f ? (1, 10.8f) : (2, 11f);
        var to = MathF.PI - facing + gigaflare.Bearing(blast) + MathF.PI;
        var at = Flat(me.Position);
        if (blast == 0) return Bearing(to) * r;
        var left = Positive((to - MathF.Atan2(at.X, -at.Y)) * way);
        return Bearing(left > 6f ? to : to - way * MathF.Max(0f, left - 0.4f)) * r;
    }

    // Round him as the next Edge will find him: his first in front, his second on a flank, whoever's turn it is under him.
    // An Exaflare leaves everyone behind him, so he keeps his facing and the tanks go round him, by a flank each.
    private Vector2 BetweenEdges(int next, float seen, SimCharacter me)
    {
        var after = next - 1;
        var afterAnExaflare = after >= 0 && Edges[after].Edge == 'E';
        var runsRound = afterAnExaflare && seen < Edges[after].FirstHits + 0.1f;
        var facing = afterAnExaflare ? facings.GetValueOrDefault(after, state.FacingAt(next)) : state.FacingAt(next);
        if (play.Seat.IsTank())
        {
            var side = play.Seat == MainTank ? -1f : 1f;
            if (state.Enmity?.First != me) return Turned(runsRound ? new(8f * side, 0.8f) : new(play.SecondOnHisLeft ? -7.6f : 7.6f, -5.8f), facing);
            var round = seen < Edges[Math.Max(after, 0)].FirstHits + 0.1f ? play.AfterAnExaflare.First : play.AfterAnExaflare.Second;
            if (afterAnExaflare && round != 0f) return Turned(Bearing(round * MathF.PI / 180f) * 9.2f, facing);
            var turnsHim = play.HoldsHimTheOtherWay && after >= 0 && !afterAnExaflare;
            return Turned(runsRound ? new(7.8f * side, -4.8f) : new(0f, -9.2f), turnsHim ? facing + MathF.PI : facing);
        }
        var turn = after < 0 ? -1 : seen < Edges[after].FirstHits + 0.1f ? 2 * after : seen < Edges[after].SecondHits + 0.1f ? 2 * after + 1 : -1;
        return Turned(turn >= 0 && Baits[turn % Baits.Length] == play.Seat ? new(0f, 0.9f) : new(play.WaitsWest ? -1.5f : 1.5f, 7.4f), facing);
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f) return;
        var speed = play.Sprints && far >= SprintsRunsOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot, float most = 1f) => spot + Bearing(play.AsideBearing * MathF.PI / 180f) * MathF.Min(most, play.Aside);

    private static float Positive(float radians) => (radians % (2f * MathF.PI) + 2f * MathF.PI) % (2f * MathF.PI);

    private static Vector2 Bearing(float radians) => new(MathF.Sin(radians), -MathF.Cos(radians));

    private static Vector2 Turned(Vector2 northern, float rotation)
    {
        var (sin, cos) = MathF.SinCos(MathF.PI - rotation);
        return new(northern.X * cos - northern.Y * sin, northern.X * sin + northern.Y * cos);
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
