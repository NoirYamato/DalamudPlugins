using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Fight = AnoMech.Scenarios.Tea.TeaP2BruteJusticeAndCruiseChaser;
using Scenario = AnoMech.Tests.TeaP2BjccScenarioTests;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// Compressed Water and Compressed Lightning, on the stage (TeaP2BjccStage, whose header has the timeline): they land at
// 24.1 for 29 s, run out at 53.1 and go off at 53.2, the water on H2 on D with H1 and R2, the lightning on R1 with the
// main tank. Each Resistance Down lands at 53.825, each debuff on its next carrier at 53.87. A second go-off, which the
// part has none of, and the rules a start leaves in place are played on the piece alone.
public class TeaP2BjccCompressedTests
{
    private static readonly Stage TheStage = TeaP2BjccChakramsScenarioTests.TheStage;

    private const float GoesOff = 53.2f;

    // -- The landing --

    [Test]
    public void TheyLandOnTheRolledSeatsForTwentyNineSecondsWithTheirMarkers()
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MainTank, stopAt: 25f, probe: watch.See);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(watch.Gained(ShieldHealer, P2StatusId.CompressedWater), Is.EqualTo(new[] { (24.1f, 29f) }).Using<(float, float)>(Near));
            Assert.That(watch.Gained(PhysRangedDps, P2StatusId.CompressedLightning), Is.EqualTo(new[] { (24.1f, 29f) }).Using<(float, float)>(Near));
            Assert.That(watch.ActorControls(watch.ActorOf(ShieldHealer), 0x22), Is.EqualTo(new[] { (24.1f, $"0x{P2LockonId.CompressedWater:X}") })
                .Using<(float, string)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2));
            Assert.That(watch.ActorControls(watch.ActorOf(PhysRangedDps), 0x22), Is.EqualTo(new[] { (24.1f, $"0x{P2LockonId.CompressedLightning:X}") })
                .Using<(float, string)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && a.Item2 == b.Item2));
        });
    }

    // The rolled water healer, H2, walks past the rim at 20.0, before Link-up goes out.
    [Test]
    public void ARolledSeatDeadByThenGivesWayToTheNextOfItsOrder()
    {
        (PartyRole? Water, PartyRole? Lightning) carriers = default;
        var run = TheStage.Run(ShieldHealer, stopAt: 24.5f, takeovers: new Takeover(20f, new Vector2(-21f, 0f)), probe: p =>
        {
            if (p.Crossed(24.2f)) carriers = Carriers(p);
        });

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { ShieldHealer }), run.ToString);
        Assert.That(carriers, Is.EqualTo(((PartyRole?)RegenHealer, (PartyRole?)PhysRangedDps)));
    }

    // The four damage dealers walk past the rim at 20.0, and with `mainTankToo` the main tank as well.
    [TestCase(false, MainTank)]
    [TestCase(true, OffTank)]
    public void WithNoDamageDealerAliveTheLightningGoesToATank(bool mainTankToo, PartyRole takesIt)
    {
        (PartyRole? Water, PartyRole? Lightning) carriers = default;
        PartyRole[] walkOff = mainTankToo ? [.. TeaP2BjccState.DamageDealers, MainTank] : TeaP2BjccState.DamageDealers;
        var run = TheStage.Run(RegenHealer, stopAt: 24.5f, probe: p =>
        {
            if (p.Crossed(20f))
                foreach (var seat in walkOff)
                    Scenario.Put(p, seat, 0f, 21f);
            if (p.Crossed(24.2f)) carriers = Carriers(p);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(walkOff), run.ToString);
        Assert.That(carriers.Lightning, Is.EqualTo(takesIt));
    }

    // -- The water --

    // R2 steps away from D at 52.0, the given distance from H2, which carries the water on D.
    [TestCase(7.9f, false)]
    [TestCase(8.1f, true)]
    public void TheWaterTakesInEveryoneWithinEightYalmsOfItsCarrierAndNeedsThree(float r2FromTheCarrier, bool tooFew)
    {
        var spot = Stage.D + r2FromTheCarrier * Vector2.Normalize(new Vector2(1f, 1f));
        var run = TheStage.Run(MainTank, stopAt: 55f, probe: p =>
        {
            if (p.Crossed(52f)) Scenario.Put(p, CasterDps, spot.X, spot.Y);
        });

        if (!tooFew)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        AssertTheWaterSharedByTooFew(run, [ShieldHealer, RegenHealer]);
    }

    // H1 and R2 step away from D at 52.0: H2 stands alone in its water.
    [Test]
    public void ACarrierAloneInTheWaterDiesAndEveryoneElseWithIt()
    {
        var run = TheStage.Run(MainTank, stopAt: 55f, probe: p =>
        {
            if (!p.Crossed(52f)) return;
            Scenario.Put(p, RegenHealer, -5f, -5f);
            Scenario.Put(p, CasterDps, -5f, 5f);
        });

        AssertTheWaterSharedByTooFew(run, [ShieldHealer]);
    }

    private static void AssertTheWaterSharedByTooFew(ScenarioRun run, PartyRole[] inIt)
    {
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(GoesOff).Within(0.05f), "at once");
            Assert.That(run.Deaths.Where(death => inIt.Contains(death.Role)).Select(death => death.Cause), Is.All.Contain(TeaP2Compressed.WaterSharedByTooFew));
            Assert.That(run.Deaths.Where(death => !inIt.Contains(death.Role)).Select(death => death.Cause), Is.All.Contain(TeaP2Compressed.NobodyToTakeTheWater));
        });
    }

    // The order puts H2, the carrier, first and M1, which isn't in it, second: the water goes to H1.
    [TestCase(new[] { CasterDps }, CasterDps)]
    [TestCase(new[] { ShieldHealer, MeleeDpsA, RegenHealer }, RegenHealer)]
    public void TheWaterMovesToTheFirstSeatOfTheOrderItHitOtherThanItsCarrier(PartyRole[] order, PartyRole movesTo)
    {
        var watch = new Scenario.Watch();
        (PartyRole? Carrier, PartyRole? Next) at53p15 = default, at53p5 = default, at53p9 = default;
        var stage = new Stage
        {
            First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams,
            WaterMovesTo = order.Concat(PerRole.All.Except(order)).ToList(),
        };
        var run = stage.Run(MainTank, stopAt: 55f, probe: p =>
        {
            watch.See(p);
            var compressed = Stage.Fight(p).Compressed;
            (PartyRole?, PartyRole?) Slots() => (Scenario.Seat(compressed.Carrier(TeaP2Element.Water)), Scenario.Seat(compressed.Next(TeaP2Element.Water)));
            if (p.Crossed(53.15f)) at53p15 = Slots();
            if (p.Crossed(53.5f)) at53p5 = Slots();
            if (p.Crossed(53.9f)) at53p9 = Slots();
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(at53p15, Is.EqualTo(((PartyRole?)ShieldHealer, (PartyRole?)null)), "the carrier through its debuff's run-out at 53.1");
            Assert.That(at53p5, Is.EqualTo(((PartyRole?)null, (PartyRole?)movesTo)), "its next carrier from the go-off");
            Assert.That(at53p9, Is.EqualTo(((PartyRole?)movesTo, (PartyRole?)null)), "which carries it once it lands");
            Assert.That(watch.Gained(ShieldHealer, P2StatusId.WaterResistanceDown), Is.EqualTo(new[] { (53.825f, 31f) }).Using<(float, float)>(Near));
            Assert.That(watch.Gained(movesTo, P2StatusId.CompressedWater), Is.EqualTo(new[] { (53.87f, 29f) }).Using<(float, float)>(Near));
            Assert.That(watch.Sent("ability", P2ActionId.CrashingWave).Single().Hits, Is.EquivalentTo(new[] { ShieldHealer, RegenHealer, CasterDps }));
        });
    }

    // The old carrier, H2, or its next carrier, R2, walks past the rim at 53.5, between the go-off and the landing.
    [TestCase(ShieldHealer, false)]
    [TestCase(CasterDps, true)]
    public void ANextCarrierThatDiesBeforeItLandsSetsOffAPunishing(PartyRole walksOff, bool punishes)
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MainTank, stopAt: 56f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(53.5f)) Scenario.Put(p, walksOff, -21f, 0f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths[0].Role, Is.EqualTo(walksOff), run.ToString);
        if (!punishes)
        {
            Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
            Assert.That(watch.Sent("ability", P2ActionId.PunishingWave, P2ActionId.PunishingThunder), Is.Empty);
            return;
        }
        AssertPunished(watch, run, P2ActionId.PunishingWave, 53.5f, TeaP2Compressed.WaterCarrierDied);
    }

    // H2, which carries the water, or R1, which carries the lightning, walks past the rim at 40.0.
    [TestCase(ShieldHealer, P2ActionId.PunishingWave, TeaP2Compressed.WaterCarrierDied)]
    [TestCase(PhysRangedDps, P2ActionId.PunishingThunder, TeaP2Compressed.LightningCarrierDied)]
    public void ACarrierThatDiesBeforeItGoesOffSetsOffAPunishingWhichKillsEveryone(PartyRole carrier, uint punishing, string because)
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MainTank, stopAt: 42f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(40f)) Scenario.Put(p, carrier, -21f, 0f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths[0].Role, Is.EqualTo(carrier), run.ToString);
        AssertPunished(watch, run, punishing, 40f, because);
    }

    private static void AssertPunished(Scenario.Watch watch, ScenarioRun run, uint punishing, float diedAt, string because)
    {
        var cast = watch.Sent("ability", punishing).Single();
        var rest = run.Deaths.Skip(1).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(cast.At, Is.EqualTo(diedAt + 0.09f).Within(0.05f), "0.09 s after the death");
            Assert.That(rest.Select(death => death.Role), Is.EquivalentTo(PerRole.All.Except([run.Deaths[0].Role])), run.ToString);
            Assert.That(rest.Select(death => (death.ActionId, death.Time)), Is.All.EqualTo(((uint?)punishing, cast.At))
                .Using<(uint?, float)>((a, b) => a.Item1 == b.Item1 && MathF.Abs(a.Item2 - b.Item2) < 0.05f));
            Assert.That(rest.Select(death => death.Cause), Is.All.Contain(because));
            TeaP2BjccChakramsScenarioTests.AssertShownUnder(watch, [cast], P2BNpcNameId.BruteJustice, watch.Spawned(P2BNpcBaseId.BruteJustice).Single(), 1,
                "the Punishing");
        });
    }

    // -- The lightning --

    [Test]
    public void TheLightningMovesToTheOtherOfItsTwo()
    {
        var watch = new Scenario.Watch();
        var run = TheStage.Run(MainTank, stopAt: 55f, probe: watch.See);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(watch.Gained(PhysRangedDps, P2StatusId.LightningResistanceDown), Is.EqualTo(new[] { (53.825f, 31f) }).Using<(float, float)>(Near));
            Assert.That(watch.Gained(MainTank, P2StatusId.CompressedLightning), Is.EqualTo(new[] { (53.87f, 29f) }).Using<(float, float)>(Near));
            Assert.That(watch.Sent("ability", P2ActionId.CrashingThunder).Single().Hits, Is.EquivalentTo(new[] { PhysRangedDps, MainTank }));
        });
    }

    // The main tank steps 10 y from R1 at 52.0: R1 is alone in its lightning. Nothing is said of it.
    [Test]
    public void ALightningCarrierAloneTakesItBackAndNobodyDiesHere()
    {
        var watch = new Scenario.Watch();
        PartyRole? carrier = null;
        var saidBefore = 0;
        IReadOnlyList<string> said = [];
        var run = TheStage.Run(MainTank, stopAt: 55f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(52f))
            {
                Scenario.Put(p, MainTank, 0f, -8f);
                saidBefore = p.Chat.Count;
            }
            if (p.Crossed(53.95f)) carrier = Scenario.Seat(Stage.Fight(p).Compressed.Carrier(TeaP2Element.Lightning));
            if (p.Crossed(54.9f)) said = p.Chat.Skip(saidBefore).ToList();
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(said, Is.Empty, "what was said from the mistake on");
            Assert.That(carrier, Is.EqualTo(PhysRangedDps));
            Assert.That(watch.Gained(PhysRangedDps, P2StatusId.LightningResistanceDown), Is.EqualTo(new[] { (53.825f, 31f) }).Using<(float, float)>(Near));
            Assert.That(watch.Gained(PhysRangedDps, P2StatusId.CompressedLightning), Is.EqualTo(new[] { (24.1f, 29f), (53.87f, 29f) }).Using<(float, float)>(Near));
            Assert.That(watch.ActorControls(watch.ActorOf(PhysRangedDps), 0x22).Select(marker => marker.At), Is.EqualTo(new[] { 24.1f, 53.87f }).Within(0.05f),
                "its marker again");
        });
    }

    // M1 steps beside R1 at 52.0.
    [Test]
    public void ThreeInTheLightningDieAndEveryoneElseWithThem()
    {
        var run = TheStage.Run(MainTank, stopAt: 55f, probe: p =>
        {
            if (p.Crossed(52f)) Scenario.Put(p, MeleeDpsA, -3f, -14f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        PartyRole[] inIt = [PhysRangedDps, MainTank, MeleeDpsA];
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(GoesOff).Within(0.05f));
            Assert.That(run.Deaths.Where(death => inIt.Contains(death.Role)).Select(death => death.Cause), Is.All.Contain(TeaP2Compressed.ThunderCaughtTooMany));
            Assert.That(run.Deaths.Where(death => !inIt.Contains(death.Role)).Select(death => death.Cause), Is.All.Contain(TeaP2Compressed.NobodyToTakeTheLightning));
        });
    }

    // -- The second go-off and the rest, on the piece alone --
    // Everyone stands in a row 15 y north but whom the test puts; each element lands at 0.5 for 1.5 s and goes off at 2.0.

    // H2 carries Water Resistance Down from an earlier water, and stands in the next one with H1 and M1; M2 carries the
    // lightning with the main tank, which carries Lightning Resistance Down, in it. H1 and M1 walk out of the tornado that
    // rises on H1 at 3.0 before its first check, which comes before the run freezes for the deaths.
    [Test]
    public void ACarrierOfTheResistanceDownInTheNextStackOfItsElementDies()
    {
        var run = Piece((world, fight) =>
        {
            world.Events.Add(0.5f, () =>
            {
                Put(world, (RegenHealer, 0f, 0f), (ShieldHealer, 2f, 0f), (MeleeDpsA, -2f, 0f), (MeleeDpsB, 15f, 0f), (MainTank, 17f, 0f));
                fight.Compressed.Land(TeaP2Element.Water, world.Party.Get(RegenHealer)!, 1.5f);
                fight.Compressed.Land(TeaP2Element.Lightning, world.Party.Get(MeleeDpsB)!, 1.5f);
                fight.Compressed.GiveResistanceDown(world.Party.Get(ShieldHealer)!, TeaP2Element.Water, 10f);
                fight.Compressed.GiveResistanceDown(world.Party.Get(MainTank)!, TeaP2Element.Lightning, 10f);
            });
            fight.WaterAndLightningGoOff(2f, [MeleeDpsA, ShieldHealer]);
            world.Events.Add(4f, () => Put(world, (RegenHealer, -12f, 10f), (MeleeDpsA, 12f, 10f)));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId,
                death.Cause.Contains(TeaP2Compressed.SecondCrashingWave), death.Cause.Contains(TeaP2Compressed.SecondCrashingThunder))),
            Is.EquivalentTo(new[] { (ShieldHealer, (uint?)P2ActionId.CrashingWave, true, false), (MainTank, (uint?)P2ActionId.CrashingThunder, false, true) }),
            run.ToString);
    }

    // R1 stands alone in its lightning at 2.0, takes it back for 29 s, and stands alone in it again as it goes off once
    // more at 4.0.
    [Test]
    public void ALoneLightningCarrierDiesAtItsNextGoOffAndEveryoneElseWithIt()
    {
        var run = Piece((world, fight) =>
        {
            world.Events.Add(0.5f, () =>
            {
                Put(world, (PhysRangedDps, 0f, 0f));
                fight.Compressed.Land(TeaP2Element.Lightning, world.Party.Get(PhysRangedDps)!, 1.5f);
            });
            fight.WaterAndLightningGoOff(2f, []);
            fight.WaterAndLightningGoOff(4f, []);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(4f).Within(0.05f), "none at its first go-off");
            Assert.That(run.Deaths.Single(death => death.Role == PhysRangedDps).Cause, Does.Contain(TeaP2Compressed.SecondCrashingThunder));
            Assert.That(run.Deaths.Where(death => death.Role != PhysRangedDps).Select(death => death.Cause), Is.All.Contain(TeaP2Compressed.NobodyToTakeTheLightning));
        });
    }

    // M1 stands 4.25 y from both carriers, which stand 8.5 y apart, and H1 3 y from the water's: M1 is due both. Nobody
    // dies as they go off at 2.0; both land on M1 at 2.67, and everyone dies then.
    [Test]
    public void OneSeatBothLandOnKillsEveryoneAsTheyLand()
    {
        (int Living, PartyRole? Water, PartyRole? Lightning) dueAt2p6 = default;
        (PartyRole? Water, PartyRole? Lightning) carriersAt2p7 = default;
        var run = Piece((world, fight) =>
        {
            world.Events.Add(0.5f, () =>
            {
                Put(world, (ShieldHealer, 0f, 0f), (PhysRangedDps, 8.5f, 0f), (MeleeDpsA, 4.25f, 0f), (RegenHealer, -3f, 0f));
                fight.Compressed.Land(TeaP2Element.Water, world.Party.Get(ShieldHealer)!, 1.5f);
                fight.Compressed.Land(TeaP2Element.Lightning, world.Party.Get(PhysRangedDps)!, 1.5f);
            });
            fight.WaterAndLightningGoOff(2f, [MeleeDpsA, RegenHealer]);
            world.Events.Add(2.6f, () => dueAt2p6 = (world.Party.ActiveMembers().Count(), Scenario.Seat(fight.Compressed.Next(TeaP2Element.Water)),
                Scenario.Seat(fight.Compressed.Next(TeaP2Element.Lightning))));
            world.Events.Add(2.7f, () => carriersAt2p7 = (Scenario.Seat(fight.Compressed.Carrier(TeaP2Element.Water)), Scenario.Seat(fight.Compressed.Carrier(TeaP2Element.Lightning))));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(dueAt2p6, Is.EqualTo((8, (PartyRole?)MeleeDpsA, (PartyRole?)MeleeDpsA)), "everyone alive at 2.6, M1 due both");
            Assert.That(carriersAt2p7, Is.EqualTo(((PartyRole?)MeleeDpsA, (PartyRole?)MeleeDpsA)), "both landed on M1");
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(2.67f).Within(0.05f), "as both land");
            Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contain(TeaP2Compressed.TookBothCompressed));
        });
    }

    // R1 carries the lightning with M1 and the main tank, under Holmgang, in it: three in a thunder that takes two. R1 and
    // M1 die of it, and the main tank lives and takes the lightning.
    [Test]
    public void ATankUnderItsInvulnerabilityLivesAThunderThatCaughtTooMany()
    {
        PartyRole? next = null;
        var run = Piece((world, fight) =>
        {
            world.Events.Add(0.5f, () =>
            {
                Put(world, (PhysRangedDps, 0f, 0f), (MeleeDpsA, 2f, 0f), (MainTank, -2f, 0f));
                world.Party.Get(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
                fight.Compressed.Land(TeaP2Element.Lightning, world.Party.Get(PhysRangedDps)!, 1.5f);
            });
            fight.WaterAndLightningGoOff(2f, []);
            world.Events.Add(2.3f, () => next = Scenario.Seat(fight.Compressed.Next(TeaP2Element.Lightning)));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Compressed.ThunderCaughtTooMany))),
            Is.EquivalentTo(new[] { (PhysRangedDps, true), (MeleeDpsA, true) }), run.ToString);
        Assert.That(next, Is.EqualTo(MainTank));
    }

    // Both healers walk past the rim at 4.0. Link-up is cast at 0.6 with the State's own orders, so the debuffs land at
    // 4.4 on the first living seat of each, and both go off at 5.0; M1 and M2 stand 2 y apart in the south-west, R1 and R2
    // in the south-east, so whichever damage dealer the lightning lands on has one other in it. No water lands, so none
    // goes off, no tornado rises and no Punishing comes; the lightning goes off and moves on.
    [Test]
    public void WithNeitherHealerAliveTheWaterIsNotPlayedAndTheLightningIs()
    {
        TeaP2BjccState? state = null;
        (bool Carried, bool Due, bool Shown, bool WentOff, int Tornadoes, PartyRole? Lightning) at6 = default;
        var run = TeaP2BjccTankTests.Bosses((world, fight) =>
        {
            world.Events.Add(0.2f, () =>
            {
                state = new TeaP2BjccState(world.Rng, world.Party, new TeaP2BjccStateOverrides());
                Put(world, (MeleeDpsA, -10f, 10f), (MeleeDpsB, -10f, 12f), (PhysRangedDps, 10f, 10f), (CasterDps, 10f, 12f));
            });
            world.Events.Add(0.6f, () => fight.LinkUp(world.Events.Elapsed, state!.FirstWater, state.FirstLightning, TeaP2ChakramAxis.NorthSouth,
                [Stage.Order(MainTank), Stage.Order(MainTank)]));
            world.Events.Add(4f, () => Put(world, (RegenHealer, 0f, 21f), (ShieldHealer, 0f, -21f)));
            fight.WaterAndLightningGoOff(5f, PerRole.All);
            world.Events.Add(6f, () => at6 = (fight.Compressed.Carrier(TeaP2Element.Water) is not null, fight.Compressed.Next(TeaP2Element.Water) is not null,
                world.Party.ActiveMembers().Any(member => member.HasStatus(P2StatusId.CompressedWater)), fight.Compressed.WaterLastWentOffAt is not null,
                fight.Tornadoes.Count, Scenario.Seat(fight.Compressed.Carrier(TeaP2Element.Lightning))));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        var first = state!.FirstLightning[0];
        var itsMate = first switch { MeleeDpsA => MeleeDpsB, MeleeDpsB => MeleeDpsA, PhysRangedDps => CasterDps, _ => PhysRangedDps };
        Assert.Multiple(() =>
        {
            Assert.That(state.FirstWater, Is.EquivalentTo(new[] { RegenHealer, ShieldHealer }), "the State's water order holds the healers alone");
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { RegenHealer, ShieldHealer }), run.ToString);
            Assert.That(at6, Is.EqualTo((false, false, false, false, 0, (PartyRole?)itsMate)), "the water, its tornado and the lightning's next carrier at 6.0");
            Assert.That(run.Sent("ability", P2ActionId.CrashingWave, P2ActionId.PunishingWave, P2ActionId.PunishingThunder), Is.Empty);
            Assert.That(run.Sent("ability", P2ActionId.CrashingThunder), Has.Count.EqualTo(1));
        });
    }

    // H2 carries the water with only the main tank, under Holmgang, in it: H2 dies and the main tank takes the water.
    [Test]
    public void ATankUnderItsInvulnerabilityLivesAWaterSharedByTooFew()
    {
        PartyRole? next = null;
        var run = Piece((world, fight) =>
        {
            world.Events.Add(0.5f, () =>
            {
                Put(world, (ShieldHealer, 0f, 0f), (MainTank, 2f, 0f));
                world.Party.Get(MainTank)!.AddStatus(TeaP1Constants.P1StatusId.Holmgang, 10f);
                fight.Compressed.Land(TeaP2Element.Water, world.Party.Get(ShieldHealer)!, 1.5f);
            });
            fight.WaterAndLightningGoOff(2f, [MainTank]);
            world.Events.Add(2.3f, () => next = Scenario.Seat(fight.Compressed.Next(TeaP2Element.Water)));
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Compressed.WaterSharedByTooFew))), Is.EqualTo(new[] { (ShieldHealer, true) }), run.ToString);
        Assert.That(next, Is.EqualTo(MainTank));
    }

    // Gavel's clearing: H2 carries the water and R1 the lightning from 0.5, H1 Water Resistance Down; all cleared at 1.0,
    // and H2 walks past the rim at 1.5.
    [Test]
    public void ClearingTakesEveryDebuffOffAndADeathThenSetsOffNothing()
    {
        var left = new List<bool>();
        var run = Piece((world, fight) =>
        {
            world.Events.Add(0.5f, () =>
            {
                fight.Compressed.Land(TeaP2Element.Water, world.Party.Get(ShieldHealer)!, 10f);
                fight.Compressed.Land(TeaP2Element.Lightning, world.Party.Get(PhysRangedDps)!, 10f);
                fight.Compressed.GiveResistanceDown(world.Party.Get(RegenHealer)!, TeaP2Element.Water, 10f);
            });
            world.Events.Add(1f, fight.Compressed.Clear);
            world.Events.Add(1.2f, () => left.AddRange(new[]
            {
                fight.Compressed.Carrier(TeaP2Element.Water) is not null, fight.Compressed.Carrier(TeaP2Element.Lightning) is not null,
                world.Party.Get(ShieldHealer)!.HasStatus(P2StatusId.CompressedWater), world.Party.Get(PhysRangedDps)!.HasStatus(P2StatusId.CompressedLightning),
                world.Party.Get(RegenHealer)!.HasStatus(P2StatusId.WaterResistanceDown),
                fight.Compressed.HasResistanceDown(world.Party.Get(RegenHealer)!, TeaP2Element.Water),
            }));
            world.Events.Add(1.5f, () => TimelineRun.Place(world, ShieldHealer, 0f, 21f));
        });

        Assert.That(left, Is.All.False);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { ShieldHealer }), run.ToString);
    }

    private static TimelineRunResult Piece(Action<SimWorld, Fight> schedule) => TeaP2BjccTankTests.Bosses((world, fight) =>
    {
        world.Events.Add(0.2f, () => TimelineRun.Place(world, PerRole.All.ToDictionary(seat => seat, seat => new Vector2(-7f + 2f * (int)seat, -15f))));
        schedule(world, fight);
    });

    private static void Put(SimWorld world, params (PartyRole Seat, float X, float Z)[] spots)
    {
        foreach (var (seat, x, z) in spots) TimelineRun.Place(world, seat, x, z);
    }

    private static (PartyRole? Water, PartyRole? Lightning) Carriers(ScenarioProbe p)
        => (Scenario.Seat(Stage.Fight(p).Compressed.Carrier(TeaP2Element.Water)), Scenario.Seat(Stage.Fight(p).Compressed.Carrier(TeaP2Element.Lightning)));

    private static bool Near((float At, float Seconds) a, (float At, float Seconds) b) => MathF.Abs(a.At - b.At) < 0.05f && MathF.Abs(a.Seconds - b.Seconds) < 0.1f;
}
