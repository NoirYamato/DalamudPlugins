using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP2Constants;

namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P2 actions beyond upstream's Party Synergy, kept out of TopActions so upstream release merges stay
// clean. Beyond Defense and Pile Pitch are upstream's (TopActions), as P5 Delta plays them.
public static class TopP2Actions
{
    private static readonly VulnSpec SolarRayVulnerability = TankPresses.InvulnerabilityStatuses.Aggregate(
        VulnSpec.None.VulnerableTo(StatusId.MagicVulnerabilityUp), (spec, statusId) => spec.ProtectedBy(statusId));

    // The two rays go off together, so the vulnerability is put on as each hits, where the other one still finds it.
    // UNVERIFIED: that a tank in both rays dies (no log shows one there), and both rays' damage delay.
    private static EnemyAction SolarRay(uint actionId) => new(actionId)
    {
        Effects =
        [
            Damage(SolarRayVulnerability, TankBuster),
            ApplyStatus(StatusId.MagicVulnerabilityUp, P2Duration.SolarRayVulnerability),
        ],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Solar Ray is a tank buster round each Omega's target: only a tank may stand in one, and only in one",
    };

    public static readonly EnemyAction SolarRayOfM = SolarRay(ActionId.SolarRay_7E6A);
    public static readonly EnemyAction SolarRayOfF = SolarRay(ActionId.SolarRay_7E6B);

    // Both cones go off together, so the vulnerability goes on as each hits, where the other one still finds it: a tank
    // holding both tethers dies. UNVERIFIED: the cone's width and its damage delay.
    public static readonly EnemyAction BladedanceHit = new(P2ActionId.BladedanceHit)
    {
        Area = new() { Size = P2Geometry.BladedanceHalfAngleDegrees * MathF.PI / 180f },
        Effects =
        [
            OnTarget(Damage(VulnSpec.None.VulnerableTo(P2StatusId.PhysicalVulnerabilityUp), TankBuster)),
            OnTarget(ApplyStatus(P2StatusId.PhysicalVulnerabilityUp, P2Duration.PhysicalVulnerability)),
            OnOthers(Damage(Lethal)),
        ],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Optimized Bladedance cleaves at its tether's holder: only a tank may hold one, and nobody else may stand in its cone",
    };

    public static readonly EnemyAction SagittariusArrow = new(P2ActionId.SagittariusArrow)
    {
        Area = new() { AdjustTargets = (_, hits) => hits.Where(hit => !ShieldedByPassageOfArms(hit.Position)).ToList() },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Optimized Sagittarius Arrow crosses the arena: only Omega-M's Passage of Arms, in the middle, shields from it",
    };

    internal static bool ShieldedByPassageOfArms(Vector3 position) =>
        new Vector2(position.X, position.Z).Length() <= P2Geometry.ArrowSparesWithin;

    public static readonly EnemyAction OptimizedMeteorHit = new(P2ActionId.OptimizedMeteorHit)
    {
        Effects = [Damage(Harmless)],
    };

    public static readonly EnemyAction CosmoMemoryHit = new(P2ActionId.CosmoMemoryHit)
    {
        Effects = [Damage(Harmless)],
    };
}
