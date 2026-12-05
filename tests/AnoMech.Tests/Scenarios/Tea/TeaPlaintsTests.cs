using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Tests;

// The Plaints judged on a bare world, with a real TeaPresses and a recording HelperCast: everyone placed at 0.5 (those
// the test does not place wait together on (0, 18)), the Plaints recorded at 1.0, judged at 2.0 (`JudgedAt`) into one
// Verdicts that is dealt TeaPlaintRules.DeathShowsAfter later, as a caller deals it.
public class TeaPlaintsTests
{
    private const float JudgedAt = 2f;

    // -- House Arrest and Restraining Order --

    [TestCase(4.9f, 0f, false)]
    [TestCase(5.1f, 0f, true)]
    [TestCase(3.4f, 3.4f, false, TestName = "{m}(a diagonal 4.81 y)")]
    public void AHouseArrestPairIsPulledApartPastFiveYalms(float x, float z, bool die)
    {
        var judged = Judged(plaints => plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), JudgedAt),
            Spots((MainTank, 0f, 0f), (OffTank, x, z)));

        AssertDied(judged.Run, die ? [(MainTank, TeaPlaints.HouseArrestPulledApart), (OffTank, TeaPlaints.HouseArrestPulledApart)] : []);
    }

    [TestCase(0f, -14.95f, 0f, 14.95f, true, TestName = "{m}(29.9 y)")]
    [TestCase(0f, -15.05f, 0f, 15.05f, false, TestName = "{m}(30.1 y)")]
    [TestCase(-10.63f, -10.63f, 10.62f, 10.63f, false, TestName = "{m}(a diagonal 30.05 y inside the rim)")]
    public void ARestrainingOrderPairHeldWithinThirtyYalmsDies(float x1, float z1, float x2, float z2, bool die)
    {
        var judged = Judged(plaints => plaints.Pair(TeaPlaintKind.RestrainingOrder, Seat(MainTank), Seat(OffTank), JudgedAt),
            Spots((MainTank, x1, z1), (OffTank, x2, z2)), others: new Vector2(10f, 0f));

        AssertDied(judged.Run, die ? [(MainTank, TeaPlaints.RestrainingOrderHeldTooClose), (OffTank, TeaPlaints.RestrainingOrderHeldTooClose)] : []);
    }

    // -- Shared Sentence --

    [Test]
    public void ASharedSentenceOfThreeLives()
    {
        var judged = Judged(plaints => plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt),
            Spots((RegenHealer, 0f, 0f), (MeleeDpsA, 1f, 0f), (MeleeDpsB, 0f, 3.9f)));

        Assert.That(judged.Run.Passed, judged.Run.ToString);
    }

    [Test]
    public void ASharedSentenceOfTwoKillsBoth()
    {
        var judged = Judged(plaints => plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt),
            Spots((RegenHealer, 0f, 0f), (MeleeDpsA, 1f, 0f), (MeleeDpsB, 0f, 4.1f)));

        AssertDied(judged.Run, (RegenHealer, TeaPlaints.SharedSentenceTooFew), (MeleeDpsA, TeaPlaints.SharedSentenceTooFew));
    }

    [Test]
    public void AnInvulnerableMemberCountsTowardTheThreeAndLivesInAStackOfTwo()
    {
        var three = Judged(plaints => plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt),
            Spots((RegenHealer, 0f, 0f), (MeleeDpsA, 1f, 0f), (MainTank, -1f, 0f)), statuses: [(MainTank, P1StatusId.Holmgang)]);
        var two = Judged(plaints => plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt),
            Spots((RegenHealer, 0f, 0f), (MainTank, -1f, 0f)), statuses: [(MainTank, P1StatusId.Holmgang)]);

        Assert.That(three.Run.Passed, three.Run.ToString);
        AssertDied(two.Run, (RegenHealer, TeaPlaints.SharedSentenceTooFew));
    }

    // -- The defamation --

    [TestCase(14.9f, true)]
    [TestCase(15.1f, false)]
    public void ADefamationKillsEveryoneElseWithinThirtyYalmsOfItsHolder(float z, bool die)
    {
        var judged = Judged(plaints => plaints.Mark(TeaPlaintKind.Defamation, Seat(PhysRangedDps), JudgedAt),
            Spots((PhysRangedDps, 0f, -15f), (MeleeDpsA, 0f, z)), others: new Vector2(0f, 15.5f));

        AssertDied(judged.Run, die ? [(MeleeDpsA, TeaPlaints.CaughtInADefamation)] : []);
    }

    [Test]
    public void TheDefamationsHolderNeverDiesOfItsOwn()
    {
        var judged = Judged(plaints => plaints.Mark(TeaPlaintKind.Defamation, Seat(PhysRangedDps), JudgedAt),
            Spots((PhysRangedDps, 0f, -15f)), others: new Vector2(0f, 15.5f));

        Assert.That(judged.Run.Passed, judged.Run.ToString);
    }

    // -- Aggravated Assault --

    [Test]
    public void AnAssaultHolderInsideASolidarityDies()
    {
        var judged = Judged(plaints =>
            {
                plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt);
                plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(MeleeDpsA), JudgedAt);
            },
            Spots((RegenHealer, 0f, 0f), (MeleeDpsA, 1f, 0f), (MeleeDpsB, -1f, 0f), (CasterDps, 0f, 1f)));

        AssertDied(judged.Run, (MeleeDpsA, TeaPlaints.AggravatedAssaultHitAgain));
    }

    // Its Assault judged only at 3.0, the holder stands in a Solidarity judged at 2.0: the earlier hit kills it, and
    // nothing is left of its Assault to go off.
    [Test]
    public void AnAssaultHolderInsideASolidarityJudgedBeforeItsOwnAssaultDiesOfIt()
    {
        var judged = Judged(plaints =>
            {
                plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt);
                plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(MeleeDpsA), 3f);
            },
            Spots((RegenHealer, 0f, 0f), (MeleeDpsA, 1f, 0f), (MeleeDpsB, -1f, 0f), (CasterDps, 0f, 1f)),
            judgeAt: [JudgedAt, 3f]);

        AssertDied(judged.Run, (MeleeDpsA, TeaPlaints.AggravatedAssaultHitAgain));
        Assert.That(judged.Run.Deaths.Single().Time, Is.EqualTo(JudgedAt + TeaPlaintRules.DeathShowsAfter).Within(TimelineRun.FrameLate));
        Assert.That(judged.Shows.Where(show => show.ActionId == TeaPlaintIds.Severity), Is.Empty, "no Severity from a dead holder");
    }

    [Test]
    public void AnAssaultHolderOutsideEveryOtherPlaintLivesVulnerable()
    {
        var judged = Judged(plaints =>
            {
                plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt);
                plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(MeleeDpsA), JudgedAt);
            },
            Spots((RegenHealer, 0f, 0f), (MeleeDpsB, -1f, 0f), (CasterDps, 0f, 1f), (MeleeDpsA, 8f, 0f)));

        Assert.That(judged.Run.Passed, judged.Run.ToString);
        Assert.That(judged.Statuses[MeleeDpsA], Is.SupersetOf(new[] { TeaPlaintIds.PhysicalVulnerabilityUp, TeaPlaintIds.MagicVulnerabilityUp }));
    }

    [Test]
    public void AnAssaultHolderInsideAnObloquyDiesOfTheDefamationFirst()
    {
        var judged = Judged(plaints =>
            {
                plaints.Mark(TeaPlaintKind.Defamation, Seat(PhysRangedDps), JudgedAt);
                plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(MeleeDpsA), JudgedAt);
            },
            Spots((PhysRangedDps, 0f, -15f), (MeleeDpsA, 0f, 10f)), others: new Vector2(0f, 15.5f));

        AssertDied(judged.Run, (MeleeDpsA, TeaPlaints.CaughtInADefamation));
    }

    // -- A tank under its invulnerability, and the dead --

    [TestCase(TeaPlaintKind.HouseArrest, 8f)]
    [TestCase(TeaPlaintKind.RestrainingOrder, 8f)]
    public void AnInvulnerablePairMemberLivesAndItsPartnerDies(TeaPlaintKind kind, float apart)
    {
        var judged = Judged(plaints => plaints.Pair(kind, Seat(MainTank), Seat(MeleeDpsA), JudgedAt),
            Spots((MainTank, 0f, 0f), (MeleeDpsA, apart, 0f)), statuses: [(MainTank, P1StatusId.Holmgang)]);

        AssertDied(judged.Run, (MeleeDpsA, kind == TeaPlaintKind.HouseArrest ? TeaPlaints.HouseArrestPulledApart : TeaPlaints.RestrainingOrderHeldTooClose));
    }

    // The off tank falls at 1.5 on (0, 0); the main tank stands 3 y or 6 y from where it fell.
    [TestCase(3f, false)]
    [TestCase(6f, true)]
    public void APairMemberDeadBeforeTheJudgmentIsJudgedWhereItFell(float apart, bool partnerDies)
    {
        var judged = Judged(plaints => plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), JudgedAt),
            Spots((MainTank, apart, 0f), (OffTank, 0f, 0f)), dies: [(OffTank, 1.5f)]);

        AssertDied(judged.Run, partnerDies ? [(OffTank, Elsewhere), (MainTank, TeaPlaints.HouseArrestPulledApart)] : [(OffTank, Elsewhere)]);
    }

    [Test]
    public void AHolderDeadByItsJudgmentHasNoPlaint()
    {
        var judged = Judged(plaints =>
            {
                plaints.Mark(TeaPlaintKind.Defamation, Seat(PhysRangedDps), JudgedAt);
                plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt);
                plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(MeleeDpsA), JudgedAt);
            },
            Spots((PhysRangedDps, 0f, 0f), (RegenHealer, 0f, 5f), (MeleeDpsA, 0f, -5f)),
            dies: [(PhysRangedDps, 1.5f), (RegenHealer, 1.5f), (MeleeDpsA, 1.5f)]);

        AssertDied(judged.Run, (PhysRangedDps, Elsewhere), (RegenHealer, Elsewhere), (MeleeDpsA, Elsewhere));
        Assert.That(judged.Shows, Is.Empty);
        Assert.That(judged.Statuses.Values.SelectMany(statuses => statuses), Is.Empty);
    }

    // -- When a Plaint is judged --

    [Test]
    public void TwoPlaintsDueInOneCallLandInOneVerdictsAndOneDueLaterWaits()
    {
        var judged = Judged(plaints =>
            {
                plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), JudgedAt);
                plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt);
                plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MeleeDpsA), Seat(MeleeDpsB), 3f);
            },
            Spots((MainTank, -10f, 0f), (OffTank, -4f, 0f), (RegenHealer, 10f, 0f), (MeleeDpsA, 0f, -10f), (MeleeDpsB, 0f, -2f)),
            judgeAt: [JudgedAt, 3f]);

        AssertDied(judged.Run, (MainTank, TeaPlaints.HouseArrestPulledApart), (OffTank, TeaPlaints.HouseArrestPulledApart),
            (RegenHealer, TeaPlaints.SharedSentenceTooFew), (MeleeDpsA, TeaPlaints.HouseArrestPulledApart), (MeleeDpsB, TeaPlaints.HouseArrestPulledApart));
        Assert.That(judged.Run.Deaths.Where(death => death.Role is MainTank or OffTank or RegenHealer).Select(death => death.Time),
            Has.All.EqualTo(JudgedAt + TeaPlaintRules.DeathShowsAfter).Within(TimelineRun.FrameLate), "the two due at 2.0, in one Verdicts");
        Assert.That(judged.Run.Deaths.Where(death => death.Role is MeleeDpsA or MeleeDpsB).Select(death => death.Time),
            Has.All.EqualTo(3f + TeaPlaintRules.DeathShowsAfter).Within(TimelineRun.FrameLate), "the one due at 3.0, in its own call");
    }

    [TestCase(0.0009f, true)]
    [TestCase(0.002f, false)]
    public void APlaintDueAHairAfterTheTimeAskedIsJudgedWithIt(float later, bool judgedThen)
    {
        var judged = Judged(plaints => plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), JudgedAt + later),
            Spots((MainTank, 0f, 0f), (OffTank, 8f, 0f)), judgeAt: [JudgedAt, 3f]);

        Assert.That(judged.Run.Deaths.Select(death => death.Time).ToList(), Has.Count.EqualTo(2).And.All.EqualTo((judgedThen ? JudgedAt : 3f) + TeaPlaintRules.DeathShowsAfter)
            .Within(TimelineRun.FrameLate), judged.Run.ToString);
    }

    [Test]
    public void NothingIsJudgedBeforeItsTime()
    {
        var judged = Judged(plaints => plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), JudgedAt),
            Spots((MainTank, 0f, 0f), (OffTank, 8f, 0f)), judgeAt: [1.5f]);

        Assert.That(judged.Run.Passed, judged.Run.ToString);
        Assert.That(judged.Shows, Is.Empty);
    }

    [Test]
    public void NothingIsJudgedOnceTheFightIsNoLongerPlayed()
    {
        var judged = Judged(plaints => plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), JudgedAt),
            Spots((MainTank, 0f, 0f), (OffTank, 8f, 0f)), stopsAt: 1.8f);

        Assert.That(judged.Run.Passed, judged.Run.ToString);
        Assert.That(judged.Shows, Is.Empty);
    }

    // -- The vulnerabilities --

    [Test]
    public void SeverityAndSolidarityLeaveBothVulnerabilitiesForTheirMeasuredTimes()
    {
        var judged = Judged(plaints =>
            {
                plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt);
                plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(MeleeDpsA), JudgedAt);
            },
            Spots((RegenHealer, 0f, 0f), (MeleeDpsB, -1f, 0f), (CasterDps, 0f, 1f), (MeleeDpsA, 8f, 0f)));

        Assert.Multiple(() =>
        {
            foreach (var seat in new[] { RegenHealer, MeleeDpsB, CasterDps, MeleeDpsA })
            {
                Assert.That(judged.Remaining[seat][TeaPlaintIds.PhysicalVulnerabilityUp], Is.EqualTo(TeaPlaintRules.SeverityPhysicalVulnerability).Within(0.05f), $"{seat}'s 695");
                Assert.That(judged.Remaining[seat][TeaPlaintIds.MagicVulnerabilityUp], Is.EqualTo(TeaPlaintRules.SeverityMagicVulnerability).Within(0.05f), $"{seat}'s 1138");
                Assert.That(judged.PhysicallyUntil[seat], Is.EqualTo(JudgedAt + TeaPlaintRules.SeverityPhysicalVulnerability).Within(1e-4f), $"{seat}'s 695 in the table");
                Assert.That(judged.MagicallyUntil[seat], Is.EqualTo(JudgedAt + TeaPlaintRules.SeverityMagicVulnerability).Within(1e-4f), $"{seat}'s 1138 in the table");
            }
            Assert.That(judged.Statuses[OffTank], Is.Empty, "one Solidarity did not take in");
        });
    }

    [Test]
    public void TimeStoppedLengthensTheVulnerabilities()
    {
        var judged = Judged(plaints => plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(MeleeDpsA), JudgedAt),
            Spots((MeleeDpsA, 0f, 0f)), frozenFor: 7.07f);

        Assert.That(judged.Remaining[MeleeDpsA][TeaPlaintIds.PhysicalVulnerabilityUp], Is.EqualTo(18.03f).Within(0.05f));
        Assert.That(judged.Remaining[MeleeDpsA][TeaPlaintIds.MagicVulnerabilityUp], Is.EqualTo(11.03f).Within(0.05f));
        Assert.That(judged.PhysicallyUntil[MeleeDpsA], Is.EqualTo(JudgedAt + 18.03f).Within(1e-4f));
        Assert.That(judged.MagicallyUntil[MeleeDpsA], Is.EqualTo(JudgedAt + 11.03f).Within(1e-4f));
    }

    [Test]
    public void TheTableReadsNoVulnerabilityBeforeAnyHit()
    {
        var judged = Judged(plaints => plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(MeleeDpsA), JudgedAt), Spots((MeleeDpsA, 0f, 0f)));

        Assert.That(judged.UntilBefore, Has.All.EqualTo(float.NegativeInfinity));
    }

    [Test]
    public void TheStatusesGoOnlyOnTheLivingTheHitsTook()
    {
        var judged = Judged(plaints => plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt),
            Spots((RegenHealer, 0f, 0f), (MeleeDpsA, 1f, 0f)));

        AssertDied(judged.Run, (RegenHealer, TeaPlaints.SharedSentenceTooFew), (MeleeDpsA, TeaPlaints.SharedSentenceTooFew));
        Assert.That(judged.Statuses[RegenHealer].Concat(judged.Statuses[MeleeDpsA]), Is.Empty);
        Assert.That(judged.PhysicallyUntil[RegenHealer], Is.EqualTo(float.NegativeInfinity));
    }

    // -- The shows, and what recording puts on nobody --

    [Test]
    public void EachPlaintIsShownOncePerLivingHolderOrPairMember()
    {
        var alpha = Judged(plaints =>
            {
                plaints.Mark(TeaPlaintKind.Defamation, Seat(PhysRangedDps), JudgedAt);
                plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt);
                foreach (var seat in new[] { MeleeDpsA, MeleeDpsB, CasterDps }) plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(seat), JudgedAt);
            },
            Spots((PhysRangedDps, 0f, -15f)), godMode: true);
        var beta = Judged(plaints =>
            {
                plaints.Pair(TeaPlaintKind.RestrainingOrder, Seat(MainTank), Seat(OffTank), JudgedAt);
                plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MeleeDpsA), Seat(MeleeDpsB), JudgedAt);
                plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt);
            },
            Spots(), godMode: true);

        Assert.That(alpha.Shows.Select(show => (show.ActionId, show.Seat)), Is.EquivalentTo(new[]
        {
            (TeaPlaintIds.Obloquy, PhysRangedDps), (TeaPlaintIds.Solidarity, RegenHealer),
            (TeaPlaintIds.Severity, MeleeDpsA), (TeaPlaintIds.Severity, MeleeDpsB), (TeaPlaintIds.Severity, CasterDps),
        }));
        Assert.That(beta.Shows.Select(show => (show.ActionId, show.Seat)), Is.EquivalentTo(new[]
        {
            (TeaPlaintIds.Surety, MainTank), (TeaPlaintIds.Surety, OffTank), (TeaPlaintIds.Surety, MeleeDpsA), (TeaPlaintIds.Surety, MeleeDpsB),
            (TeaPlaintIds.Solidarity, RegenHealer),
        }));
        Assert.That(beta.Shows.Where(show => show.ActionId == TeaPlaintIds.Surety).Select(show => show.At), Is.All.Not.Null, "each Surety stands on its member");
    }

    [Test]
    public void RecordingPutsNoStatusAndNoTetherOnAnyone()
    {
        var judged = Judged(plaints =>
            {
                plaints.Pair(TeaPlaintKind.RestrainingOrder, Seat(MainTank), Seat(OffTank), JudgedAt);
                plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MeleeDpsA), Seat(MeleeDpsB), JudgedAt);
                plaints.Mark(TeaPlaintKind.SharedSentence, Seat(RegenHealer), JudgedAt);
                plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(CasterDps), JudgedAt);
                plaints.Mark(TeaPlaintKind.Defamation, Seat(PhysRangedDps), JudgedAt);
            },
            Spots(), judgeAt: []);

        Assert.That(judged.StatusesAfterRecording, Is.Empty);
        Assert.That(judged.TethersAfterRecording, Is.Zero);
        Assert.That(judged.Recorded, Is.EqualTo(5));
    }

    [Test]
    public void APairKindIsNoHoldersAndAHolderKindIsNoPairs()
    {
        var thrown = new List<string>();
        var run = TimelineRun.Execute(world => world.Events.Add(1f, () =>
        {
            var plaints = new TeaPlaints(world, new TeaPresses(world), (_, _, _, _) => { }, () => true);
            foreach (var kind in new[] { TeaPlaintKind.SharedSentence, TeaPlaintKind.AggravatedAssault, TeaPlaintKind.Defamation })
                if (Throws(() => plaints.Pair(kind, world.Party.Get(MainTank)!, world.Party.Get(OffTank)!, 2f))) thrown.Add($"Pair {kind}");
            foreach (var kind in new[] { TeaPlaintKind.HouseArrest, TeaPlaintKind.RestrainingOrder })
                if (Throws(() => plaints.Mark(kind, world.Party.Get(MainTank)!, 2f))) thrown.Add($"Mark {kind}");
            Assert.That(plaints.Recorded, Is.Empty);
        }), new TimelineRunOptions { Phase = TeaZone.P2 });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(thrown, Has.Count.EqualTo(5));
    }

    [Test]
    public void ClearEmptiesTheTableAndTheRunOuts()
    {
        var judged = Judged(plaints =>
            {
                plaints.Mark(TeaPlaintKind.AggravatedAssault, Seat(MeleeDpsA), JudgedAt);
                plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), 5f);
            },
            Spots((MeleeDpsA, 0f, 0f), (MainTank, 10f, 0f), (OffTank, -10f, 0f)), clearAt: 3f, judgeAt: [JudgedAt, 5f]);

        Assert.That(judged.Run.Passed, judged.Run.ToString);
        Assert.That(judged.RecordedAfterClear, Is.Zero);
        Assert.That(judged.UntilAfterClear, Has.All.EqualTo(float.NegativeInfinity));
    }

    // -- The deaths show after the hit, decided at it --

    [Test]
    public void ADeathShowsSevenTenthsOfASecondAfterTheHit()
    {
        var judged = Judged(plaints => plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), JudgedAt),
            Spots((MainTank, 0f, 0f), (OffTank, 6f, 0f)), aliveAt: JudgedAt + 0.69f);

        Assert.That(judged.AliveThen, Is.EqualTo(new[] { true, true }));
        AssertDied(judged.Run, (MainTank, TeaPlaints.HouseArrestPulledApart), (OffTank, TeaPlaints.HouseArrestPulledApart));
        Assert.That(judged.Run.Deaths.Select(death => death.Time), Has.All.InRange(JudgedAt + 0.7f, JudgedAt + 0.7f + TimelineRun.FrameLate));
    }

    // The main tank, the player, presses Holmgang at the hit + 0.3 as the off tank walks back beside it.
    [Test]
    public void TheReasonDecidedAtTheHitHolds()
    {
        var judged = Judged(plaints => plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), JudgedAt),
            Spots((MainTank, 0f, 0f), (OffTank, 6f, 0f)), human: true, between: world =>
            {
                TimelineRun.Place(world, OffTank, 1.5f, 0f);
                ((FakeUserActions)Natives.UserActions).Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, P1PlayerActionId.Holmgang, 0));
            });

        Assert.That(judged.HolmgangUpBetween, Is.True, "the press was heard");
        AssertDied(judged.Run, (MainTank, TeaPlaints.HouseArrestPulledApart), (OffTank, TeaPlaints.HouseArrestPulledApart));
    }

    [Test]
    public void ADeathInBetweenKeepsItsOwnReason()
    {
        var judged = Judged(plaints => plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), JudgedAt),
            Spots((MainTank, 0f, 0f), (OffTank, 6f, 0f)), dies: [(OffTank, JudgedAt + 0.3f)]);

        AssertDied(judged.Run, (OffTank, Elsewhere), (MainTank, TeaPlaints.HouseArrestPulledApart));
        Assert.That(judged.Run.Deaths.Count(death => death.Role == OffTank), Is.EqualTo(1));
    }

    [Test]
    public void TheDealComesAfterTheFightStops()
    {
        var judged = Judged(plaints => plaints.Pair(TeaPlaintKind.HouseArrest, Seat(MainTank), Seat(OffTank), JudgedAt),
            Spots((MainTank, 0f, 0f), (OffTank, 6f, 0f)), stopsAt: JudgedAt + 0.3f);

        AssertDied(judged.Run, (MainTank, TeaPlaints.HouseArrestPulledApart), (OffTank, TeaPlaints.HouseArrestPulledApart));
    }

    // -- The harness --

    private const string Elsewhere = "Fell to something else";
    private const uint ElsewhereActionId = 18503;

    private static SimWorld? current;

    private static SimCharacter Seat(PartyRole role) => current!.Party.Get(role)!;

    private sealed record Show(uint ActionId, PartyRole? Seat, Placement? At);

    private sealed class Judgment
    {
        public TimelineRunResult Run = null!;
        public readonly List<Show> Shows = [];
        public readonly Dictionary<PartyRole, List<ushort>> Statuses = [];
        public readonly Dictionary<PartyRole, Dictionary<ushort, float>> Remaining = [];
        public readonly Dictionary<PartyRole, float> PhysicallyUntil = [];
        public readonly Dictionary<PartyRole, float> MagicallyUntil = [];
        public readonly List<float> UntilBefore = [];
        public readonly List<float> UntilAfterClear = [];
        public readonly List<bool> AliveThen = [];
        public List<ushort> StatusesAfterRecording = [];
        public int TethersAfterRecording;
        public int Recorded;
        public int RecordedAfterClear = -1;
        public bool HolmgangUpBetween;
    }

    private static Dictionary<PartyRole, Vector2> Spots(params (PartyRole Role, float X, float Z)[] spots)
        => spots.ToDictionary(spot => spot.Role, spot => new Vector2(spot.X, spot.Z));

    private static Judgment Judged(Action<TeaPlaints> record, Dictionary<PartyRole, Vector2> spots, Vector2? others = null,
        (PartyRole Role, ushort Status)[]? statuses = null, (PartyRole Role, float At)[]? dies = null, float[]? judgeAt = null,
        float frozenFor = 0f, float? stopsAt = null, float? clearAt = null, float? aliveAt = null, bool human = false,
        Action<SimWorld>? between = null, bool godMode = false)
    {
        var judgment = new Judgment();
        var played = true;
        TeaPresses? presses = null;
        judgment.Run = TimelineRun.Execute(world =>
        {
            current = world;
            presses = new TeaPresses(world);
            PartyRole? SeatOf(SimCharacter? member) => member is null ? null : PerRole.All.First(role => world.Party.Get(role) == member);
            var plaints = new TeaPlaints(world, presses, (action, target, at, _) => judgment.Shows.Add(new Show(action.ActionId, SeatOf(target.Character), at)), () => played);
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => others ?? new Vector2(0f, 18f)));
                TimelineRun.Place(world, spots);
            });
            world.Events.Add(1f, () =>
            {
                foreach (var (role, status) in statuses ?? []) world.Party.Get(role)!.AddStatus(status, 20f);
                foreach (var role in PerRole.All)
                    judgment.UntilBefore.AddRange([plaints.PhysicallyVulnerableUntil(Seat(role)), plaints.MagicallyVulnerableUntil(Seat(role))]);
                record(plaints);
                judgment.Recorded = plaints.Recorded.Count;
                judgment.StatusesAfterRecording = PerRole.All.SelectMany(role => Seat(role).ActiveStatusSnapshot.Select(status => status.StatusId)).ToList();
                judgment.TethersAfterRecording = world.Children.OfType<SimTether>().Count();
            });
            foreach (var (role, at) in dies ?? [])
                world.Events.Add(at, () => world.Party.Get(role)!.Die(ElsewhereActionId, Elsewhere));
            if (stopsAt is { } stop) world.Events.Add(stop, () => played = false);
            if (clearAt is { } clear)
                world.Events.Add(clear, () =>
                {
                    plaints.Clear();
                    judgment.RecordedAfterClear = plaints.Recorded.Count;
                    foreach (var role in PerRole.All)
                        judgment.UntilAfterClear.AddRange([plaints.PhysicallyVulnerableUntil(Seat(role)), plaints.MagicallyVulnerableUntil(Seat(role))]);
                });
            foreach (var at in judgeAt ?? [JudgedAt])
                world.Events.Add(at, () =>
                {
                    var verdicts = new Verdicts();
                    plaints.Judge(at, verdicts, frozenFor);
                    world.Events.Add(TeaPlaintRules.DeathShowsAfter, verdicts.Deal);
                    if (at != JudgedAt) return;
                    foreach (var role in PerRole.All)
                    {
                        var snapshot = Seat(role).ActiveStatusSnapshot;
                        judgment.Statuses[role] = snapshot.Select(status => status.StatusId)
                            .Where(id => id is TeaPlaintIds.PhysicalVulnerabilityUp or TeaPlaintIds.MagicVulnerabilityUp).ToList();
                        judgment.Remaining[role] = snapshot.ToDictionary(status => status.StatusId, status => status.RemainingTime);
                        judgment.PhysicallyUntil[role] = plaints.PhysicallyVulnerableUntil(Seat(role));
                        judgment.MagicallyUntil[role] = plaints.MagicallyVulnerableUntil(Seat(role));
                    }
                });
            if (between is not null)
                world.Events.Add(JudgedAt + 0.3f, () =>
                {
                    between(world);
                    judgment.HolmgangUpBetween = Seat(MainTank).HasStatus(P1StatusId.Holmgang);
                });
            if (aliveAt is { } alive)
                world.Events.Add(alive, () => judgment.AliveThen.AddRange([Seat(MainTank).IsAlive(), Seat(OffTank).IsAlive()]));
            world.Events.Add(4f, () => { });
        }, new TimelineRunOptions { Phase = TeaZone.P2, HumanPlayer = human, GodMode = godMode });
        presses?.Dispose();
        current = null;
        return judgment;
    }

    private static bool Throws(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    private static void AssertDied(TimelineRunResult run, params (PartyRole Role, string Reason)[] deaths)
    {
        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(deaths.Select(death => death.Role)), run.ToString);
        foreach (var (role, reason) in deaths)
            Assert.That(run.Deaths.First(death => death.Role == role).Cause, Does.Contain(reason), run.ToString);
    }
}
