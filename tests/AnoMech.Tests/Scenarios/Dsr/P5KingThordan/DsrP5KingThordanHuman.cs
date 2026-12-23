using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;

namespace AnoMech.Tests;

// How a scripted human plays its seat: how late it sets off after each cue, how far off the strat's spots it stands and
// toward which bearing, and, as a tank, whether it takes Heavenly Heel's Mights under its own invulnerability whatever the
// plan says. Without `Sprints` it walks every way. `LightningPlace` (0 or 1, west to east with Ser Grinnaux south) and
// `StormPlace` (0 to 3, west to east among those with a Doom or those without) are places of its own choice instead of
// the strat's. On a `Job` it is asked for its own mitigation, as with its own actions on, and presses nothing as a tank.
internal sealed record DsrP5HumanPlay(PartyRole Seat, float Late, float Aside = 0f, float AsideBearing = 0f, bool AlwaysInvulnerable = false,
    bool Sprints = true, int? LightningPlace = null, int? StormPlace = null, JobId? Job = null);

// The scripted human the suite seats from the first frame. It walks at 6 y/s, or sprints a long walk whole at 7.8, to the
// spot the strat gives its seat, as late as it plays, and presses what the strat has its seat press: a tank's
// invulnerability and Provoke, and the caster's or physical ranged's limit break 3 on the Meteor Circles.
internal sealed class DsrP5KingThordanHuman
{
    internal const int LpduStrat = 0;

    private const float FarthestOut = 20.2f;
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 12f;

    // A twister shows 0.62 s after it was laid under everyone, and is laid 0.6 s after a dive lands: nobody who plays it
    // right waits half a second more.
    private const float LeavesATwisterWithin = 0.25f;
    private static readonly (float From, float To)[] TwistersLaid = [(41.2f, 42.2f), (106.7f, 108f)];

    // Off its spot by much less while it stands on the ring it is thrown from.
    private const float KnockbackSetsUp = 116.9f, Lands = 120.6f, LooksAway = 118.9f, KnockbackAside = 0.3f;

    private readonly DsrP5HumanPlay play;
    private DsrP5KingThordanScenario scenario = null!;
    private DsrP5KingThordanState? state;
    private PhaseClock clock = null!;
    private float lastTick;
    private Vector2 goal;
    private float speed = WalkSpeed;
    private readonly HashSet<string> pressed = [];

    private DsrP5KingThordanHuman(DsrP5HumanPlay play) => this.play = play;

    public IReadOnlyCollection<string> Pressed => pressed;

    public static (ScenarioRun Run, DsrP5KingThordanHuman Human) Play(DsrP5HumanPlay play, int seed, Action<DsrP5KingThordanStateOverrides>? pin = null,
        Action<ScenarioProbe>? probe = null)
    {
        var human = new DsrP5KingThordanHuman(play);
        var run = ScenarioRun.Execute(typeof(DsrP5KingThordanScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            UserActionsEnabled = play.Job is not null,
            Overrides = o =>
            {
                if (play.Job is { } job) ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
                pin?.Invoke((DsrP5KingThordanStateOverrides)o);
            },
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
            scenario = (DsrP5KingThordanScenario)p.Game.ActiveScenario!;
            state = scenario.State!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        var now = clock.Now;
        var strat = (DsrP5KingThordanLpduAi)scenario.AiStrats[LpduStrat];
        if (play.Seat.IsTank() && play.Job is null) TankPresses(p, me, now - play.Late);
        if (strat.PressesTheLimitBreak(play.Seat, now - play.Late) && pressed.Add("limit break"))
            TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreakHandler.ActionId(PartyPresets.Standard[(int)play.Seat].ClassJob, 3),
                () => strat.LimitBreakTarget(play.Seat));
        if (delta <= 0f || me.MovementLocked || LimitBreakCasts()) return;
        if (now is >= LooksAway and < Lands)
        {
            if (now >= LooksAway + MathF.Min(play.Late, 0.4f)) me.SetRotation(AwayFromBoth(me.Position));
            return;
        }
        var late = TwistersLaid.Any(laid => now >= laid.From && now < laid.To) ? MathF.Min(play.Late, LeavesATwisterWithin) : play.Late;
        var aside = now is >= KnockbackSetsUp and < Lands ? KnockbackAside : 1f;
        Walk(me, OnTheFloor(SpotOf(strat, MathF.Max(state.StartsAt, now - late)) + Bearing(play.AsideBearing) * play.Aside * aside), delta);
    }

    private Vector2 SpotOf(DsrP5KingThordanLpduAi strat, float seen)
    {
        var spot = strat.SpotOf(play.Seat, seen);
        if (play.LightningPlace is { } lightning && seen is >= 47f and < 55f && Enumerable.Range(0, 2).Any(place => Vector2.Distance(strat.LightningPlace(place), spot) < 0.01f))
            return strat.LightningPlace(lightning);
        return play.StormPlace is { } storm && seen is >= 98.7f and < 106.87f ? strat.StormPlace(play.Seat, storm) : spot;
    }

    // Never as far as the wall, which kills at 21.
    private static Vector2 OnTheFloor(Vector2 spot) => spot.Length() > FarthestOut ? Vector2.Normalize(spot) * FarthestOut : spot;

    private bool LimitBreakCasts() => state!.LimitBreaks!.Presses.Any(press => press.ByHuman && press.IsCasting);

    private void TankPresses(ScenarioProbe p, SimCharacter me, float seen)
    {
        if (state!.King?.Enemy is not { } king) return;
        var holds = king.Target == me;
        var invulnerable = state.TankPlan == DsrP5TankPlan.Invulnerability || play.AlwaysInvulnerable;
        if (seen >= 70.4f && seen < 72f && holds && invulnerable && pressed.Add("invulnerability"))
            Act(play.Seat == MainTank ? 43u : 30u, me);
        var needed = !holds && king.Target is { } holder && holder.HasStatus(StatusId.SlashingResistanceDown)
            && !AnoMech.Core.Game.Party.TankPresses.InvulnerabilityUp(holder);
        if (needed && seen >= 73f && seen < 74f && state.TankPlan == DsrP5TankPlan.Swap) Provoke(me, king, "the first swap");
        if (seen >= 79.6f && seen < 80.5f && !holds && play.Seat == OffTank && state.TankPlan == DsrP5TankPlan.Invulnerability) Provoke(me, king, "the off tank's turn");
        if (needed && state.ReturnedAt is { } back && seen >= back + DsrP5KingThordanScenario.SecondQuagaAfterReturn + 17.6f) Provoke(me, king, "the last swap");
    }

    private void Provoke(SimCharacter me, SimEnemy king, string which)
    {
        if (!pressed.Add(which)) return;
        JobActions.ApplyProvoke(me, JobActions.Provoke, (ulong)king.GameObjectId);
    }

    private static void Act(uint actionId, SimCharacter me)
        => ((FakeUserActions)Natives.UserActions).Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, actionId, (ulong)me.GameObjectId));

    private float AwayFromBoth(Vector3 at)
    {
        var gazes = new[] { state!.King!.Enemy!.Position, state.Death.Eye.Apply(new Vector3(0f, 0f, -Geometry.P5EyeRadius)) };
        var towards = gazes.Select(gaze => Vector2.Normalize(new(gaze.X - at.X, gaze.Z - at.Z))).ToArray();
        var between = towards[0] + towards[1];
        var away = between.Length() < 0.05f ? new Vector2(-towards[0].Y, towards[0].X) : -between;
        return MathF.Atan2(away.X, away.Y);
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = new Vector2(me.Position.X, me.Position.Z);
        var far = Vector2.Distance(at, to);
        if (Vector2.Distance(goal, to) > 0.5f) speed = play.Sprints && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        goal = to;
        if (far < 0.01f) return;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }
}
