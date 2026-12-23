using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea;

// Inception's four Plasmaspheres. Each shows facing its own player, is tethered to it a while, then makes for it at a
// walk, shrinking at each of four steps; whoever living comes within reach of one sets it off where it is. Its blast takes
// in everyone within its 6 y: its own player takes it, and before its first shrink that is a tank buster, a non-tank seat
// dying of it; anyone else in it dies. Two blasts within 12 y of each other set off Electromagnetic Burst, once a run,
// which kills the two who set them off. Where one went off, a zone lies a while that only slows. An orb nobody has set off
// by the end bursts over everyone and kills its own player. A tank under its invulnerability is spared each of these.
// UNVERIFIED, each: that anyone else in a blast dies; that the burst kills only the two who set the blasts off; that an
// invulnerability spares anyone; that a zone only slows; and the reach an orb is set off within.
public sealed class TeaP3Plasmaspheres(TeaP3AlexanderPrime fight)
{
    internal const string CaughtInAnotherPlasmasphere =
        "Caught in another player's Plasmasphere as it went off: each orb's blast is its own player's to take";
    internal const string AnUnshrunkPlasmasphere =
        "Took its Plasmasphere before it had shrunk without being a tank: until its first shrink the blast is a tank buster";
    internal const string BlastsOverlapped =
        "Set off a Plasmasphere within 12 y of where another went off: two blasts overlapping set off Electromagnetic Burst on the two who set them off";
    internal const string LetItsPlasmasphereBurst =
        "Let its Plasmasphere burst: each orb must be set off by its own player before it does";

    private const float ReaimsPast = 0.3f;

    private sealed class Orb(SimEnemy enemy, SimCharacter? holder)
    {
        public SimEnemy Enemy { get; } = enemy;
        public SimCharacter? Holder { get; } = holder;
        public SimTether? Tether { get; set; }
        public bool Homing { get; set; }
        public bool Shrunk { get; set; }
        public bool Spent { get; set; }
    }

    private readonly List<Orb> orbs = [];
    private readonly List<(Vector3 At, SimCharacter SetOffBy)> blasts = [];
    private readonly List<(Vector3 Centre, float Until)> zones = [];
    private readonly HashSet<SimCharacter> slowed = [];

    // Where each blast went off, in order, and who set it off.
    public IReadOnlyList<(Vector3 At, SimCharacter SetOffBy)> Blasts => blasts;

    public bool ElectromagneticBurstWentOff { get; private set; }

    // Each orb's own player, by orb, and the orbs still to go off.
    public IReadOnlyList<SimCharacter?> Holders => orbs.Select(orb => orb.Holder).ToList();
    public IReadOnlyList<SimEnemy> StillUp => orbs.Where(orb => !orb.Spent && orb.Enemy.IsActive).Select(orb => orb.Enemy).ToList();

    // The k-th orb for the k-th seat of `holders`, on its spawn on his side, facing its player.
    public void Show(float at, IReadOnlyList<PartyRole> holders, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            for (var k = 0; k < holders.Count && k < P3Geometry.OrbSpawnsWithHimNorth.Length; k++)
            {
                var holder = fight.World.Party.Get(holders[k]) is { } member && member.IsAlive() ? member : null;
                var spawn = fight.OnHisSide(P3Geometry.OrbSpawnsWithHimNorth[k]);
                var placement = new Placement(spawn, 0f).Face(holder?.Position ?? Vector3.Zero);
                if (fight.World.SpawnEnemy(new EnemySpawnConfig(
                        BNpcBaseId: P3ActorId.PlasmasphereBase,
                        NameId: P3ActorId.PlasmasphereName,
                        Level: TeaConstants.Level,
                        Targetable: false,
                        EnemyList: EnemyListMode.Never,
                        Visibility: SpawnVisibility.Visible,
                        Placement: placement)) is not { } enemy) continue;
                if (holder is not null) enemy.KeepFacing(holder);
                orbs.Add(new Orb(enemy, holder));
            }
        }, file, line);

    public void Tether(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var orb in orbs.Where(orb => orb.Holder is { } holder && holder.IsAlive()))
                orb.Tether = fight.World.Tether(orb.Enemy, orb.Holder, P3TetherId.Plasmasphere);
        }, file, line);

    public void Untether(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            foreach (var orb in orbs)
            {
                orb.Tether?.Despawn();
                orb.Tether = null;
            }
        }, file, line);

    public void Home(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var orb in orbs.Where(orb => !orb.Spent && orb.Holder is { } holder && holder.IsAlive()))
            {
                orb.Homing = true;
                orb.Enemy.KeepFacing(null);
                orb.Enemy.MoveTo(orb.Holder!.Position, P3Geometry.OrbSpeed);
            }
        }, file, line);

    // Each orb still up shrinks a step and stacks a Damage Down.
    public void Shrink(float at, uint step, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            foreach (var orb in orbs.Where(orb => !orb.Spent && orb.Enemy.IsActive))
            {
                orb.Enemy.Activate(0x10u + step);
                orb.Enemy.AddStatus(P3StatusId.DamageDown, P3Duration.OrbDamageDown);
                orb.Shrunk = true;
            }
        }, file, line);

    public void BurstTheRest(float at, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => fight.At(at, () =>
        {
            if (!fight.Played) return;
            var verdicts = new Verdicts();
            foreach (var orb in orbs.Where(orb => !orb.Spent && orb.Enemy.IsActive))
            {
                Spend(orb);
                orb.Enemy.Cast(TeaP3Actions.Burst);
                if (orb.Holder is { } holder && holder.IsAlive() && !TeaParty.Invulnerable(holder))
                    verdicts.Kill(holder, P3ActionId.Burst, LetItsPlasmasphereBurst);
            }
            fight.World.Events.Add(P3Duration.BurstDeathShowsAfter, verdicts.Deal, file, line);
        }, file, line);

    // A later run's: nothing of the last one's orbs holds.
    public void Clear()
    {
        orbs.Clear();
        blasts.Clear();
        zones.Clear();
        slowed.Clear();
        ElectromagneticBurstWentOff = false;
    }

    internal void Tick()
    {
        var now = fight.World.Events.Elapsed;
        SlowWhoeverStandsInAZone(now);
        foreach (var orb in orbs.Where(orb => orb.Homing && !orb.Spent && orb.Enemy.IsActive && !orb.Enemy.PacketSpawnPending).ToList())
        {
            var setOffBy = fight.World.Party.ActiveMembers()
                .Where(member => member.IsAlive() && TeaParty.Apart(member.Position, orb.Enemy.Position) <= P3Geometry.OrbSetOffWithin)
                .MinBy(member => TeaParty.Apart(member.Position, orb.Enemy.Position));
            if (setOffBy is not null)
            {
                GoesOff(orb, setOffBy);
                continue;
            }
            if (orb.Holder is not { } holder || !holder.IsAlive())
            {
                orb.Enemy.StopMoving();
                continue;
            }
            if (orb.Enemy.MoveDestination is not { } heading || TeaParty.Apart(heading, holder.Position) > ReaimsPast)
                orb.Enemy.MoveTo(holder.Position, P3Geometry.OrbSpeed);
        }
    }

    private void GoesOff(Orb orb, SimCharacter setOffBy)
    {
        Spend(orb);
        var at = orb.Enemy.Position with { Y = 0f };
        orb.Enemy.Cast(TeaP3Actions.Aetheroplasm);
        var reach = SheetRange(P3ActionId.Aetheroplasm);
        var verdicts = new Verdicts();
        foreach (var member in fight.World.Party.ActiveMembers().Where(member => member.IsAlive() && TeaParty.Apart(member.Position, at) <= reach).ToList())
        {
            if (TeaParty.Invulnerable(member)) continue;
            if (!ReferenceEquals(member, orb.Holder)) verdicts.Kill(member, P3ActionId.Aetheroplasm, CaughtInAnotherPlasmasphere);
            else if (!orb.Shrunk && !TeaParty.OnATankSeat(member)) verdicts.Kill(member, P3ActionId.Aetheroplasm, AnUnshrunkPlasmasphere);
        }
        fight.World.Events.Add(P3Duration.AetheroplasmDeathShowsAfter, verdicts.Deal);

        if (!ElectromagneticBurstWentOff && blasts.FirstOrDefault(blast => TeaParty.Apart(blast.At, at) < P3Geometry.OrbBlastsOverlapWithin) is { SetOffBy: { } other })
        {
            ElectromagneticBurstWentOff = true;
            fight.World.Events.Add(P3Duration.ElectromagneticBurstAfter, () => ElectromagneticBurst(at, other, setOffBy));
        }
        var order = (uint)blasts.Count;
        blasts.Add((at, setOffBy));
        fight.World.Events.Add(P3Duration.OrbZoneAfterItsBlast, () => LayAZone(at, order));
        fight.World.Events.Add(P3Duration.OrbFallsAfterItsBlast, () => orb.Enemy.Defeat(corpseFadeDelay: P3Duration.OrbCorpseFadesAfter));
    }

    private void ElectromagneticBurst(Vector3 at, SimCharacter first, SimCharacter second)
    {
        if (!fight.Played) return;
        fight.CastFromHelper(TeaP3Actions.ElectromagneticBurst, at: new Placement(at, 0f));
        var verdicts = new Verdicts();
        foreach (var member in new[] { first, second }.Where(member => member.IsAlive() && !TeaParty.Invulnerable(member)))
            verdicts.Kill(member, P3ActionId.ElectromagneticBurst, BlastsOverlapped);
        fight.World.Events.Add(P3Duration.ElectromagneticBurstDeathShowsAfter, verdicts.Deal);
    }

    private void LayAZone(Vector3 at, uint order)
    {
        var zone = fight.World.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = P3EObjId.OrbZone,
            Placement = new Placement(at, 0f),
            EventId = P3EObjId.DirectorEventId,
            EntityId = P3EObjId.OrbZonesEntityId + order,
            TargetableStatus = P3EObjId.PuddleTargetableStatus,
            Arg2 = P3EObjId.OrbZoneArg2 + (order << 16),
        });
        zones.Add((at, fight.World.Events.Elapsed + P3Duration.OrbZoneFadesAfter));
        fight.World.Events.Add(P3Duration.OrbZoneFadesAfter, () => zone?.DirectorEObjMod(P3EObjId.PuddleFades));
        fight.World.Events.Add(P3Duration.OrbZoneGoneAfter, () => zone?.Despawn());
    }

    private void SlowWhoeverStandsInAZone(float now)
    {
        var inside = fight.Played
            ? fight.World.Party.ActiveMembers()
                .Where(member => member.IsAlive() && zones.Any(zone => now < zone.Until && TeaParty.Apart(member.Position, zone.Centre) <= P3Geometry.OrbZoneRadius))
                .ToHashSet()
            : [];
        foreach (var member in slowed.Where(member => !inside.Contains(member)).ToList())
        {
            slowed.Remove(member);
            member.RemoveStatus(P3StatusId.Heavy);
        }
        foreach (var member in inside.Where(slowed.Add)) member.AddStatus(P3StatusId.Heavy, statusParam: P3Rules.OrbZoneSlowsBy);
    }

    private static void Spend(Orb orb)
    {
        orb.Spent = true;
        orb.Enemy.StopMoving();
        orb.Tether?.Despawn();
        orb.Tether = null;
    }

    private static float SheetRange(uint actionId) => Natives.Data.Action(actionId)?.EffectRange ?? 0f;
}
