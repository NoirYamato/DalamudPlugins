using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P4Ultima;

namespace AnoMech.Tests;

public enum UwuP4HumanPace { Walk, Sprint }

// How a scripted human plays its seat: its pace and how late it sets off after each beat of the strat's and presses
// its limit break after the strat's time for it.
internal sealed record UwuP4UltimaHumanPlay(PartyRole Seat, UwuP4HumanPace Pace, float Late);

// The scripted human the human suite seats. At each of the strat's beats that gives its seat a spot it sets off for it,
// its reaction time later, walking at 6 y/s or sprinting at 7.8, straight there, and stops exactly on it. Each beat reads
// only what its cue has shown by then, so a seat's spot is the strat's own, planned round what is coming as the strat
// plans its bots'. Where the strat has its seat press a limit break it presses it, as late, aiming as the strat aims
// (the caster's Meteor on the middle). Nothing moves it while a lock holds it or something else moves it.
internal sealed class UwuP4UltimaHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;

    private readonly UwuP4UltimaHumanPlay play;
    private readonly UwuP4UltimaLpduAi strat = new();
    private readonly List<(UwuP4UltimaLpduAi.Beat Beat, float DueAt)> steps = [];
    private readonly List<string> taken = [];
    private Vector2? goal;
    private float speed = WalkSpeed;
    private float lastTick;
    private Vector2? put;
    private bool scripted;

    private UwuP4UltimaHuman(UwuP4UltimaHumanPlay play) => this.play = play;

    public PartyRole Seat => play.Seat;

    public IReadOnlyList<string> Taken => taken;

    public static (ScenarioRun Run, UwuP4UltimaHuman Human) Play(UwuP4UltimaHumanPlay play, int seed,
        Action<UwuP4UltimaStateOverrides>? pin = null, Action<ScenarioProbe>? probe = null, bool mayLose = false)
    {
        var human = new UwuP4UltimaHuman(play);
        var run = ScenarioRun.Execute(typeof(UwuP4UltimaScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            WriteArtifactsOnFailure = !mayLose,
            Overrides = o => pin?.Invoke((UwuP4UltimaStateOverrides)o),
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
        if (!scripted) Script(p);
        var at = Flat(me.Position);
        put ??= at;
        foreach (var step in steps.Where(step => p.Time >= step.DueAt).ToList())
        {
            steps.Remove(step);
            if (strat.SpotsOf(step.Beat)[(int)play.Seat] is not { } spot) continue;
            taken.Add($"{F(step.Beat.At)} at {F(p.Time)} to ({F(spot.X)}, {F(spot.Y)})");
            goal = spot;
            speed = play.Pace == UwuP4HumanPace.Sprint && Vector2.Distance(at, spot) >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        }
        if (me.MovementLocked) goal = null;
        if (!Carried(p.World, me, at)) Walk(me, at, delta);
    }

    private void Script(ScenarioProbe p)
    {
        var scenario = (UwuP4UltimaScenario)p.Game.ActiveScenario!;
        strat.Bind(scenario.State!, p.World);
        steps.AddRange(strat.Beats().Select(beat => (beat, beat.At + play.Late)));
        var job = PartyPresets.Standard[(int)play.Seat].ClassJob;
        foreach (var press in strat.Presses().Where(press => press.Seat == play.Seat))
        {
            var meteor = play.Seat is PartyRole.PhysRangedDps or PartyRole.CasterDps;
            TopP6HumanLimitBreak.Press(p.World, press.At + play.Late - p.Time, LimitBreakHandler.ActionId(job, 3), press.Aim,
                groundPoint: meteor ? Vector3.Zero : null);
        }
        scripted = true;
    }

    // The beats whose time the run never reached.
    public IEnumerable<string> StepsNeverTaken => steps.Select(step => F(step.Beat.At));

    private bool Carried(SimWorld world, SimCharacter me, Vector2 at)
    {
        var carried = me.MovementLocked || TopP6HumanLimitBreak.Holds(world) || (put is { } last && Vector2.Distance(at, last) > 0.02f);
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
