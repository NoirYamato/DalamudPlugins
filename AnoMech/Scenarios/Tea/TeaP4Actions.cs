using AnoMech.Core.EnemyActions;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Scenarios.Tea;

// The rows P4 casts, each with its cast time and shape from the Action sheet. None has an effect yet: what each does is
// its part's to add.
public static class TeaP4Actions
{
    public static readonly EnemyAction FinalWord = new(P4ActionId.FinalWord);

    public static readonly EnemyAction OrdainedMotion = new(P4ActionId.OrdainedMotion);

    public static readonly EnemyAction OrdainedStillness = new(P4ActionId.OrdainedStillness);

    public static readonly EnemyAction OrdainedMotionFailed = new(P4ActionId.OrdainedMotionFailed);

    public static readonly EnemyAction OrdainedStillnessFailed = new(P4ActionId.OrdainedStillnessFailed);

    public static readonly EnemyAction OrdainedMotionKept = new(P4ActionId.OrdainedMotionKept);

    public static readonly EnemyAction OrdainedStillnessKept = new(P4ActionId.OrdainedStillnessKept);

    public static readonly EnemyAction OpticalSightSpread = new(P4ActionId.OpticalSightSpread);

    public static readonly EnemyAction OpticalSightStack = new(P4ActionId.OpticalSightStack);

    public static readonly EnemyAction Faithlessness = new(P4ActionId.Faithlessness);

    public static readonly EnemyAction DivineRetributionLight = new(P4ActionId.DivineRetributionLight);

    public static readonly EnemyAction DivineRetributionDark = new(P4ActionId.DivineRetributionDark);

    public static readonly EnemyAction JJump = new(P4ActionId.JJump);

    public static readonly EnemyAction RadiantSacrament = new(P4ActionId.RadiantSacrament)
    {
        Area = new() { Size = P4Geometry.RadiantSacramentSafeWithin },
    };

    public static readonly EnemyAction Sacrament = new(P4ActionId.Sacrament);

    public static readonly EnemyAction IndividualReprobation = new(P4ActionId.IndividualReprobation);

    public static readonly EnemyAction CollectiveReprobation = new(P4ActionId.CollectiveReprobation);

    public static readonly EnemyAction AlmightyJudgmentTelegraph = new(P4ActionId.AlmightyJudgmentTelegraph);

    public static readonly EnemyAction AlmightyJudgmentHit = new(P4ActionId.AlmightyJudgmentHit);

    public static readonly EnemyAction Punishment = new(P4ActionId.Punishment);

    public static readonly EnemyAction CapitalPunishment = new(P4ActionId.CapitalPunishment);

    public static readonly EnemyAction CapitalPunishmentHit = new(P4ActionId.CapitalPunishmentHit);

    public static readonly EnemyAction IrresistibleGrace = new(P4ActionId.IrresistibleGrace);

    public static readonly EnemyAction CloneFirstTell = new(P4ActionId.CloneFirstTell);

    public static readonly EnemyAction ShownSecondMotion = new(P4ActionId.ShownSecondMotion);

    public static readonly EnemyAction ShownSecondStillness = new(P4ActionId.ShownSecondStillness);

    public static readonly EnemyAction ShownCross = new(P4ActionId.ShownCross);

    public static readonly EnemyAction ShownDefamation = new(P4ActionId.ShownDefamation);

    public static readonly EnemyAction ShownAssault = new(P4ActionId.ShownAssault);

    public static readonly EnemyAction ShownSharedSentence = new(P4ActionId.ShownSharedSentence);

    public static readonly EnemyAction SafeCloneTell = new(P4ActionId.SafeCloneTell);

    public static readonly EnemyAction AlphaMotion = new(P4ActionId.AlphaMotion);

    public static readonly EnemyAction AlphaStillness = new(P4ActionId.AlphaStillness);

    public static readonly EnemyAction BetaOpticalSightSpread = new(P4ActionId.BetaOpticalSightSpread);

    public static readonly EnemyAction BetaOpticalSightStack = new(P4ActionId.BetaOpticalSightStack);

    public static readonly EnemyAction ShownFirstMotion = new(P4ActionId.ShownFirstMotion);

    public static readonly EnemyAction ShownFirstStillness = new(P4ActionId.ShownFirstStillness);
}
