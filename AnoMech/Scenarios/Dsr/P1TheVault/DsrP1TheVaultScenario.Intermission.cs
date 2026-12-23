using static AnoMech.Scenarios.Dsr.P1TheVault.DsrP1Constants;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

// From the knights' reappearance to Charibert's leave: the Planar Prison with his Brightwings, and beside it Haurchefant
// under Ser Zephirin's spear, whose shockwaves are all of it that reaches the party.
public sealed partial class DsrP1TheVaultScenario
{
    private void Intermission()
    {
        const float prison = DsrP1TheVaultParts.PlanarPrison;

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
        });
        clock.Add(prison - 1.29f, () => DsrKnights.Grinnaux.Says(P1Yell.ThisEndsHere));

        DsrPlanarPrison.Play(world, clock, prison, () => grinnaux);
        brightwings.Play(clock, prison, () => charibert, () => adelphel);
        new DsrHaurchefant(world).Play(clock, prison, zephirinComes: -2.62f, haurchefantComes: 6.77f);
        clock.Add(prison + 0.45f, () =>
        {
            charibert?.SetTargetable(true);
            charibert?.SetVisibleInEnemyList(true);
        });
        clock.Add(prison + 2.98f, () => DsrKnights.Charibert.Says(P1Yell.AndNowTheFinalCurtain));

        clock.Add(prison + 33.09f, () =>
        {
            DsrKnights.Leaves(world, grinnaux);
            DsrKnights.Leaves(world, adelphel);
        });
        clock.Add(prison + 38.09f, () => Vanishes(charibert));
        clock.Add(prison + 38.18f, () => DsrKnights.Leaves(world, charibert));
    }
}
