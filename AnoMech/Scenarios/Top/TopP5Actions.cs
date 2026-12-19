using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P5 actions, kept out of TopActions so upstream release merges stay clean.
public static class TopP5Actions
{
    // The first ray's Magic Vulnerability Up makes the second a kill, short of a tank's invulnerability.
    private static readonly VulnSpec FirstRaysVulnerability = TankPresses.InvulnerabilityStatuses
        .Aggregate(VulnSpec.None.VulnerableTo(StatusId.MagicVulnerabilityUp), (spec, statusId) => spec.ProtectedBy(statusId));

    // UNVERIFIED: both hits' damage delay.
    public static readonly EnemyAction SolarRay = new(ActionId.SolarRay)
    {
        Effects = [Damage(FirstRaysVulnerability, TankBuster), ApplyStatus(StatusId.MagicVulnerabilityUp, 4f, delayToEffectResult: true)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Solar Ray is a tank buster round Omega's target: only tanks may stand in it",
    };

    // On whoever Omega targets as it goes out. The sheet gives it a bar that retail never shows.
    public static readonly EnemyAction SolarRaySecond = new(ActionId.SolarRay_81AD)
    {
        Cast = new() { CastSecondsOverride = 0f },
        Effects = [Damage(FirstRaysVulnerability, TankBuster)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Solar Ray hits twice: the tank the first hit left vulnerable hands Omega to the other tank, or takes both under its invulnerability",
    };
}
