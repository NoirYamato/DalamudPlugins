using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP2Constants;

namespace AnoMech.Scenarios.Top.P2OmegaMF;

public sealed partial class TopP2OmegaMFScenario
{
    // UNVERIFIED: when Omega-M's base falls is the party's doing; the sim's pick lies among the logs'.
    internal const float OmegaMFalls = 139.16f;

    // The clones a run spawns from Limitless Synergy on, carried through the closures of the steps that use them.
    private sealed class LimitlessSynergyClones
    {
        public SimEnemy? BladedanceM, BladedanceF, Arrow, Shield, Meteor, CosmoMemoryM, CosmoMemoryF, OpticalUnit;
    }

    // From Party Synergy's end: both Omegas on the tanks, Limitless Synergy's clones, Optimized Passage of Arms,
    // Bladedance, Sagittarius Arrow, the meteors, Beyond Defense and Pile Pitch, Omega-F's base leaving, and Cosmo
    // Memory, to Omega-M's base leaving. When it leaves is the party's doing, the sim's pick.
    private void LimitlessSynergyIntoCosmoMemory(TopP2OmegaMFState state)
    {
        var clones = new LimitlessSynergyClones();

        At(TopP2OmegaMFParts.PartySynergyEnds, TakeTheTanks);
        At(65.20f, () => SwingAtTheTarget(omegaF, P2ActionId.SwingInMForm));
        At(66.17f, () => SwingAtTheTarget(omegaM, P2ActionId.SwingInFForm));
        At(68.25f, () => SwingAtTheTarget(omegaF, P2ActionId.SwingInMForm));
        At(69.21f, () => SwingAtTheTarget(omegaM, P2ActionId.SwingInFForm));
        At(71.22f, () => SwingAtTheTarget(omegaF, P2ActionId.SwingInMForm));
        At(72.25f, () => SwingAtTheTarget(omegaM, P2ActionId.SwingInFForm));
        At(72.33f, () => omegaF?.Cast(P2ActionId.SyntheticShield, animationLock: 0.2f));
        At(73.28f, () => omegaF?.SetModeAttributeFlags(P2ModeAttributeFlags.Shield));
        At(75.28f, () => SwingAtTheTarget(omegaM, P2ActionId.SwingInFForm));
        At(77.42f, () => RaiseTheShield(omegaF));
        At(78.29f, () => OnceThere(omegaM, them =>
            them.BattleTalk(P2BattleTalkId.ImprobablePerformance, 6000, shownAs: BNpcNameId.OmegaF)));
        At(78.31f, () => SwingAtTheTarget(omegaM, P2ActionId.SwingInFForm));
        At(78.40f, () =>
        {
            clones.BladedanceM = SpawnClone(BNpcBaseId.OmegaMClone, OnTheRingFacingTheMiddle(state.BladedanceMBearing));
            clones.BladedanceF = SpawnClone(BNpcBaseId.OmegaFClone, OnTheRingFacingTheMiddle(state.BladedanceFBearing));
            clones.Arrow = SpawnClone(BNpcBaseId.OmegaMClone, OnTheRingFacingTheMiddle(state.ArrowBearing));
            clones.Shield = SpawnClone(BNpcBaseId.OmegaMClone, OnTheRingFacingTheMiddle(state.ShieldBearing));
            clones.Meteor = SpawnClone(BNpcBaseId.OmegaFClone, OnTheRingFacingTheMiddle(state.MeteorBearing));
        });
        At(78.60f, () => omegaF?.Cast(P2ActionId.LimitlessSynergyOfF, animationLock: 0.2f));
        At(78.60f, () => omegaM?.Cast(P2ActionId.LimitlessSynergyOfM, animationLock: 0.2f));
        At(83.58f, TakeThePacketFiltersOff);
        At(86.66f, () => world.Map.AddEffect(P2MapEffect.AsTheClonesComeIn, P2MapEffect.Index));
        At(86.75f, TheOmegasTakeTheirPlaces);
        At(86.75f, () =>
        {
            foreach (var clone in new[] { clones.BladedanceM, clones.BladedanceF, clones.Arrow, clones.Shield, clones.Meteor })
                Warps.Play(world, clone, ActionTimelineId.WarpEnd);
        });
        At(88.53f, () => omegaM?.AddStatus(P2StatusId.Invincibility));
        At(88.60f, () => omegaF?.Cast(P2ActionId.PassageOfArms, animationLock: 0.2f));
        At(88.62f, LaserShowersBar);
        At(88.81f, () =>
        {
            state.TetherOfM = world.Tether(clones.BladedanceM,
                End.Passable(world.Party.Get(state.BladedanceHolders[0])), P2TetherId.Bladedance);
            state.TetherOfF = world.Tether(clones.BladedanceF,
                End.Passable(world.Party.Get(state.BladedanceHolders[1])), P2TetherId.Bladedance);
        });
        At(88.90f, () => clones.BladedanceM?.Cast(P2ActionId.BladedanceM, animationLock: 0.2f));
        At(88.90f, () => clones.BladedanceF?.Cast(P2ActionId.BladedanceF, animationLock: 0.2f));
        At(88.91f, () => clones.Shield?.Cast(P2ActionId.SyntheticShield, animationLock: 0.2f));
        At(88.99f, () => AimTheArrow(clones.Arrow, state));
        At(89.89f, () => clones.Shield?.SetModeAttributeFlags(P2ModeAttributeFlags.Shield));
        At(90.02f, () =>
        {
            omegaF?.SetModelState(P2ModelState.Bladedance);
            omegaF?.AddStatusParam(P2StatusId.Unknown95D, Unknown95DParam);
        });
        At(94.02f, () => RaiseTheShield(clones.Shield));
        At(97.03f, () =>
        {
            BladedanceAtItsHolder(clones.BladedanceM, state.TetherOfM);
            BladedanceAtItsHolder(clones.BladedanceF, state.TetherOfF);
            clones.BladedanceM?.Cast(P2ActionId.BladedanceShowM, animationLock: 2.1f);
            clones.BladedanceF?.Cast(P2ActionId.BladedanceShowF, animationLock: 2.1f);
        });
        At(102.13f, () => Warps.OutAndAway(world, clones.BladedanceM));
        At(102.13f, () => Warps.OutAndAway(world, clones.BladedanceF));
        At(102.86f, () =>
        {
            foreach (var role in state.MeteorTargets)
            {
                if (world.Party.Get(role) is not { } marked || !marked.IsAlive()) continue;
                marked.AttachLockonVfx(P2LockonId.Meteor);
                marked.AddStatus(P2StatusId.Prey, P2Duration.MeteorMarker);
            }
        });
        At(102.95f, () => clones.Meteor?.Cast(P2ActionId.OptimizedMeteor, animationLock: 0.2f));
        At(103.07f, () => clones.Shield?.Cast(ActionId.BeyondDefense, animationLock: 0.2f));
        At(107.15f, () => Warps.OutAndAway(world, clones.Arrow));
        At(107.70f, () =>
        {
            clones.CosmoMemoryM = SpawnClone(BNpcBaseId.OmegaMClone, new Placement(
                new Vector3(-P2Geometry.CosmoMemoryClonesAside, 0f, -P2Geometry.CosmoMemoryClonesNorth), 0f));
            clones.CosmoMemoryF = SpawnClone(BNpcBaseId.OmegaFClone, new Placement(
                new Vector3(P2Geometry.CosmoMemoryClonesAside, 0f, -P2Geometry.CosmoMemoryClonesNorth), 0f));
        });
        At(108.16f, () => BeyondDefense(clones.Shield, state.BeyondDefenseOnTheFarther));
        At(109.73f, () => Warps.Play(world, clones.CosmoMemoryM, ActionTimelineId.WarpEnd));
        At(109.78f, () => Warps.Play(world, clones.CosmoMemoryF, ActionTimelineId.WarpEnd));
        At(111.01f, () =>
        {
            foreach (var role in state.MeteorTargets)
                if (world.Party.Get(role) is { } marked && marked.IsAlive())
                    clones.Meteor?.CastFromHelper(TopP2Actions.OptimizedMeteorHit, marked);
        });
        At(111.31f, () =>
        {
            if (clones.Shield is { } shield && OneOfTheTwoClosest(shield, state.PilePitchOnTheFarther) is { } target)
                shield.Cast(TopActions.PilePitch, target);
        });
        At(113.59f, () =>
        {
            omegaF?.SetTargetable(false);
            omegaM?.RemoveStatus(P2StatusId.Invincibility);
        });
        At(113.68f, () =>
        {
            omegaF?.Cast(P2ActionId.OmegaFLeaves, animationLock: 0.2f);
            omegaF?.RemoveStatus(P2StatusId.Unknown95D);
        });
        At(114.45f, () => Warps.OutAndAway(world, clones.Shield));
        At(114.66f, () => omegaF?.CastFromHelper(ActionId.SuperfluidAnimationM, animationLock: 2.1f));
        At(114.75f, () =>
        {
            omegaF?.SetModelState(P2ModelState.OmegaMSuperfluid);
            omegaF?.RemoveStatus(StatusId.OmegaM_D7E);
            omegaF?.AddStatus(StatusId.Superfluid, stacks: SuperfluidParam, overrideStacks: true);
        });
        At(114.86f, () => world.Map.AddEffect(P2MapEffect.AsCosmoMemoryCasts, P2MapEffect.Index));
        At(114.95f, () => clones.CosmoMemoryM?.Cast(P2ActionId.CosmoMemoryM, animationLock: 0.2f));
        At(114.95f, () => clones.CosmoMemoryF?.Cast(P2ActionId.CosmoMemoryF, animationLock: 0.2f));
        At(115.73f, () => omegaF?.Cast(P2ActionId.OmegaFAside, animationLock: 0.2f));
        At(116.01f, () => Warps.OutAndAway(world, clones.Meteor));
        At(116.27f, () => omegaF?.SetModelState(P2ModelState.Rest));
        At(118.00f, () => clones.OpticalUnit = SpawnTheOpticalUnit());
        At(119.93f, () => world.Map.AddEffect(P2MapEffect.AsCosmoMemoryHits, P2MapEffect.Index));
        At(120.02f, () => clones.OpticalUnit?.Cast(TopP2Actions.CosmoMemoryHit));
        At(123.09f, () => Warps.OutAndAway(world, clones.CosmoMemoryM));
        At(123.09f, () => Warps.OutAndAway(world, clones.CosmoMemoryF));

        At(OmegaMFalls, () =>
        {
            omegaM?.SetTargetable(false);
            omegaM?.Casting.Cancel(CastCancelReason.Interrupted);
        });
        At(OmegaMFalls + 0.09f, () => omegaM?.Cast(P2ActionId.OmegaMLeaves, animationLock: 0.2f));
        At(OmegaMFalls + 1.57f, () => omegaM?.CastFromHelper(ActionId.SuperfluidAnimationF, animationLock: 2.1f));
        At(OmegaMFalls + 1.75f, () =>
        {
            omegaM?.SetModelState(P2ModelState.OmegaFSuperfluid);
            omegaM?.RemoveStatus(StatusId.OmegaF);
            omegaM?.AddStatus(StatusId.Superfluid, stacks: SuperfluidParam, overrideStacks: true);
        });
        At(OmegaMFalls + 2.15f, () => omegaM?.Cast(P2ActionId.OmegaMAside, animationLock: 0.2f));
        At(OmegaMFalls + 2.78f, () => omegaM?.SetModelState(P2ModelState.Rest));
    }

    // Each tank keeps the form it held before, whose Packet Filter it is: Omega-F's base, now in Omega-M's, walks after
    // the main tank, and Omega-M's base, now in Omega-F's, holds still on the off tank.
    private void TakeTheTanks()
    {
        omegaM?.SetTarget(world.Party.Get(PartyRole.OffTank), follow: false);
        omegaF?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: true);
    }

    // Model state first, then the raised shield's flags, then the shield's own.
    private static void RaiseTheShield(SimEnemy? omega)
    {
        omega?.SetModelState(P2ModelState.Shielded);
        omega?.SetModeAttributeFlags(P2ModeAttributeFlags.ShieldRaised);
        omega?.SetModeAttributeFlags(P2ModeAttributeFlags.Shield);
    }

    // Both let go of their tanks and face south: Omega-F's base, in Omega-M's form, onto the middle for Passage of Arms,
    // and Omega-M's base, in Omega-F's, north of it, behind the shield.
    private void TheOmegasTakeTheirPlaces()
    {
        foreach (var omega in new[] { omegaM, omegaF })
        {
            if (omega is null) continue;
            omega.Follow(null);
            omega.SetTarget(null, follow: false);
            omega.KeepFacing(null);
            omega.StopMoving();
        }
        if (omegaF is { } f)
        {
            f.Cast(P2ActionId.OmegaFMoves, Vector3.Zero, animationLock: 0.2f);
            f.SetPosition(new Placement(Vector3.Zero, 0f));
        }
        if (omegaM is { } m)
        {
            m.Cast(P2ActionId.OmegaMMoves, animationLock: 0.2f);
            m.SetPosition(new Placement(new Vector3(0f, 0f, -P2Geometry.OmegaMStandsNorth), 0f));
        }
    }

    // Laser Shower's enrage isn't played: its bar only shows, and is cut as Omega-M's base leaves.
    private void LaserShowersBar()
    {
        if (omegaM is not { } boss) return;
        boss.Casting.NativeCast(P2ActionId.LaserShower, ActionType.Action, 0f, P2Duration.LaserShowersBar,
            interruptible: false, rotation: boss.Rotation, targetId: boss.GameObjectId);
    }

    // As its bar starts it takes its line from its clone to where one player stands then, and keeps it.
    private void AimTheArrow(SimEnemy? archer, TopP2OmegaMFState state)
    {
        if (archer is null) return;
        var at = state.ArrowGoesAt.Select(world.Party.Get).OfType<SimCharacter>().FirstOrDefault(member => member.IsAlive());
        var line = at is null ? archer.Placement() : archer.Placement().Face(at.Position);
        state.ArrowLine = line;
        archer.Cast(TopP2Actions.SagittariusArrow(line.Rotation - archer.Rotation));
    }

    // Each clone cleaves at whoever holds its tether as it goes off, from a helper on the clone facing the holder.
    private static void BladedanceAtItsHolder(SimEnemy? clone, SimTether? tether)
    {
        if (tether is null) return;
        if (clone is not null && tether.IsActive && tether.B is { } holder && holder.IsAlive())
            clone.CastFromHelper(TopP2Actions.BladedanceHit, holder,
                at: new Placement(clone.Position, 0f).Face(holder.Position));
        tether.Despawn();
    }

    // The shield clone jumps onto one of the two players closest to it and lands short of where that player stood.
    private void BeyondDefense(SimEnemy? shield, bool onTheFarther)
    {
        if (shield is null) return;
        if (OneOfTheTwoClosest(shield, onTheFarther) is not { } target) return;
        var from = shield.Position;
        var toward = target.Position - from;
        shield.Cast(TopActions.BeyondDefense, target);
        if (toward.LengthSquared() < 1e-4f) return;
        var lands = target.Position - P2Geometry.ShieldCloneLandsShort * Vector3.Normalize(toward);
        var facing = target.Position;
        world.Events.Add(P2Duration.ShieldCloneLandsAfter, () =>
            shield.SetPosition(new Placement(lands, 0f).Face(facing)));
    }

    private SimCharacter? OneOfTheTwoClosest(SimEnemy shield, bool theFarther)
    {
        var closest = world.Party.Find.ClosestN(shield.Position, 2);
        return theFarther && closest.Count > 1 ? closest[1] : closest.FirstOrDefault();
    }

    private static Placement OnTheRingFacingTheMiddle(float bearingDegrees)
        => new Placement(TopP2OmegaMFState.OnTheRing(bearingDegrees), 0f).Face(Vector3.Zero);

    private SimEnemy? SpawnClone(uint baseId, Placement at)
    {
        var isM = baseId == BNpcBaseId.OmegaMClone;
        return world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId, NameId: isM ? BNpcNameId.OmegaM : BNpcNameId.OmegaF, Level: 90, Targetable: false,
            EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown,
            LayoutId: isM ? BNpcLayoutId.OmegaMClone : BNpcLayoutId.OmegaFClone,
            InitialModeAttributeFlags: OmegaAttack.SpawnAttributeFlags, Placement: at));
    }

    // Cosmo Memory's hit comes from an Optical Unit far north, never seen, as Party Synergy's lasers do.
    private SimEnemy? SpawnTheOpticalUnit() => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.OpticalUnit, NameId: BNpcNameId.OpticalUnit, Level: 90, Targetable: false,
        EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.OpticalUnit,
        Placement: new Placement(new Vector3(0f, 0f, -P2Geometry.OpticalUnitNorth), 0f)));
}
