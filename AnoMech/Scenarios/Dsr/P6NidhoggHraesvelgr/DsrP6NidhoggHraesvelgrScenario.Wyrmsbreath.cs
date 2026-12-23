using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;
using Actions = AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Actions;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

// Wyrmsbreath: three non-tanks on each dragon's tether, a breath down each as the bars are done, and a donut that leaves
// the inner 20 y. A body in one of each comes away clean; in one alone it boils or freezes. The mouths that glow say what
// the tanks get: both, an orb each to share; one, that dragon's breath straight ahead and a blast on the other's tank.
public sealed partial class DsrP6NidhoggHraesvelgrScenario
{
    private const float BarsAfterTethers = 0.09f;
    private const float BreathsAfterTethers = 7.18f;
    private const float BlastAfterBreaths = 0.02f;
    private const float DebuffAfterBreaths = 0.02f;
    private const float DebuffLasts = 10.96f;

    private sealed class BreathTether(SimCharacter member, DsrP6Breath breath)
    {
        public SimCharacter Member => member;
        public DsrP6Breath Breath => breath;
        public SimTether? Shown { get; set; }
    }

    private readonly List<BreathTether> breathTethers = [];
    private readonly HashSet<SimCharacter> inFire = [];
    private readonly HashSet<SimCharacter> inIce = [];
    private readonly HashSet<SimCharacter> deadToABreath = [];

    private void ResetTheBreaths()
    {
        breathTethers.Clear();
        ForgetTheLastBreaths();
    }

    private void ForgetTheLastBreaths()
    {
        inFire.Clear();
        inIce.Clear();
        deadToABreath.Clear();
    }

    private void Wyrmsbreath(int turn, float tethersAt)
    {
        clock.Add(tethersAt, () => TetherTheSix(turn));
        clock.Add(tethersAt + BarsAfterTethers, () =>
        {
            var glow = state.Glow[turn];
            nidhogg?.Cast(glow == DsrP6Glow.Hraesvelgr ? P6ActionId.DreadWyrmsbreath : P6ActionId.DreadWyrmsbreathGlowing, animationLock: 2.8f);
            hraesvelgr?.Cast(glow == DsrP6Glow.Nidhogg ? P6ActionId.GreatWyrmsbreath : P6ActionId.GreatWyrmsbreathGlowing, animationLock: 2.8f);
            hraesvelgr?.CastFromHelper(Actions.SwirlingBlizzard, at: new Placement(Vector3.Zero, 0f));
        });
        clock.Add(tethersAt + BreathsAfterTethers, () =>
        {
            Breathe(turn);
            if (state.Glow[turn] == DsrP6Glow.Both) BothOrbs();
        });
        if (state.Glow[turn] != DsrP6Glow.Both)
            clock.Add(tethersAt + BreathsAfterTethers + BlastAfterBreaths, () => OneGlowsAndTheOtherBlasts(state.Glow[turn]));
    }

    private void TetherTheSix(int turn)
    {
        breathTethers.Clear();
        foreach (var (role, breath) in state.Tethers[turn].OrderBy(tether => tether.Key))
            if (party.Living(role) is { } member) breathTethers.Add(new BreathTether(member, breath));
        StretchTheTethers();
    }

    private SimEnemy? Breather(DsrP6Breath breath) => breath == DsrP6Breath.Fire ? nidhogg : hraesvelgr;

    private static float Between(SimCharacter a, SimCharacter b)
        => Vector2.Distance(new Vector2(a.Position.X, a.Position.Z), new Vector2(b.Position.X, b.Position.Z));

    // Each shows arrows while its holder is too near its dragon, and its own element beyond.
    private void StretchTheTethers()
    {
        foreach (var tether in breathTethers)
        {
            if (Breather(tether.Breath) is not { } dragon || tether.Shown is { IsActive: false }) continue;
            var looks = Between(tether.Member, dragon) < P6Geometry.TetherLongerThan ? P6TetherId.TooShort
                : tether.Breath == DsrP6Breath.Fire ? P6TetherId.Fire
                : P6TetherId.Ice;
            if (tether.Shown?.TetherId == looks) continue;
            var before = tether.Shown;
            tether.Shown = world.Tether(tether.Member, dragon, looks);
            before?.Despawn();
        }
    }

    private void Breathe(int turn)
    {
        ForgetTheLastBreaths();
        var tethers = breathTethers.Where(tether => tether.Member.IsAlive()).ToList();
        foreach (var tether in tethers)
        {
            if (Breather(tether.Breath) is not { } dragon) continue;
            var upClose = Between(tether.Member, dragon) < P6Geometry.TetherKillsUnder;
            dragon.CastFromHelper((tether.Breath, upClose) switch
            {
                (DsrP6Breath.Fire, false) => Actions.FlameBreath,
                (DsrP6Breath.Fire, true) => Actions.FlameBreathUpClose,
                (_, true) => Actions.IceBreathUpClose,
                _ => OathBroken ? Actions.ForswornIceBreath : Actions.IceBreath,
            }, tether.Member);
        }
        foreach (var tether in breathTethers) tether.Shown?.Despawn();
        breathTethers.Clear();
        // Once CountTheBreaths has heard what they hit.
        world.Events.Add(DebuffAfterBreaths, () => BoilOrFreezeWhoeverTookOne(turn));
    }

    private void CountTheBreaths(ActionResolved resolved)
    {
        var struck = resolved.Action.ActionId switch
        {
            P6ActionId.FlameBreath => inFire,
            P6ActionId.IceBreath => inIce,
            _ => null,
        };
        if (struck is null) return;
        struck.UnionWith(resolved.Hits);
        deadToABreath.UnionWith(resolved.Killed);
    }

    private void BoilOrFreezeWhoeverTookOne(int turn)
    {
        var boiling = inFire.Except(inIce).Except(deadToABreath).ToList();
        var freezing = inIce.Except(inFire).Except(deadToABreath).ToList();
        foreach (var member in boiling) member.AddStatus(P6StatusId.Boiling, DebuffLasts).ShownSource = nidhogg?.GameObjectId;
        foreach (var member in freezing) member.AddStatus(P6StatusId.Freezing, DebuffLasts).ShownSource = hraesvelgr?.GameObjectId;
        if (turn == 0 && boiling.Count + freezing.Count > 0)
            world.Fail($"{Seats(boiling.Concat(freezing))}: took one breath alone; each pair stands in one fire and one ice, which cancel");
    }

    private void BothOrbs()
    {
        if (MainTarget(PartyRole.MainTank) is { } nidhoggsTank) nidhogg?.CastFromHelper(Actions.DarkOrb, nidhoggsTank);
        if (MainTarget(PartyRole.OffTank) is { } hraesvelgrsTank) hraesvelgr?.CastFromHelper(OathBroken ? Actions.ForswornHolyOrb : Actions.HolyOrb, hraesvelgrsTank);
    }

    private void OneGlowsAndTheOtherBlasts(DsrP6Glow glow)
    {
        if (glow == DsrP6Glow.Nidhogg)
        {
            nidhogg?.CastFromHelper(Actions.DarkBreath);
            if (MainTarget(PartyRole.OffTank) is { } tank) hraesvelgr?.CastFromHelper(OathBroken ? Actions.ForswornStaggeringBreath : Actions.StaggeringBreathOfHraesvelgr, tank);
        }
        else
        {
            hraesvelgr?.CastFromHelper(Actions.HolyBreath);
            if (MainTarget(PartyRole.MainTank) is { } tank) nidhogg?.CastFromHelper(Actions.StaggeringBreathOfNidhogg, tank);
        }
    }
}
