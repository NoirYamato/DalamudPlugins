using System;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP1Constants;

namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P1 actions, kept out of TopActions so upstream release merges stay clean. Death reasons describe the
// fight, never a strat's spots.
public static class TopP1Actions
{
    private static readonly VulnSpec MagicVulns = VulnSpec.None
        .VulnerableTo(StatusId.MagicVulnerabilityUp)
        .VulnerableTo(StatusId.VulnerabilityUp)
        .VulnerableTo(StatusId.MagicVulnerabilityUpMini, minStacks: 2);

    private static readonly RuinSpec ComeRuin = new((2, StatusId.TwiceComeRuin), (3, StatusId.TriceComeRuin));

    private static readonly VulnSpec Invulnerable = TankPresses.InvulnerabilityStatuses
        .Aggregate(VulnSpec.None, (spec, statusId) => spec.ProtectedBy(statusId));

    public static readonly EnemyAction AutoAttack = new(P1ActionId.AutoAttack) { Cast = new() { FaceTarget = false } };

    // A tower takes only whoever still carries a Looper, leaves Twice-come Ruin and ends the Looper and the number; a
    // second Ruin hit while it lasts kills. Anyone else in it is not hit.
    public static readonly EnemyAction StorageViolation = new(ActionId.StorageViolationSolo)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { AdjustTargets = (_, hits) => hits.Where(hit => hit.HasStatus(StatusId.Looper)).ToList() },
        Timing = new() { DamageDelay = 0.63f },
        Effects =
        [
            Damage(MagicVulns),
            ApplyRuin(ComeRuin, 2, P1Duration.Ruin),
            RemoveStatus(StatusId.Looper),
            .. P1StatusId.InLine.Select(id => RemoveStatus(id)),
        ],
        DeathExplanation = "Soaked a tower while still carrying Twice-come Ruin from a Blaster",
    };

    public static readonly EnemyAction Obliteration = new(ActionId.StorageViolationObliteration)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { DamageDelay = 0.67f },
        Effects = [Damage(MagicVulns, Lethal)],
        DeathExplanation = "A tower went off with nobody in it who still carried a Looper",
    };

    // Each tether's holder is blasted 15 y round as its tower round goes off.
    public static readonly EnemyAction Blaster = new(ActionId.Blaster_7B0A)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { DamageDelay = 0.64f },
        Effects =
        [
            Damage(MagicVulns),
            ApplyRuin(ComeRuin, 2, P1Duration.Ruin),
            ApplyStatus(StatusId.HPPenalty, P1Duration.HpPenalty, delayToEffectResult: true),
        ],
        DeathExplanation = "Hit by Blaster while still carrying Twice-come Ruin from a tower or a Blaster",
    };

    // A flame or a puddle kills anyone but a tank, and a tank still carrying a missile's or a beam's vulnerability; a
    // tank who lives is left with Damage Down.
    private static IEnemyActionEffect[] ATankLivesThroughOne =>
    [
        Damage(MagicVulns, TankBuster),
        ApplyStatus(P1StatusId.DamageDown, P1Duration.DamageDown, delayToEffectResult: true),
    ];

    // The first pair of flames shows for its whole bar, and every pair after it, 30 degrees on, only as the last goes off.
    public static readonly EnemyAction FlameThrowerFirst = FlameThrowerPair(ActionId.FlameThrower_7B0D, showsAfter: 0f);

    public static readonly EnemyAction FlameThrower = FlameThrowerPair(ActionId.FlameThrower, P1Duration.FlameShowsAfter);

    private static EnemyAction FlameThrowerPair(uint actionId, float showsAfter) => new(actionId)
    {
        Cast = new() { OmenDelay = showsAfter },
        Area = new() { Size = MathF.PI / 6f },
        Effects = ATankLivesThroughOne,
        DeathExplanation = "Hit by Flame Thrower: each pair goes off along the cones shown, 30 degrees on from the last",
    };

    public static readonly EnemyAction BallisticImpact = new(ActionId.BallisticImpact)
    {
        Effects = ATankLivesThroughOne,
        DeathExplanation = "Stood in a Ballistic Impact puddle: one drops under everyone every two seconds",
    };

    public static readonly EnemyAction GuidedMissile = new(ActionId.GuidedMissileKyrios)
    {
        Timing = new() { DamageDelay = 0.62f },
        Effects =
        [
            OnTarget(
            [
                Damage(),
                ApplyStatus(StatusId.MagicVulnerabilityUp, P1Duration.BeamVulnerability, delayToEffectResult: true),
                .. P1StatusId.InLine.Select(id => RemoveStatus(id)),
            ]),
            OnOthers(Damage(Lethal)),
        ],
        DeathExplanation = "Caught in another player's Guided Missile Kyrios",
    };

    // Who a beam kills is the scenario's: too few in it, a player in two, or a missile's target in one.
    public static readonly EnemyAction CondensedBeam = new(ActionId.CondensedWaveCannonKyrios)
    {
        Timing = new() { DamageDelay = 0.36f },
        Effects =
        [
            Damage(),
            ApplyStatus(StatusId.MagicVulnerabilityUp, P1Duration.BeamVulnerability, delayToEffectResult: true),
        ],
    };

    public static readonly EnemyAction WaveCannonKyrios = new(ActionId.WaveCannonKyrios)
    {
        Timing = new() { DamageDelay = 0.49f },
        Effects =
        [
            OnTarget(
                Damage(),
                ApplyStatus(StatusId.MagicVulnerabilityUp, P1Duration.WaveCannonVulnerability, delayToEffectResult: true)),
            OnOthers(Damage(Lethal)),
        ],
        DeathExplanation = "Caught in another player's Wave Cannon Kyrios line",
    };

    // Its cones go at the two farthest from Omega, five in a row: only a tank lives through them, under its
    // invulnerability, whichever tank job it is, asked of a human tank only with "Require tank mitigation" on.
    public static readonly EnemyAction DiffuseWaveCannon = new(ActionId.DiffuseWaveCannonKyrios)
    {
        Timing = new() { DamageDelay = 0.53f },
        Area = new() { Size = MathF.PI / 3f },
        Effects = [Damage(Invulnerable, TankBuster.MinMit(1f))],
        DeathExplanation = "Diffuse Wave Cannon Kyrios goes at the two farthest from Omega: only a tank takes it, under its invulnerability",
    };
}
