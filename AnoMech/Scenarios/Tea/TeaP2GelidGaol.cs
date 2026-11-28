using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea;

// The Gelid Gaol the ice leaves round a tornado it froze, on the tornado's own centre: seen, untargetable and off the
// enemy list, from its standing until Gavel clears it. One a run.
public sealed class TeaP2GelidGaol(SimWorld world)
{
    public SimEnemy? Enemy { get; private set; }

    // Its centre, from its standing on.
    public Vector3? StandsOn { get; private set; }

    public void Stand(Vector3 at)
    {
        if (StandsOn is not null) return;
        var centre = new Vector3(at.X, 0f, at.Z);
        StandsOn = centre;
        Enemy = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P2BNpcBaseId.GelidGaol,
            NameId: P2BNpcNameId.GelidGaol,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.Visible,
            Placement: new Placement(centre, 0f)));
    }
}
