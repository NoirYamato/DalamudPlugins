using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Actions = AnoMech.Scenarios.Tea.TeaP2Actions;

namespace AnoMech.Scenarios.Tea;

// One of the phase's Liquid Rages: a tornado on no water, which kills nobody who enters it, and the bots' way round it.
// From its first check, P2Duration.TornadoFirstChecksAfterTheWave after the wave that raised it, and every
// P2Duration.TornadoChecksEvery while it stands unfrozen, it tethers the nearest living player within
// P2Geometry.TornadoReach of its centre, and P2Duration.DrainageAfterItsTether later its Drainage kills that player and
// everyone within P2Geometry.DrainageReach of it, short of a tank's invulnerability (UNVERIFIED: everyone it was seen to
// hit died); one who died first takes nobody with it. Whom it spares it throws P2Rules.DrainageKnockback straight away
// from the tornado, a human short of its own anti-knockback and no bot (TeaParty.Thrown). It schedules nothing and
// compares the run's clock with its next check: its owner ticks it while the fight plays, so a run whose timeline has
// ended isn't kept going by it. UNVERIFIED: that a freeze stops a Drainage already tethered.
public sealed class TeaP2Tornado
{
    internal const string DrainedByATornado =
        "Drained by a Liquid Rage: from a few seconds after it rises, the tornado tethers the nearest player within its reach, again and again while it stands, and Drainage kills that player";
    internal const string InATornadosDrainage =
        "Stood near a player a Liquid Rage drained: Drainage hits everyone within 6 y of the player its tornado tethered";

    private readonly SimWorld world;
    private readonly TeaPresses presses;
    private readonly float firstCheckAt;
    private float nextCheckAt;
    private (SimCharacter Seat, SimTether Tether, float At)? pending;

    // `firstCheckAt` on the run's clock.
    public TeaP2Tornado(SimWorld world, TeaPresses presses, Vector3 centre, float firstCheckAt)
    {
        this.world = world;
        this.presses = presses;
        this.firstCheckAt = nextCheckAt = firstCheckAt;
        Rage = new TeaLiquidRage(world, centre, P2Geometry.TornadoReach);
    }

    public TeaLiquidRage Rage { get; }

    public Vector3 Centre => Rage.Centre;

    public bool Frozen { get; private set; }

    public bool Gone { get; private set; }

    // From its first check until it is frozen or gone.
    public bool Checks => !Frozen && !Gone && world.Events.Elapsed >= firstCheckAt;

    // When it next looks for a player to tether, on the run's clock: what a later start hands over.
    internal float NextCheckAt => nextCheckAt;

    // From a check's tether to its Drainage.
    public SimCharacter? Tethered => pending?.Seat;

    // It checks no more and casts nothing, and stands.
    public void Freeze()
    {
        Frozen = true;
        DropTheTether();
    }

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
        if (pending is { } due && now >= due.At) Drain(due.Seat);
        if (now < nextCheckAt) return;
        TetherTheNearest(nextCheckAt);
        nextCheckAt += P2Duration.TornadoChecksEvery;
    }

    private void TetherTheNearest(float checkedAt)
    {
        if (Rage.Enemy is not { } tornado) return;
        var nearest = world.Party.ActiveMembers()
            .Where(member => TeaParty.Apart(member.Position, Centre) <= P2Geometry.TornadoReach)
            .MinBy(member => TeaParty.Apart(member.Position, Centre));
        if (nearest is null) return;
        pending = (nearest, world.Tether(tornado, nearest, TeaP1Constants.P1TetherId.Drainage), checkedAt + P2Duration.DrainageAfterItsTether);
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
