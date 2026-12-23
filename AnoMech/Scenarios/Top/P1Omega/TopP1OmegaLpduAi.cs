using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;

namespace AnoMech.Scenarios.Top.P1Omega;

public sealed partial class TopP1OmegaLpduAi : IScenarioAi<TopP1OmegaState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    public static readonly IReadOnlyList<PartyRole> Priority =
    [
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.RegenHealer, PartyRole.ShieldHealer,
    ];

    private const float SprintsFrom = 12f;
    private const float OmegaFacesNorthFrom = 56.25f;
    private const float WaveCannonFrom = 101.0f;
    private const float InvulnerabilityAt = 106.9f;

    private static readonly Dictionary<PartyRole, (float R, float Bearing)> BehindOmega = new()
    {
        [PartyRole.MainTank] = (8f, 0f), [PartyRole.OffTank] = (6.5f, 135f),
        [PartyRole.MeleeDpsA] = (6.5f, 195f), [PartyRole.MeleeDpsB] = (6.5f, 165f),
        [PartyRole.PhysRangedDps] = (6.5f, 210f), [PartyRole.CasterDps] = (6.5f, 150f),
        [PartyRole.RegenHealer] = (6.5f, 225f), [PartyRole.ShieldHealer] = (6.5f, 180f),
    };

    private static readonly Dictionary<PartyRole, (float R, float Bearing)> WaveCannonSpots = new()
    {
        [PartyRole.MainTank] = (15f, 2f), [PartyRole.OffTank] = (15f, 358f),
        [PartyRole.RegenHealer] = (10f, 270f), [PartyRole.MeleeDpsA] = (10f, 232f),
        [PartyRole.PhysRangedDps] = (10f, 196f), [PartyRole.CasterDps] = (10f, 164f),
        [PartyRole.MeleeDpsB] = (10f, 128f), [PartyRole.ShieldHealer] = (10f, 90f),
    };

    private TopP1OmegaState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private Dictionary<PartyRole, int> pantokratorGroup = [];

    public void Run(TopP1OmegaState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        pantokratorGroup = PantokratorGroups(state);
        world.Events.Add(0f, PlaceEveryone);
        clock.Add(InvulnerabilityAt, () => InvulnerabilityFor(PartyRole.MainTank, JobId.Warrior));
        clock.Add(InvulnerabilityAt, () => InvulnerabilityFor(PartyRole.OffTank, JobId.Paladin));
    }

    public void Tick(TopP1OmegaState s, SimWorld w, float delta)
    {
        var now = clock.Now;
        foreach (var seat in PerRole.All)
        {
            if (Living(seat) is not { } member || !world.Party.IsBotDriven(member)) continue;
            if (now < OmegaFacesNorthFrom) WalkInProgramLoop(seat, member, now);
            else WalkAfterTheLoop(seat, member, now);
        }
    }

    private Vector2 SpotAfterTheLoop(PartyRole seat, float now)
    {
        if (now >= WaveCannonFrom) return Polar(WaveCannonSpots[seat]);
        if (now >= GroupsSplitFrom) return PantokratorSpot(seat, now);
        return Polar(BehindOmega[seat]);
    }

    private void WalkAfterTheLoop(PartyRole seat, SimCharacter member, float now)
    {
        var spot = SpotAfterTheLoop(seat, now);
        var from = Flat(member.Position);
        Go(member, now is >= WaveCannonFrom or < GroupsSplitFrom ? RoundTheRing(from, spot) : spot,
            RunsWithTheMissile(seat, now) || Vector2.Distance(from, spot) > SprintsFrom ? AiManager.SprintSpeed : AiManager.RunSpeed);
    }

    private void InvulnerabilityFor(PartyRole seat, JobId whenItsJobHasNone)
    {
        if (Living(seat) is { } tank) TankPresses.Invulnerability(tank, whenItsJobHasNone);
    }

    private void PlaceEveryone()
    {
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            var spot = state.StartsWith == TopP1OmegaPart.ProgramLoop
                ? AtC(seat)
                : SpotAfterTheLoop(seat, clock.StartsAt);
            member.StopMoving();
            member.SetPosition(new Placement(Lift(spot), 0f).Face(Vector3.Zero));
        }
    }

    private SimCharacter? Living(PartyRole seat) => world.Party.Get(seat) is { } member && member.IsAlive() ? member : null;

    private static Vector2 RoundTheRing(Vector2 from, Vector2 to)
    {
        const float step = 40f;
        if (from.Length() < 0.5f || to.Length() < 0.5f) return to;
        var gap = Delta(Bearing(from), Bearing(to));
        if (MathF.Abs(gap) <= step) return to;
        var radius = from.Length() + (to.Length() - from.Length()) * step / MathF.Abs(gap);
        return Polar(radius, Bearing(from) + MathF.Sign(gap) * step);
    }

    private static void Go(SimCharacter member, Vector2 spot, float speed)
    {
        var heading = member.MoveDestination is { } dest ? Flat(dest) : Flat(member.Position);
        if (Vector2.Distance(heading, spot) < 0.2f) return;
        if (Vector2.Distance(Flat(member.Position), spot) < 0.15f) return;
        if (speed > AiManager.RunSpeed && member is ISimPartyMember partyMember)
            partyMember.UseAction(JobActions.Sprint);
        member.MoveTo(Lift(spot), speed);
    }

    private static int Rank(PartyRole seat) => Priority.ToList().IndexOf(seat);

    public static Vector2 Polar(float radius, float bearing)
    {
        var rad = bearing * MathF.PI / 180f;
        return new Vector2(radius * MathF.Sin(rad), -radius * MathF.Cos(rad));
    }

    private static Vector2 Polar((float R, float Bearing) spot) => Polar(spot.R, spot.Bearing);

    private static float Bearing(Vector2 v) => Norm(MathF.Atan2(v.X, -v.Y) * 180f / MathF.PI);

    private static float Delta(float from, float to) => ((to - from) % 360f + 540f) % 360f - 180f;

    private static float Norm(float degrees) => ((degrees % 360f) + 360f) % 360f;

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);
}
