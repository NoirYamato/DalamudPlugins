using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Nisi through the Verdict part, on the stage (TeaP2BjccStage): the group the first Nisi landed on holds its own
// colours back from the second pass as the part starts; the third pass at 19.9 hands each seat of the other group its
// own Final Judgment's colour, and the line-up from 36.0 hands each of the first group its own.
public class TeaP2BjccThirdPassTests
{
    private static readonly IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> OnTheDamageDealers =
        [(MeleeDpsA, TeaP2NisiColour.Alpha), (MeleeDpsB, TeaP2NisiColour.Beta), (PhysRangedDps, TeaP2NisiColour.Gamma), (CasterDps, TeaP2NisiColour.Delta)];

    // With the Nisi on the supports, each damage dealer walks onto the support that holds its own Final Judgment's colour;
    // with them on the damage dealers, each walks onto the support judged the colour it holds. Either way the part plays
    // on to Gavel with nobody dead.
    [TestCase(true)]
    [TestCase(false)]
    public void TheThirdPassHandsEachOfTheOtherGroupItsOwnFinalJudgmentsColour(bool onTheSupports)
    {
        var stage = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, Nisi = onTheSupports ? new Stage().Nisi : OnTheDamageDealers };
        var atTheStart = new Dictionary<PartyRole, TeaP2NisiColour?>();
        var afterThePass = new Dictionary<PartyRole, (TeaP2NisiColour? Colour, float SecondsLeft)>();
        IReadOnlyList<(PartyRole? From, PartyRole? To)> passes = [];
        var run = stage.Run(MainTank, probe: p =>
        {
            var nisi = Stage.Fight(p).Nisi;
            if (p.Crossed(0.2f)) foreach (var seat in PerRole.All) atTheStart[seat] = nisi.Held(p.Member(seat)!);
            if (p.Crossed(20.2f))
            {
                foreach (var seat in PerRole.All) afterThePass[seat] = (nisi.Held(p.Member(seat)!), nisi.SecondsLeft(p.Member(seat)!));
                passes = nisi.Passes.Select(pass => (Scenario.Seat(pass.From), Scenario.Seat(pass.To))).ToList();
            }
        });

        Assert.That(run.Passed, run.ToString);
        var groupA = stage.GroupA;
        Assert.Multiple(() =>
        {
            foreach (var seat in PerRole.All)
            {
                Assert.That(atTheStart[seat], groupA.Contains(seat) ? Is.EqualTo(stage.Nisi.Single(nisi => nisi.Seat == seat).Colour) : Is.Null, $"{seat} at the start");
                if (groupA.Contains(seat)) continue;
                Assert.That(afterThePass[seat].Colour, Is.EqualTo(stage.JudgedOf(seat)), $"{seat} after the third pass");
                Assert.That(afterThePass[seat].SecondsLeft, Is.EqualTo(36f - 0.3f).Within(0.1f), $"{seat}'s copy, a fresh 36 s from 19.9");
            }
            Assert.That(passes.Select(pass => pass.To), Is.EquivalentTo(PerRole.All.Except(groupA).Cast<PartyRole?>()), "one copy to each of the other group");
        });
    }

    // With the Nisi on the supports, H1 is put back on M1 at 20.6, after their pass: as H1's own colour runs out at 26.75 it
    // takes it back from M1 with a fresh 36 s, which is why each pair parts at once.
    [Test]
    public void APairKeptTogetherPastTheGiversRunOutGivesTheColourBackWithAFreshThirtySixSeconds()
    {
        (TeaP2NisiColour? Colour, float SecondsLeft) h1 = default;
        var run = TeaP2BjccVerdictTests.TheStage.Run(MainTank, stopAt: 27.5f, probe: p =>
        {
            if (p.Crossed(20.6f))
            {
                var m1 = Stage.Flat(p.Member(MeleeDpsA)!.Position);
                Scenario.Put(p, RegenHealer, m1.X + 0.5f, m1.Y);
            }
            if (p.Crossed(27f)) h1 = (Stage.Fight(p).Nisi.Held(p.Member(RegenHealer)!), Stage.Fight(p).Nisi.SecondsLeft(p.Member(RegenHealer)!));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(h1.Colour, Is.EqualTo(TeaP2NisiColour.Delta), "green back, not its own purple");
        Assert.That(h1.SecondsLeft, Is.EqualTo(36f - 0.25f).Within(0.1f), "a fresh 36 s from 26.75");
    }

    // The supports carry once the Nisi landed on the damage dealers: each of them takes the colour it was judged from the
    // damage dealer that joins it at 36.0, or at 46.8 for the off tank.
    [Test]
    public void TheLineUpHandsEachPartnerItsOwnColour()
    {
        var stage = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, Nisi = OnTheDamageDealers };
        var atTheDecision = new Dictionary<PartyRole, TeaP2NisiColour?>();
        var run = stage.Run(MainTank, probe: p =>
        {
            if (p.Crossed(54.4f)) foreach (var seat in PerRole.All) atTheDecision[seat] = Stage.Fight(p).Nisi.Held(p.Member(seat)!);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(PerRole.All.Select(seat => atTheDecision[seat]), Is.EqualTo(PerRole.All.Select(seat => (TeaP2NisiColour?)stage.JudgedOf(seat))));
    }
}
