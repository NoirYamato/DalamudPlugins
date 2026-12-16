using System.Numerics;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Ucob;
using UcobP1Scenario = AnoMech.Scenarios.Ucob.P1Twintania.UcobP1TwintaniaScenario;
using UcobP2Scenario = AnoMech.Scenarios.Ucob.P2Nael.UcobP2NaelScenario;
using UcobP4Scenario = AnoMech.Scenarios.Ucob.P4TwintaniaNael.UcobP4TwintaniaNaelScenario;
using UcobP5Scenario = AnoMech.Scenarios.Ucob.P5GoldenBahamut.UcobP5GoldenBahamutScenario;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.UcobTestPull;

namespace AnoMech.Tests;

// A UCoB pull reaching P3: Seventh Umbral Era's hit at the pull's 100 s, T 5 on the scenario's clock, so a time on that
// clock is the pull's 95 s plus it; Bahamut Prime and a helper stand in the middle.
internal static class UcobTestPull
{
    public const uint Bahamut = 0x40000100, Helper = 0x40000101, Twintania = 0x40000102, Nael = 0x40000103, Geminus = 0x40000104;
    public const double Zero = 95;

    private static readonly JobId[] Seats =
        [JobId.Warrior, JobId.Paladin, JobId.WhiteMage, JobId.Scholar, JobId.Samurai, JobId.Monk, JobId.Bard, JobId.BlackMage];

    public static uint Player(int seat) => 0x10000000u + (uint)seat;

    // A time on the scenario's clock as the pull's seconds.
    public static double At(double sim) => Zero + sim;

    public static UcobPull Of(IEnumerable<string> lines, double ends = 600, double p3 = Zero + T)
    {
        var pull = new ActPull
        {
            File = "Network_test.log", Number = 1, Start = Origin, End = Origin.AddSeconds(ends),
            Jobs = Enumerable.Range(1, 8).ToDictionary(Player, seat => (uint)Seats[seat - 1]),
            Standing =
            [
                ActLine.Parse(Enemy(-10, Bahamut, BNpcBaseId.BahamutPrime, Vector2.Zero, 0f))!,
                ActLine.Parse(Enemy(-10, Helper, BNpcBaseId.Helper, Vector2.Zero, 0f))!,
            ],
        };
        pull.Lines.AddRange(new[] { Hit(p3, Helper, ActionId.SeventhUmbralEra, Player(1), aoe: true) }.Concat(lines).Select(l => ActLine.Parse(l)!));
        return new UcobPull(pull);
    }

    public static List<LogFinding> Findings(IUcobPullLogMeasures measures, params UcobPull[] pulls)
    {
        foreach (var pull in pulls) measures.Observe(pull);
        return measures.Findings().ToList();
    }

    public static LogFinding Called(this IEnumerable<LogFinding> findings, string name) => findings.Single(f => f.Name == name);
}

public class UcobPullLogsTests
{
    // A finding points at the line of the scenario that holds its value; a constant renamed or moved out leaves "?".
    [Test]
    public void EveryFindingFindsItsConstant()
    {
        var unfound = UcobPullLogReport.Measures().SelectMany(m => m.Findings()).Where(f => f.Constant.EndsWith(":?", StringComparison.Ordinal))
            .Select(f => $"[{f.Section}] {f.Name}: {f.Constant}").ToList();
        Assert.That(unfound, Is.Empty);
    }

    [Test]
    public void EveryFindingHasItsOwnName()
    {
        var names = UcobPullLogReport.Measures().SelectMany(m => m.Findings()).Select(f => $"{f.Section}/{f.Name}").ToList();
        Assert.That(names, Is.Unique);
    }

    // A pull that shows little (a wipe in the opening seconds, one with nothing but the transition) leaves every finding
    // readable: no NaN in what it measured.
    [Test]
    public void APullThatShowsLittleLeavesNoNaN()
    {
        var measures = UcobPullLogReport.Measures();
        var pulls = new[] { Of([], ends: 5), Of([Hit(At(TransitionTargetable), Bahamut, ActionId.AutoAttack, Player(1))]) };
        foreach (var measure in measures)
            foreach (var pull in pulls)
                measure.Observe(pull);

        var nan = measures.SelectMany(m => m.Findings()).Where(f => f.Measured.Contains("NaN", StringComparison.Ordinal)
                                                                     || f.Details.Any(d => d.Contains("NaN", StringComparison.Ordinal)))
            .Select(f => $"[{f.Section}] {f.Name}").ToList();
        Assert.That(nan, Is.Empty);
    }

    // The transition's Flames are numbered from Seventh Umbral Era's hit; the second off by more than a quarter second
    // differs.
    [TestCase(4.06, "Matches")]
    [TestCase(4.50, "Differs")]
    public void ATransitionRowIsHeldAgainstItsTimeFromSeventhUmbralEra(double second, string verdict)
    {
        var flames = new[] { 2.99, second, 5.13 }.Select(t => Hit(At(T + t), Helper, ActionId.CalamitousFlame, Player(1), aoe: true));

        var findings = Findings(new UcobP3TimelinePullLogs(), Of(flames));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Called("Calamitous Flame 1").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Called("Calamitous Flame 2").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(findings.Called("Calamitous Blaze").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
        });
    }

    // A trio's rows count from its bar, wherever the bar came in the pull: here Quickmarch's a second late.
    [Test]
    public void ATriosRowsCountFromItsOwnBar()
    {
        var bar = At(Q + 1);
        var lines = new[]
        {
            Cast(bar, Bahamut, ActionId.QuickmarchTrio, 4f),
            Cast(bar + 8.36, Bahamut, ActionId.MegaflareDive, 4f),
            HeadMarker(bar + 15.28, Player(5), LockonId.MegaflareStack),
            HeadMarker(bar + 15.28, Player(6), LockonId.MegaflareStack),
            HeadMarker(bar + 15.28, Player(7), LockonId.MegaflareStack),
            NameToggle(bar + 17.58, Bahamut, true),
            Tether(bar + 18.66, Player(3), Bahamut, TetherId.TempestWing),
        };

        var findings = Findings(new UcobP3TimelinePullLogs(), Of(lines));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Called("Quickmarch's bar").Verdict, Is.EqualTo(Verdict.Differs));
            foreach (var name in new[] { "Quickmarch's dives, bars", "Quickmarch's Megaflare markers", "He turns targetable in Quickmarch", "Quickmarch's Tempest Wing tethers" })
                Assert.That(findings.Called(name).Verdict, Is.EqualTo(Verdict.Matches), name);
        });
    }

    // Thermionic Burst's pairs are two helpers' bars each: a pair counts once, so the third pair is the third.
    [Test]
    public void APairOfBarsIsOneEvent()
    {
        var bar = At(H);
        var lines = new List<string> { Cast(bar, Bahamut, ActionId.HeavensfallTrio, 4f) };
        foreach (var at in ThermionicBurstBarsAt.Take(3))
        {
            lines.Add(Cast(bar + (at - H), Helper, ActionId.ThermionicBurst, 3f));
            lines.Add(Cast(bar + (at - H) + 0.05, Helper + 1, ActionId.ThermionicBurst, 3f));
        }

        var findings = Findings(new UcobP3TimelinePullLogs(), Of(lines));

        Assert.That(new[] { 1, 2, 3 }.Select(pair => findings.Called($"Thermionic Burst pair {pair}, bars").Verdict), Is.All.EqualTo(Verdict.Matches));
    }

    // Fellruin's Meteor Streams land a few hundredths of a second apart, each its own.
    [Test]
    public void FellruinsMeteorStreamsAreEachTheirOwn()
    {
        var bar = At(F);
        var lines = new List<string> { Cast(bar, Bahamut, ActionId.FellruinTrio, 4f) };
        for (var meteor = 0; meteor < FellruinMeteorsAt.Count; meteor++)
            lines.Add(Hit(bar + (FellruinMeteorsAt[meteor] - F), Helper, ActionId.MeteorStream, Player(meteor + 1)));

        var findings = Findings(new UcobP3TimelinePullLogs(), Of(lines));

        Assert.That(Enumerable.Range(1, FellruinMeteorsAt.Count).Select(m => findings.Called($"Fellruin's Meteor Stream {m}").Verdict), Is.All.EqualTo(Verdict.Matches));
    }

    // His first swing after the transition lands as he turns targetable, then every 3.03 s; Quickmarch's swing at Q -1.25,
    // before he went untargetable, is not its stretch's first.
    [Test]
    public void HisFirstSwingsAndHisBeatAreHeldAgainstTheSim()
    {
        var lines = new List<string>();
        for (var swing = 0; swing < 4; swing++) lines.Add(Hit(At(TransitionTargetable + swing * AutoAttackEvery), Bahamut, ActionId.AutoAttack, Player(1)));
        lines.Add(Hit(At(Q - 1.25), Bahamut, ActionId.AutoAttack, Player(1)));
        lines.Add(Cast(At(Q), Bahamut, ActionId.QuickmarchTrio, 4f));
        lines.Add(Hit(At(SwingsResumeAt[1]), Bahamut, ActionId.AutoAttack, Player(2)));

        var findings = Findings(new UcobP3AutosPullLogs(), Of(lines));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Called("His first swing after the transition").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Called("His first swing in Quickmarch").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Called("His swings' beat, no bar of his between two").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Called("His first swing in Blackfire").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
        });
    }

    // A swing in Grand Octet differs from the sim's none.
    [TestCase(false, "Matches")]
    [TestCase(true, "Differs")]
    public void ASwingInGrandOctetDiffers(bool swings, string verdict)
    {
        var lines = new List<string>
        {
            Hit(At(TransitionTargetable), Bahamut, ActionId.AutoAttack, Player(1)),
            Cast(At(GO), Bahamut, ActionId.GrandOctet, 4f),
        };
        if (swings) lines.Add(Hit(At(GO + 20), Bahamut, ActionId.AutoAttack, Player(1)));

        var findings = Findings(new UcobP3AutosPullLogs(), Of(lines));

        Assert.That(findings.Called("His swings in Grand Octet").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
    }

    // P1's pull counts from the combat flag and each later stretch from its own neurolink's appearing, so a party that
    // pushes her early brings her timeline with it: here the first neurolink comes 2.43 s early.
    [Test]
    public void P1sStretchesCountFromTheirOwnNeurolink()
    {
        const double neurolink = 24.5;
        var lines = new[]
        {
            Hit(6.50, Twintania, ActionId.Plummet, Player(1)),
            Memory(neurolink, "Add", 0x40000200, ("BNpcID", Hex(EObjId.Neurolink))),
            Hit(neurolink + 8.57, Twintania, ActionId.LiquidHell, Player(7)),
            HeadMarker(neurolink + 14.14 + UcobHatches.MarkerAfter, Player(5), LockonId.Hatch),
            Cast(neurolink + 14.14 + UcobHatches.GenerateAfter, Twintania, ActionId.Generate, 3f, Player(5)),
        };

        var findings = Findings(new UcobP1TimelinePullLogs(), Of(lines));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Called("Plummet").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Called("The first neurolink").Verdict, Is.EqualTo(Verdict.Differs));
            foreach (var name in new[] { "N1's first Liquid Hells, first drop", "N1's first Generate, hatch markers", "N1's first Generate, bar" })
                Assert.That(findings.Called(name).Verdict, Is.EqualTo(Verdict.Matches), name);
            Assert.That(findings.Called("N1's first Liquid Hells, last drop").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
        });
    }

    // The second neurolink is held only where N1's twisters came first: one that came before them, a party pushing her
    // past them, is listed apart rather than held against the sim's unpushed time.
    [TestCase(true, "Matches", "no pull left out")]
    [TestCase(false, "NotInTheseLogs", "pushed past it: 38.00 s (n=1)")]
    public void P1sSecondNeurolinkIsHeldOnlyWhereN1sTwistersCameFirst(bool twisters, string verdict, string leftOut)
    {
        const double neurolink = 26.93;
        var lines = new List<string> { Memory(neurolink, "Add", 0x40000200, ("BNpcID", Hex(EObjId.Neurolink))) };
        if (twisters)
            lines.Add(Memory(neurolink + 40.94 + UcobP1Scenario.TwistersDropAfter, "Add", 0x40000201, ("BNpcID", Hex(EObjId.Twister))));
        lines.Add(Memory(neurolink + (twisters ? 44.87 : 38.0), "Add", 0x40000202, ("BNpcID", Hex(EObjId.Neurolink))));

        var finding = Findings(new UcobP1TimelinePullLogs(), Of(lines)).Called("The second neurolink");

        Assert.Multiple(() =>
        {
            Assert.That(finding.Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(finding.Details[0], Does.Contain(leftOut));
        });
    }

    // Each Thunder's bursts are read from its own Chain Lightning: a burst between rounds takes no round's place.
    [Test]
    public void AThundersBurstsAreReadFromItsOwnChainLightning()
    {
        const double n = 20;
        var lines = new List<string> { Hit(n, Helper, ActionId.Heavensfall, Player(1), aoe: true) };
        foreach (var at in UcobP2Scenario.ThundersAt.Take(2))
        {
            var cast = n + (at - UcobP2Scenario.N);
            lines.Add(Hit(cast, Helper, ActionId.ChainLightning, Player(3)));
            lines.Add(Hit(cast + UcobP2Scenario.ThunderBurstAfter, Helper, ActionId.ChainLightningBurst, Player(3)));
        }
        lines.Add(Hit(n + (UcobP2Scenario.ThundersAt[0] - UcobP2Scenario.N) + 2.0, Helper, ActionId.ChainLightningBurst, Player(4)));

        var findings = Findings(new UcobP2TimelinePullLogs(), Of(lines));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Called("Thunder 1's bursts").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Called("Thunder 2's bursts").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Called("Thunder 3's bursts").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
        });
    }

    // A row whose samples spread wide prints where they lie: here one late pull among five.
    [Test]
    public void AWideRowPrintsWhereItsSamplesLie()
    {
        var measures = new UcobP1TimelinePullLogs();
        foreach (var plummet in new[] { 6.50, 6.50, 6.50, 6.50, 8.50 })
            measures.Observe(Of([Hit(plummet, Twintania, ActionId.Plummet, Player(1))]));

        var finding = measures.Findings().Called("Plummet");

        Assert.That(finding.Details, Does.Contain("median 6.50 s, the middle half 6.50 to 6.50 s, the middle 80 % 6.50 to 8.50 s"));
    }

    // P2's fourth quote plays Meteor Streams then a Dalamud Dive, or a Dalamud Dive then a Beam: a dive is held as the
    // second move only after Meteor Streams.
    [TestCase(true)]
    [TestCase(false)]
    public void Quote4sDalamudDiveIsHeldAsItsSecondMoveOnlyAfterItsMeteorStreams(bool meteors)
    {
        const double n = 20;
        var d = n + (UcobP2Scenario.D - UcobP2Scenario.N);
        var lines = new List<string>
        {
            Hit(n, Helper, ActionId.Heavensfall, Player(1), aoe: true),
            Enemy(n + (UcobP2Scenario.DragonsArrive - UcobP2Scenario.N), 0x40000300, BNpcBaseId.Firehorn, new Vector2(0, -24), 0f),
            HeadMarker(d, Player(3), LockonId.Divebomb),
        };
        if (meteors)
        {
            lines.AddRange(Enumerable.Range(1, 8).Select(seat => Hit(d + 14.7, Geminus, ActionId.MeteorStream, Player(seat))));
            lines.Add(Hit(d + 17.7, Nael, ActionId.DalamudDive, Player(1)));
        }
        else
        {
            lines.Add(Hit(d + 14.7, Nael, ActionId.DalamudDive, Player(1)));
            lines.Add(Hit(d + 16.9, Nael, ActionId.ThermionicBeam, Player(1), aoe: true));
        }

        var findings = Findings(new UcobP2TimelinePullLogs(), Of(lines, p3: d + 30));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Called("The dragons appear").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Called("The first divebomb marker").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Called("Quote 4's first move").Verdict, Is.EqualTo(Verdict.Matches));
            Assert.That(findings.Called("Quote 4's Dalamud Dive after its Meteor Streams").Verdict, Is.EqualTo(meteors ? Verdict.Matches : Verdict.NotInTheseLogs));
            Assert.That(findings.Called("Quote 4's Thermionic Beam").Verdict, Is.EqualTo(meteors ? Verdict.NotInTheseLogs : Verdict.Matches));
        });
    }

    // Grand Octet marks its dives as Nael's divebombs are marked: a pull that brought her down before them is held to
    // none of P2's divebomb rows, and one that played them is held from its own first marker.
    [TestCase(true)]
    [TestCase(false)]
    public void TheDivebombsAreNaelsNotGrandOctets(bool naelsDivebombs)
    {
        const double n = 20;
        var d = n + (UcobP2Scenario.D - UcobP2Scenario.N);
        var p3 = d + 30;
        var lines = new List<string> { Hit(n, Helper, ActionId.Heavensfall, Player(1), aoe: true) };
        if (naelsDivebombs)
            lines.AddRange(UcobP2Scenario.DiveMarkersAt.Select((at, i) => HeadMarker(d + (at - UcobP2Scenario.D), Player(3 + i), LockonId.Divebomb)));
        lines.AddRange(Enumerable.Range(0, 5).Select(i => HeadMarker(p3 + 60 + 2 * i, Player(1 + i), LockonId.Divebomb)));

        var findings = Findings(new UcobP2TimelinePullLogs(), Of(lines, ends: p3 + 80, p3: p3));

        var expected = naelsDivebombs ? Verdict.Matches : Verdict.NotInTheseLogs;
        Assert.Multiple(() =>
        {
            Assert.That(findings.Called("The first divebomb marker").Verdict, Is.EqualTo(expected));
            Assert.That(findings.Called("Divebomb marker 2").Verdict, Is.EqualTo(expected));
            Assert.That(findings.Called("Divebomb marker 3").Verdict, Is.EqualTo(expected));
        });
    }

    // P4's Generate: the oviforms appear, their markers go out and her bar starts, each from the favour's landing.
    [Test]
    public void P4sGenerateIsHeldFromTheFavour()
    {
        const double a = 30;
        var at = a + (UcobP4Scenario.GeneratesAt[0] - UcobP4Scenario.A);
        var lines = new[]
        {
            Hit(a, Helper, ActionId.BahamutPrimesFavor, Twintania, aoe: true),
            Enemy(at, 0x40000400, BNpcBaseId.Oviform, Vector2.Zero, 0f),
            HeadMarker(at + UcobHatches.MarkerAfter, Player(5), LockonId.Hatch),
            Cast(at + UcobHatches.GenerateAfter, Twintania, ActionId.Generate, 3f, Player(5)),
        };

        var findings = Findings(new UcobP4TimelinePullLogs(), Of(lines));

        Assert.That(new[] { "Generate 1, the oviforms appear", "Generate 1, hatch markers", "Generate 1, bar" }.Select(name => findings.Called(name).Verdict),
                    Is.All.EqualTo(Verdict.Matches));
    }

    // An Akh Morn's follow-up hits are held from its own first hit, its two tanks' lines one hit.
    [TestCase(2.1, "Matches")]
    [TestCase(2.6, "Differs")]
    public void AnAkhMornsFollowUpsCountFromItsFirstHit(double second, string verdict)
    {
        const double m = 50, first = m + 12.13;
        var lines = new List<string>
        {
            Cast(m, Bahamut, ActionId.MornAfah, 6f, Player(4)),
            Cast(first - 4, Bahamut, ActionId.AkhMorn, 4f, Player(1)),
            Hit(first, Bahamut, ActionId.AkhMorn, Player(1), aoe: true),
            Hit(first + 0.02, Bahamut, ActionId.AkhMorn, Player(2), index: 1, count: 2, aoe: true),
        };
        foreach (var hit in new[] { second, second + UcobP5Scenario.AkhMornHitsApart })
        {
            lines.Add(Hit(first + hit, Bahamut, ActionId.AkhMornRest, Player(1), aoe: true));
            lines.Add(Hit(first + hit + 0.02, Bahamut, ActionId.AkhMornRest, Player(2), index: 1, count: 2, aoe: true));
        }

        var findings = Findings(new UcobP5TimelinePullLogs(), Of(lines));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Called("Akh Morn 1, second hit").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(findings.Called("Akh Morn 1, last hit").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
        });
    }

    // Her beat in P1 counts the gaps between her swings with nothing else of hers between them: a Plummet holds one back.
    [TestCase(true, "Matches")]
    [TestCase(false, "Differs")]
    public void TwintaniasBeatLeavesOutAGapSheActedIn(bool plummet, string verdict)
    {
        var lines = new List<string>();
        foreach (var swing in new[] { 3.38, 6.42, 9.46, 13.0 }) lines.Add(Hit(swing, Twintania, ActionId.TwintaniaAutoAttack, Player(1)));
        if (plummet) lines.Add(Hit(11.0, Twintania, ActionId.Plummet, Player(1)));

        var findings = Findings(new UcobSwingsPullLogs(), Of(lines));

        Assert.Multiple(() =>
        {
            Assert.That(findings.Called("Twintania's beat in P1").Verdict, Is.EqualTo(Enum.Parse<Verdict>(verdict)));
            Assert.That(findings.Called("Nael's beat in P2").Verdict, Is.EqualTo(Verdict.NotInTheseLogs));
        });
    }
}
