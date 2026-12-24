using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// The Vodoriga Minion a broken window lets in. It goes for the tank and falls to the party, whose damage isn't played.
internal sealed class TfvMinion
{
    private const float ComesAt = 14f;
    private const float TargetableAfter = 6.17f, SetsOffAfter = 7.5f, FirstReachesFrom = 7.25f, SwingsEvery = 3.03f;
    private const float ClawAfterTheFirstSwing = 5.5f, FallsAfter = 18.5f;
    private const float RunsAt = 8.5f, StandsOff = 3.7f;

    private readonly TfvFight fight;
    private readonly float from;
    private SimEnemy? minion;
    private float swingsAt = float.PositiveInfinity;

    public TfvMinion(TfvFight fight, float window)
    {
        this.fight = fight;
        from = fight.Now;
        minion = fight.World.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.VodorigaMinion, NameId: BNpcNameId.VodorigaMinion, Level: Level,
            Placement: new Placement(new Vector2(window, ComesAt).OnTheFloor(), MathF.PI)));
        fight.Clock.Add(from + TargetableAfter, () => minion?.SetTargetable(true));
        fight.Clock.Add(from + FirstReachesFrom, () => swingsAt = fight.Now);
        fight.Clock.Add(from + SetsOffAfter, () =>
        {
            minion?.SetTarget(fight.Tank, follow: false);
            minion?.KeepFacing(fight.Tank);
        });
        fight.Clock.Add(from + FallsAfter, () =>
        {
            minion?.Defeat();
            minion = null;
        });
    }

    public void Tick()
    {
        if (minion is null || fight.Now < from + FirstReachesFrom || fight.Tank is not { } tank) return;
        var (at, target) = (minion.Position.Flat(), tank.Position.Flat());
        var inReach = Vector2.Distance(at, target) <= StandsOff + 0.4f;
        if (inReach && minion.MoveDestination is not null) minion.StopMoving();
        if (!inReach && fight.Now >= from + SetsOffAfter) minion.MoveTo((target + Vector2.Normalize(at - target) * StandsOff).OnTheFloor(), RunsAt);
        if (!inReach || fight.Now < swingsAt) return;
        var first = swingsAt <= from + FirstReachesFrom + 0.01f;
        swingsAt = fight.Now + SwingsEvery;
        minion.Cast(TfvActions.MinionsSwing, tank);
        if (first) fight.Clock.Add(fight.Now + ClawAfterTheFirstSwing, () =>
        {
            if (fight.Tank is { } then) minion?.Cast(TfvActions.BloodyClaw, then);
        });
    }
}
