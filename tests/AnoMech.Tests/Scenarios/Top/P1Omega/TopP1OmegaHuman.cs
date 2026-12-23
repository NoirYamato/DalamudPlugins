using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P1Omega;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP1Constants;

namespace AnoMech.Tests;

public enum TopP1HumanPace { Walking, Sprinting }

// How a scripted human plays its seat: its pace, how late it reacts to what it sees, and how far off its spots it
// stands, a yalm toward `AsideBearing` when `Aside` is one. It holds a tether `HoldsOut` from the middle, or on Omega's
// ring until just before the Blaster and again after it when `OutOnlyForTheBlaster`.
internal sealed record TopP1HumanPlay(PartyRole Seat, TopP1HumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    float HoldsOut = 16f, bool OutOnlyForTheBlaster = false);

// The scripted human the P1 suite seats. It plays LPDU's raidplan (7gDX3dkkPX1kO9u2) from what a player sees, on spots
// of its own read off the plan's pictures, never the bot strat's: its number, the towers, who holds which tether, and
// each Blaster going off.
internal sealed class TopP1OmegaHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;
    private const float BlasterLandsAfter = 0.64f;

    // The plan's pictures, in yalms: the #3s at the boss before the tethers with everyone else behind them, the
    // tethers held near the rim, and the idle pairs between two towers or behind one.
    private const float ThirdsStandOut = 7f, StackStandsOut = 11f, OmegasRing = 11.6f, IdleBetween = 12f, IdleBehind = 17f;
    private const float RunsRoundTheBossAt = 9f;
    // A missile's run goes by the beat, not by what shows, and half a second behind it the puddles catch its runner.
    private const float RunsItsMissileAtMostLate = 0.25f;
    private const float LoopIsOver = 57f, TheMarksComeAt = 101.2f;

    private static readonly PartyRole[] Priority =
        [MeleeDpsA, MeleeDpsB, MainTank, OffTank, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer];

    private readonly TopP1HumanPlay play;
    private readonly HashSet<string> problems = [];
    private TopP1OmegaState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;

    private TopP1OmegaHuman(TopP1HumanPlay play) => this.play = play;

    public PartyRole Seat => play.Seat;
    public IReadOnlyCollection<string> Problems => problems;

    public static (ScenarioRun Run, TopP1OmegaHuman Human) Play(TopP1HumanPlay play, int seed,
        Action<TopP1OmegaStateOverrides>? pin = null, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool mitigationChecks = false)
    {
        var human = new TopP1OmegaHuman(play);
        var run = ScenarioRun.Execute(typeof(TopP1OmegaScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            StopAt = stopAt,
            UserActionsEnabled = mitigationChecks,
            Overrides = o => pin?.Invoke((TopP1OmegaStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            Probe = p =>
            {
                human.Tick(p);
                probe?.Invoke(p);
            },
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
            state = ((TopP1OmegaScenario)p.Game.ActiveScenario!).State!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(p, me), delta);
    }

    private Vector2 Goal(ScenarioProbe p, SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        if (seen < LoopIsOver) return ProgramLoop(p, me, seen);
        return seen < TheMarksComeAt ? Pantokrator(me, seen) : WaveCannon();
    }

    // ---- Program Loop

    private Vector2 ProgramLoop(ScenarioProbe p, SimCharacter me, float seen)
    {
        var number = state.ProgramLoopNumber(play.Seat);
        if (seen < TopP1OmegaScenario.NumbersAt) return Aside(Polar(StackStandsOut, 180f));
        if (seen < TopP1OmegaScenario.TethersAt)
            return Aside(number == 3 ? Polar(ThirdsStandOut, Higher(number) ? 178f : 182f) : Polar(StackStandsOut, 180f));

        var round = Enumerable.Range(0, TopP1OmegaState.Rounds - 1)
            .Count(k => seen >= TopP1OmegaScenario.BlastersAt[k] + BlasterLandsAfter);
        var towers = Towers(round);
        var index = Higher(number) ? 0 : 1;
        var holds = Tethers(p).Any(tether => tether.A == me);
        if (round == 0 && FirstTethersOnTheWay(p, seen)) return number == 3 && !holds ? OntoTheTether(p, me, round, Higher(number) ? 0 : 1) : Flat(me.Position);
        var duty = ((number - 1 - round) % TopP1OmegaState.Rounds + TopP1OmegaState.Rounds) % TopP1OmegaState.Rounds;

        if (duty == 2)
        {
            var isOut = !play.OutOnlyForTheBlaster || seen >= TopP1OmegaScenario.BlastersAt[round] - 2.5f;
            return holds ? Aside(Polar(isOut ? play.HoldsOut : OmegasRing, FreeCardinals(towers)[index])) : OntoTheTether(p, me, round, index);
        }
        // Its tether is still on it: it stays put until the next pair takes it.
        if (holds)
        {
            if (seen > TopP1OmegaScenario.BlastersAt[round] - 2f) problems.Add($"nobody took the human's tether after round {round}");
            var at = Flat(me.Position);
            return play.OutOnlyForTheBlaster && at.Length() > OmegasRing ? Polar(OmegasRing, Bearing(at)) : at;
        }
        return RoundOmega(p, me, duty == 0 ? Aside(OnTheRing(towers[index], P1Geometry.TowerRing)) : Aside(Idle(towers, Bearing(Flat(me.Position)))));
    }

    // The plan's "do not run through the middle if not in line to grab a tether, run along the boss's hitbox": the shorter
    // way that no tether crosses, or behind whoever holds the one that does.
    private static Vector2 RoundOmega(ScenarioProbe p, SimCharacter me, Vector2 to)
    {
        var at = Flat(me.Position);
        var bearing = Bearing(at);
        var lines = Tethers(p).Select(tether => Flat(tether.A!.Position)).ToList();
        var clockwise = Norm(Bearing(to) - bearing);
        var (turn, gap) = new[] { (Turn: 1f, Gap: clockwise), (Turn: -1f, Gap: 360f - clockwise) }
            .OrderBy(way => way.Gap + 90f * lines.Count(line => Norm(way.Turn * (Bearing(line) - bearing)) < way.Gap)).First();
        var near = lines.Where(line => Norm(turn * (Bearing(line) - bearing) + 5f) < MathF.Min(20f, gap + 5f)).ToList();
        if (near.Count > 0)
        {
            var behind = MathF.Min(19.5f, near.Max(line => line.Length()) + 1.5f);
            return Polar(behind, bearing + turn * (at.Length() >= behind - 0.8f ? 12f : 0f));
        }
        return gap < 30f ? to : Polar(MathF.Max(13.5f, at.Length() - 1f), bearing + turn * 20f);
    }

    // Through the middle onto the line of the tether that is its own by priority, between Omega and its holder.
    private Vector2 OntoTheTether(ScenarioProbe p, SimCharacter me, int round, int index)
    {
        var number = state.ProgramLoopNumber(play.Seat);
        var left = Tethers(p).Where(tether => tether.A is { } holder && Number(p, holder) != number)
            .OrderBy(tether => Norm(Cardinal(Bearing(Flat(tether.A!.Position)))))
            .ToList();
        if (left.Count == 0) return Flat(me.Position);
        var mine = left.Count == 1 ? left[0] : left[index];
        return Polar(round == 0 ? ThirdsStandOut : 4f, Bearing(Flat(mine.A!.Position)));
    }

    // The plan's "till you confirm both tethers snapped onto them".
    private bool FirstTethersOnTheWay(ScenarioProbe p, float seen)
        => seen < 24f && Tethers(p).Any(tether => tether.A is { } holder && Number(p, holder) != 3);

    private int Number(ScenarioProbe p, SimCharacter member)
        => PerRole.All.Where(seat => p.Member(seat) == member).Select(state.ProgramLoopNumber).FirstOrDefault();

    private static IEnumerable<SimTether> Tethers(ScenarioProbe p)
        => p.World.Children.OfType<SimTether>().Where(tether => tether.IsActive && tether.TetherId == TetherId.PassableTether);

    private bool Higher(int number)
    {
        var partner = PerRole.All.First(seat => seat != play.Seat && state.ProgramLoopNumber(seat) == number);
        return Array.IndexOf(Priority, play.Seat) < Array.IndexOf(Priority, partner);
    }

    // Clockwise from north, the tower just left of north first.
    private float[] Towers(int round)
    {
        var (a, b) = state.TowerPairs[round];
        return a == 346f || (b != 346f && a < b) ? [a, b] : [b, a];
    }

    private static float[] FreeCardinals(float[] towers)
        => new[] { 0f, 90f, 180f, 270f }.Except(towers.Select(Cardinal)).ToArray();

    // Between the towers when they are a quarter apart, else behind the nearer.
    private static Vector2 Idle(float[] towers, float from)
    {
        var gap = Norm(towers[1] - towers[0]);
        if (MathF.Abs(gap - 180f) < 1f) return Polar(IdleBehind, towers.MinBy(tower => MathF.Min(Norm(tower - from), Norm(from - tower))));
        return Polar(IdleBetween, gap < 180f ? towers[0] + 45f : towers[1] + 45f);
    }

    // ---- Pantokrator

    // The main tank holds Omega facing north and the rest stand behind him; as the numbers come each light party goes to
    // its half; and as the first flames show, to the safe side nearer to it, where it waits until the third pair shows.
    // From then on it leaves a puddle as it drops, once the missiles and beams due with it have gone off. A missile's target runs ahead of its group through the middle, stands a third of
    // the way round from it as the missile lands, then drifts on outside until the group has caught up.
    private Vector2 Pantokrator(SimCharacter me, float seen)
    {
        if (seen < TopP1OmegaScenario.SnapsAt[0] - 12f)
            return play.Seat == MainTank ? Polar(RunsRoundTheBossAt, 0f) : Aside(Polar(7f, 180f));
        var group = LightParty();
        if (seen < TopP1OmegaScenario.FlamePairsFrom + 0.2f) return Aside(Polar(8f, 180f * group));

        var since = clock.Now - MathF.Min(play.Late, RunsItsMissileAtMostLate) - TopP1OmegaScenario.SnapsAt[state.PantokratorNumber(play.Seat) - 1];
        var gap = 90f * state.PantokratorNumber(play.Seat);
        return since switch
        {
            < -4.0f or >= 4.35f => Aside(InTheFlames(WithTheGroup(StepsRound(seen)), 11.8f, group)),
            < -2.5f => InTheFlames(gap + 60f, 4.5f, group),
            < 0.1f => Aside(InTheFlames(gap + 134f, 13f, group)),
            < 2.4f => Aside(InTheFlames(gap + 146f, 17.5f, group)),
            _ => Aside(InTheFlames(gap + 166f, 16.5f, group)),
        };
    }

    private static int StepsRound(float seen)
    {
        if (seen < TopP1OmegaScenario.PuddlesFrom)
            return seen < TopP1OmegaScenario.FlamePairsFrom + 2f * TopP1OmegaScenario.FlamePairsApart + P1Duration.FlameShowsAfter - 0.25f ? 1 : 2;
        var steps = 2;
        for (var i = 0; i < TopP1OmegaState.FlamePairs - 3; i++)
        {
            var leaves = TopP1OmegaScenario.PuddlesFrom + TopP1OmegaScenario.FlamePairsApart * i;
            foreach (var snap in TopP1OmegaScenario.SnapsAt)
                if (snap > leaves && snap < leaves + 0.6f) leaves = snap;
            if (seen >= leaves) steps = i + 3;
        }
        return steps;
    }

    private static float WithTheGroup(int pair) => pair < 2 ? 90f : pair == 2 ? 102f : 30f * pair + 48f;

    // `ahead` in degrees round the way the flames turn, from the first pair.
    private Vector2 InTheFlames(float ahead, float radius, int group)
    {
        var side = Norm(state.FlameStart + 90f);
        var nearerNorth = MathF.Min(side, 360f - side) <= 90f ? side : Norm(side + 180f);
        if (MathF.Abs(MathF.Min(side, 360f - side) - 90f) < 15f) nearerNorth = side < 180f ? side : side - 180f;
        var half = nearerNorth + 180f * group;
        return Polar(radius, half + state.FlameTurn * (ahead - 90f));
    }

    // Tank, then melee, then ranged goes over to the other light party when another of its own has its number.
    private int LightParty()
    {
        PartyRole[][] parties = [[MainTank, MeleeDpsA, PhysRangedDps, RegenHealer], [OffTank, MeleeDpsB, CasterDps, ShieldHealer]];
        var mine = parties[0].Contains(play.Seat) ? 0 : 1;
        var lower = parties[mine].SkipWhile(seat => seat != play.Seat).Skip(1);
        return lower.Any(seat => state.PantokratorNumber(seat) == state.PantokratorNumber(play.Seat)) ? 1 - mine : mine;
    }

    // ---- Wave Cannon: the tanks together in the north, the rest round Omega's south inside his ring.
    private Vector2 WaveCannon() => Aside(play.Seat switch
    {
        MainTank => Polar(15f, 4f),
        OffTank => Polar(15f, 358f),
        RegenHealer => Polar(10f, 272f),
        MeleeDpsA => Polar(10f, 233f),
        PhysRangedDps => Polar(10f, 197f),
        CasterDps => Polar(10f, 163f),
        MeleeDpsB => Polar(10f, 127f),
        _ => Polar(10f, 88f),
    });

    // ---- walking

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f) return;
        var speed = play.Pace == TopP1HumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var step = MathF.Min(far, speed * delta);
        var next = at + (to - at) / far * step;
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot) => play.Aside == 0f ? spot : spot + Polar(play.Aside, play.AsideBearing);

    private static Vector2 OnTheRing(float bearing, float radius) => Flat(TopP1OmegaScenario.OnTheRing(bearing, radius));

    private static Vector2 Polar(float radius, float bearing)
    {
        var radians = bearing * MathF.PI / 180f;
        return new Vector2(radius * MathF.Sin(radians), -radius * MathF.Cos(radians));
    }

    private static float Cardinal(float bearing) => Norm(MathF.Round(bearing / 90f) * 90f);

    private static float Bearing(Vector2 v) => Norm(MathF.Atan2(v.X, -v.Y) * 180f / MathF.PI);

    private static float Norm(float degrees) => (degrees % 360f + 360f) % 360f;

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    internal static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
