using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Scenarios.Ucob;

public static class UcobActions
{

    public static readonly EnemyAction AutoAttack = new(ActionId.AutoAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 1.03f },
    };

    // -- Twintania --

    // Her swing on her target. UNVERIFIED: its damage delay.
    public static readonly EnemyAction TwintaniaAutoAttack = new(ActionId.TwintaniaAutoAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 1.03f },
    };

    private static readonly VulnSpec SlashingVulnerable = VulnerableTo(StatusId.SlashingResistanceDownII);

    // Her cleave on her target. UNVERIFIED: the cone's half-angle.
    public static readonly EnemyAction Plummet = new(ActionId.Plummet)
    {
        Area = new() { Size = 45f * System.MathF.PI / 180f },
        Effects = [Damage(SlashingVulnerable, TankBuster)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Plummet is taken by the tank she faces, without Death Sentence's vulnerability",
    };

    // The buster that leaves its target the slashing vulnerability the next one kills through.
    public static readonly EnemyAction DeathSentence = new(ActionId.DeathSentence)
    {
        Effects = [Damage(SlashingVulnerable, TankBuster), ApplyStatus(StatusId.SlashingResistanceDownII, DeathSentenceVulnerability)],
        Timing = new() { DamageDelay = 0.9f },
        DeathExplanation = "Death Sentence is taken by the tank she faces, without its vulnerability from the last one",
    };

    public const float DeathSentenceVulnerability = 34f;

    // The bar only: the twisters drop on their own.
    public static readonly EnemyAction Twister = new(ActionId.Twister)
    {
        Cast = new() { AnimationLock = 1.0f },
    };

    // A twister going off under whoever walked into it. The sheet's shape is Custom: it is a circle.
    public static readonly EnemyAction TwisterSetOff = new(ActionId.TwisterSetOff)
    {
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [OnTarget(Damage(Lethal)), OnOthers(Damage())],
        Timing = new() { DamageDelay = 2.4f },
        DeathExplanation = "walked into a twister",
    };

    public static readonly EnemyAction FireballForFive = new(ActionId.Fireball)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(5))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "the first Fireball is shared by five",
    };

    public static readonly EnemyAction FireballForSix = FireballForFive with
    {
        Effects = [Damage(split: Distribution.Stack(6))],
        DeathExplanation = "the late Fireball is shared by everyone but the tanks",
    };

    public static readonly EnemyAction LiquidHell = new(ActionId.LiquidHell)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.6f },
    };

    // The bar only, on herself: the marked players get the hatch markers.
    public static readonly EnemyAction Generate = new(ActionId.Generate);

    // An oviform set off inside a neurolink: everyone it catches outside one dies, and anyone it catches still under
    // the last hatch's Mana Hypersensitivity. UNVERIFIED: that one caught outside a neurolink dies.
    public static readonly EnemyAction Hatch = new(ActionId.Hatch)
    {
        Effects =
        [
            new UcobHatches.OutsideANeurolinkDies(),
            Damage(VulnerableTo(StatusId.ManaHypersensitivity)),
            ApplyStatus(StatusId.ManaHypersensitivity, ManaHypersensitivity),
            DefeatCaster(),
        ],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "a hatch is taken in a neurolink, once until its Mana Hypersensitivity wears off",
    };

    // The game's runs 15.96 s.
    public const float ManaHypersensitivity = 16f;

    // An oviform set off outside every neurolink. UNVERIFIED: that it kills.
    public static readonly EnemyAction DeepHatch = new(ActionId.DeepHatch)
    {
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "an oviform set off outside a neurolink",
    };

    // -- Exaflare --

    public static readonly EnemyAction Exaflare = new(ActionId.Exaflare)
    {
        Cast = new() { AnimationLock = 3.1f },
    };

    public static readonly EnemyAction ExaflareFirst = new(ActionId.ExaflareFirst)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.52f },
    };

    public static readonly EnemyAction ExaflareRest = new(ActionId.ExaflareRest)
    {
        Cast = new() { AnimationLock = 1.5f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.22f },
    };

    // -- Golden Bahamut --

    // A tank's invulnerability takes it through any Akh Morn hit.
    private static readonly VulnSpec Invulnerable = TankPresses.InvulnerabilityStatuses
        .Aggregate(VulnSpec.None, (spec, statusId) => spec.ProtectedBy(statusId));

    // Every hit of one Akh Morn lands on his target; only tanks may stand in it. A shared one needs both tanks in each
    // hit; one a tank takes alone needs its invulnerability, asked of a human tank only with "Require tank mitigation"
    // on. UNVERIFIED: each hit's damage delay.
    public static readonly EnemyAction AkhMornShared = new(ActionId.AkhMorn)
    {
        Effects = [Damage(Invulnerable, TankBuster, split: Distribution.Stack(2))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Akh Morn is shared by both tanks",
    };

    public static readonly EnemyAction AkhMornSharedRest = AkhMornShared with { ActionId = ActionId.AkhMornRest };

    public static readonly EnemyAction AkhMornAlone = new(ActionId.AkhMorn)
    {
        Effects = [Damage(Invulnerable, TankBuster.MinMit(1f))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "this Akh Morn is taken by one tank under its invulnerability",
    };

    public static readonly EnemyAction AkhMornAloneRest = AkhMornAlone with { ActionId = ActionId.AkhMornRest };

    // A stack round its target that the whole party shares. The sheet's shape is Custom: it is a circle. UNVERIFIED: its
    // damage delay.
    public static readonly EnemyAction MornAfah = new(ActionId.MornAfah)
    {
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [Damage(split: Distribution.Stack(8))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Morn Afah is shared by the whole party",
    };

    // The same, which a human takes under a tank's limit break 3 when "Require tank mitigation" is on.
    public static readonly EnemyAction MornAfahUnderTankLimitBreak3 = MornAfah with
    {
        Effects = [Damage(Normal.MinMit(0.8f), split: Distribution.Stack(8))],
        DeathExplanation = "this Morn Afah is shared by the whole party under a tank's limit break 3",
    };

    // The enrage's bar and hits, shown only: a run that reaches it is a clear.
    public static readonly EnemyAction MornAfahEnrage = new(ActionId.MornAfahEnrage)
    {
        Effects = [Damage(Normal)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction MornAfahEnrageRest = MornAfahEnrage with { ActionId = ActionId.MornAfahEnrageRest };
}
