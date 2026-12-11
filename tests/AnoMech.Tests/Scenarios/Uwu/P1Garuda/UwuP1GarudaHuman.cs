using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P1Garuda;

namespace AnoMech.Tests;

public enum UwuP1HumanPace { Walk, Sprint }

// How a scripted human plays its seat: its pace, how late it sets off after each beat of the strat's, and the beats it
// leaves out (by their time on the run's clock).
internal sealed record UwuP1GarudaHumanPlay(PartyRole Seat, UwuP1HumanPace Pace, float Late)
{
    public IReadOnlySet<float> Skips { get; init; } = new HashSet<float>();
}

// The scripted human the human suite seats. At each of the strat's beats that gives its seat a spot it sets off for it,
// its reaction time later, walking at 6 y/s or sprinting at 7.8, straight there, and stops exactly on it. Where the bots
// step round the puddles to come it does too, from where it stands as it sets off, as a player steps out of the markers
// on the floor. Each beat reads only what its cue has shown by then (the song's lockon, the bubble, the sisters and
// their lockons), so a seat's spot is the strat's own. Nothing moves it while a lock holds it or something else moves it.
internal sealed class UwuP1GarudaHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;

    private readonly UwuP1GarudaHumanPlay play;
    private readonly UwuP1GarudaLpduAi strat = new();
    private readonly List<(UwuP1GarudaLpduAi.Beat Beat, float DueAt)> steps = [];
    private readonly List<string> taken = [];
    private Vector2? goal;
    private float speed = WalkSpeed;
    private float lastTick;
    private Vector2? put;
    private bool scripted;

    private UwuP1GarudaHuman(UwuP1GarudaHumanPlay play) => this.play = play;

    public PartyRole Seat => play.Seat;

    public IReadOnlyList<string> Taken => taken;

    public static (ScenarioRun Run, UwuP1GarudaHuman Human) Play(UwuP1GarudaHumanPlay play, int seed,
        Action<UwuP1GarudaStateOverrides>? pin = null, Action<ScenarioProbe>? probe = null, bool mayLose = false)
    {
        var human = new UwuP1GarudaHuman(play);
        var run = ScenarioRun.Execute(typeof(UwuP1GarudaScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            WriteArtifactsOnFailure = !mayLose,
            Overrides = o => pin?.Invoke((UwuP1GarudaStateOverrides)o),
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
            var scenario = (UwuP1GarudaScenario)p.Game.ActiveScenario!;
            strat.Bind(scenario.State!, p.World);
            steps.AddRange(strat.Beats().Where(beat => !play.Skips.Contains(beat.At)).Select(beat => (beat, beat.At + play.Late)));
            scripted = true;
        }
        var at = Flat(me.Position);
        put ??= at;
        foreach (var step in steps.Where(step => p.Time >= step.DueAt).ToList())
        {
            steps.Remove(step);
            if (step.Beat.Spots()[(int)play.Seat] is not { } spot) continue;
            var to = step.Beat.Plans ? strat.NearestClear(spot, at, p.Time, p.Time, step.Beat.ReachFor(play.Seat)) ?? spot : spot;
            taken.Add($"{F(step.Beat.At)} at {F(p.Time)} to ({F(to.X)}, {F(to.Y)})");
            goal = to;
            speed = play.Pace == UwuP1HumanPace.Sprint && Vector2.Distance(at, to) >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        }
        if (!Carried(me, at)) Walk(me, at, delta);
    }

    // The beats whose time the run never reached.
    public IEnumerable<string> StepsNeverTaken => steps.Select(step => F(step.Beat.At));

    private bool Carried(SimCharacter me, Vector2 at)
    {
        var carried = me.MovementLocked || (put is { } last && Vector2.Distance(at, last) > 0.02f);
        put = at;
        return carried;
    }

    private void Walk(SimCharacter me, Vector2 at, float delta)
    {
        if (goal is not { } to || delta <= 0f) return;
        var step = speed * delta;
        var arrives = Vector2.Distance(at, to) <= step;
        var next = arrives ? to : at + Vector2.Normalize(to - at) * step;
        if (arrives) goal = null;
        var heading = Vector2.Distance(next, at) > 1e-4f ? MathF.Atan2(next.X - at.X, next.Y - at.Y) : me.Rotation;
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), heading));
        put = next;
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
