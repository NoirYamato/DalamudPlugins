using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P3Titan;

namespace AnoMech.Tests;

public enum UwuP3HumanPace { Walk, Sprint }

// How a scripted human plays its seat: its pace, how late it sets off after each beat of the strat's, and the beats it
// leaves out (by their time on the run's clock).
internal sealed record UwuP3TitanHumanPlay(PartyRole Seat, UwuP3HumanPace Pace, float Late)
{
    public IReadOnlySet<float> Skips { get; init; } = new HashSet<float>();
}

// The scripted human the human suite seats. At each of the strat's beats that gives its seat a spot it sets off for it,
// its reaction time later, walking at 6 y/s or sprinting at 7.8, straight there, and stops exactly on it. Each beat reads
// only what its cue has shown by then (Titan's landing cardinals, the bombs, the gaols, the weights' puddles and his
// Landslides' lines), so a seat's spot is the strat's own, planned round them as the strat plans its bots'. It walks
// round a broken gaol's puddle it sees in its way, as the bots do. Nothing moves it while a lock holds it or something
// else moves it, and a gaol drops the walk it was on.
internal sealed class UwuP3TitanHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f, OwnGaol = 1.5f;

    private readonly UwuP3TitanHumanPlay play;
    private readonly UwuP3TitanLpduAi strat = new();
    private readonly List<(UwuP3TitanLpduAi.Beat Beat, float DueAt)> steps = [];
    private readonly List<string> taken = [];
    private Vector2? goal;
    private float speed = WalkSpeed;
    private float lastTick;
    private Vector2? put;
    private bool scripted;

    private UwuP3TitanHuman(UwuP3TitanHumanPlay play) => this.play = play;

    public PartyRole Seat => play.Seat;

    public IReadOnlyList<string> Taken => taken;

    public static (ScenarioRun Run, UwuP3TitanHuman Human) Play(UwuP3TitanHumanPlay play, int seed,
        Action<UwuP3TitanStateOverrides>? pin = null, Action<ScenarioProbe>? probe = null, bool mayLose = false)
    {
        var human = new UwuP3TitanHuman(play);
        var run = ScenarioRun.Execute(typeof(UwuP3TitanScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            WriteArtifactsOnFailure = !mayLose,
            Overrides = o => pin?.Invoke((UwuP3TitanStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            Probe = p =>
            {
                human.Tick(p);
                probe?.Invoke(p);
            },
        });
        return (run, human);
    }

    public void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (!scripted)
        {
            var scenario = (UwuP3TitanScenario)p.Game.ActiveScenario!;
            strat.Bind(scenario.State!, p.World);
            steps.AddRange(strat.Beats().Where(beat => !play.Skips.Contains(beat.At)).Select(beat => (beat, beat.At + play.Late)));
            scripted = true;
        }
        var at = Flat(me.Position);
        put ??= at;
        foreach (var step in steps.Where(step => p.Time >= step.DueAt).ToList())
        {
            steps.Remove(step);
            if (strat.SpotsOf(step.Beat)[(int)play.Seat] is not { } spot) continue;
            var to = spot;
            taken.Add($"{F(step.Beat.At)} at {F(p.Time)} to ({F(to.X)}, {F(to.Y)})");
            goal = to;
            speed = play.Pace == UwuP3HumanPace.Sprint && Vector2.Distance(at, to) >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        }
        if (me.MovementLocked) goal = null;
        if (!Carried(me, at)) Walk(me, at, delta, TheSludge(p));
    }

    // The beats whose time the run never reached.
    public IEnumerable<string> StepsNeverTaken => steps.Select(step => F(step.Beat.At));

    private bool Carried(SimCharacter me, Vector2 at)
    {
        var carried = me.MovementLocked || (put is { } last && Vector2.Distance(at, last) > 0.02f);
        put = at;
        return carried;
    }

    private void Walk(SimCharacter me, Vector2 at, float delta, IReadOnlyList<CircleObstacle> sludge)
    {
        if (goal is not { } to || delta <= 0f) return;
        var step = speed * delta;
        var arrives = Vector2.Distance(at, to) <= step;
        var next = arrives ? to : at + RoundTheSludge(at, to, sludge) * step;
        if (arrives) goal = null;
        var heading = Vector2.Distance(next, at) > 1e-4f ? MathF.Atan2(next.X - at.X, next.Y - at.Y) : me.Rotation;
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), heading));
        put = next;
    }

    // The broken gaols' puddles, each as far as the bots keep from it.
    private static IReadOnlyList<CircleObstacle> TheSludge(ScenarioProbe p) => p.World.Obstacles.All.OfType<CircleObstacle>().ToList();

    // Straight at its spot, unless a puddle lies across the way: then along that puddle's edge, on the shorter side. A
    // prisoner freed in the middle of its own gaol's puddle runs straight out.
    private static Vector2 RoundTheSludge(Vector2 at, Vector2 to, IReadOnlyList<CircleObstacle> sludge)
    {
        var length = Vector2.Distance(at, to);
        var straight = (to - at) / length;
        foreach (var puddle in sludge.OrderBy(puddle => Vector2.Distance(at, puddle.Center)))
        {
            var keep = puddle.Radius;
            if (Vector2.Distance(to, puddle.Center) < keep || Vector2.Distance(at, puddle.Center) < OwnGaol) continue;
            var toCentre = puddle.Center - at;
            var along = Vector2.Dot(toCentre, straight);
            if (along <= 0f || along >= length) continue;
            if (MathF.Abs(Cross(straight, toCentre)) >= keep) continue;
            var distance = toCentre.Length();
            var inward = toCentre / distance;
            var side = Cross(inward, straight) >= 0f ? 1f : -1f;
            if (distance <= keep + 0.01f) return Vector2.Normalize(Turned(inward, side * MathF.PI / 2f) - 0.3f * inward);
            return Turned(inward, side * MathF.Asin(keep / distance));
        }
        return straight;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    private static Vector2 Turned(Vector2 v, float radians)
    {
        var (sin, cos) = MathF.SinCos(radians);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
