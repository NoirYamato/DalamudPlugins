using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr;
using AnoMech.Scenarios.Dsr.P1TheVault;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P1TheVault.DsrP1Constants;

namespace AnoMech.Tests;

public enum DsrP1HumanPace { Walking, Sprinting }

// How a scripted human plays its seat in P1: its pace, how late it reacts to what it sees, how far off its spots it
// stands, toward `AsideBearing`, which of the four spots west to east it takes when a slash marks it (its seat's by
// default) and whether it takes it close in, which side it takes with a circle, which side of Charibert it baits on (its
// seat's by default), and as the main tank how far off the middle it leaves Grinnaux for the second Faith Unmoving.
internal sealed record DsrP1HumanPlay(PartyRole Seat, DsrP1HumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    int? Beam = null, bool CloseIn = false, bool? CircleGoesWest = null, bool? BaitsWest = null, float GrinnauxOff = 0f, float GrinnauxBearing = 0f);

// The scripted human the suite seats from P1's first moment, or a later start's. It plays LPDU's steps from what a player
// sees, on spots of its own, and presses its own invulnerability, Arm's Length or Surecast, and interrupt.
internal sealed class DsrP1TheVaultHuman
{
    internal const int LpduStrat = 0;

    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 10f;

    private const float TheTetherShows = 17.99f, TheTankIsUpAgain = 29.2f;
    private const float FirstMarks = 38.44f, FirstLinesHit = 44.68f, SecondMarks = 45.47f, SecondLinesHit = 51.75f;
    private const float AdelphelIsBack = 54.51f, HeDashes = 62.90f, HeLeapsNext = 66.5f, ExecutionHits = 69.6f, HisHealIsStopped = 72.9f;
    private const float TheMarkersShow = 80.72f, ThePushComes = 85.8f, ThePushLands = 87.4f, TheFlamesHit = 88.43f;
    private const float TheDimensionShows = 99.04f, TheDimensionHits = 104.05f, TheKnightsAreGone = 106f;
    private const float InTheCircle = 111.6f;

    private const float PressesTheBashsAt = 21.6f, PressesArmsLengthAt = 57.2f, PressesExecutionsAt = 67f;
    private const float InterruptsAfter = 0.8f;
    private const float StepsInBefore = 1.7f, StepsOutAfter = 0.1f, ThePuddleIsDownAfter = 5.4f;

    private const float CloseInOut = 7.6f;
    private static readonly float[] CloseInNorth = [297f, 334f, 26f, 62f], CloseInSouth = [244f, 206f, 154f, 116f];

    private static readonly Vector2 North = new(0f, -3.3f), South = new(0f, 3.6f), West = new(-3.6f, 0f);
    private static readonly Vector2 Waits = new(-11f, -1f), EastBait = new(-9f, 7f), WestBait = new(-13f, 7f), EastDrop = new(-4.4f, 0f), WestDrop = new(-17f, 2.5f);

    private static readonly IReadOnlyDictionary<JobId, ushort> InvulnerabilityOf = new Dictionary<JobId, ushort>
    {
        [JobId.Paladin] = 82, [JobId.Warrior] = 409, [JobId.DarkKnight] = 810, [JobId.Gunbreaker] = 1836,
    };

    private readonly DsrP1HumanPlay play;
    private readonly HashSet<string> problems = [];
    private readonly HashSet<string> pressed = [];
    private DsrP1TheVaultState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;
    private float adelphelHealsSince = float.MaxValue;

    private DsrP1TheVaultHuman(DsrP1HumanPlay play) => this.play = play;

    public IReadOnlyCollection<string> Problems => problems;

    // Its hits check its mitigation, as they do with the UserActions module on.
    public static (ScenarioRun Run, DsrP1TheVaultHuman Human) Play(DsrP1HumanPlay play, int seed, Action<DsrP1TheVaultStateOverrides>? pin = null)
    {
        var human = new DsrP1TheVaultHuman(play);
        var run = ScenarioRun.Execute(typeof(DsrP1TheVaultScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            UserActionsEnabled = true,
            Overrides = o => pin?.Invoke((DsrP1TheVaultStateOverrides)o),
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
            state = ((DsrP1TheVaultScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f) return;
        Presses(p, me);
        if (!me.MovementLocked) Walk(me, Goal(me), delta);
    }

    private Vector2 Goal(SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        return seen switch
        {
            < 0.3f => Flat(me.Position),
            < 16.3f => Aside(play.Seat.IsTank() ? North : South),
            < TheTetherShows => Aside(play.Seat == MainTank ? North : South),
            < TheTankIsUpAgain => play.Seat == MainTank ? TheTether(me, seen) : Aside(South),
            < FirstMarks => Aside(play.Seat.IsTank() ? North : South),
            < FirstLinesHit + 0.3f => Aside(state.MarkedIn(0, play.Seat) ? Beam(0) : new(0f, 4.3f)),
            < SecondMarks => Aside(state.MarkedIn(0, play.Seat) ? new(0f, -4.8f) : new(0f, 4.3f)),
            < SecondLinesHit + 0.3f => Aside(state.MarkedIn(1, play.Seat) ? Beam(1) : new(0f, -4.8f)),
            < AdelphelIsBack => Aside(play.Seat.IsTank() ? North : South),
            < HeDashes => Aside(state.SpotAt(180f, 5.2f)),
            < HeLeapsNext => Aside(state.SpotAt(135f, 14.5f)),
            < HisHealIsStopped when HoldsAdelphel(me) => state.SpotAt(90f, 11.5f),
            < ExecutionHits => Aside(state.SpotAt(135f, 14.5f)),
            < TheMarkersShow - 3f => play.Seat.IsTank() ? DragsItsKnight(me) : Aside(South),
            < TheMarkersShow when play is { Seat: MainTank, GrinnauxOff: > 0f } => Bearing(play.GrinnauxBearing) * (play.GrinnauxOff + 4.4f),
            < TheMarkersShow => Aside(play.Seat.IsTank() ? North : Heals ? South : West),
            < ThePushLands when clock.Now > ThePushComes => Flat(me.Position),
            < ThePushLands => Aside(Spoke()),
            < TheFlamesHit + 0.3f => Aside(FlameSpot()),
            < 96f => play.Seat.IsTank() ? DragsItsKnight(me) : Aside(South),
            < TheDimensionShows + 0.3f => Aside(Flat(state.Grinnaux!.Position) + (play.Seat.IsTank() ? North : South)),
            < TheDimensionHits + 0.2f when state.LastDimension == DsrP1Dimension.Full => Aside(Flat(state.Grinnaux!.Position) + (play.Seat.IsTank() ? North : South) * 2.4f),
            < TheKnightsAreGone => Aside(play.Seat.IsTank() ? North : South),
            < InTheCircle => Aside(Waits),
            _ => InsideThePrison(seen),
        };
    }

    // Onto the line between Adelphel and whoever he is tethered to, then back north with it.
    private Vector2 TheTether(SimCharacter me, float seen)
    {
        if (state.BashTether is not { IsActive: true, A: { } adelphel, B: { } holder }) return Aside(new(0f, -3f));
        if (holder == me) return Aside(new(0f, -3f));
        if (seen > TheTetherShows + 3.5f) problems.Add("the human never got Adelphel's tether");
        return Flat(holder.Position) + Vector2.Normalize(Flat(adelphel.Position) - Flat(holder.Position)) * 2f;
    }

    private Vector2 Beam(int set)
    {
        var which = play.Beam ?? state.Marked(set).ToList().IndexOf(play.Seat);
        return play.CloseIn ? Bearing((set == 0 ? CloseInNorth : CloseInSouth)[which]) * CloseInOut : (set == 0 ? NorthBeams : SouthBeams)[which];
    }

    // Between Grinnaux and its flame spot, near enough to him to land on it, turned aside as far as it takes to land inside
    // the arena.
    private Vector2 Spoke()
    {
        const float inside = 21f;
        var grinnaux = Flat(state.Grinnaux!.Position);
        var toward = Vector2.Normalize(FlameSpot() - grinnaux);
        var beside = Math.Clamp(Vector2.Distance(FlameSpot(), grinnaux) - Geometry.FaithUnmovingPush, 1f, 2.5f + play.GrinnauxOff);
        for (var turn = 0f; ; turn += 5f)
            foreach (var way in new[] { turn, -turn })
            {
                var along = Vector2.Transform(toward, Matrix3x2.CreateRotation(way * MathF.PI / 180f));
                var lands = grinnaux + along * (beside + Geometry.FaithUnmovingPush);
                if (turn >= 90f || MathF.Max(MathF.Abs(lands.X), MathF.Abs(lands.Y)) <= inside) return grinnaux + along * beside;
            }
    }

    private bool Heals => play.Seat is RegenHealer or ShieldHealer;

    private bool HoldsAdelphel(SimCharacter me) => state.Adelphel?.Target == me;

    // Past the middle from its knight, until he stands there.
    private Vector2 DragsItsKnight(SimCharacter me)
    {
        var knight = new[] { state.Grinnaux, state.Adelphel }.FirstOrDefault(one => one?.Target == me);
        if (knight is null) return Aside(North);
        var at = Flat(knight.Position);
        return at.Length() > 1f ? -Vector2.Normalize(at) * 4.4f : Aside(North);
    }

    private Vector2 FlameSpot() => state.Markers[play.Seat] switch
    {
        PlaystationMarker.Cross => play.Seat.IsTank() ? new(0f, -19.8f) : new(0f, 19.8f),
        PlaystationMarker.Square => play.Seat.IsTank() ? new(16f, -16f) : new(-16f, 16f),
        PlaystationMarker.Triangle => Heals ? new(16f, 16f) : new(-16f, -16f),
        _ => new(play.CircleGoesWest ?? play.Seat < state.PartnerOf(play.Seat) ? -19.8f : 19.8f, 0f),
    };

    private Vector2 InsideThePrison(float seen)
    {
        var wave = play.Seat switch
        {
            RegenHealer or ShieldHealer => 0,
            MeleeDpsA or MeleeDpsB => 1,
            PhysRangedDps or CasterDps => 2,
            _ => 3,
        };
        var cut = DsrP1TheVaultParts.PlanarPrison + DsrBrightwings.CutsAt[wave];
        if (seen < cut - StepsInBefore || seen > cut + ThePuddleIsDownAfter + 0.2f) return Aside(Waits);
        if (seen > cut + StepsOutAfter) return Aside(wave % 2 == 0 ? EastDrop : WestDrop);
        var west = play.BaitsWest ?? play.Seat is OffTank or ShieldHealer or MeleeDpsB or CasterDps;
        return Aside(west ? WestBait : EastBait);
    }

    private void Presses(ScenarioProbe p, SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        if (state.BashTether?.B == me && play.Seat.IsTank() && seen is > PressesTheBashsAt and < 23f) Invulnerability(me, "the bash");
        if (HoldsAdelphel(me) && play.Seat.IsTank() && seen is > PressesExecutionsAt and < 69f) Invulnerability(me, "Execution");
        if (seen is > PressesArmsLengthAt and < 59f) Once("the first knockback", () => me.AddStatus(1209, 6f));

        var heals = state.Adelphel is { IsCasting: true, CastActionId: P1ActionId.HoliestHallowing };
        adelphelHealsSince = heals ? MathF.Min(adelphelHealsSince, clock.Now) : float.MaxValue;
        if (!heals || clock.Now < adelphelHealsSince + InterruptsAfter + play.Late) return;
        if (play.Seat == (clock.Now < 80f ? OffTank : PhysRangedDps))
            Once($"the heal at {adelphelHealsSince:F0}", () => p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action,
                play.Seat.IsTank() ? DsrP1Interrupts.Interject : DsrP1Interrupts.HeadGraze, (ulong)state.Adelphel!.GameObjectId)));
        else if (clock.Now > adelphelHealsSince + 3.4f) problems.Add("a bot that owed an interrupt never pressed it");
    }

    private void Invulnerability(SimCharacter me, string why)
        => Once(why, () => me.AddStatus(InvulnerabilityOf[(JobId)((ISimPartyMember)me).ClassJob], 10f));

    private void Once(string what, Action press)
    {
        if (pressed.Add(what)) press();
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f) return;
        var speed = play.Pace == DsrP1HumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot) => play.Aside == 0f ? spot : spot + Bearing(play.AsideBearing) * play.Aside;

    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
