using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;

namespace AnoMech.Scenarios.Dsr;

// Ser Grinnaux's Planar Prison, as P1's intermission and the rewind cast it: everyone is stunned and pulled to him, then
// held for 33 s in a circle that kills whoever leaves it. Times count from its cast.
public static class DsrPlanarPrison
{
    // Where Grinnaux stands to cast it.
    public static readonly Vector3 Centre = new(-11f, 0f, 0f);
    public static readonly Placement GrinnauxStands = new(Centre, MathF.PI / 2f);

    // UNVERIFIED to better than half a yalm: standing 8.9 and 9.3 y out in game would settle it.
    public const float SafeRadius = 9f;
    public const float Lasts = 33f;

    private const uint PlanarPrisonId = 0x62E1;
    private const uint RingId = 0x63EC;
    private const ushort Stun = 149;
    private const ushort PlanarImprisonment = 2662;
    // Its param is the slow in percent.
    private const ushort PlanarImprisonmentParam = 10;
    private const ushort TetherToGrinnaux = 53;
    private const uint ChainsEObjId = 2012801;

    private const float StunnedAt = 0.39f;
    private const float StunLasts = 1f;
    private const float TetheredAt = 0.4f;
    private const float ImprisonedAt = 0.49f;
    private const float ChainsShowAt = 0.5f;
    private const float ChainsFadeFor = 3f;
    private const float RingStarts = 1.96f;
    private const float RingEnds = 32.97f;
    private const int RingTicks = 88;

    // Whoever stands farther out is pulled to the edge of his hitbox; whoever is nearer stays.
    private const float PulledTo = 4.4f;
    // UNVERIFIED: how long the pull takes; everyone is in before the ring starts.
    private const float PullStarts = 0.58f;
    private const float PullLasts = 1.3f;

    public static readonly EnemyAction PlanarPrison = new(PlanarPrisonId)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.58f },
    };

    public static readonly EnemyAction Ring = new(RingId)
    {
        Cast = new() { AnimationLock = 0.4f },
        Area = new() { Size = SafeRadius },
        Effects = [Instakill()],
        Timing = new() { ImpactDelay = 0.1f },
        DeathExplanation = "left the Planar Prison; stay inside its circle until it goes",
    };

    // The whole prison on the phase's clock, cast at `at`. A run that starts inside it finds everyone shackled already.
    public static void Play(SimWorld world, PhaseClock clock, float at, Func<SimEnemy?> grinnaux)
    {
        var tethers = new List<SimTether>();
        SimEventObject? chains = null;
        clock.Add(at, () => grinnaux()?.Cast(PlanarPrison));
        clock.Add(at + StunnedAt, () =>
        {
            foreach (var member in Living(world)) member.AddStatus(Stun, StunLasts);
        });
        clock.Add(at + TetheredAt, () => Tether(world, grinnaux(), tethers));
        clock.Add(at + ImprisonedAt, () => Imprison(world, Lasts - ImprisonedAt));
        clock.Add(at + ChainsShowAt, () => chains = ShowTheChains(world));
        clock.Add(at + PullStarts, () => Pull(world, grinnaux()?.Position ?? Centre));
        for (var tick = 0; tick < RingTicks; tick++)
            clock.Add(at + RingStarts + tick * (RingEnds - RingStarts) / (RingTicks - 1),
                () => grinnaux()?.CastFromHelper(Ring, at: GrinnauxStands));
        clock.Add(at + Lasts, () =>
        {
            foreach (var tether in tethers) tether.Despawn();
            if (chains is null) return;
            chains.DirectorEObjMod(7);
            world.Events.Add(ChainsFadeFor, chains.Despawn);
        });

        if (clock.Plays(at + ImprisonedAt) || !clock.Plays(at + Lasts)) return;
        world.Events.Add(0f, () =>
        {
            Imprison(world, at + Lasts - clock.StartsAt);
            chains = ShowTheChains(world);
            DsrKnights.OnceThere(world, grinnaux(), () => Tether(world, grinnaux(), tethers));
        });
    }

    // The ring of chains round him that shows how far everyone may go.
    private static SimEventObject? ShowTheChains(SimWorld world) => world.SpawnEventObject(new EventObjectSpawnConfig
    {
        EObjId = ChainsEObjId,
        Placement = GrinnauxStands,
        EventId = DsrConstants.DirectorEventId,
        TargetableStatus = 5,
        Arg2 = 0x50 << 16 | 3,
    });

    private static List<SimCharacter> Living(SimWorld world) => world.Party.ActiveMembers().Where(member => member.IsAlive()).ToList();

    private static void Tether(SimWorld world, SimEnemy? grinnaux, List<SimTether> tethers)
    {
        if (grinnaux is null) return;
        foreach (var member in Living(world)) tethers.Add(world.Tether(member, grinnaux, TetherToGrinnaux));
    }

    private static void Imprison(SimWorld world, float seconds)
    {
        foreach (var member in Living(world)) member.AddStatus(PlanarImprisonment, seconds, PlanarImprisonmentParam);
    }

    private static void Pull(SimWorld world, Vector3 to)
    {
        foreach (var member in Living(world))
        {
            var away = Vector2.Distance(new(member.Position.X, member.Position.Z), new(to.X, to.Z));
            if (away > PulledTo) member.Push(member.Placement().Face(to).Rotation, away - PulledTo, PullLasts);
        }
    }
}
