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
// fight, never a strat's spots. UNVERIFIED: no damage values are known, so the flames, the puddles and the lines kill
// on their own.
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

    // A tower takes whoever stands in it and leaves Twice-come Ruin; a second Ruin hit while it lasts kills. A soak
    // also ends its player's Looper and number.
    public static readonly EnemyAction StorageViolation = new(ActionId.StorageViolationSolo)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { DamageDelay = 0.63f },
        Effects =
        [
            Damage(MagicVulns),
            ApplyRuin(ComeRuin, 2, P1Duration.Ruin),
            RemoveStatus(StatusId.Looper),
            .. P1StatusId.InLine.Select(id => RemoveStatus(id)),
        ],
        DeathExplanation = "Soaked a tower while still carrying Twice-come Ruin from a tower or a Blaster",
    };

    public static readonly EnemyAction Obliteration = new(ActionId.StorageViolationObliteration)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { DamageDelay = 0.67f },
        Effects = [Damage(MagicVulns, Lethal)],
        DeathExplanation = "A tower went off with nobody in it",
    };

    // Each tether's holder is blasted 15 y round as its tower round goes off. UNVERIFIED that the fight's Blaster
    // leaves no Magic Vulnerability Up here: only Twice-come Ruin and HP Penalty show.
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

    // The first pair of flames, then every pair after it 30 degrees on.
    public static readonly EnemyAction FlameThrowerFirst = FlameThrowerPair(ActionId.FlameThrower_7B0D);

    public static readonly EnemyAction FlameThrower = FlameThrowerPair(ActionId.FlameThrower);

    private static EnemyAction FlameThrowerPair(uint actionId) => new(actionId)
    {
        Area = new() { Size = MathF.PI / 6f },
        Effects = [Damage(Lethal)],
        DeathExplanation = "Hit by Flame Thrower: each pair goes off along the cones shown, 30 degrees on from the last",
    };

    // UNVERIFIED that one puddle kills: it hurts, and the fight drops one under everyone every two seconds.
    public static readonly EnemyAction BallisticImpact = new(ActionId.BallisticImpact)
    {
        Effects = [Damage(Lethal)],
        DeathExplanation = "Stood in a Ballistic Impact puddle: one drops under everyone every two seconds",
    };

    // UNVERIFIED: the missile's and the beam's damage delays.
    public static readonly EnemyAction GuidedMissile = new(ActionId.GuidedMissileKyrios)
    {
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
        Effects =
        [
            Damage(),
            ApplyStatus(StatusId.MagicVulnerabilityUp, P1Duration.BeamVulnerability, delayToEffectResult: true),
        ],
    };

    public static readonly EnemyAction WaveCannonKyrios = new(ActionId.WaveCannonKyrios)
    {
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
    // invulnerability, asked of a human tank only with "Require tank mitigation" on. UNVERIFIED: the cones' 60-degree
    // half-angle (the sheet has no omen for them).
    public static readonly EnemyAction DiffuseWaveCannon = new(ActionId.DiffuseWaveCannonKyrios)
    {
        Area = new() { Size = MathF.PI / 3f },
        Effects = [Damage(Invulnerable, TankBuster.MinMit(1f))],
        DeathExplanation = "Diffuse Wave Cannon Kyrios goes at the two farthest from Omega: only a tank takes it, under its invulnerability",
    };
}
