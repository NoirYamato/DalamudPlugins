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

    [Test]
    public void SacramentsCrossIsSixteenYalmsWideAndRadiantSacramentsSafeCircleIsRadiantSacramentSafeWithin()
    {
        Assert.That(Natives.Data.Action(P4ActionId.Sacrament)!.XAxisModifier, Is.EqualTo(16));
        Assert.That(TeaP4Actions.RadiantSacrament.Area.Size, Is.EqualTo(P4Geometry.RadiantSacramentSafeWithin));
    }

    [Test]
    public void EveryActionIsDeclaredOnTheActionsClassWithNoEffects()
    {
        var actions = typeof(TeaP4Actions).GetFields().Select(field => (EnemyAction)field.GetValue(null)!).ToList();
        var ids = typeof(P4ActionId).GetFields().Select(field => (uint)field.GetValue(null)!).ToList();

        Assert.That(actions.Select(action => action.ActionId), Is.EquivalentTo(ids));
        Assert.That(actions.SelectMany(action => action.Effects), Is.Empty);
    }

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
