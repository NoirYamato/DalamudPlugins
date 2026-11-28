using System.Numerics;
using static AnoMech.Scenarios.Tea.TeaP1Constants;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.ActLogLines;
using static AnoMech.Tests.TeaTestPull;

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
