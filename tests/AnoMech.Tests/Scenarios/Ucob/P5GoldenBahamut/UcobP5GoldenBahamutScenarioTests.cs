using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ucob;
using AnoMech.Scenarios.Ucob.P5GoldenBahamut;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned: each Morn Afah goes at the main tank, under him with the party, and every Exaflare set rolls
// north with the drill's lane order, lane 4's first eruption at (4, 19).
//
//    5.04 Morn Afah 1 (lands 11.04)          13.17 Akh Morn, shared, 3 hits (17.17, 19.27, 20.34)
//   25.46 Exaflares 1 (lane 4 erupts 31.44)  44.64 Akh Morn, the main tank alone under its invuln, 4 hits (48.64 on)
//   60.14 Morn Afah 2                        93.48 Morn Afah 3, under the main tank's limit break 3 (lands 99.48)
//  101.0  the off tank's Provoke            107.64 Akh Morn, the off tank alone, 5 hits (111.64 on)
// Spots: under him the main tank at (-0.6, -0.9), the regen healer at (-0.6, -0.3); north of him for Akh Morn the
// main tank at (-0.6, -7), the off tank at (0.6, -7).
public class UcobP5GoldenBahamutScenarioTests
{
    private static readonly float[] LaneOrder = [4f, -12f, -20f, 12f, -4f, 20f];
    private static readonly Vector2 MainTankNorth = new(-0.6f, -7f);
    private static readonly Vector2 OffTankNorth = new(0.6f, -7f);
    private static readonly Vector2 RegenHealerUnderHim = new(-0.6f, -0.3f);

    private const uint Holmgang = 43;

    private static void Pin(UcobP5GoldenBahamutStateOverrides o)
    {
        o.MornAfahTargets = Enumerable.Repeat(MainTank, UcobP5GoldenBahamutState.MornAfahs).ToList();
        o.ExaflaresRollToward = Enumerable.Repeat(Direction.N, UcobP5GoldenBahamutState.ExaflareSets).ToList();
        o.ExaflareLaneOrders = Enumerable.Repeat<IReadOnlyList<float>>(LaneOrder, UcobP5GoldenBahamutState.ExaflareSets).ToList();
    }

    private static NegativeRun<UcobP5GoldenBahamutScenario> GoldenBahamut(PartyRole player, Action<UcobP5GoldenBahamutStateOverrides>? set = null)
        => Negative<UcobP5GoldenBahamutScenario>(player)
            .Overrides<UcobP5GoldenBahamutStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    private static ScenarioRun Run(PartyRole player, float? stopAt = null, bool mitigationChecks = false,
        Action<UcobP5GoldenBahamutStateOverrides>? set = null, Action<ScenarioProbe>? probe = null, Takeover[]? takeovers = null)
        => ScenarioRun.Execute(typeof(UcobP5GoldenBahamutScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = mitigationChecks,
            Overrides = o =>
            {
                var overrides = (UcobP5GoldenBahamutStateOverrides)o;
                Pin(overrides);
                set?.Invoke(overrides);
            },
            Probe = probe,
            Takeovers = takeovers ?? [],
        });

    // ---- Morn Afah

    // Staying out of the stack leaves the other seven one short, and it kills them.
    [Test]
    public void OneOutOfMornAfahKillsTheSevenInIt()
        => GoldenBahamut(RegenHealer)
            .TeleportAt(2f, to: new(10f, 10f))
            .ShouldKill(ActionId.MornAfah, AllBut(RegenHealer));

    // Morn Afah on the player, alone.
    [Test]
    public void MornAfahOnAPlayerAloneKillsThem()
        => GoldenBahamut(RegenHealer, o => o.MornAfahTargets = Enumerable.Repeat(RegenHealer, UcobP5GoldenBahamutState.MornAfahs).ToList())
            .TeleportAt(2f, to: new(10f, 10f))
            .ShouldKill(ActionId.MornAfah, RegenHealer);

    // ---- Akh Morn

    [Test]
    public void ATankLeavingTheSharedAkhMornDiesToIt()
        => GoldenBahamut(MainTank)
            .TeleportAt(15f, to: new(-8f, -7f))
            .ShouldKill(ActionId.AkhMorn, MainTank);

    [Test]
    public void ANonTankInAkhMornDies()
        => GoldenBahamut(MeleeDpsA)
            .TeleportAt(12f, to: new(0f, -7f))
            .ShouldKill(ActionId.AkhMorn, MeleeDpsA);

    // The second Akh Morn takes the main tank's invulnerability: a human main tank who doesn't press one dies.
    [Test]
    public void AMainTankWithoutItsInvulnerabilityDiesToTheSecondAkhMorn()
        => GoldenBahamut(MainTank)
            .WithMitigationChecks()
            .TeleportAt(45.5f, to: MainTankNorth)
            .ShouldKill(ActionId.AkhMorn, MainTank);

    [Test]
    public void AMainTankWhoPressesItsInvulnerabilityLives()
    {
        var run = Run(MainTank, stopAt: 54f, mitigationChecks: true,
                      probe: p => { if (p.Crossed(46f)) TopP6HumanMitigation.PressNow(p.World, [Holmgang]); },
                      takeovers: [new Takeover(45.5f, MainTankNorth)]);

        Assert.That(run.Passed, run.ToString);
    }

    // The off tank stays put instead of provoking: the third Akh Morn goes at the main tank, under him with the party.
    [Test]
    public void AnOffTankWhoDoesntProvokeLetsTheThirdAkhMornLandInTheParty()
        => GoldenBahamut(OffTank)
            .TeleportAt(100.5f, to: OffTankNorth)
            .ShouldKill(ActionId.AkhMorn, AllBut(MainTank, OffTank));

    [Test]
    public void TheOffTanksProvokeTakesTheThirdAkhMorn()
    {
        var onTheOffTank = false;
        var run = Run(RegenHealer, stopAt: 112f, probe: p =>
        {
            if (!p.Crossed(107f)) return;
            var scenario = (UcobP5GoldenBahamutScenario)p.Game.ActiveScenario!;
            onTheOffTank = scenario.State?.Bahamut?.Target == p.World.Party.Get(OffTank);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(onTheOffTank, Is.True, "his target at 107 s");
    }

    // ---- Morn Afah 3 under the main tank's limit break 3

    // A human the check reads, under him for Morn Afah 3 with the gauge emptied, so the main tank has nothing to press.
    [Test]
    public void MornAfah3KillsAHumanTheLimitBreakDoesntCover()
        => GoldenBahamut(RegenHealer)
            .WithMitigationChecks()
            .At(95f, p => p.World.Party.LimitBreak.Set(0))
            .TeleportAt(95f, to: RegenHealerUnderHim)
            .ShouldKill(ActionId.MornAfah, RegenHealer);

    [Test]
    public void TheMainTanksLimitBreak3CarriesAHumanThroughMornAfah3()
    {
        var covered = false;
        var run = Run(RegenHealer, stopAt: 101f, mitigationChecks: true,
                      probe: p => { if (p.Crossed(99f)) covered = TankPresses.LimitBreak3Up(p.World.Party.Get(RegenHealer)!); },
                      takeovers: [new Takeover(95f, RegenHealerUnderHim)]);

        Assert.That(run.Passed, run.ToString);
        Assert.That(covered, Is.True, "the main tank's limit break 3 on the regen healer at 99 s");
    }

    [Test]
    public void WithTheLimitBreakOffMornAfah3AsksNoMitigation()
    {
        var run = Run(RegenHealer, stopAt: 101f, mitigationChecks: true, set: o => o.TankLimitBreak3ForMornAfah3 = false,
                      probe: p => { if (p.Crossed(95f)) p.World.Party.LimitBreak.Set(0); },
                      takeovers: [new Takeover(95f, RegenHealerUnderHim)]);

        Assert.That(run.Passed, run.ToString);
    }

    // ---- Exaflares

    [Test]
    public void StandingOnALaneKills()
        => GoldenBahamut(RegenHealer)
            .TeleportAt(29f, to: new(4f, 19f))
            .ShouldKill(ActionId.ExaflareFirst, RegenHealer);

    // ---- The whole phase

    // Each dodge plays to the enrage's last hit, 7 after its 10 s cast at 202.10, and the enrage kills nobody.
    [TestCase(UcobP5ExaflareDodge.Wall)]
    [TestCase(UcobP5ExaflareDodge.Middle)]
    public void ThePhasePlaysOutToTheEnrageWithEitherDodge(UcobP5ExaflareDodge dodge)
    {
        var run = ScenarioRun.Execute(typeof(UcobP5GoldenBahamutScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => ((UcobP5GoldenBahamutStateOverrides)o).ExaflareDodge = dodge,
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.GreaterThan(202.10f + 10f + 2.2f + 6 * 1.15f), run.ToString);
    }

    [TestCase(MainTank, UcobSpot.L1)]
    [TestCase(OffTank, UcobSpot.R1)]
    [TestCase(RegenHealer, UcobSpot.L2)]
    [TestCase(ShieldHealer, UcobSpot.R2)]
    [TestCase(MeleeDpsA, UcobSpot.L3)]
    [TestCase(MeleeDpsB, UcobSpot.R3)]
    [TestCase(PhysRangedDps, UcobSpot.L4)]
    [TestCase(CasterDps, UcobSpot.R4)]
    public void EachSeatHasItsSpot(PartyRole seat, UcobSpot spot)
        => Assert.That(UcobSeats.SpotOf(seat), Is.EqualTo(spot));

    [Test]
    public void NeurolinksAndDivesIsTheDefaultPreset()
        => Assert.That(new UcobZone().WaymarkPresets[0].Name, Is.EqualTo("Neurolinks + Dives"));
}
