using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP5Constants;

namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P5 actions, kept out of TopActions so upstream release merges stay clean.
public static class TopP5Actions
{
    // The first ray's Magic Vulnerability Up makes the second a kill, short of a tank's invulnerability.
    private static readonly VulnSpec FirstRaysVulnerability = TankPresses.InvulnerabilityStatuses
        .Aggregate(VulnSpec.None.VulnerableTo(StatusId.MagicVulnerabilityUp), (spec, statusId) => spec.ProtectedBy(statusId));

    // Each form has a pair of its own: an action's animation is another on the other form's body, where Omega-F's ray
    // is Omega-M's warp.
    public static readonly EnemyAction SolarRayOfM = FirstHit(ActionId.SolarRay);
    public static readonly EnemyAction SolarRayOfF = FirstHit(ActionId.SolarRay_81AD);
    public static readonly EnemyAction SolarRayAgainOfM = SecondHit(ActionId.SolarRay_7B01);
    public static readonly EnemyAction SolarRayAgainOfF = SecondHit(ActionId.SolarRay_7B02);

    private static EnemyAction FirstHit(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(FirstRaysVulnerability, TankBuster), ApplyStatus(StatusId.MagicVulnerabilityUp, 4f)],
        Timing = new() { ImpactDelay = 1.1f },
        DeathExplanation = "Solar Ray is a tank buster round Omega's target: only tanks may stand in it",
    };

    // No bar, and on whoever Omega targets as it goes out.
    private static EnemyAction SecondHit(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(FirstRaysVulnerability, TankBuster)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "Solar Ray hits twice: the tank the first hit left vulnerable hands Omega to the other tank, or takes both under its invulnerability",
    };

    public static readonly EnemyAction BlindFaith = new(P5ActionId.BlindFaith)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    // Knockback immunity doesn't stop the throw. The fight keeps everyone down through the cutscene into P6; here they get
    // up once the run is over.
    public static readonly EnemyAction BlindFaithHit = new(P5ActionId.BlindFaithHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            Damage(),
            Knockback(P5KnockbackId.BlindFaith, knockbackDelay: CastSpec.ActionEffectOffset),
            ApplyStatus(P5StatusId.DownForTheCount, 6f, statusParam: P5StatusId.DownForTheCountParam),
        ],
        Timing = new() { ImpactDelay = 0.63f },
    };
}
