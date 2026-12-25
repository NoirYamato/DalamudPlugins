using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.IntermissionRewind;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.IntermissionRewind.DsrRewindConstants;

namespace AnoMech.Tests;

public enum DsrRewindHumanPace { Walking, Sprinting }

// How a scripted human plays its seat in the rewind: its pace, how late it reacts to what it sees, how far off its spots
// it stands, toward `AsideBearing`, which side of Charibert it baits on (its seat's by default), and when it presses its
// limit break 3 if that is its job.
internal sealed record DsrRewindHumanPlay(PartyRole Seat, DsrRewindHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    bool? BaitsWest = null, float PressesAt = 25.6f);

// The scripted human the suite seats from the rewind's first moment, or a later start's. It plays LPDU's steps from what a
// player sees, on spots of its own.
internal sealed class DsrRewindHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;
    private const float SetsOffAt = 13.4f, StepsInBefore = 1.7f, StepsOutAfter = 0.1f, ThePuddleIsDownAfter = 5.4f;

    private static readonly Vector2 Waits = new(-11f, -1f), EastBait = new(-9f, 7f), WestBait = new(-13f, 7f), EastDrop = new(-4.4f, 0f), WestDrop = new(-17f, 2.5f);
    private static readonly Vector2 InTheMiddle = new(-11f, 7.4f);

    private readonly DsrRewindHumanPlay play;
    private readonly HashSet<string> problems = [];
    private DsrRewindState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;
    private bool pressed;

    private DsrRewindHuman(DsrRewindHumanPlay play) => this.play = play;

    public IReadOnlyCollection<string> Problems => problems;

    public static (ScenarioRun Run, DsrRewindHuman Human) Play(DsrRewindHumanPlay play, int seed, Action<DsrRewindStateOverrides>? pin = null, bool userActions = true)
    {
        var human = new DsrRewindHuman(play);
        var run = ScenarioRun.Execute(typeof(DsrRewindScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            UserActionsEnabled = userActions,
            Overrides = o => pin?.Invoke((DsrRewindStateOverrides)o),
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
            state = ((DsrRewindScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f) return;
        if (!pressed && play.Seat == state.LimitBreakTank && clock.Now > play.PressesAt + play.Late && clock.Now < At.SpearTargetable && clock.Plays(play.PressesAt))
        {
            pressed = true;
            TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreakHandler.ActionId(((ISimPartyMember)me).ClassJob, 3));
        }
        if (!me.MovementLocked && !TopP6HumanLimitBreak.Holds(p.World)) Walk(me, Goal(me), delta);
    }

    private Vector2 Goal(SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        if (seen < SetsOffAt) return new Vector2(me.Position.X, me.Position.Z);
        var wave = play.Seat switch
        {
            RegenHealer or ShieldHealer => 0,
            MeleeDpsA or MeleeDpsB => 1,
            PhysRangedDps or CasterDps => 2,
            _ => 3,
        };
        var cut = At.PlanarPrison + DsrBrightwings.CutsAt[wave];
        if (seen > At.CharibertLeaves || (wave == 3 && seen > cut + ThePuddleIsDownAfter + 0.1f)) return Aside(new(-1.8f, 0.4f));
        if (seen < cut - StepsInBefore || seen > cut + ThePuddleIsDownAfter + 0.2f) return Aside(Waits);
        if (seen > cut + StepsOutAfter) return Aside(wave == 3 ? InTheMiddle : wave == 0 || wave == 2 ? EastDrop : WestDrop);
        var groupTwo = play.Seat is OffTank or ShieldHealer or MeleeDpsB or CasterDps;
        return Aside(play.BaitsWest ?? groupTwo != (state.GroupOneBaits == DsrRewindSide.West) ? WestBait : EastBait);
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = new Vector2(me.Position.X, me.Position.Z);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f) return;
        var speed = play.Pace == DsrRewindHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot)
    {
        var radians = play.AsideBearing * MathF.PI / 180f;
        return spot + new Vector2(MathF.Sin(radians), -MathF.Cos(radians)) * play.Aside;
    }
}
