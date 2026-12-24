using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P4Eyes.DsrP4Constants;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

public static class DsrP4Actions
{
    // The low bytes of the statuses' amplitudes.
    private const int FireResistanceDownBy = 72;
    private const int PiercingResistanceDownBy = -10;

    private static readonly VulnSpec Burning = VulnerableTo(StatusId.FireResistanceDownII);

    public static readonly EnemyAction EyesMoveOut = new(P4ActionId.EyesMoveOut)
    {
        Cast = new() { AnimationLock = 0.6f },
    };

    public static readonly EnemyAction SoulOfFriendship = new(P4ActionId.SoulOfFriendship)
    {
        Effects = [ApplyStatus(P4StatusId.SoulOfFriendship, P4Duration.Soul)],
    };

    public static readonly EnemyAction SoulOfDevotion = new(P4ActionId.SoulOfDevotion)
    {
        Effects = [ApplyStatus(P4StatusId.SoulOfDevotion, P4Duration.Soul)],
    };

    public static readonly EnemyAction AutoAttack = new(P4ActionId.EyesAutoAttack)
    {
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.80f },
        DeathExplanation = DsrActions.SwingPastTheTanks("an eye's"),
    };

    public static readonly EnemyAction Resentment = new(P4ActionId.Resentment)
    {
        Effects = [Damage(), ApplyStatus(StatusId.Bleeding, P4Duration.Bleeding, atImpact: true, amplitude: DamageOverTimeAmplitude)],
        Timing = new() { ImpactDelay = 1.45f },
    };

    public static readonly EnemyAction FlareNova = new(P4ActionId.FlareNova)
    {
        Effects =
        [
            Damage(Burning, split: Stack(2, understacked: TankBuster)),
            ApplyStatus(StatusId.FireResistanceDownII, P4Duration.FireResistanceDown, amplitude: FireResistanceDownBy),
        ],
        Timing = new() { ImpactDelay = 0.84f },
        DeathExplanation = "a yellow orb takes two red players without a burn; alone, only a tank lives through it",
    };

    public static readonly EnemyAction FlareStar = new(P4ActionId.FlareStar)
    {
        Effects =
        [
            Damage(Burning),
            ApplyStatus(StatusId.FireResistanceDownII, P4Duration.FireResistanceDown, amplitude: FireResistanceDownBy),
        ],
        Timing = new() { ImpactDelay = 0.27f },
        DeathExplanation = "an orb on someone still burning from the last",
    };

    // UNVERIFIED for the yellow orbs: taken as the blue ones' own.
    private static EnemyAction OrbLeft(uint actionId, string which) => new(actionId)
    {
        Effects =
        [
            Damage(Burning),
            ApplyStatus(StatusId.FireResistanceDownII, P4Duration.FireResistanceDown, amplitude: FireResistanceDownBy),
            DsrMistakes.DamageDown,
        ],
        Timing = new() { ImpactDelay = 0.84f },
        DeathExplanation = $"a {which} orb was left to go off by itself",
    };

    public static readonly EnemyAction FlareNovaFailed = OrbLeft(P4ActionId.FlareNovaFailed, "yellow");
    public static readonly EnemyAction FlareStarFailed = OrbLeft(P4ActionId.FlareStarFailed, "blue");

    // Whoever else stands in it takes the same hit and flies into the wall.
    public static readonly EnemyAction MirageDive = new(P4ActionId.MirageDiveHit)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(P4StatusId.PiercingResistanceDown)),
            ApplyStatus(P4StatusId.PiercingResistanceDown, P4Duration.PiercingResistanceDown, amplitude: PiercingResistanceDownBy),
            On(ExceptCastTarget, DsrThrows.Throw(KnockbackId.Twister, StatusId.ThrownByAMirageDive)),
        ],
        Timing = new() { ImpactDelay = 0.58f },
        DeathExplanation = "dived on again within 13 seconds",
    };

    public static readonly EnemyAction SteepInRage = new(P4ActionId.SteepInRage)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.9f },
    };

    public static readonly EnemyAction RevengeOfTheHorde = new(P4ActionId.RevengeOfTheHorde)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.9f },
        DeathExplanation = "an eye was still up as Nidhogg's Influence filled",
    };
}
