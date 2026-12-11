using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios.Tea;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// P4's ids against the sheets: each action's cast and shape, each status's locks, and Perfect Alexander's row.
public class TeaP4ActionsTests
{
    [SetUp]
    public void InstallTheSheets() => FakeGame.Install();

    [TestCase(P4ActionId.FinalWord, 4f, CastType.SingleTarget, 0)]
    [TestCase(P4ActionId.OrdainedMotion, 4f, CastType.SingleTarget, 0)]
    [TestCase(P4ActionId.OrdainedStillness, 4f, CastType.SingleTarget, 0)]
    [TestCase(P4ActionId.OrdainedMotionFailed, 0f, CastType.SingleTarget, 0)]
    [TestCase(P4ActionId.OrdainedStillnessFailed, 0f, CastType.SingleTarget, 0)]
    [TestCase(P4ActionId.OrdainedMotionKept, 0f, CastType.SingleTarget, 0)]
    [TestCase(P4ActionId.OrdainedStillnessKept, 0f, CastType.SingleTarget, 0)]
    [TestCase(P4ActionId.OpticalSightSpread, 3f, CastType.SingleTarget, 0)]
    [TestCase(P4ActionId.OpticalSightStack, 3f, CastType.SingleTarget, 0)]
    [TestCase(P4ActionId.Faithlessness, 0f, CastType.Circle, 100)]
    [TestCase(P4ActionId.DivineRetributionLight, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.DivineRetributionDark, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.JJump, 0f, CastType.Circle, 10)]
    [TestCase(P4ActionId.RadiantSacrament, 0f, CastType.Donut, 60)]
    [TestCase(P4ActionId.Sacrament, 0f, CastType.Cross, 100)]
    [TestCase(P4ActionId.IndividualReprobation, 0f, CastType.Circle, 6)]
    [TestCase(P4ActionId.CollectiveReprobation, 0f, CastType.Circle, 6)]
    [TestCase(P4ActionId.AlmightyJudgmentTelegraph, 1.5f, CastType.Circle, 6)]
    [TestCase(P4ActionId.AlmightyJudgmentHit, 0f, CastType.Circle, 6)]
    [TestCase(P4ActionId.Punishment, 5f, CastType.Circle, 5)]
    [TestCase(P4ActionId.CapitalPunishment, 3f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.CapitalPunishmentHit, 0f, CastType.Circle, 4)]
    [TestCase(P4ActionId.IrresistibleGrace, 5f, CastType.Circle, 6)]
    [TestCase(P4ActionId.CloneFirstTell, 1f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.SafeCloneTell, 1f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownSecondMotion, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownSecondStillness, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownCross, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownDefamation, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownAssault, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownSharedSentence, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.AlphaMotion, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.AlphaStillness, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.BetaOpticalSightSpread, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.BetaOpticalSightStack, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownFirstMotion, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownFirstStillness, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.FateProjectionAlpha, 5f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.FateCalibrationAlpha, 22f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.FateProjectionBeta, 5f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.FateCalibrationBeta, 35f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownLightResolve, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownDarkResolve, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownJJump, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownRadiantSacrament, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownOpticalSightSpread, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownOpticalSightStack, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownIndividualReprobation, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.ShownCollectiveReprobation, 0f, CastType.SingleTarget, -1)]
    [TestCase(P4ActionId.CrossOmen, 11.5f, CastType.Cross, 60)]
    public void EachActionHasTheSheetsCastAndShape(uint actionId, float castSeconds, CastType shape, int range)
    {
        var row = Natives.Data.Action(actionId);

        Assert.That(row, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(row!.CastSeconds, Is.EqualTo(castSeconds).Within(0.001f), "cast");
            Assert.That(row.CastType, Is.EqualTo(shape), "shape");
            if (range >= 0) Assert.That(row.EffectRange, Is.EqualTo(range), "range");
        });
    }

    // The Final Word part's rows, each its own name on the sheet: a kept or failed order shows under the order's name.
    [TestCase(P4ActionId.FinalWord, "the Final Word")]
    [TestCase(P4ActionId.OrdainedMotion, "Ordained Motion")]
    [TestCase(P4ActionId.OrdainedMotionFailed, "Ordained Motion")]
    [TestCase(P4ActionId.OrdainedMotionKept, "Ordained Motion")]
    [TestCase(P4ActionId.OrdainedStillness, "Ordained Stillness")]
    [TestCase(P4ActionId.OrdainedStillnessFailed, "Ordained Stillness")]
    [TestCase(P4ActionId.OrdainedStillnessKept, "Ordained Stillness")]
    [TestCase(P4ActionId.DivineRetributionLight, "Divine Retribution")]
    [TestCase(P4ActionId.DivineRetributionDark, "Divine Retribution")]
    [TestCase(P4ActionId.OpticalSightSpread, "Optical Sight")]
    [TestCase(P4ActionId.OpticalSightStack, "Optical Sight")]
    [TestCase(P4ActionId.IndividualReprobation, "Individual Reprobation")]
    [TestCase(P4ActionId.CollectiveReprobation, "Collective Reprobation")]
    [TestCase(P4ActionId.Faithlessness, "Faithlessness")]
    [TestCase(P4ActionId.FateProjectionBeta, "Fate Projection β")]
    [TestCase(P4ActionId.FateCalibrationBeta, "Fate Calibration β")]
    [TestCase(P4ActionId.JJump, "J Jump")]
    [TestCase(P4ActionId.RadiantSacrament, "Radiant Sacrament")]
    public void EachFinalWordRowHasItsName(uint actionId, string name)
        => Assert.That(Natives.Data.ActionName(actionId), Is.EqualTo(name).IgnoreCase);

    [TestCase(P4StatusId.ContactProhibition, "Final Word: Contact Prohibition")]
    [TestCase(P4StatusId.ContactRegulation, "Final Word: Contact Regulation")]
    [TestCase(P4StatusId.EscapeProhibition, "Final Word: Escape Prohibition")]
    [TestCase(P4StatusId.EscapeDetection, "Final Word: Escape Detection")]
    [TestCase(P4StatusId.ContactProhibitionOrdained, "Contact Prohibition Ordained")]
    [TestCase(P4StatusId.ContactRegulationOrdained, "Contact Regulation Ordained")]
    [TestCase(P4StatusId.EscapeProhibitionOrdained, "Escape Prohibition Ordained")]
    [TestCase(P4StatusId.EscapeDetectionOrdained, "Escape Detection Ordained")]
    public void EachFinalWordStatusHasItsName(ushort statusId, string name)
        => Assert.That(Natives.Data.Status(statusId)!.Name, Is.EqualTo(name));

    // Beta's Plaints show their futures on the players, and a J Jump leaves its vulnerability.
    [TestCase(TeaPlaintIds.HouseArrest, "House Arrest")]
    [TestCase(TeaPlaintIds.RestrainingOrder, "Restraining Order")]
    [TestCase(TeaPlaintIds.PhysicalVulnerabilityUp, "Physical Vulnerability Up")]
    public void EachBetaStatusHasItsName(ushort statusId, string name)
        => Assert.That(Natives.Data.Status(statusId)!.Name, Is.EqualTo(name));

    [Test]
    public void SacramentsCrossIsSixteenYalmsWideAndRadiantSacramentsSafeCircleIsRadiantSacramentSafeWithin()
    {
        Assert.That(Natives.Data.Action(P4ActionId.Sacrament)!.XAxisModifier, Is.EqualTo(16));
        Assert.That(TeaP4Actions.RadiantSacrament.Area.Size, Is.EqualTo(P4Geometry.RadiantSacramentSafeWithin));
    }

    // Sacrament and Radiant Sacrament alone kill through their actions; a Capital Punishment hit only names whom it takes in,
    // and every other row only shows, its piece deciding what it brings about, or takes HP under "Require healing".
    [Test]
    public void EveryActionIsDeclaredOnTheActionsClassAndOnlyTheSacramentsKillThroughThem()
    {
        var actions = typeof(TeaP4Actions).GetFields().Where(field => field.FieldType == typeof(EnemyAction))
            .Select(field => (EnemyAction)field.GetValue(null)!).ToList();
        var ids = typeof(P4ActionId).GetFields().Select(field => (uint)field.GetValue(null)!).ToList();

        Assert.That(actions.Select(action => action.ActionId), Is.EquivalentTo(ids));
        Assert.That(actions.Where(action => action.Effects.Any(effect => effect is not HpOnlyEffect)).Select(action => action.ActionId),
            Is.EquivalentTo(new[] { P4ActionId.Sacrament, P4ActionId.RadiantSacrament, P4ActionId.CapitalPunishmentHit }));
        Assert.That(TeaP4Actions.Sacrament.DeathExplanation, Is.EqualTo(TeaP4Actions.CaughtInASacrament));
        Assert.That(TeaP4Actions.RadiantSacrament.DeathExplanation, Is.EqualTo(TeaP4Actions.OutsideRadiantSacrament));
    }

    // P4's own cross rows draw nothing ahead: the borrowed row's omen is the cross, as wide as Sacrament's.
    [Test]
    public void OnlyTheBorrowedRowDrawsACrossAsWideAsSacraments()
    {
        var omen = Natives.Data.Action(P4ActionId.CrossOmen)!;

        Assert.Multiple(() =>
        {
            Assert.That(omen.OmenPath, Does.Contain("general_x02f"));
            Assert.That(omen.XAxisModifier, Is.EqualTo(Natives.Data.Action(P4ActionId.Sacrament)!.XAxisModifier));
            Assert.That(Natives.Data.Action(P4ActionId.Sacrament)!.OmenPath, Is.Null.Or.Empty);
            Assert.That(Natives.Data.Action(P4ActionId.ShownCross)!.OmenPath, Is.Null.Or.Empty);
        });
    }


    [TestCase(P4StatusId.ContactProhibition, false, false, false)]
    [TestCase(P4StatusId.ContactRegulation, false, false, false)]
    [TestCase(P4StatusId.EscapeProhibition, false, false, false)]
    [TestCase(P4StatusId.EscapeDetection, false, false, false)]
    [TestCase(P4StatusId.ContactProhibitionOrdained, false, false, true)]
    [TestCase(P4StatusId.ContactRegulationOrdained, false, true, true)]
    [TestCase(P4StatusId.EscapeProhibitionOrdained, false, false, true)]
    [TestCase(P4StatusId.EscapeDetectionOrdained, false, true, true)]
    [TestCase(P4StatusId.TemporalDisplacement, true, true, true)]
    [TestCase(P4StatusId.TemporalDisplacementOfStasis, true, true, true)]
    [TestCase(P4StatusId.Stun, true, true, false)]
    public void EachStatusLocksWhatTheSheetSays(ushort statusId, bool movement, bool actions, bool control)
    {
        var row = Natives.Data.Status(statusId);

        Assert.That(row, Is.Not.Null);
        Assert.That((row!.LockMovement, row.LockActions, row.LockControl), Is.EqualTo((movement, actions, control)));
    }

    [Test]
    public void PerfectAlexandersRowGivesHisHitboxAndName()
    {
        var row = Natives.Data.BNpcBase(P4ActorId.PerfectAlexanderBase);
        var model = Natives.Data.ModelChara(row!.ModelChara);

        Assert.That(Natives.Data.BNpcName(P4ActorId.PerfectAlexanderName), Is.EqualTo("Perfect Alexander").IgnoreCase);
        Assert.That(row.Scale, Is.EqualTo(0.9f).Within(0.001f));
        var unscaled = model!.Radius > 0f ? model.Radius : Natives.Data.ModelSkeleton(model.Model)!.Radius;
        Assert.That(unscaled * row.Scale, Is.EqualTo(P4Geometry.AlexandersHitbox).Within(0.01f));
    }
}
