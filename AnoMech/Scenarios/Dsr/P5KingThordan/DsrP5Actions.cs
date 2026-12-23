using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// King Thordan's own swings and busters, and the Heavens' actions whose hit costs a Damage Down in the fight and not a
// death, which DsrActions has as kills.
public static class DsrP5Actions
{
    private static readonly VulnSpec Invulnerable = new() { Protections = TankPresses.InvulnerabilityStatuses.ToList() };

    // UNVERIFIED: how much of each buster a tank's own presses have to take, the party's mitigation and shields covering
    // the rest. Every set of LPDU's sheet reaches it, for the Mights with a shield spent on the first of them.
    public const float HeavenlyHeelMitigation = 0.3f;
    public const float AscalonsMightMitigation = 0.25f;

    // Whoever it catches lives, tank or not. UNVERIFIED: the half-angle, no sheet has it.
    public static readonly EnemyAction AutoAttack = new(P5ActionId.AutoAttack)
    {
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction HeavenlyHeel = new(P5ActionId.HeavenlyHeel)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Damage(Invulnerable, split: new Buster(HeavenlyHeelMitigation)),
            ApplyStatus(P5StatusId.SlashingResistanceDown, P5Duration.SlashingResistanceDown, atImpact: true),
        ],
        Timing = new() { ImpactDelay = 1.2f },
        DeathExplanation = "Heavenly Heel kills a tank without a cooldown, and anyone else",
    };

    // UNVERIFIED: the half-angle; only the tank ever stands in front of him.
    public static readonly EnemyAction AscalonsMight = new(P5ActionId.AscalonsMight)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 6f },
        Effects = [Damage(Invulnerable.VulnerableTo(P5StatusId.SlashingResistanceDown), split: new Buster(AscalonsMightMitigation))],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "Ascalon's Might needs an invulnerability on whoever took Heavenly Heel, or the other tank to provoke; it kills anyone else in front of him",
    };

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

    public static readonly EnemyAction Deathstorm = DsrActions.Deathstorm with
    {
        Effects = [ApplyStatus(StatusId.Doom, P5Duration.Doom, atImpact: true)],
        Timing = new() { ImpactDelay = 1.08f },
    };

    // UNVERIFIED: that it takes no life.
    public static readonly EnemyAction AltarFlareHit = DsrActions.AltarFlareHit with { Effects = [Damage(), DsrMistakes.DamageDown] };

    private static readonly IReadOnlyList<IEnemyActionEffect> RingHit =
        [Damage(), ApplyStatus(P5StatusId.Stun, P5Duration.Stun, atImpact: true), DsrMistakes.DamageDown];

    public static readonly EnemyAction HeavyImpactHit = DsrActions.HeavyImpactHit with { Effects = RingHit };

    public static readonly EnemyAction[] HeavyImpactRings = [.. DsrActions.HeavyImpactRings.Select(ring => ring with { Effects = RingHit })];

    private static readonly IReadOnlyList<IEnemyActionEffect> Gazed =
        [Gaze(lookAway: true, Damage(), ApplyStatus(P5StatusId.Hysteria, P5Duration.Hysteria, atImpact: true), DsrMistakes.DamageDown)];

    public static readonly EnemyAction DragonsGazeHit = DsrActions.DragonsGazeHit with { Effects = Gazed };
    public static readonly EnemyAction DragonsGlory = DsrActions.DragonsGlory with { Effects = Gazed };

    public static readonly EnemyAction HolyChain = DsrActions.HolyChain with
    {
        Effects = [Damage(), DsrMistakes.DamageDown],
        DeathExplanation = "Burning Chains held; the knockback and a few steps on have to carry you away from your partner",
    };

    // The same casts found part way through by a run that starts then, on a bar as long as what is left of theirs: a peer
    // gets the bar as it starts and nothing of how far it has come.
    public static readonly EnemyAction AltarFlareUnderWay = AltarFlareHit with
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

    // Asks `Mitigation` only of a player on a tank's job: a human seated as a tank on another has none of its cooldowns.
    private sealed record Buster(float Mitigation) : Distribution
    {
        internal override (Hit? Hit, string? Reason) Assign(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits, int index, SimCharacter target)
            => (TopP6AlphaOmega.OnATankJob(target) ? TankBuster.MinMit(Mitigation) : TankBuster, null);
    }
}
