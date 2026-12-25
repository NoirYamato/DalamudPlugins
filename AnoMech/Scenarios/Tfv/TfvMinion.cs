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
    private const float ClawAfter = 14.4f, FallsAfter = 16.8f;
    private const float RunsAt = 8.5f, StandsOff = 3.7f;

    private readonly TfvFight fight;
    private readonly float from;
    private SimEnemy? minion;
    private float swingsAt;

    // A run that starts after it came finds it beside the tank.
    public TfvMinion(TfvFight fight, float window, float came)
    {
        (this.fight, from) = (fight, came);
        var at = new Vector2(window, ComesAt);
        if (fight.Now > from + SetsOffAfter && fight.Tank is { } tank) at = Beside(tank.Position.Flat(), at);
        minion = fight.World.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.VodorigaMinion, NameId: BNpcNameId.VodorigaMinion, Level: Level,
            Targetable: fight.Now >= from + TargetableAfter, Placement: new Placement(at.OnTheFloor(), MathF.PI)));
        for (swingsAt = from + FirstReachesFrom; swingsAt < fight.Now;) swingsAt += SwingsEvery;
        fight.Clock.Add(from + TargetableAfter, () => minion?.SetTargetable(true));
        fight.Clock.Since(from + SetsOffAfter, () =>
        {
            minion?.SetTarget(fight.Tank, follow: false);
            minion?.KeepFacing(fight.Tank);
        });
        fight.Clock.Add(from + ClawAfter, () =>
        {
            if (fight.Tank is { } then) minion?.Cast(TfvActions.BloodyClaw, then);
        });
        fight.Clock.Add(from + FallsAfter, () =>
        {
            minion?.Defeat();
            minion = null;
        });
    }

    public static bool IsUpAt(float now, float came) => now < came + FallsAfter;

    private static Vector2 Beside(Vector2 tank, Vector2 comesFrom) => tank + Vector2.Normalize(comesFrom - tank) * StandsOff;

    public void Tick()
    {
        if (minion is null || fight.Now < from + FirstReachesFrom || fight.Tank is not { } tank) return;
        var (at, target) = (minion.Position.Flat(), tank.Position.Flat());
        var inReach = Vector2.Distance(at, target) <= StandsOff + 0.4f;
        if (inReach && minion.MoveDestination is not null) minion.StopMoving();
        if (!inReach && fight.Now >= from + SetsOffAfter) minion.MoveTo(Beside(target, at).OnTheFloor(), RunsAt);
        if (!inReach || fight.Now < swingsAt) return;
        swingsAt = fight.Now + SwingsEvery;
        minion.Cast(TfvActions.MinionsSwing, tank);
    }
}
