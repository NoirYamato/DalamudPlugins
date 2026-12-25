using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea;

// The Gelid Gaol the ice leaves round a tornado it froze, on the tornado's own centre: seen, untargetable and off the
// enemy list, from its standing until it fades after Propeller Wind (P2Duration.GelidGaolFadesAfterTheWind). One a run.
// While it stands it hides players from Cruise Chaser as Propeller Wind goes off.
public sealed class TeaP2GelidGaol(SimWorld world)
{
    internal const string SeenByCruiseChaser = "Seen by Cruise Chaser as Propeller Wind went off: only the Gelid Gaol hides you from it";

    public SimEnemy? Enemy { get; private set; }

    // Its centre, from its standing on.
    public Vector3? StandsOn { get; private set; }

    // From its fade after Propeller Wind on.
    public bool Left { get; private set; }

    public bool Stands => StandsOn is not null && !Left;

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

    // It fades, and hides nobody from then on.
    public void Leave()
    {
        if (!Stands) return;
        Left = true;
        Enemy?.FadeOut();
    }

    // Whether it hides `member` from someone whose centre stands on `from`, R being P2Geometry.GelidGaolShadow and d how
    // far its centre lies from `from`: everyone while d is R or less, since every sight line from there starts inside
    // it; beyond that, whoever stands farther from `from` than its centre, within asin(R / d) of its bearing. Nobody
    // while it does not stand.
    public bool HiddenFrom(Vector3 from, Vector3 member)
    {
        if (!Stands || StandsOn is not { } centre) return false;
        var toTheGaol = new Vector2(centre.X - from.X, centre.Z - from.Z);
        var apart = toTheGaol.Length();
        if (apart <= P2Geometry.GelidGaolShadow) return true;
        var toTheMember = new Vector2(member.X - from.X, member.Z - from.Z);
        var reach = toTheMember.Length();
        if (reach <= apart) return false;
        var halfAngle = MathF.Asin(P2Geometry.GelidGaolShadow / apart);
        return Vector2.Dot(toTheGaol / apart, toTheMember / reach) >= MathF.Cos(halfAngle);
    }
}
