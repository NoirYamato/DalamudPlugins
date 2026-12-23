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
        DsrPlanarPrison.TheKnightsComeAndGo(world, clock, prison, () => grinnaux, () => charibert, () => adelphel);
        DsrPlanarPrison.Play(world, clock, prison, () => grinnaux);
        brightwings.Play(clock, prison, () => charibert, () => adelphel);
        new DsrHaurchefant(world).Play(clock, prison, zephirinComes: -2.62f, haurchefantComes: 6.77f);
    }
}
