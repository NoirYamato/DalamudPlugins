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

// Missile Command's Enumerations, on the stage (TeaP2BjccStage), from a start here: the markers at 8.08 on the pinned
// pair, M2 and R2 by default, and at 13.2 a circle round each marked player where it stands then, which must hold exactly
// three: by default the left one H1, M2 and M1 and the right one H2, R2 and R1. A wrong count kills everyone in the
// circle, and anyone in both everyone in either, at once, a tank under its invulnerability too.
public class TeaP2BjccEnumerationTests
{
    private static readonly Stage TheStage = TeaP2BjccMissileCommandTests.TheStage;

    private static readonly Stage InGodmode = new() { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, GodMode = true };

    // M2, the player, marked, walks 3 y north of the left stack's centre at 10.0: its Enumeration goes off round it there.
    [Test]
    public void EachGoesOffRoundItsMarkedPlayerWhereItStandsAsItGoesOff()
    {
        var watch = new Scenario.Watch();
        var moved = Stage.LeftCentre + new Vector2(0f, -3f);
        var run = InGodmode.Run(MeleeDpsB, stopAt: 13.5f, takeovers: new Takeover(10f, moved), probe: watch.See);

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        var enumerations = watch.Sent("ability", P2ActionId.Enumeration);
        Assert.Multiple(() =>
        {
            Assert.That(enumerations.Select(each => each.Position), Is.EquivalentTo(new[] { moved, Stage.RightCentre })
                .Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.05f));
            Assert.That(watch.DamageShown(P2ActionId.Enumeration), Is.Empty, "a right count shows no damage, nor does a wrong one");
            foreach (var marked in new[] { MeleeDpsB, CasterDps })
                Assert.That(watch.ActorControls(watch.ActorOf(marked), 0x22).Where(marker => marker.At > 1f).Select(marker => marker.At), Is.EqualTo(new[] { 8.08f }).Within(0.05f));
        });
    }

    // H1, the player, leaves the left stack at 12.0 for the north wall's east end: M2 and M1 are left in it, and die.
    [Test]
    public void AnEnumerationOfTwoKillsBoth()
    {
        var run = TheStage.Run(RegenHealer, stopAt: 14f, takeovers: new Takeover(12f, new Vector2(10f, -14f)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { MeleeDpsB, MeleeDpsA }), run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Time, death.ActionId)), Is.All.EqualTo((13.2f, (uint?)P2ActionId.Enumeration))
            .Using<(float, uint?)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2));
        Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contain(TeaP2Enumerations.AnEnumerationHeldTheWrongCount));
    }

    // The off tank, the player, walks the given distance north of the left stack's centre, where M2 is marked, at 12.0.
    [TestCase(4.9f, true)]
    [TestCase(5.1f, false)]
    public void AFourthInACircleKillsAllFour(float fromItsCentre, bool counts)
    {
        var run = TheStage.Run(OffTank, stopAt: 14f, takeovers: new Takeover(12f, Stage.LeftCentre + new Vector2(0f, -fromItsCentre)));

        if (!counts)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { OffTank, RegenHealer, MeleeDpsA, MeleeDpsB }), run.ToString);
        Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(13.2f).Within(0.05f));
        Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contain(TeaP2Enumerations.AnEnumerationHeldTheWrongCount));
    }

    // As above 4.9 y out, under Holmgang from 11.9: the four die all the same, the off tank among them.
    [Test]
    public void AnInvulnerabilityTakesNobodyThroughAWrongCount()
    {
        var run = TheStage.Run(OffTank, stopAt: 14f, takeovers: new Takeover(12f, Stage.LeftCentre + new Vector2(0f, -4.9f)), probe: p =>
        {
            if (p.Crossed(11.9f)) p.Member(OffTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { OffTank, RegenHealer, MeleeDpsA, MeleeDpsB }), run.ToString);
        Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contain(TeaP2Enumerations.AnEnumerationHeldTheWrongCount));
    }

    // M2, marked, falls past the rim at 12.0: only R2's goes off, and the left stack's two live.
    [Test]
    public void AMarkedPlayerDeadByThenHasNoCircle()
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MeleeDpsB, stopAt: 14f, takeovers: new Takeover(12f, new Vector2(-20.5f, 0f)), probe: watch.See);

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaZone.WentPastTheRim))), Is.EqualTo(new[] { (MeleeDpsB, true) }), run.ToString);
        Assert.That(watch.Sent("ability", P2ActionId.Enumeration).Select(each => each.Position), Is.EqualTo(new[] { Stage.RightCentre })
            .Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.05f));
    }

    // M2, marked, a bot, is put a yalm east of the left stack's centre at 12.0, and the off tank, the player, halfway
    // between it and R2 on the right centre, within 5 y of both: everyone in either circle dies, and with the second
    // water's carrier, R2, among them its Punishing takes the main tank.
    [Test]
    public void ASeatInBothKillsEveryoneInEither()
    {
        var left = Stage.LeftCentre + new Vector2(1f, 0f);
        var run = TheStage.Run(OffTank, stopAt: 14f, takeovers: new Takeover(12f, (left + Stage.RightCentre) / 2f), probe: p =>
        {
            if (p.Crossed(12f)) Scenario.Put(p, MeleeDpsB, left.X, left.Y);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var atOnce = run.Deaths.Where(death => death.Time < 13.25f).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(atOnce.Select(death => death.Role), Is.EquivalentTo(new[] { OffTank, RegenHealer, MeleeDpsA, MeleeDpsB, ShieldHealer, PhysRangedDps, CasterDps }),
                run.ToString);
            Assert.That(atOnce.Select(death => death.Cause), Is.All.Contain(TeaP2Enumerations.InBothEnumerations));
            Assert.That(run.Deaths.Except(atOnce).Select(death => (death.Role, death.Cause.Contains(TeaP2Compressed.WaterCarrierDied))), Is.EqualTo(new[] { (MainTank, true) }),
                run.ToString);
        });
    }

    // Each pair of four damage dealers, its stacks as LPDU's split strat forms them: M1 and R1 trade stacks for a pair of
    // one stack's damage dealers. The whole part plays with nobody dying.
    [TestCase(MeleeDpsA, MeleeDpsB)]
    [TestCase(MeleeDpsA, PhysRangedDps)]
    [TestCase(MeleeDpsA, CasterDps)]
    [TestCase(MeleeDpsB, PhysRangedDps)]
    [TestCase(MeleeDpsB, CasterDps)]
    [TestCase(PhysRangedDps, CasterDps)]
    public void EachPairResolvesWithItsStacksAsTheSplitStratFormsThem(PartyRole first, PartyRole second)
    {
        var stacks = new List<IReadOnlyList<PartyRole>>();
        var run = new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, Enumeration = (first, second) }.Run(MainTank, probe: p =>
        {
            if (!p.Crossed(13.15f)) return;
            foreach (var marked in new[] { first, second })
            {
                var at = p.Member(marked)!.Position;
                stacks.Add(PerRole.All.Where(seat => TeaParty.Apart(p.Member(seat)!.Position, at) <= P2Geometry.EnumerationRadius).ToList());
            }
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(stacks.Select(stack => stack.Count), Is.EqualTo(new[] { 3, 3 }), string.Join(" | ", stacks.Select(stack => string.Join(",", stack))));
        Assert.That(stacks.SelectMany(stack => stack), Is.Unique);
    }
}
