using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// Gavel and its clearing on the stage (TeaP2BjccStage): the damage dealers carry their colours from the third pass at
// 19.9 and stand on their places from 34.4, the supports joining them at 36.0 and the off tank at 46.8. Gavel's bar ends
// at 54.51, when every living player must carry the Nisi its Final Judgment names; it goes out at 54.81, and at 56.86
// every Nisi goes, a player without its colour or not. The gaol and the third tornado go before it, at 55.79, on
// Propeller Wind's clock.
public class TeaP2BjccGavelTests
{
    private static readonly Stage TheStage = TeaP2BjccVerdictTests.TheStage;

    private static readonly ushort[] TheStatusesItClears =
    [
        P2StatusId.FinalDecreeNisiAlpha, P2StatusId.FinalDecreeNisiBeta, P2StatusId.FinalDecreeNisiGamma, P2StatusId.FinalDecreeNisiDelta,
        P2StatusId.FinalJudgmentDecreeNisiAlpha, P2StatusId.FinalJudgmentDecreeNisiBeta, P2StatusId.FinalJudgmentDecreeNisiGamma, P2StatusId.FinalJudgmentDecreeNisiDelta,
        P2StatusId.FinalJudgmentPenaltyIII, P2StatusId.CompressedWater, P2StatusId.CompressedLightning, P2StatusId.WaterResistanceDown, P2StatusId.LightningResistanceDown,
    ];

    // The carriers' copies from the third pass run out at 55.9, as their partners touch them: each takes its colour back.
    [Test]
    public void WithEveryLivingPlayerOnItsColourNobodyDiesAndTheClearingTakesEveryDebuff()
    {
        var before = new Dictionary<PartyRole, TeaP2NisiColour?>();
        var after = new Dictionary<PartyRole, (TeaP2NisiColour? Held, TeaP2NisiColour? Judged, int Statuses)>();
        var (carriedAt56, carriedAt56p8) = (0, 0);
        var run = TheStage.Run(MainTank, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (p.Crossed(54.4f)) foreach (var seat in PerRole.All) before[seat] = fight.Nisi.Held(p.Member(seat)!);
            if (p.Crossed(56f)) carriedAt56 = PerRole.All.Count(seat => fight.Nisi.Held(p.Member(seat)!) == TheStage.JudgedOf(seat));
            if (p.Crossed(56.8f)) carriedAt56p8 = PerRole.All.Count(seat => fight.Nisi.Held(p.Member(seat)!) == TheStage.JudgedOf(seat));
            if (!p.Crossed(56.95f)) return;
            foreach (var seat in PerRole.All)
                after[seat] = (fight.Nisi.Held(p.Member(seat)!), fight.Nisi.Judgment(p.Member(seat)!), TheStatusesItClears.Count(p.Member(seat)!.HasStatus));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var seat in PerRole.All) Assert.That(before[seat], Is.EqualTo(TheStage.JudgedOf(seat)), $"{seat} carries its colour");
            Assert.That((carriedAt56, carriedAt56p8), Is.EqualTo((8, 8)), "every colour carried on past the copies' run-out, until the clearing");
            Assert.That(after.Values, Is.All.EqualTo(((TeaP2NisiColour?)null, (TeaP2NisiColour?)null, 0)), "nothing carried, judged or shown from the clearing on");
        });
    }

    // H1 is never brought to its carrier, R1, so it carries no Nisi; or it steps onto the orange carrier from the north at
    // 36.0 and carries orange, where it was judged purple; with the main tank under Holmgang from 54.0, or not.
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public void ALivingPlayerWithoutItsColourAsTheBarEndsKillsEveryoneOfFinalSentence(bool anotherColour, bool invulnerableTank)
    {
        var watch = new Scenario.Watch();
        var stage = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, NoJoinBy = [RegenHealer] };
        var run = stage.Run(MainTank, probe: p =>
        {
            watch.See(p);
            if (anotherColour && p.Crossed(36f)) Scenario.Put(p, RegenHealer, Stage.PlaceOf(TeaP2NisiColour.Beta).X, -0.5f);
            if (invulnerableTank && p.Crossed(54f)) p.Member(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(54.51f).Within(0.05f));
            Assert.That(run.Deaths.Select(death => (death.ActionId, death.Cause.Contains(TeaP2Nisi.NotHeldAsJudged))),
                Is.All.EqualTo(((uint?)P2ActionId.FinalSentenceInstant, true)), "each death named Final Sentence");
            Assert.That(watch.Sent("cast", P2ActionId.FinalSentenceInstant).Concat(watch.Sent("ability", P2ActionId.FinalSentenceInstant)), Is.Empty, "nothing cast");
            Assert.That(watch.Sent("ability", P2ActionId.Gavel).Single().Hits, Is.EquivalentTo(PerRole.All), "Gavel's own hit shows on everyone");
            Assert.That(watch.Spoken()[^1].Line, Is.EqualTo(P2BattleTalkId.FinalJudgmentFailed), "Brute Justice's other line");
            Assert.That(watch.Spoken()[^1].At, Is.EqualTo(54.79f).Within(0.05f));
        });
    }

    // The same as H1's first case, under godmode: each player is reported once, and the run goes on with everything
    // cleared. A run with a mistake in it never reports itself ended, so it is stopped at 58.
    [Test]
    public void UnderGodmodeGavelsWipeIsReportedOnceAndTheClearingStillTakesEveryDebuffTheTornadoAndTheGaol()
    {
        IReadOnlyList<string> chat = [];
        var carriedBefore = 0;
        var after = new Dictionary<PartyRole, (TeaP2NisiColour? Held, TeaP2NisiColour? Judged, int Statuses)>();
        var (tornadoesGone, gaolGone) = (false, false);
        var run = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, NoJoinBy = [RegenHealer], GodMode = true }.Run(MainTank, stopAt: 58f, probe: p =>
        {
            chat = p.Chat.ToList();
            var fight = Stage.Fight(p);
            if (p.Crossed(56.8f)) carriedBefore = PerRole.All.Count(seat => fight.Nisi.Held(p.Member(seat)!) is not null);
            if (!p.Crossed(57.5f)) return;
            (tornadoesGone, gaolGone) = (fight.Tornadoes.All(tornado => tornado.Gone), fight.Gaol.Enemy is { IsActive: false });
            foreach (var seat in PerRole.All)
                after[seat] = (fight.Nisi.Held(p.Member(seat)!), fight.Nisi.Judgment(p.Member(seat)!), TheStatusesItClears.Count(p.Member(seat)!.HasStatus));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(chat.Count(line => line.Contains(TeaP2Nisi.NotHeldAsJudged)), Is.EqualTo(8), () => string.Join(Environment.NewLine, chat));
        Assert.Multiple(() =>
        {
            Assert.That(carriedBefore, Is.EqualTo(6), "every pair but H1 and R1, whose copy ran out at 55.9, carries its colour until the clearing");
            Assert.That(after, Has.Count.EqualTo(8));
            Assert.That(after.Values, Is.All.EqualTo(((TeaP2NisiColour?)null, (TeaP2NisiColour?)null, 0)), "nothing carried, judged or shown from the clearing on");
            Assert.That((tornadoesGone, gaolGone), Is.EqualTo((true, true)));
        });
    }

    // The main tank and R2, both judged blue, die at 50.0: nobody carries blue, and Gavel, reading the living, kills
    // nobody. With R2 alone dead and the main tank never brought to it, the main tank is judged blue and carries nothing.
    [TestCase(true)]
    [TestCase(false)]
    public void GavelReadsTheLiving(bool bothBlueSeatsDie)
    {
        var stage = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, NoJoinBy = bothBlueSeatsDie ? [] : [MainTank] };
        var run = stage.Run(MeleeDpsA, probe: p =>
        {
            if (!p.Crossed(50f)) return;
            p.Member(CasterDps)!.Die(SimCharacterDeathExtensions.Environment, "the test");
            if (bothBlueSeatsDie) p.Member(MainTank)!.Die(SimCharacterDeathExtensions.Environment, "the test");
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        if (bothBlueSeatsDie)
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { CasterDps, MainTank }), run.ToString);
        else
        {
            Assert.That(run.Deaths.Skip(1).Select(death => death.Role), Is.EquivalentTo(PerRole.All.Except([CasterDps])), run.ToString);
            Assert.That(run.Deaths.Skip(1).Select(death => (death.Time, death.Cause.Contains(TeaP2Nisi.NotHeldAsJudged))), Is.All.EqualTo((54.51f, true))
                .Using<(float, bool)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2));
        }
    }

    // M1, green, is put 0.9 y north of M2, orange, at 55.5, before the clearing, or at 57.5, after it.
    [TestCase(55.5f, true)]
    [TestCase(57.5f, false)]
    public void TheNisiStillPassAndClashUntilTheClearing(float putAt, bool clash)
    {
        var run = TheStage.Run(MainTank, probe: p =>
        {
            if (!p.Crossed(putAt)) return;
            var orange = Stage.PlaceOf(TeaP2NisiColour.Beta);
            Scenario.Put(p, MeleeDpsA, orange.X, orange.Y - 0.9f);
        });

        if (!clash)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Nisi.TookASecondNisi))), Is.EquivalentTo(new[] { (MeleeDpsA, true), (MeleeDpsB, true) }),
            run.ToString);
        Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(55.5f).Within(0.05f));
    }

    // H1 is given no colour back as the part starts: nobody carries green to pass on, which kills nobody until Gavel.
    [Test]
    public void AColourLostEarlierInTheFightIsPaidForHere()
    {
        var run = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, NoColourAtTheStartFor = [RegenHealer] }.Run(MainTank);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Time, death.Cause.Contains(TeaP2Nisi.NotHeldAsJudged))), Is.All.EqualTo((54.51f, true))
            .Using<(float, bool)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2));
    }
}
