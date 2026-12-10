using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP2Actions;

namespace AnoMech.Scenarios.Tea;

// One of the phase's Liquid Rages: a tornado on no water, which kills nobody who enters it, and the bots' way round it,
// P2Geometry.BotsKeepOutOfATornado and a little more.
// From its first check, P2Duration.TornadoFirstChecksAfterTheWave after the wave that raised it, while it stands
// unfrozen, it tethers the nearest living player within P2Geometry.TornadoReach of its centre: one in its reach as a
// check falls due at that moment, and with nobody there whoever comes in first, as soon as one does; after each tether
// it checks again P2Duration.TornadoChecksEvery later. P2Duration.DrainageAfterItsTether after a tether its Drainage
// kills that player and everyone within P2Geometry.DrainageReach of it, short of a tank's invulnerability
// (UNVERIFIED for a tank: one was seen to live through it); one who died first takes nobody with it. Whom it spares it
// throws P2Rules.DrainageKnockback straight away from the tornado, a human short of its own anti-knockback and no bot
// (TeaParty.Thrown). One its owner has left standing, which the ice did not freeze or Flarethrower did not burn, floods
// the arena P2Duration.TornadoFloodsAfterItsWave after its wave unless it is frozen or gone by then: Severe Contamination,
// which kills everyone, once, the sim's stand-in for the party falling to it. It schedules nothing and compares the
// run's clock with its next check and its flood: its owner ticks it while the fight plays, so a run whose timeline has
// ended isn't kept going by it. UNVERIFIED: that a freeze stops a Drainage already tethered.
public sealed class TeaP2Tornado
{
    internal const string DrainedByATornado =
        "Drained by a Liquid Rage: from a few seconds after it rises, the tornado tethers the nearest player within its reach, again and again while it stands, and Drainage kills that player";
    internal const string InATornadosDrainage =
        "Stood near a player a Liquid Rage drained: Drainage hits everyone within 6.5 y of the player its tornado tethered";

    private readonly SimWorld world;
    private readonly TeaPresses presses;
    private float nextCheckAt;
    // Its check at nextCheckAt found nobody in its reach, so it looks every frame until somebody comes in.
    private bool looking;
    private (SimCharacter Seat, SimTether Tether, float At)? pending;
    private string? floodsBecause;

    // `wentOffAt`, the wave that raised it, on the run's clock.
    public TeaP2Tornado(SimWorld world, TeaPresses presses, Vector3 centre, float wentOffAt)
    {
        this.world = world;
        this.presses = presses;
        FirstChecksAt = nextCheckAt = wentOffAt + P2Duration.TornadoFirstChecksAfterTheWave;
        FloodsAt = wentOffAt + P2Duration.TornadoFloodsAfterItsWave;
        Rage = new TeaLiquidRage(world, centre, P2Geometry.BotsKeepOutOfATornado);
    }

    public TeaLiquidRage Rage { get; }

    public Vector3 Centre => Rage.Centre;

    public bool Frozen { get; private set; }

    public bool Gone { get; private set; }

    // When its checks begin, on the run's clock, frozen or not.
    public float FirstChecksAt { get; }

    // When it floods the arena, on the run's clock, if it has been left standing.
    public float FloodsAt { get; }

    public bool Flooded { get; private set; }

    // When it next looks for a player to tether, on the run's clock, now while it looks every frame: what a later start
    // hands over.
    internal float NextCheckAt => MathF.Max(nextCheckAt, world.Events.Elapsed);

    // From a check's tether to its Drainage.
    public SimCharacter? Tethered => pending?.Seat;

    // It checks no more and casts nothing, and stands.
    public void Freeze()
    {
        Frozen = true;
        DropTheTether();
    }

    // What should have stopped it has gone by: unless it is frozen or gone by FloodsAt, it floods the arena then, its
    // deaths given `because`, the first one it was left with.
    public void LeftStanding(string because) => floodsBecause ??= because;

    // It checks no more and goes, and the bots no longer walk round it.
    public void Leave()
    {
        if (Gone) return;
        Gone = true;
        DropTheTether();
        Rage.Leave();
    }

    internal void Tick()
    {
        if (Frozen || Gone) return;
        var now = world.Events.Elapsed;
        if (floodsBecause is { } because && !Flooded && now >= FloodsAt) Flood(because);
        if (pending is { } due && now >= due.At) Drain(due.Seat);
        if (now < nextCheckAt) return;
        var at = looking ? now : nextCheckAt;
        looking = !TetherTheNearest(at);
        if (!looking) nextCheckAt = at + P2Duration.TornadoChecksEvery;
    }

    private void Flood(string because)
    {
        Flooded = true;
        Rage.Enemy?.Cast(Actions.SevereContamination);
        world.Party.WipeAllPlayers(P2ActionId.SevereContamination, because);
    }

    // Whether it found someone to tether.
    private bool TetherTheNearest(float checkedAt)
    {
        if (Rage.Enemy is not { } tornado) return false;
        var nearest = world.Party.ActiveMembers()
            .Where(member => TeaParty.Apart(member.Position, Centre) <= P2Geometry.TornadoReach)
            .MinBy(member => TeaParty.Apart(member.Position, Centre));
        if (nearest is null) return false;
        pending = (nearest, world.Tether(tornado, nearest, TeaP1Constants.P1TetherId.Drainage), checkedAt + P2Duration.DrainageAfterItsTether);
        return true;
    }

    private void Drain(SimCharacter seat)
    {
        DropTheTether();
        if (!seat.IsAlive() || Rage.Enemy is not { } tornado) return;
        tornado.Cast(Actions.Drainage, seat);
        var verdicts = new Verdicts();
        var thrown = new List<(SimCharacter Member, float Distance)>();
        foreach (var member in world.Party.ActiveMembers().OrderBy(member => ReferenceEquals(member, seat) ? 0 : 1).ToList())
        {
            var itsOwn = ReferenceEquals(member, seat);
            if (!itsOwn && TeaParty.Apart(member.Position, seat.Position) > P2Geometry.DrainageReach) continue;
            if (!TeaParty.Invulnerable(member)) verdicts.Kill(member, P2ActionId.Drainage, itsOwn ? DrainedByATornado : InATornadosDrainage);
            else if (TeaParty.Thrown(world.Party, presses, member, P2Rules.DrainageKnockback) is { } distance) thrown.Add((member, distance));
        }
        verdicts.Deal();
        foreach (var (member, distance) in thrown) member.Push(tornado.Position, distance, distance / P2Rules.DrainageKnockbackSpeed);
    }

    private void DropTheTether()
    {
        pending?.Tether.Despawn();
        pending = null;
    }
}
