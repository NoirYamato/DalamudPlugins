using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// King Thordan's enrage, and what a run that starts part way finds under way. His swings, his
// busters and the Heavens' actions are DsrActions'.
public static class DsrP5Actions
{
    public static readonly EnemyAction AethericBurst = new(P5ActionId.AethericBurst)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1f },
        DeathExplanation = "Aetheric Burst, his enrage",
    };

    public static readonly EnemyAction MeteorImpact = new(P5ActionId.MeteorImpact)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1f },
        DeathExplanation = "a Meteor Circle was still up; limit break 3 has to take the north three of the eight",
    };

    // The same casts found part way through by a run that starts then, on a bar as long as what is left of theirs: a peer
    // gets the bar as it starts and nothing of how far it has come.
    public static readonly EnemyAction AltarFlareUnderWay = DsrActions.AltarFlareHit with
    {
        Cast = DsrActions.AltarFlareHit.Cast with { CastSecondsOverride = 0.25f },
    };

    public static readonly EnemyAction WingsOfSalvationUnderWay = DsrActions.WingsOfSalvationHit with
    {
        Cast = DsrActions.WingsOfSalvationHit.Cast with { CastSecondsOverride = 2.9f },
    };

    public static readonly EnemyAction HolyMeteorUnderWay = new(ActionId.HolyMeteor)
    {
        Cast = new() { AnimationLock = 2.1f, CastSecondsOverride = 0.55f },
    };
}
