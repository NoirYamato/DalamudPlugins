using System;
using System.Numerics;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.P1TheVault.DsrP1Constants;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

// From the knights' reappearance to Charibert's leave: the Planar Prison with his Brightwings, and beside it Haurchefant
// under Ser Zephirin's spear, whose shockwaves are all of it that reaches the party.
public sealed partial class DsrP1TheVaultScenario
{
    private const float ShockwavesFrom = 11.81f;
    private const float ShockwavesEvery = 1.069f;
    private const int Shockwaves = 7;

    private void Intermission()
    {
        const float prison = DsrP1TheVaultParts.PlanarPrison;
        SimEnemy? zephirin = null;
        SimEnemy? haurchefant = null;
        SimEnemy? spear = null;

        clock.Add(prison - 2.62f, () => zephirin = DsrKnights.Zephirin.Spawn(world, P1Geometry.ZephirinStands, SpawnVisibility.HiddenUntilShown));
        clock.Add(prison - 2.32f, () =>
        {
            grinnaux?.SetPosition(DsrPlanarPrison.GrinnauxStands);
            charibert?.SetPosition(DsrBrightwings.CharibertStands);
            adelphel?.SetPosition(DsrBrightwings.AdelphelStands);
        });
        clock.Add(prison - 2.23f, () =>
        {
            DsrKnights.WarpIn(world, grinnaux);
            DsrKnights.WarpIn(world, charibert);
            DsrKnights.WarpIn(world, adelphel);
            DsrKnights.Rises(world, zephirin);
        });
        clock.Add(prison - 1.29f, () => DsrKnights.Grinnaux.Says(P1Yell.ThisEndsHere));
        clock.Add(prison - 0.28f, () => spear = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: P1BNpcBaseId.SpearOfTheFury,
            NameId: P1BNpcNameId.SpearOfTheFury, Level: DsrConstants.Level, EnemyList: EnemyListMode.Never, Placement: P1Geometry.SpearStands)));

        DsrPlanarPrison.Play(world, clock, prison, () => grinnaux);
        brightwings.Play(clock, prison, () => charibert, () => adelphel);
        clock.Add(prison, () => zephirin?.Cast(DsrP1Actions.SpearOfTheFury));
        clock.Add(prison + 0.45f, () =>
        {
            charibert?.SetTargetable(true);
            charibert?.SetVisibleInEnemyList(true);
        });
        clock.Add(prison + 2.98f, () => DsrKnights.Charibert.Says(P1Yell.AndNowTheFinalCurtain));

        clock.Add(prison + 6.77f, () => haurchefant = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P1BNpcBaseId.Haurchefant,
            NameId: P1BNpcNameId.Haurchefant,
            Level: DsrConstants.Level,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: P1Geometry.HaurchefantStands,
            IsHostile: false,
            Appearance: HaurchefantLooks)));
        clock.Add(prison + 7.04f, () => haurchefant?.SetModelState(HaurchefantKneels));
        clock.Add(prison + 7.13f, () => haurchefant?.PlayActionTimeline(P1TimelineId.HaurchefantRises));
        clock.Add(prison + 7.17f, () => NpcYells.Say(P1Yell.LookOut, P1BNpcNameId.Haurchefant, "Haurchefant"));
        clock.Add(prison + 9.09f, () => haurchefant?.SetTargetable(true));
        clock.Add(prison + 9.98f, () => DsrKnights.Zephirin.Says(P1Yell.Fall));
        clock.Add(prison + 10.74f, () =>
        {
            haurchefant?.AddStatus(P1StatusId.HaurchefantHolds, statusParam: P1StatusId.HaurchefantHoldsParam);
            haurchefant?.AddStatus(P1StatusId.HpRecoveryDown, 60f);
        });
        clock.Add(prison + 15.42f, () => haurchefant?.AddStatus(P1StatusId.HaurchefantPose, statusParam: P1StatusId.HaurchefantPoseParam));
        clock.Add(prison + 18.62f, () =>
        {
            haurchefant?.RemoveStatus(P1StatusId.HaurchefantPose);
            haurchefant?.RemoveStatus(P1StatusId.HaurchefantHolds);
            haurchefant?.RemoveStatus(P1StatusId.HpRecoveryDown);
            haurchefant?.AddStatus(P1StatusId.HaurchefantFalls, statusParam: P1StatusId.HaurchefantFallsParam);
        });
        clock.Add(prison + 20.63f, () => haurchefant?.SetTargetable(false));
        clock.Add(prison + 24.5f, () => haurchefant?.FadeOut());

        for (var i = 0; i < Shockwaves; i++)
            clock.Add(prison + ShockwavesFrom + i * ShockwavesEvery, () => spear?.Cast(DsrP1Actions.Shockwave));
        clock.Add(prison + 23.4f, () => spear?.FadeOut());

        clock.Add(prison + 33.09f, () =>
        {
            foreach (var knight in new[] { grinnaux, adelphel, zephirin }) DsrKnights.Leaves(world, knight);
        });
        clock.Add(prison + 38.09f, () => Vanishes(charibert));
        clock.Add(prison + 38.18f, () => DsrKnights.Leaves(world, charibert));
    }
}
