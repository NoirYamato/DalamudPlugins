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

// The Final Decree Nisi: their landing and run-out on the stage (TeaP2BjccStage), and the touch rule on the piece alone
// (TeaP2Nisi), its seats put where each test says and well apart otherwise.
public class TeaP2BjccNisiTests
{
    private static readonly Stage TheStage = TeaP2BjccChakramsScenarioTests.TheStage;

    // -- The landing and the run-out, on the stage --

    [Test]
    public void TheFourLandOnTheStatesSeatsForThirtySixSeconds()
    {
        var watch = new Scenario.Watch();
        var held = new Dictionary<PartyRole, (TeaP2NisiColour? Colour, float SecondsLeft)>();
        var run = TheStage.Run(MainTank, stopAt: 18.5f, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(18.1f))
                foreach (var seat in PerRole.All) held[seat] = (Stage.Fight(p).Nisi.Held(p.Member(seat)!), Stage.Fight(p).Nisi.SecondsLeft(p.Member(seat)!));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var (seat, colour) in TheStage.Nisi)
            {
                Assert.That(held[seat].Colour, Is.EqualTo(colour), $"{seat}");
                Assert.That(held[seat].SecondsLeft, Is.EqualTo(35.9f).Within(0.06f), $"{seat}");
                Assert.That(watch.Gained(seat, TeaP2Nisi.StatusOf(colour)), Is.EqualTo(new[] { (18.0f, 36f) })
                    .Using<(float, float)>((a, b) => MathF.Abs(a.Item1 - b.Item1) < 0.05f && MathF.Abs(a.Item2 - b.Item2) < 0.1f), $"{seat}'s status, as the client shows it");
            }
            foreach (var seat in TeaP2BjccState.DamageDealers) Assert.That(held[seat].Colour, Is.Null, $"{seat}");
        });
    }

    // H1 walks past the rim at 15.0, before the landing.
    [Test]
    public void ASeatDeadAsTheyLandGetsNoneAndNobodyDiesOfIt()
    {
        var held = new List<TeaP2NisiColour?>();
        var run = TheStage.Run(RegenHealer, stopAt: 19f, takeovers: new Takeover(15f, new Vector2(-21f, 0f)), probe: p =>
        {
            if (p.Crossed(18.1f)) held.AddRange(PerRole.All.Select(seat => Stage.Fight(p).Nisi.Held(p.Member(seat)!)));
        });

        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaZone.WentPastTheRim))), Is.EqualTo(new[] { (RegenHealer, true) }), run.ToString);
        Assert.That(held, Is.EqualTo(new TeaP2NisiColour?[]
        {
            TeaP2NisiColour.Alpha, TeaP2NisiColour.Beta, null, TeaP2NisiColour.Gamma, null, null, null, null,
        }));
    }

    // The pass at 39.0 copies each support's colour onto its damage dealer: the supports' own run out at 54.0, the
    // copies 36 s after the pass.
    [Test]
    public void TheFirstFourRunOutAtFiftyFourAndTheirCopiesRunOnWithTheirOwn()
    {
        var before = new List<TeaP2NisiColour?>();
        var after = new List<(TeaP2NisiColour? Colour, float SecondsLeft)>();
        IReadOnlyList<TeaP2NisiPass> passes = [];
        var run = TheStage.Run(MainTank, stopAt: 55f, probe: p =>
        {
            var nisi = Stage.Fight(p).Nisi;
            if (p.Crossed(53.9f)) before.AddRange(PerRole.All.Select(seat => nisi.Held(p.Member(seat)!)));
            if (p.Crossed(54.1f)) after.AddRange(PerRole.All.Select(seat => (nisi.Held(p.Member(seat)!), nisi.SecondsLeft(p.Member(seat)!))));
            passes = nisi.Passes.ToList();
        });

        Assert.That(run.Passed, run.ToString);
        var colours = TheStage.Nisi.ToDictionary(nisi => nisi.Seat, nisi => nisi.Colour);
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.All.Not.Null, "every seat carries one through the split");
            Assert.That(after.Take(4).Select(held => held.Colour), Is.All.Null, "the supports' own have run out");
            foreach (var (dealer, support) in Stage.PassPartner)
            {
                Assert.That(after[(int)dealer].Colour, Is.EqualTo(colours[support]), $"{dealer} keeps {support}'s copy");
                Assert.That(after[(int)dealer].SecondsLeft, Is.EqualTo(39f + 36f - 54.1f).Within(0.06f), $"{dealer}'s own 36 s");
            }
            Assert.That(passes.Select(pass => (Scenario.Seat(pass.From), Scenario.Seat(pass.To), pass.Colour)),
                Is.EquivalentTo(Stage.PassPartner.Select(pair => ((PartyRole?)pair.Value, (PartyRole?)pair.Key, colours[pair.Value]))));
            Assert.That(passes.Select(pass => pass.At), Is.All.EqualTo(39f).Within(0.05f));
        });
    }

    // R1 is never brought to the off tank, so the off tank alone carries orange, and it walks past the rim at 45.0: from then
    // on nothing is said of the Nisi.
    [Test]
    public void ALostColourKillsNobodyHereAndNothingIsSaidOfIt()
    {
        IReadOnlyList<SimCharacter> holders = [];
        IReadOnlyList<string> chat = [];
        var saidBefore = 0;
        var run = new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, NoPassBy = [PhysRangedDps] }.Run(OffTank, stopAt: 55f,
            takeovers: new Takeover(45f, new Vector2(0f, 21f)), probe: p =>
            {
                if (p.Crossed(44.9f)) saidBefore = p.Chat.Count;
                if (p.Crossed(45.5f)) holders = Stage.Fight(p).Nisi.Holders(TeaP2NisiColour.Beta);
                chat = p.Chat.Skip(saidBefore).ToList();
            });

        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaZone.WentPastTheRim))), Is.EqualTo(new[] { (OffTank, true) }), run.ToString);
        Assert.That(holders, Is.Empty, "orange is held by nobody");
        Assert.That(chat.Where(line => line.Contains("Nisi", StringComparison.OrdinalIgnoreCase)), Is.Empty, () => string.Join(Environment.NewLine, chat));
    }

    // -- From a start at Missile Command, on the stage --
    // With the Nisi on the supports, the damage dealers carry their partners' first-pass copies, with 19.7 s left, and the
    // supports none; the stage brings each damage dealer half a yalm from its partner after Enumeration, at 13.3 (R1 at
    // 16.0), and parts each pair at 16.5.

    private static readonly Stage TheMissileCommandPart = TeaP2BjccMissileCommandTests.TheStage;

    private static readonly IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> OnTheDamageDealers =
        [(MeleeDpsA, TeaP2NisiColour.Alpha), (MeleeDpsB, TeaP2NisiColour.Beta), (PhysRangedDps, TeaP2NisiColour.Gamma), (CasterDps, TeaP2NisiColour.Delta)];

    [Test]
    public void AStartAtMissileCommandFindsTheFirstPassCopiesOnTheGroupTheNisiDidNotLandOn([Values] bool onTheSupports)
    {
        var stage = new Stage
        {
            First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, Nisi = onTheSupports ? TheMissileCommandPart.Nisi : OnTheDamageDealers,
        };
        var held = new Dictionary<PartyRole, (TeaP2NisiColour? Colour, float SecondsLeft)>();
        var run = stage.Run(MainTank, stopAt: 0.2f, probe: p =>
        {
            if (p.Crossed(0.1f))
                foreach (var seat in PerRole.All) held[seat] = (Stage.Fight(p).Nisi.Held(p.Member(seat)!), Stage.Fight(p).Nisi.SecondsLeft(p.Member(seat)!));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            foreach (var (seat, colour) in stage.Nisi)
            {
                Assert.That(held[seat].Colour, Is.Null, $"{seat}, whose own has run out");
                var copy = TeaP2BjccPlan.PassPartner(seat);
                Assert.That(held[copy].Colour, Is.EqualTo(colour), $"{copy}");
                Assert.That(held[copy].SecondsLeft, Is.EqualTo(19.65f).Within(0.06f), $"{copy}");
            }
        });
    }

    // M2, the player, carrying H1's green alone, falls past the rim at 1.0: green has nobody, which kills nobody else.
    [Test]
    public void ACarrierThatDiesLeavesItsColourWithNobodyAndNobodyElseDiesOfIt()
    {
        IReadOnlyList<SimCharacter> holders = [];
        var run = TheMissileCommandPart.Run(MeleeDpsB, takeovers: new Takeover(1f, new Vector2(0f, 21f)), probe: p =>
        {
            if (p.Crossed(2f)) holders = Stage.Fight(p).Nisi.Holders(TeaP2NisiColour.Delta);
        });

        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaZone.WentPastTheRim))), Is.EqualTo(new[] { (MeleeDpsB, true) }), run.ToString);
        Assert.That(holders, Is.Empty);
    }

    // M2 is left out of the stage's passes and put the given distance from H1 at 14.0.
    [TestCase(0.9f, true)]
    [TestCase(1.1f, false)]
    public void TheSecondPassCopiesAColourBackOnATouchWithAFresh36Seconds(float apart, bool copies)
    {
        (TeaP2NisiColour? Colour, float SecondsLeft) healer = default;
        var run = new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, NoPassBy = [MeleeDpsB] }.Run(MainTank, stopAt: 14.5f, probe: p =>
        {
            var h1 = Stage.Flat(p.Member(RegenHealer)!.Position);
            if (p.Crossed(14f)) Scenario.Put(p, MeleeDpsB, h1.X + apart, h1.Y);
            if (p.Crossed(14.1f)) healer = (Stage.Fight(p).Nisi.Held(p.Member(RegenHealer)!), Stage.Fight(p).Nisi.SecondsLeft(p.Member(RegenHealer)!));
        });

        Assert.That(run.Passed, run.ToString);
        if (copies) Assert.That(healer, Is.EqualTo(((TeaP2NisiColour?)TeaP2NisiColour.Delta, 35.9f)).Using<(TeaP2NisiColour?, float)>((a, b) => a.Item1 == b.Item1 && MathF.Abs(a.Item2 - b.Item2) < 0.06f));
        else Assert.That(healer.Colour, Is.Null);
    }

    // The stage's passes make each pair share its colour again; the damage dealers' copies run out at 19.7, and nobody
    // dies of it. With M2 left out of them, green, which H1 never took back, has nobody from 19.7 on, to the part's end
    // and past it, and nobody dies of it either.
    [TestCase(false)]
    [TestCase(true)]
    public void TheFirstPassCopiesRunOutAtNineteenPointSevenAndAColourNotPassedBackIsLostWithoutADeath(bool m2NeverPasses)
    {
        var stage = new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, NoPassBy = m2NeverPasses ? [MeleeDpsB] : [] };
        var before = new List<TeaP2NisiColour?>();
        var after = new List<TeaP2NisiColour?>();
        var green = -1;
        var run = stage.Run(MainTank, stopAt: 30f, runOn: true, probe: p =>
        {
            var nisi = Stage.Fight(p).Nisi;
            if (p.Crossed(19.6f)) before.AddRange(PerRole.All.Select(seat => nisi.Held(p.Member(seat)!)));
            if (p.Crossed(19.8f))
            {
                after.AddRange(PerRole.All.Select(seat => nisi.Held(p.Member(seat)!)));
                green = nisi.Holders(TeaP2NisiColour.Delta).Count;
            }
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(before.Skip(4), Is.All.Not.Null, "the damage dealers' copies until 19.7");
            Assert.That(after.Skip(4), Is.All.Null, "and none after");
            Assert.That(after.Take(4), m2NeverPasses ? Is.EqualTo(new TeaP2NisiColour?[] { TeaP2NisiColour.Alpha, TeaP2NisiColour.Beta, null, TeaP2NisiColour.Gamma })
                : Is.EqualTo(new TeaP2NisiColour?[] { TeaP2NisiColour.Alpha, TeaP2NisiColour.Beta, TeaP2NisiColour.Delta, TeaP2NisiColour.Gamma }), "each support's own back but H1's");
            Assert.That(green, Is.EqualTo(m2NeverPasses ? 0 : 1));
        });
    }

    // M2 is put half a yalm from H1, on its water slot, at 16.6, and stays: as M2's first-pass copy runs out, 19.7 s after
    // the start gave it at 0.05, it takes green again from H1 at once, for 36 s more, which is why each pair parts once it
    // shares its colour.
    [Test]
    public void APairStillTogetherAsTheOlderCopyRunsOutTakesItAgainAtOnce()
    {
        (TeaP2NisiColour? Colour, float SecondsLeft) m2 = default;
        IReadOnlyList<TeaP2NisiPass> passes = [];
        var run = TheMissileCommandPart.Run(MainTank, stopAt: 20f, probe: p =>
        {
            if (p.Crossed(16.6f)) Scenario.Put(p, MeleeDpsB, Stage.WestSlot.X + 0.5f, Stage.WestSlot.Y);
            if (!p.Crossed(19.85f)) return;
            m2 = (Stage.Fight(p).Nisi.Held(p.Member(MeleeDpsB)!), Stage.Fight(p).Nisi.SecondsLeft(p.Member(MeleeDpsB)!));
            passes = Stage.Fight(p).Nisi.Passes.Where(pass => pass.At > 19f).ToList();
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(m2.Colour, Is.EqualTo(TeaP2NisiColour.Delta));
        Assert.That(m2.SecondsLeft, Is.EqualTo(36f - 0.1f).Within(0.06f), "a fresh copy, taken as the old one ran out at 19.75");
        Assert.That(passes.Select(pass => (Scenario.Seat(pass.From), Scenario.Seat(pass.To))), Is.EqualTo(new[] { ((PartyRole?)RegenHealer, (PartyRole?)MeleeDpsB) }));
    }

    // In the left stack M1, the flexer, is put 0.9 y from M2, marked on its centre, at 10.0: with the Nisi on the
    // supports both carry a copy, of two colours, and both die; with them on the damage dealers neither carries one, and
    // M1 put 0.9 y from H1, which carries M2's, takes it.
    [Test]
    public void InAStackTwoCarriersOfDifferentColoursThatTouchBothDie()
    {
        var run = TheMissileCommandPart.Run(MainTank, stopAt: 11f, probe: p =>
        {
            if (p.Crossed(10f)) Scenario.Put(p, MeleeDpsA, Stage.LeftCentre.X + 0.9f, Stage.LeftCentre.Y);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { MeleeDpsA, MeleeDpsB }), run.ToString);
        Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contain(TeaP2Nisi.TookASecondNisi));
    }

    [Test]
    public void InAStackOneWithNoneTouchingACarrierTakesItsColour()
    {
        TeaP2NisiColour? m1 = null;
        var stage = new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, Nisi = OnTheDamageDealers };
        var run = stage.Run(MainTank, stopAt: 11f, probe: p =>
        {
            if (p.Crossed(10f)) Scenario.Put(p, MeleeDpsA, Stage.LeftHealer.X + 0.9f, Stage.LeftHealer.Y);
            if (p.Crossed(10.1f)) m1 = Stage.Fight(p).Nisi.Held(p.Member(MeleeDpsA)!);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(m1, Is.EqualTo(TeaP2NisiColour.Beta), "H1 carries M2's orange");
    }

    // With the Nisi on the damage dealers the main tank carries M1's blue and H1 M2's orange: M1, carrying none, is put
    // 0.9 y from both at 10.0, the two 1.8 y apart, and dies alone.
    [Test]
    public void OneWithNoneTouchingCarriersOfTwoColoursDiesAlone()
    {
        var stage = new Stage { First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, Nisi = OnTheDamageDealers };
        var run = stage.Run(MainTank, stopAt: 11f, probe: p =>
        {
            if (!p.Crossed(10f)) return;
            Scenario.Put(p, RegenHealer, 0f, -12f);
            Scenario.Put(p, MeleeDpsA, 0.9f, -12f);
            Scenario.Put(p, MainTank, 1.8f, -12f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Nisi.TookASecondNisi))), Is.EqualTo(new[] { (MeleeDpsA, true) }), run.ToString);
    }

    // The main tank, the lightning's carrier and, with the Nisi on the damage dealers, the only holder of M1's blue, falls
    // past the rim at 1.0: everyone else dies at once of the lightning's Punishing, and of nothing else. M2, carrying H1's
    // green alone with the Nisi on the supports, kills nobody else as it falls.
    [TestCase(MainTank, true)]
    [TestCase(MainTank, false)]
    [TestCase(MeleeDpsB, true)]
    public void ADeathThatLeavesAColourWithNobodyKillsOnlyByItsOwnRule(PartyRole falls, bool onTheSupports)
    {
        var stage = new Stage
        {
            First = TeaP2BjccPart.MissileCommand, Last = TeaP2BjccPart.MissileCommand, Nisi = onTheSupports ? TheMissileCommandPart.Nisi : OnTheDamageDealers,
        };
        var run = stage.Run(falls, takeovers: new Takeover(1f, new Vector2(0f, 21f)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths[0].Role, Is.EqualTo(falls), run.ToString);
        var others = run.Deaths.Skip(1).ToList();
        if (falls == MainTank)
        {
            Assert.That(others.Select(death => death.Role), Is.EquivalentTo(PerRole.All.Except([MainTank])), run.ToString);
            Assert.That(others.Select(death => death.Cause), Is.All.Contain(TeaP2Compressed.LightningCarrierDied));
        }
        else Assert.That(others, Is.Empty, run.ToString);
    }

    // -- The touch rule, on the piece alone --
    // The main tank carries blue and the off tank orange from 0.5; a seat is put where the test says at 1.0.

    [TestCase(0.95f, true)]
    [TestCase(1.05f, false)]
    public void ASeatWithNoneTouchingACarrierTakesItsColourForThirtySixSeconds(float apart, bool copies)
    {
        (TeaP2NisiColour? Colour, float SecondsLeft) m1 = default, mainTank = default;
        IReadOnlyList<TeaP2NisiPass> passes = [];
        var run = Nisi((world, nisi) =>
        {
            world.Events.Add(1f, () => TimelineRun.Place(world, MeleeDpsA, apart, 0f));
            world.Events.Add(1.5f, () =>
            {
                m1 = (nisi.Held(world.Party.Get(MeleeDpsA)!), nisi.SecondsLeft(world.Party.Get(MeleeDpsA)!));
                mainTank = (nisi.Held(world.Party.Get(MainTank)!), nisi.SecondsLeft(world.Party.Get(MainTank)!));
                passes = nisi.Passes.ToList();
            });
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(mainTank.Colour, Is.EqualTo(TeaP2NisiColour.Alpha), "the giver keeps its own");
        Assert.That(mainTank.SecondsLeft, Is.EqualTo(35f).Within(0.05f), "with its own run");
        if (copies)
        {
            Assert.That(m1.Colour, Is.EqualTo(TeaP2NisiColour.Alpha));
            Assert.That(m1.SecondsLeft, Is.EqualTo(35.5f).Within(0.05f), "a fresh 36 s from the touch");
            Assert.That(passes.Select(pass => (Scenario.Seat(pass.From), Scenario.Seat(pass.To), pass.Colour)),
                Is.EqualTo(new[] { ((PartyRole?)MainTank, (PartyRole?)MeleeDpsA, TeaP2NisiColour.Alpha) }));
        }
        else
        {
            Assert.That(m1.Colour, Is.Null);
            Assert.That(passes, Is.Empty);
        }
    }

    [TestCase(0.95f, true)]
    [TestCase(1.05f, false)]
    public void TwoCarriersOfDifferentColoursThatTouchBothDieOfASecondColour(float apart, bool kills)
    {
        var run = Nisi((world, _) => world.Events.Add(1f, () => TimelineRun.Place(world, OffTank, apart, 0f)));

        if (!kills)
        {
            Assert.That(run.Passed, run.ToString);
            return;
        }
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { MainTank, OffTank }), run.ToString);
            Assert.That(run.Deaths.Select(death => death.ActionId), Is.All.EqualTo(P2ActionId.FinalSentenceInstant), "dealt as Final Sentence");
            Assert.That(run.Deaths.Select(death => death.Cause), Is.All.Contain(TeaP2Nisi.TookASecondNisi));
            Assert.That(run.Deaths.Select(death => death.Time), Is.All.EqualTo(1f).Within(0.05f), "at once");
        });
    }

    // Under godmode the two touch at 1.0, part at 2.0 and touch again at 3.0.
    [Test]
    public void GodmodeHearsOfATouchOnceAndAgainOnlyAfterTheTwoHaveParted()
    {
        TeaP2NisiColour?[] heldAfter = [];
        var run = Nisi((world, nisi) =>
        {
            world.Events.Add(1f, () => TimelineRun.Place(world, OffTank, 0.9f, 0f));
            world.Events.Add(2f, () => TimelineRun.Place(world, OffTank, 6f, 0f));
            world.Events.Add(3f, () => TimelineRun.Place(world, OffTank, 0.9f, 0f));
            world.Events.Add(4f, () => heldAfter = [nisi.Held(world.Party.Get(MainTank)!), nisi.Held(world.Party.Get(OffTank)!)]);
        }, godMode: true);

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(run.Chat.Count(line => line.Contains(TeaP2Nisi.TookASecondNisi)), Is.EqualTo(4), () => string.Join(Environment.NewLine, run.Chat));
        Assert.That(heldAfter, Is.EqualTo(new TeaP2NisiColour?[] { TeaP2NisiColour.Alpha, TeaP2NisiColour.Beta }), "each keeps what it had");
    }

    // M1 stands 0.95 y from both, which stand 1.9 y apart.
    [Test]
    public void ASeatWithNoneTouchingCarriersOfTwoColoursAtOnceDiesAloneAndTheyKeepTheirs()
    {
        TeaP2NisiColour?[] held = [];
        var run = Nisi((world, nisi) =>
        {
            world.Events.Add(1f, () =>
            {
                TimelineRun.Place(world, OffTank, 1.9f, 0f);
                TimelineRun.Place(world, MeleeDpsA, 0.95f, 0f);
            });
            world.Events.Add(1.5f, () => held = [nisi.Held(world.Party.Get(MainTank)!), nisi.Held(world.Party.Get(OffTank)!)]);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.Cause.Contains(TeaP2Nisi.TookASecondNisi))), Is.EqualTo(new[] { (MeleeDpsA, true) }), run.ToString);
        Assert.That(held, Is.EqualTo(new TeaP2NisiColour?[] { TeaP2NisiColour.Alpha, TeaP2NisiColour.Beta }));
    }

    // M1 0.9 y from the main tank and M2 0.9 y beyond it, 1.8 y from the main tank, all at once.
    [Test]
    public void AColourReceivedPassesOnAtTheNextTick()
    {
        float m1At = float.NaN, m2At = float.NaN;
        var run = Nisi((world, _) => world.Events.Add(1f, () =>
        {
            TimelineRun.Place(world, MeleeDpsA, 0.9f, 0f);
            TimelineRun.Place(world, MeleeDpsB, 1.8f, 0f);
        }), everyFrame: (world, nisi) =>
        {
            if (float.IsNaN(m1At) && nisi.Held(world.Party.Get(MeleeDpsA)!) is not null) m1At = world.Events.Elapsed;
            if (float.IsNaN(m2At) && nisi.Held(world.Party.Get(MeleeDpsB)!) is not null) m2At = world.Events.Elapsed;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(m1At, Is.EqualTo(1f).Within(0.05f));
        Assert.That(m2At - m1At, Is.EqualTo(ScenarioRun.FrameSeconds).Within(0.002f), "a tick later, not in the same");
    }

    // M1 carries blue for 20 s from 0.5 and stands 0.5 y from the main tank, which carries blue for 36 s, from 1.0.
    [Test]
    public void ATouchBetweenTwoOfOneColourChangesNothing()
    {
        (float MainTank, float M1) left = default;
        IReadOnlyList<TeaP2NisiPass> passes = [];
        var run = Nisi((world, nisi) =>
        {
            world.Events.Add(0.5f, () => nisi.Give(world.Party.Get(MeleeDpsA)!, TeaP2NisiColour.Alpha, 20f));
            world.Events.Add(1f, () => TimelineRun.Place(world, MeleeDpsA, 0.5f, 0f));
            world.Events.Add(2f, () =>
            {
                left = (nisi.SecondsLeft(world.Party.Get(MainTank)!), nisi.SecondsLeft(world.Party.Get(MeleeDpsA)!));
                passes = nisi.Passes.ToList();
            });
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(left.MainTank, Is.EqualTo(34.5f).Within(0.05f));
        Assert.That(left.M1, Is.EqualTo(18.5f).Within(0.05f), "never refreshed");
        Assert.That(passes, Is.Empty);
    }

    // The main tank carries blue for 2 s from 0.5 and M1 blue for 36 s, 0.5 y from it: as the main tank's runs out at
    // 2.5, it takes blue again from M1 in that very tick, with a fresh 36 s (UNVERIFIED in the fight: any immunity after a
    // run-out is under 3.4 s).
    [Test]
    public void AHolderStillTouchingACarrierOfItsColourTakesItAgainTheMomentItsOwnRunsOut()
    {
        TeaP2NisiColour? held = null;
        var left = float.NaN;
        IReadOnlyList<TeaP2NisiPass> passes = [];
        var run = Nisi((world, nisi) =>
        {
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MeleeDpsA, 0.5f, 0f);
                nisi.Give(world.Party.Get(MainTank)!, TeaP2NisiColour.Alpha, 2f);
                nisi.Give(world.Party.Get(MeleeDpsA)!, TeaP2NisiColour.Alpha, 36f);
            });
            world.Events.Add(2.55f, () =>
            {
                held = nisi.Held(world.Party.Get(MainTank)!);
                left = nisi.SecondsLeft(world.Party.Get(MainTank)!);
                passes = nisi.Passes.ToList();
            });
        }, carriers: false);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(held, Is.EqualTo(TeaP2NisiColour.Alpha));
            Assert.That(left, Is.EqualTo(35.95f).Within(0.05f), "a fresh 36 s from 2.5");
            Assert.That(passes.Select(pass => (Scenario.Seat(pass.From), Scenario.Seat(pass.To), pass.Colour)),
                Is.EqualTo(new[] { ((PartyRole?)MeleeDpsA, (PartyRole?)MainTank, TeaP2NisiColour.Alpha) }));
            Assert.That(passes.Select(pass => pass.At), Is.All.EqualTo(2.5f).Within(TimelineRun.FrameLate), "in the tick it ran out");
        });
    }

    [Test]
    public void TwoMustNotMeetWhenTheirColoursDiffer()
    {
        var met = new List<bool>();
        var run = Nisi((world, nisi) => world.Events.Add(1f, () =>
        {
            nisi.Give(world.Party.Get(RegenHealer)!, TeaP2NisiColour.Alpha, 10f);
            SimCharacter Seat(PartyRole seat) => world.Party.Get(seat)!;
            met.AddRange(new[]
            {
                nisi.MustNotMeet(Seat(MainTank), Seat(RegenHealer)), nisi.MustNotMeet(Seat(MainTank), Seat(OffTank)),
                nisi.MustNotMeet(Seat(MainTank), Seat(MeleeDpsA)), nisi.MustNotMeet(Seat(MeleeDpsA), Seat(MainTank)),
                nisi.MustNotMeet(Seat(MeleeDpsA), Seat(MeleeDpsB)),
            });
        }));

        Assert.That(run.Passed, run.ToString);
        Assert.That(met, Is.EqualTo(new[] { false, true, true, true, false }), "one colour; two; one and none, either way; none and none");
    }

    // The main tank's blue, given for 2 s from 0.5, runs out at 2.5.
    [Test]
    public void AColourGivenRunsTheSecondsAskedAndArmsNothing()
    {
        var left = float.NaN;
        TeaP2NisiColour? afterwards = TeaP2NisiColour.Delta;
        var run = Nisi((world, nisi) =>
        {
            world.Events.Add(0.5f, () => nisi.Give(world.Party.Get(MainTank)!, TeaP2NisiColour.Alpha, 2f));
            world.Events.Add(1f, () => left = nisi.SecondsLeft(world.Party.Get(MainTank)!));
            world.Events.Add(3f, () => afterwards = nisi.Held(world.Party.Get(MainTank)!));
        }, carriers: false);

        Assert.That(run.Passed, run.ToString);
        Assert.That(left, Is.EqualTo(1.5f).Within(0.05f));
        Assert.That(afterwards, Is.Null, "gone, and nobody dies of it");
    }

    // Every seat 12 y from the middle but the main tank, on it; with `carriers` the main tank carries blue and the off
    // tank orange from 0.5, for 36 s; the piece ticks as the scenario ticks it.
    internal static TimelineRunResult Nisi(Action<SimWorld, TeaP2Nisi> schedule, Action<SimWorld, TeaP2Nisi>? everyFrame = null, bool godMode = false,
        bool carriers = true)
    {
        TeaP2Nisi? piece = null;
        SimWorld? played = null;
        return TimelineRun.Execute(world =>
        {
            played = world;
            var nisi = piece = new TeaP2Nisi(world);
            world.Events.Add(0.1f, () =>
            {
                TimelineRun.Place(world, PerRole.All.ToDictionary(seat => seat, seat => Stage.Off(Vector2.Zero, 12f, 45f * (int)seat)));
                TimelineRun.Place(world, MainTank, 0f, 0f);
            });
            if (carriers)
                world.Events.Add(0.5f, () =>
                {
                    nisi.Give(world.Party.Get(MainTank)!, TeaP2NisiColour.Alpha, 36f);
                    nisi.Give(world.Party.Get(OffTank)!, TeaP2NisiColour.Beta, 36f);
                });
            schedule(world, nisi);
        }, new TimelineRunOptions
        {
            Phase = TeaZone.P2,
            GodMode = godMode,
            Tick = () =>
            {
                piece?.Tick();
                if (played is not null && piece is not null) everyFrame?.Invoke(played, piece);
            },
        });
    }
}
