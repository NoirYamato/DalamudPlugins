using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;
using P3 = AnoMech.Scenarios.Tea.TeaP3Constants;
using P4 = AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

public class TeaPullLogReportTests
{
    [Test]
    public void WithNoPullNothingIsSettled()
    {
        var findings = TeaPullLogReport.Measures().SelectMany(m => m.Findings()).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(findings.Select(f => f.Verdict), Is.All.EqualTo(Verdict.NotInTheseLogs));
            Assert.That(findings.Select(f => f.Measured), Has.None.Contains("NaN"));
        });
    }

    private const uint Orb = 0x40000071, BruteJustice = 0x40000031;

    // Pulls that give a measure one sample where it wants several, or one half of a pair: a wipe to the Living Liquid's
    // first auto-attack; one in which only the Living Liquid ever walks or attacks; and one whose Embolus is seen on two
    // move lines half a second apart and bursts with nobody left alive, and whose J Kick comes from an actor the log
    // places nowhere.
    private static TeaPull[] PullsThatShowLittle() =>
    [
        Of([Hit(3, Liquid, TeaLogIds.LiquidAutoAttack, Player(1), new Vector2(100f, 90f), new Vector2(100f, 85f))], ends: 5),
        Of(
        [
            .. Enumerable.Range(0, 6).Select(k => Moved(10 + 0.3 * k, Liquid, new Vector2(100f, 85f + 2.7f * k), 0f)),
            StatusList(11, Player(1), 40000, new Vector2(100f, 104f)),
            Hit(13, Liquid, TeaLogIds.LiquidAutoAttack, Player(1), new Vector2(100f, 104f), new Vector2(100f, 98.5f)),
        ], ends: 40),
        Of(
        [
            Enemy(19.5, Hand, P1BNpcBaseId.LiquidHand, new Vector2(100f, 110f), 0f, 1300000, LiquidMaxHp), .. Tornadoes(19.6),
            Hit(40, RageNorth, P1ActionId.Pressurize, RageNorth), Hit(40, RageWest, P1ActionId.Pressurize, RageWest),
            Enemy(40.4, Orb, P1BNpcBaseId.Embolus, new Vector2(100f, 85f), 0f, 3853782, 3853782),
            Moved(45.6, Orb, new Vector2(100f, 85.2f), 0f), Moved(46.1, Orb, new Vector2(100f, 86.2f), 0f),
            UpdateHp(46.5, Player(1), 0, Centre),
            Hit(47, Orb, P1ActionId.Outburst, Player(1), aoe: true),
            AbilityAt(128, Helper, P1ActionId.HawkBlaster, new Vector2(100f, 86f), 0f),
            Hit(154, BruteJustice, P1ActionId.JKick, Player(1), aoe: true),
        ], [LiquidStands(x: 100f, y: 100f)], players: 1),
        // J Kick over a dead party, and one where every P2 attack comes once with nobody placed: a tornado with no wave, a
        // chakram with no cast, a stack with no carrier, a mine with no minefield, a shield with no Limit Cut and a landing
        // with no bar.
        TeaP2TestPull.Of([UpdateHp(100, Player(1), 0, Centre), Hit(TeaP2TestPull.JKick, TeaP2TestPull.BruteJustice, P1ActionId.JKick, ActorIds.None, aoe: true)],
                         players: 1),
        TeaP2TestPull.Of(
        [
            Gains(TeaP2TestPull.K(16), P2StatusId.FinalDecreeNisiAlpha, 36f, TeaP2TestPull.BruteJustice, Player(5)),
            Enemy(TeaP2TestPull.K(22.4), 0x40000060, P2BNpcBaseId.SteamChakram, Centre, 0f),
            Hit(TeaP2TestPull.K(36.8), TeaP2TestPull.HelperA, P2ActionId.PhotonHit, Player(2)),
            Hit(TeaP2TestPull.K(51.2), TeaP2TestPull.HelperA, P2ActionId.CrashingWave, Player(3), aoe: true),
            Enemy(TeaP2TestPull.K(52.2), RageNorth, TeaP2LogIds.Tornado, Centre, 0f, 3103771, 3103771),
            Tether(TeaP2TestPull.K(56.9), RageNorth, Player(4), TeaP2LogIds.DrainageTether),
            Hit(TeaP2TestPull.K(57.2), RageNorth, P2ActionId.Drainage, Player(4), aoe: true),
            Hit(TeaP2TestPull.K(66), TeaP2TestPull.HelperB, P2ActionId.HiddenMine, Player(2), aoe: true),
            Hit(TeaP2TestPull.K(66.7), TeaP2TestPull.HelperA, P2ActionId.Enumeration, Player(6), aoe: true),
            Enemy(TeaP2TestPull.K(91), 0x40000090, P2BNpcBaseId.PlasmaShield, Centre, 0f),
            Hit(TeaP2TestPull.K(131), TeaP2TestPull.BruteJustice, P2ActionId.Gavel, Player(1), aoe: true),
            Hit(TeaP2TestPull.K(156.6), TeaP2TestPull.BruteJustice, P2ActionId.SuperJumpLanding, Player(7), aoe: true),
            Hit(TeaP2TestPull.K(160), TeaP2TestPull.BruteJustice, P2ActionId.ApocalypticRay, ActorIds.None),
        ]),
        // Temporal Stasis cast over a party nobody placed, and one where every P3 attack comes once with nobody placed: a future,
        // a cone of each robot's, a Chastening Heat and a spear, an orb set off, a crystal dropped, the True Heart appearing,
        // Super Jump, a Repentance, Mega Holy, a fall and the last blow on a dead player under a limit break.
        TeaP3TestPull.Of([]),
        TeaP3TestPull.Of(
        [
            Gains(TeaP3TestPull.S(1.7), AnoMech.Scenarios.Tea.TeaPlaintIds.HouseArrest, 0f, TeaP3TestPull.Alexander, Player(1)),
            Hit(TeaP3TestPull.S(15.1), TeaP3TestPull.CruiseChaser, P3.P3ActionId.AlphaSword, Player(3)),
            Hit(TeaP3TestPull.S(15.2), TeaP3TestPull.BruteJustice, P3.P3ActionId.Flarethrower, Player(4), aoe: true),
            Cast(TeaP3TestPull.S(24.46), TeaP3TestPull.Alexander, P3.P3ActionId.ChasteningHeat, 5f),
            Hit(TeaP3TestPull.S(32.6), TeaP3TestPull.Alexander, P3.P3ActionId.DivineSpear, Player(1)),
            Enemy(TeaP3TestPull.S(53.44), 0x400000B0, P3.P3ActorId.PlasmasphereBase, Centre, 0f),
            Hit(TeaP3TestPull.S(60), 0x400000B0, P3.P3ActionId.Aetheroplasm, Player(5), aoe: true),
            Hit(TeaP3TestPull.S(66.3), TeaP3TestPull.HelperA, P3.P3ActionId.JudgmentCrystalDrop, Player(6), aoe: true),
            Enemy(TeaP3TestPull.S(66.91), 0x400000B1, P3.P3ActorId.TrueHeartBase, Centre, 0f),
            Hit(TeaP3TestPull.S(106.5), TeaP3TestPull.BruteJustice, P3.P3ActionId.SuperJumpLanding, Player(7), aoe: true),
            Hit(TeaP3TestPull.S(163.75), TeaP3TestPull.Alexander, AnoMech.Scenarios.Tea.TeaConstants.ActionId.VoidOfRepentance, ActorIds.None),
            Cast(TeaP3TestPull.S(187.17), TeaP3TestPull.Alexander, P3.P3ActionId.MegaHoly, 4f),
            NameToggle(TeaP3TestPull.S(238.2), TeaP3TestPull.CruiseChaser, false),
            Gains(TeaP3TestPull.S(300), P3.P3PlayerActionId.TankLimitBreak3.Values.First(), 8f, Player(1), Player(2)),
            UpdateHp(TeaP3TestPull.S(301), Player(2), 0, Centre),
            Hit(TeaP3TestPull.S(304.98), TeaP3TestPull.Alexander, P3.P3ActionId.DivineJudgmentsLastBlow, Player(2), aoe: true),
        ]),
        // Perfect Alexander turning targetable and nothing more, and one where every P4 attack comes once with nobody placed:
        // a dealing with one status, an Ordain with no beacon, a verdict, both Optical Sight bars with no marker, a stack
        // with no marked player, a clone and a projection that join and never show, a tether, one cross, a Plaint, Capital
        // Punishment's one hit, a Punishment and a Provoke that turn nobody; and beta's projection with no clone placed, a
        // tether between projections, a shown row each with no role dealt, an Ordain with one beacon, one future, a Plaint
        // each and one J Jump.
        TeaP4TestPull.Of([]),
        TeaP4TestPull.Of(
        [
            Cast(TeaP4TestPull.P(10.1), TeaP4TestPull.Alexander, P4.P4ActionId.FinalWord, 4f),
            Gains(TeaP4TestPull.P(14.9), P4.P4StatusId.ContactProhibition, 10f, ActorIds.None, Player(5)),
            Gains(TeaP4TestPull.P(24.8), P4.P4StatusId.EscapeProhibitionOrdained, 5f, Player(3), Player(6)),
            Hit(TeaP4TestPull.P(21.4), TeaP4TestPull.HelperA, P4.P4ActionId.OrdainedMotionKept, Player(2)),
            Cast(TeaP4TestPull.P(39.6), TeaP4TestPull.Alexander, P4.P4ActionId.OpticalSightStack, 3f),
            Cast(TeaP4TestPull.P(45.8), TeaP4TestPull.Alexander, P4.P4ActionId.OpticalSightSpread, 3f),
            Hit(TeaP4TestPull.P(44.7), TeaP4TestPull.HelperA, P4.P4ActionId.CollectiveReprobation, Player(4), aoe: true),
            Cast(TeaP4TestPull.P(58.8), TeaP4TestPull.Alexander, P4.P4ActionId.FateProjectionAlpha, 5f),
            TeaP4TestPull.Added(0.2, TeaP4TestPull.Clone(1), P4.P4ActorId.PerfectAlexanderBase, TeaP4TestPull.At(0f, -3.75f)),
            TeaP4TestPull.Added(65.3, TeaP4TestPull.Projection(5), P4.P4ActorId.Projection, TeaP4TestPull.At(0f, 5f)),
            Tether(TeaP4TestPull.P(65), Player(7), TeaP4TestPull.Projection(5), P4.P4TetherId.Projection),
            Hit(TeaP4TestPull.P(100.2), TeaP4TestPull.Clone(1), P4.P4ActionId.Sacrament, ActorIds.None),
            Hit(TeaP4TestPull.P(99.1), TeaP4TestPull.HelperA, AnoMech.Scenarios.Tea.TeaPlaintIds.Severity, Player(8)),
            Cast(TeaP4TestPull.P(111.5), TeaP4TestPull.Alexander, P4.P4ActionId.CapitalPunishment, 3f),
            Hit(TeaP4TestPull.P(117.6), TeaP4TestPull.Alexander, P4.P4ActionId.CapitalPunishmentHit, Player(1), aoe: true),
            Cast(TeaP4TestPull.P(118.7), TeaP4TestPull.Alexander, P4.P4ActionId.Punishment, 5f),
            Hit(TeaP4TestPull.P(125), Player(2), TeaLogIds.Provoke, TeaP4TestPull.Alexander),
            UpdateHp(TeaP4TestPull.P(126), Player(1), 0, Centre),
            Cast(TeaP4TestPull.P(133.8), TeaP4TestPull.Alexander, P4.P4ActionId.FateProjectionBeta, 5f),
            Tether(TeaP4TestPull.P(151.96), TeaP4TestPull.Projection(5), TeaP4TestPull.Projection(6), P4.P4TetherId.HouseArrest),
            Hit(TeaP4TestPull.P(154.2), TeaP4TestPull.HelperA, P4.P4ActionId.ShownDarkResolve, TeaP4TestPull.Projection(5)),
            Hit(TeaP4TestPull.P(157.07), TeaP4TestPull.Clone(1), P4.P4ActionId.ShownJJump, ActorIds.None),
            Hit(TeaP4TestPull.P(162.57), TeaP4TestPull.Clone(1), P4.P4ActionId.ShownOpticalSightSpread, ActorIds.None),
            Hit(TeaP4TestPull.P(168.12), TeaP4TestPull.Clone(1), P4.P4ActionId.ShownRadiantSacrament, ActorIds.None),
            Gains(TeaP4TestPull.P(182), P4.P4StatusId.ContactRegulationOrdained, 9f, TeaP4TestPull.Alexander, Player(1)),
            Gains(TeaP4TestPull.P(182), AnoMech.Scenarios.Tea.TeaPlaintIds.HouseArrest, 0f, TeaP4TestPull.Alexander, Player(2)),
            Hit(TeaP4TestPull.P(189.1), TeaP4TestPull.HelperB, AnoMech.Scenarios.Tea.TeaPlaintIds.Surety, Player(2)),
            Hit(TeaP4TestPull.P(189.1), TeaP4TestPull.HelperA, AnoMech.Scenarios.Tea.TeaPlaintIds.Solidarity, Player(4), aoe: true),
            Hit(TeaP4TestPull.P(190.1), TeaP4TestPull.Clone(1), P4.P4ActionId.JJump, Player(3), aoe: true),
            Gains(TeaP4TestPull.P(190.5), AnoMech.Scenarios.Tea.TeaPlaintIds.PhysicalVulnerabilityUp, 4.96f, TeaP4TestPull.Clone(1), Player(3)),
        ]),
    ];

    [Test]
    public void APullThatShowsLittlePrintsNoNumberItDoesNotHave()
    {
        var measures = TeaPullLogReport.Measures();
        foreach (var pull in PullsThatShowLittle())
        foreach (var measure in measures)
            measure.Observe(pull);

        var findings = measures.SelectMany(m => m.Findings()).ToList();

        Assert.Multiple(() =>
        {
            foreach (var finding in findings)
            {
                Assert.That(finding.Measured, Does.Not.Contain("NaN"), finding.Name);
                Assert.That(finding.Details, Has.None.Contains("NaN"), finding.Name);
            }
        });
    }

    // Each finding finds its line in the plugin's source by text: a sim edit that rewords or drops that text fails here,
    // naming the finding, rather than leaving the report to print "file:?".
    [Test]
    public void EveryFindingFindsItsLineInTheSource()
    {
        var findings = TeaPullLogReport.Measures().SelectMany(m => m.Findings()).ToList();

        Assert.Multiple(() =>
        {
            foreach (var finding in findings)
            {
                Assert.That(finding.Constant, Does.Not.Contain(":?"), finding.Name);
                Assert.That(finding.Sim, Does.Not.Contain("not found in the"), finding.Name);
            }
        });
    }
}
