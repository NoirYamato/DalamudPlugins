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

// The Verdict part as a whole, played with no strat (TeaP2BjccStage, whose header has the timeline): each cast at its
// time, the Final Judgments, the second and third stacks and the tornadoes they raise, and the end of a run of the part
// alone.
public class TeaP2BjccVerdictTests
{
    internal static readonly Stage TheStage = new() { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict };

    [Test]
    public void EveryoneWhereTheFightAsksSurvivesAndTheRunEndsASecondAfterThePartsLastLine()
    {
        var run = TheStage.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(61.0f, 61.4f), "the timeline ends at 60.1, and the run reports a second after");
    }

    [Test]
    public void EachCastComesAtItsTimeFromItsCasterWithItsBar()
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MainTank, probe: watch.See);

        Assert.That(run.Passed, run.ToString);
        var bruteJustice = watch.Spawned(P2BNpcBaseId.BruteJustice).Single();
        var cruiseChaser = watch.Spawned(P2BNpcBaseId.CruiseChaser).Single();
        Assert.Multiple(() =>
        {
            AssertBars(watch.Bars(P2ActionId.Verdict), [(2.3f, bruteJustice, 3.7f)]);
            AssertBars(watch.Bars(P2ActionId.LimitCut), [(9.42f, cruiseChaser, 1.7f)]);
            AssertBars(watch.Bars(P2ActionId.Flarethrower), [(9.44f, bruteJustice, 3.6f)]);
            AssertBars(watch.Bars(P2ActionId.Whirlwind), [(21.54f, cruiseChaser, 3.7f)]);
            AssertBars(watch.Bars(P2ActionId.PropellerWind), [(46.69f, cruiseChaser, 5.7f)]);
            AssertBars(watch.Bars(P2ActionId.Gavel), [(49.81f, bruteJustice, 4.7f)]);
            foreach (var bar in new[] { P2ActionId.Verdict, P2ActionId.LimitCut, P2ActionId.Flarethrower, P2ActionId.PropellerWind })
                Assert.That(watch.Sent("ability", bar).Single().Hits, Is.Empty, $"{bar} goes out at nobody");
            Assert.That(watch.Sent("ability", P2ActionId.FlarethrowerCone).Select(cone => (cone.At, cone.Actor)), Is.EqualTo(new[] { (13.7f, bruteJustice) })
                .Using<(float, string)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2), "the cone, from Brute Justice himself");
            Assert.That(watch.Sent("ability", P2ActionId.CrashingWave, P2ActionId.CrashingThunder).Select(stack => stack.At),
                Is.EqualTo(new[] { 4.53f, 4.53f, 34.26f, 34.26f }).Within(0.05f), "the second and third stacks");
            foreach (var raidwide in new[] { P2ActionId.Whirlwind, P2ActionId.Gavel })
                Assert.That(watch.Sent("ability", raidwide).Single().Hits, Is.EquivalentTo(PerRole.All), $"{raidwide} hits everyone, and kills nobody");
            Assert.That(watch.Sent("cast", P2ActionId.FinalSentenceInstant).Concat(watch.Sent("ability", P2ActionId.FinalSentenceInstant)), Is.Empty,
                "nothing is cast for Final Sentence");
        });
    }

    // Under godmode, played on to 70: nothing goes out from the timeline's end on, and nobody is reported.
    [Test]
    public void PlayedOnPastItsEndNothingGoesOutAndNothingIsReported()
    {
        var watch = new Scenario.Watch();
        IReadOnlyList<string> chat = [];
        var played = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, GodMode = true }.Run(MainTank, stopAt: 70f, runOn: true, probe: p =>
        {
            watch.See(p);
            chat = p.Chat.ToList();
        });

        Assert.That(played.Failure, Is.Null, played.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(played.Deaths, Is.Empty, played.ToString);
            Assert.That(chat.Where(line => line.Contains(" died: ")), Is.Empty, () => string.Join(Environment.NewLine, chat));
            Assert.That(watch.Sent("ability", P2ActionId.Verdict, P2ActionId.LimitCut, P2ActionId.Flarethrower, P2ActionId.FlarethrowerCone, P2ActionId.Whirlwind,
                P2ActionId.PropellerWind, P2ActionId.Gavel, P2ActionId.CrashingWave, P2ActionId.CrashingThunder, P2ActionId.Drainage).Where(sent => sent.At > 57.1f),
                Is.Empty, "nothing goes out after the clearing");
        });
    }

    // -- A start here --

    // With the main tank's ice or the off tank's: the Gelid Gaol on D, and the grown ice 8.8 y from D on the ice tank's
    // side, with the bots' way round it, until it fades at 0.92; no tornado stands.
    [TestCase(MainTank, 22f)]
    [TestCase(OffTank, 173f)]
    public void AStartHereFindsTheGaolOnDAndTheGrownIceUntilItFades(PartyRole iceOn, float fromD)
    {
        (Vector3? Gaol, Vector3? Ice, int Tornadoes) atTheStart = default;
        var grown = new List<(bool Stands, int Obstacles)>();
        var run = new Stage { First = TeaP2BjccPart.Verdict, Last = TeaP2BjccPart.Verdict, IceOn = iceOn }.Run(MainTank, stopAt: 1.2f, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (p.Crossed(0.1f)) atTheStart = (fight.Gaol.StandsOn, fight.Ice.LandedOn, fight.Tornadoes.Count);
            foreach (var at in new[] { 0.85f, 1.0f })
                if (p.Crossed(at)) grown.Add((fight.Ice.GrownStands, p.World.Obstacles.All.Count));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(Scenario.Flat(atTheStart.Gaol!.Value), Stage.D), Is.LessThan(0.01f), "the gaol on D");
            Assert.That(Vector2.Distance(Scenario.Flat(atTheStart.Ice!.Value), Stage.Off(Stage.D, 8.8f, fromD)), Is.LessThan(0.01f), "the grown ice");
            Assert.That(atTheStart.Tornadoes, Is.Zero);
            Assert.That(grown, Is.EqualTo(new[] { (true, 1), (false, 0) }), "the grown ice and its way round it, then neither");
        });
    }

    // -- The Final Judgments --

    [Test]
    public void TheFinalJudgmentsLandOnEveryLivingSeatWithPenaltyIIIAndNoTimer()
    {
        var watch = new Scenario.Watch();
        var judged = new Dictionary<PartyRole, TeaP2NisiColour?>();
        var run = TheStage.Run(MainTank, stopAt: 8f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(7.05f)) foreach (var seat in PerRole.All) judged[seat] = Stage.Fight(p).Nisi.Judgment(p.Member(seat)!);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(judged.Values, Is.All.Null, "none before 7.1");
            foreach (var (seat, colour) in TheStage.Verdict)
            {
                Assert.That(watch.Gained(seat, TeaP2Nisi.JudgmentStatusOf(colour)), Is.EqualTo(new[] { (7.1f, 0f) })
                    .Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.01f), $"{seat}'s Final Judgment, with no timer");
                Assert.That(watch.Gained(seat, P2StatusId.FinalJudgmentPenaltyIII), Is.EqualTo(new[] { (7.1f, 0f) })
                    .Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.01f), $"{seat}'s Penalty III");
            }
        });
    }

    // M2 walks past the rim at 6.0, before the judgments: it takes neither, and its colour is kept.
    [Test]
    public void ASeatDeadAsTheyLandTakesNeither()
    {
        var watch = new Scenario.Watch();
        TeaP2NisiColour? kept = null;
        var run = TheStage.Run(MeleeDpsB, stopAt: 8f, takeovers: new Takeover(6f, new Vector2(-21f, 0f)), probe: p =>
        {
            watch.See(p);
            if (p.Crossed(7.5f)) kept = Stage.Fight(p).Nisi.Judgment(p.Member(MeleeDpsB)!);
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MeleeDpsB }), run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(watch.Gained(MeleeDpsB, TeaP2Nisi.JudgmentStatusOf(TeaP2NisiColour.Beta)), Is.Empty);
            Assert.That(watch.Gained(MeleeDpsB, P2StatusId.FinalJudgmentPenaltyIII), Is.Empty);
            Assert.That(kept, Is.EqualTo(TeaP2NisiColour.Beta));
            Assert.That(watch.Gained(ShieldHealer, P2StatusId.FinalJudgmentPenaltyIII), Has.Count.EqualTo(1), "the living take theirs");
        });
    }

    // -- The second and third stacks --

    [Test]
    public void TheSecondStacksTakeThreeInTheWaterAndTwoInTheLightningAndMoveOn()
    {
        var watch = new Scenario.Watch();
        var carriers = new List<(PartyRole? Water, PartyRole? Lightning)>();
        var run = TheStage.Run(MainTank, stopAt: 6f, probe: p =>
        {
            watch.See(p);
            var compressed = Stage.Fight(p).Compressed;
            foreach (var at in new[] { 4.5f, 5.25f })
                if (p.Crossed(at)) carriers.Add((Scenario.Seat(compressed.Carrier(TeaP2Element.Water)), Scenario.Seat(compressed.Carrier(TeaP2Element.Lightning))));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(watch.Sent("ability", P2ActionId.CrashingWave).Single().Hits, Is.EquivalentTo(new[] { CasterDps, RegenHealer, PhysRangedDps }));
            Assert.That(watch.Sent("ability", P2ActionId.CrashingThunder).Single().Hits, Is.EquivalentTo(new[] { MainTank, ShieldHealer }));
            Assert.That(carriers, Is.EqualTo(new (PartyRole?, PartyRole?)[] { (CasterDps, MainTank), (RegenHealer, ShieldHealer) }),
                "the water to the State's next, the lightning to the other in it");
            AssertGained(watch, CasterDps, P2StatusId.WaterResistanceDown, 5.155f, 31f);
            AssertGained(watch, MainTank, P2StatusId.LightningResistanceDown, 5.155f, 31f);
            AssertGained(watch, RegenHealer, P2StatusId.CompressedWater, 5.2f, 29f);
            AssertGained(watch, ShieldHealer, P2StatusId.CompressedLightning, 5.2f, 29f);
        });
    }

    [Test]
    public void TheThirdStacksTakeFourInTheWaterAndTwoInTheLightningAndMoveOn()
    {
        var watch = new Scenario.Watch();
        (PartyRole? Water, PartyRole? Lightning) next = default;
        var run = TheStage.Run(MainTank, stopAt: 36f, probe: p =>
        {
            watch.See(p);
            var compressed = Stage.Fight(p).Compressed;
            if (p.Crossed(35f)) next = (Scenario.Seat(compressed.Carrier(TeaP2Element.Water)), Scenario.Seat(compressed.Carrier(TeaP2Element.Lightning)));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(watch.Sent("ability", P2ActionId.CrashingWave)[1].Hits, Is.EquivalentTo(new[] { RegenHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps }));
            Assert.That(watch.Sent("ability", P2ActionId.CrashingThunder)[1].Hits, Is.EquivalentTo(new[] { ShieldHealer, OffTank }));
            Assert.That(next, Is.EqualTo(((PartyRole?)PhysRangedDps, (PartyRole?)OffTank)), "the water to the State's next, the lightning to the off tank");
            AssertGained(watch, RegenHealer, P2StatusId.WaterResistanceDown, 34.885f, 31f);
            AssertGained(watch, ShieldHealer, P2StatusId.LightningResistanceDown, 34.885f, 31f);
        });
    }

    // R2, the second water's carrier, under its Resistance Down to 36.155, is put beside the third water's carrier at 34.0.
    [Test]
    public void TheSecondWatersCarrierInTheThirdDiesOfIt()
    {
        var run = TheStage.Run(MainTank, probe: p =>
        {
            if (p.Crossed(34f)) Scenario.Put(p, CasterDps, Stage.TheThirdWatersCarrier.X - 4f, Stage.TheThirdWatersCarrier.Y);
        });

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, CasterDps, P2ActionId.CrashingWave, 34.26f, TeaP2Compressed.SecondCrashingWave);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // The main tank, under the second lightning's Resistance Down, is put between the healer and the off tank at 34.0.
    [Test]
    public void TheMainTankInTheThirdLightningDiesOfItAndTheThreeLeaveNobodyToTakeIt()
    {
        var run = TheStage.Run(MainTank, takeovers: new Takeover(34f, Stage.TheThirdLightningsHealer + new Vector2(2f, 2f)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Where(death => death.Cause.Contains(TeaP2Compressed.SecondCrashingThunder)).Select(death => death.Role), Is.EqualTo(new[] { MainTank }));
            Assert.That(run.Deaths.Where(death => death.Cause.Contains(TeaP2Compressed.ThunderCaughtTooMany)).Select(death => death.Role),
                Is.EquivalentTo(new[] { ShieldHealer, OffTank }));
            Assert.That(run.Deaths.Where(death => death.Cause.Contains(TeaP2Compressed.NobodyToTakeTheLightning)).Select(death => death.Role),
                Is.EquivalentTo(PerRole.All.Except([MainTank, ShieldHealer, OffTank])));
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(34.26f).Within(0.05f));
        });
    }

    // R1 and M2 leave the third water at 34.0: the carrier and M1 are left in it.
    [Test]
    public void TheThirdWaterSharedByTwoKillsBothAndLeavesNobodyToTakeIt()
    {
        var run = TheStage.Run(MainTank, probe: p =>
        {
            if (!p.Crossed(34f)) return;
            Scenario.Put(p, PhysRangedDps, 15f, 5f);
            Scenario.Put(p, MeleeDpsB, 3f, -15f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Where(death => death.Cause.Contains(TeaP2Compressed.WaterSharedByTooFew)).Select(death => death.Role),
                Is.EquivalentTo(new[] { RegenHealer, MeleeDpsA }));
            Assert.That(run.Deaths.Where(death => death.Cause.Contains(TeaP2Compressed.NobodyToTakeTheWater)).Select(death => death.Role),
                Is.EquivalentTo(PerRole.All.Except([RegenHealer, MeleeDpsA])));
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(34.26f).Within(0.05f));
        });
    }

    // H2, with the first water's Resistance Down, is put 12 y from the main tank at 4.0: the main tank, alone in the
    // second lightning, takes it back under its own Resistance Down and lives; at the third, alone in it again, it dies of
    // it, and nobody is left to take it.
    [Test]
    public void ALoneLightningCarrierTakesItBackAndDiesOfItAtItsNextGoOff()
    {
        var after = new List<(float At, PartyRole? Carrier, bool ResistanceDown)>();
        var run = TheStage.Run(MainTank, probe: p =>
        {
            if (p.Crossed(4f)) Scenario.Put(p, ShieldHealer, 0f, -3.9f);
            var compressed = Stage.Fight(p).Compressed;
            foreach (var at in new[] { 5.3f, 34f })
                if (p.Crossed(at))
                    after.Add((at, Scenario.Seat(compressed.Carrier(TeaP2Element.Lightning)), compressed.HasResistanceDown(p.Member(MainTank)!, TeaP2Element.Lightning)));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(after, Is.EqualTo(new (float, PartyRole?, bool)[] { (5.3f, MainTank, true), (34f, MainTank, true) }), "it took it back");
            Assert.That(run.Deaths.First().Role, Is.EqualTo(MainTank), run.ToString);
            Assert.That(run.Deaths.First().Cause, Does.Contain(TeaP2Compressed.SecondCrashingThunder));
            Assert.That(run.Deaths.First().Time, Is.EqualTo(34.26f).Within(0.05f));
            Assert.That(run.Deaths.Skip(1).Select(death => death.Role), Is.EquivalentTo(PerRole.All.Except([MainTank])));
            Assert.That(run.Deaths.Skip(1).Select(death => death.Cause), Is.All.Contain(TeaP2Compressed.NobodyToTakeTheLightning));
        });
    }

    // -- The tornadoes --

    // R2, the second water's carrier, steps 3 y west of B at 5.0, after the water went off and before its spot is read.
    [Test]
    public void TheSecondTornadoRisesWhereTheWatersCarrierStoodHalfASecondAfterIt()
    {
        Vector3? risesOn = null;
        var roseAt = float.NaN;
        var run = TheStage.Run(MainTank, stopAt: 6f, probe: p =>
        {
            if (p.Crossed(5f)) Scenario.Put(p, CasterDps, Stage.B.X - 3f, Stage.B.Y);
            if (float.IsNaN(roseAt) && Stage.Fight(p).Tornadoes.Count > 0) (roseAt, risesOn) = (p.Time, Stage.Fight(p).Tornadoes[0].Centre);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(roseAt, Is.EqualTo(5.53f).Within(0.05f));
        Assert.That(Vector2.Distance(Scenario.Flat(risesOn!.Value), Stage.B - new Vector2(3f, 0f)), Is.LessThan(0.01f));
    }

    // From its first check at 9.22, the wave + 4.69: M1 is put 7.5 y from it at 9.2 and is tethered, and drained 0.3 s
    // later with M2 6.4 y from it; R1, 6.6 y from it, lives. Before then H2 stood on it from 6.0 to 9.0, harmlessly.
    [Test]
    public void TheSecondTornadoTethersTheNearestWithinItsReachFromItsFirstCheck()
    {
        var tetheredAt = float.NaN;
        var run = TheStage.Run(MainTank, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (p.Crossed(6f)) Scenario.Put(p, ShieldHealer, Stage.B.X, Stage.B.Y);
            if (p.Crossed(9f)) Scenario.Put(p, ShieldHealer, -0.49f, -1.9f);
            if (p.Crossed(9.2f))
            {
                var m1 = Stage.B + new Vector2(0f, 7.5f);
                Scenario.Put(p, MeleeDpsA, m1.X, m1.Y);
                Scenario.Put(p, MeleeDpsB, m1.X - 6.4f, m1.Y);
                Scenario.Put(p, PhysRangedDps, m1.X + 6.6f * MathF.Sin(1f), m1.Y + 6.6f * MathF.Cos(1f));
            }
            if (float.IsNaN(tetheredAt) && fight.Tornadoes.Count > 0 && fight.Tornadoes[0].Tethered is not null) tetheredAt = p.Time;
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(tetheredAt, Is.EqualTo(9.22f).Within(0.05f));
            Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Tornado.DrainedByATornado), death.Cause.Contains(TeaP2Tornado.InATornadosDrainage))),
                Is.EquivalentTo(new[] { (MeleeDpsA, true, false), (MeleeDpsB, false, true) }), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(9.52f).Within(0.05f));
        });
    }

    // M1 is put 7.7 y from it at 9.0 and stays until 13.0: past its reach.
    [Test]
    public void TheSecondTornadoTethersNobodyPastItsReach()
    {
        var tethered = false;
        var run = TheStage.Run(MainTank, stopAt: 14f, probe: p =>
        {
            if (p.Crossed(9f)) Scenario.Put(p, MeleeDpsA, Stage.B.X, Stage.B.Y + 7.7f);
            if (p.Crossed(13f)) Scenario.Put(p, MeleeDpsA, -7.19f, -7.12f);
            tethered |= Stage.Fight(p).Tornadoes.Any(tornado => tornado.Tethered is not null);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(tethered, Is.False);
    }

    // The third: from its first check at 38.95 M1 is put 7.0 y from it and drained; at the clearing, 57.01, it leaves
    // with every Nisi: R1, put 7.0 y from it at 57.5, is never tethered.
    [TestCase(38.9f, true)]
    [TestCase(57.5f, false)]
    public void TheThirdTornadoChecksFromTheWavePlusFourPointSixNineUntilGavelsClearing(float putAt, bool drained)
    {
        var tetheredAt = float.NaN;
        var gone = float.NaN;
        var run = TheStage.Run(MainTank, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (p.Crossed(putAt) && fight.Tornadoes.Count > 1)
                Scenario.Put(p, drained ? MeleeDpsA : PhysRangedDps, fight.Tornadoes[1].Centre.X, fight.Tornadoes[1].Centre.Z + 7f);
            if (float.IsNaN(tetheredAt) && fight.Tornadoes.Count > 1 && fight.Tornadoes[1].Tethered is not null) tetheredAt = p.Time;
            if (float.IsNaN(gone) && fight.Tornadoes.Count > 1 && fight.Tornadoes[1].Gone) gone = p.Time;
        });

        if (drained)
        {
            TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.Drainage, 39.25f, TeaP2Tornado.DrainedByATornado);
            Assert.That(tetheredAt, Is.EqualTo(38.95f).Within(0.05f));
        }
        else
        {
            Assert.That(run.Passed, run.ToString);
            Assert.That(gone, Is.EqualTo(57.01f).Within(0.05f), "it leaves at the clearing");
            Assert.That(tetheredAt, Is.NaN);
        }
    }

    [Test]
    public void GoingPastTheRimKills()
    {
        var run = TheStage.Run(MeleeDpsA, takeovers: new Takeover(8f, new Vector2(0f, 20.5f)));

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, SimCharacterDeathExtensions.Environment, 8f, TeaZone.WentPastTheRim);
    }

    private static void AssertGained(Scenario.Watch watch, PartyRole seat, ushort statusId, float at, float seconds)
        => Assert.That(watch.Gained(seat, statusId).Where(gain => gain.At > at - 1f), Is.EqualTo(new[] { (at, seconds) })
            .Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.1f), $"{seat}'s {statusId}");

    internal static void AssertBars(IReadOnlyList<(float At, string Actor, float Bar)> bars, (float At, string Actor, float Bar)[] expected)
        => Assert.That(bars, Is.EquivalentTo(expected).Using<(float At, string Actor, float Bar), (float At, string Actor, float Bar)>(
            (a, b) => MathF.Abs(a.At - b.At) < 0.05f && a.Actor == b.Actor && MathF.Abs(a.Bar - b.Bar) < 0.01f));
}
