using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P5Pandora;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P5Pandora.FruP5Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Pinned, every cycle: the exalines' pocket south, unturned and unmirrored, every cardinal dark strip rolling inward,
// each Akh Morn on the furthest to its side; the towers unturned with the east one second, the dark wing first.
//
//    3.06 her first swing; a helper's lands on each tank 0.71 s later.
//    5.20 Fulgent Blade. 21.98 the first seams fire: light from (0,17) southward, dark northward from there, each strip
//         rolling on 5 y every 2.05 s. 38.17 Akh Morn on G1 at (-4.3,6.1) and G2 at (4.2,6).
//   42.41 Paradise Regained. 56.81 tower (0,7): H1 + H2; dark cleave on MT (-6.1,-3.5); 57.61 dark buster on the
//         nearest, OT at (0,1). 60.31 tower (6.1,-3.5): M2 + R2; 60.33 light cleave on OT (-6.1,3.5); 61.13 light
//         buster on the farthest, MT at (0,-14). 63.81 tower (-6.1,-3.5): M1 + R1.
//   71.37 Polarizing Strikes, her facing north. 77.93 the first lines from the middle: light at MT (-4,4) with H1 M1 R1
//         at (-6,6), dark at OT (4,4) with H2 M2 R2 at (6,6); 80.53 their echo. Rounds every 4.6 s to 94.32.
//  100.20 Pandora's Box; the main tank's limit break 3 at 107.71; it lands at 114.51.
//  The second cycle: Fulgent Blade 118.39, Paradise Regained 159.74, Polarizing Strikes 183.37; the third Fulgent
//  Blade at 209.02, Paradise Lost at 250.41: its bar fills the gauge at 262.89, M1's limit break 3 starts
//  at 262.99 and lands at 267.49, she falls 2.27 s later, before the enrage at 271.91.
public class FruP5PandoraScenarioTests
{
    private static NegativeRun<FruP5PandoraScenario> P5(PartyRole player, Action<FruP5PandoraStateOverrides>? tweak = null)
        => Negative<FruP5PandoraScenario>(player)
            .Overrides<FruP5PandoraStateOverrides>(o =>
            {
                Pin(o);
                tweak?.Invoke(o);
            });

    internal static void Pin(FruP5PandoraStateOverrides o)
    {
        o.PocketIndex = 0;
        o.RotationPin = 0;
        o.Mirrored = false;
        o.CardinalDarkInwardPin = [true, true, true];
        o.AkhMornLeftPickPin = 0;
        o.AkhMornRightPickPin = 0;
        o.TowerRotationPin = 0;
        o.EastSecond = true;
        o.DarkFirst = true;
    }

    private static void OwnPresses(FruP5PandoraStateOverrides o)
    {
        Pin(o);
        o.PlayerPressesItsOwnLimitBreaks = true;
    }

    private static uint LimitBreak3(PartyRole seat) => LimitBreakHandler.ActionId(PartyPresets.Standard[(int)seat].ClassJob, 3);

    private static SimTimeline WholeRun()
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p => timeline ??= p.Fake.Timeline,
        });
        Assert.That(run.Passed, run.ToString);
        return timeline!;
    }

    private static float[] Times(SimTimeline timeline, string kind, params uint[] ids) => timeline.Rows
        .Where(r => r["kind"] == kind && ids.Any(id => r["id"] == $"{id}"))
        .Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture))
        .Distinct()
        .Order()
        .ToArray();

    [Test]
    public void SheSwingsWhereTheClearsDoAndTheHelpersHitBothTanks()
    {
        var timeline = WholeRun();
        var hits = timeline.Rows.Where(r => r["kind"] == "ability" && r["id"] == $"{ActionId.PandoraAutoAttack}").ToList();
        Assert.Multiple(() =>
        {
            Assert.That(Times(timeline, "ability", ActionId.PandoraAttack), Is.EqualTo(FruP5PandoraScenario.SwingsAt).Within(0.1f));
            Assert.That(Times(timeline, "ability", ActionId.PandoraAutoAttack),
                Is.EqualTo(FruP5PandoraScenario.SwingsAt.Select(at => at + 0.71f)).Within(0.1f));
            Assert.That(hits, Has.Count.EqualTo(2 * FruP5PandoraScenario.SwingsAt.Length), "one hit on each tank a swing");
        });
    }

    private static readonly (uint Id, float[] At)[] BarsInTheClears =
    [
        (ActionId.FulgentBlade, [5.20f, 118.39f, 209.02f]),
        (ActionId.AkhMornPandora, [30.12f, 143.30f, 233.93f]),
        (ActionId.ParadiseRegained, [42.41f, 159.74f]),
        (ActionId.PolarizingStrikes, [71.37f, 183.37f]),
        (P5ActionId.PandorasBox, [100.20f]),
        (P5ActionId.ParadiseLost, [250.41f]),
    ];

    [Test]
    public void TheBarsStartWhereTheClearsStartThem()
    {
        var timeline = WholeRun();
        Assert.Multiple(() =>
        {
            foreach (var (id, at) in BarsInTheClears)
                Assert.That(Times(timeline, "cast", id), Is.EqualTo(at).Within(0.1f), $"{id}");
        });
    }

    // Both cycles play their wings alike; the clears' second cycle has its first wing up to 0.18 s later than its first.
    [Test]
    public void TheHitsLandWhereTheClearsLandThem()
    {
        var timeline = WholeRun();
        Assert.Multiple(() =>
        {
            Assert.That(Times(timeline, "ability", ActionId.AkhMornPandoraLeft), Is.EqualTo(new[] { 38.19f, 151.38f, 242.00f }).Within(0.1f), "Akh Morn");
            Assert.That(Times(timeline, "ability", ActionId.ParadiseTowerExplosion),
                Is.EqualTo(new[] { 56.81f, 60.32f, 63.83f, 174.14f, 177.64f, 181.15f }).Within(0.1f), "towers");
            Assert.That(Times(timeline, "ability", ActionId.WingsCleaveDark, ActionId.WingsCleaveLight),
                Is.EqualTo(new[] { 56.88f, 60.35f, 174.32f, 177.64f }).Within(0.2f), "cleaves");
            Assert.That(Times(timeline, "ability", ActionId.WingsBusterDark, ActionId.WingsBusterLight),
                Is.EqualTo(new[] { 57.69f, 61.15f, 175.12f, 178.44f }).Within(0.2f), "busters");
            Assert.That(Times(timeline, "cast", ActionId.CruelPathOfLight).First(), Is.EqualTo(77.93f).Within(0.1f), "first lines");
            Assert.That(Times(timeline, "ability", ActionId.CruelPathOfLightEcho).Last(), Is.EqualTo(206.41f).Within(0.15f), "last echo");
            Assert.That(Times(timeline, "ability", P5ActionId.PandorasBox), Is.EqualTo(new[] { 112.20f }).Within(0.1f), "Pandora's Box");
            Assert.That(Times(timeline, "ability", P5ActionId.ParadiseLost), Is.EqualTo(new[] { 262.35f }).Within(0.1f), "Paradise Lost's bar");
        });
    }

    [Test]
    public void TheGaugeIsFullForTheBoxThenFillsAsParadiseLostsBarEndsAndHerFallBeatsTheEnrage()
    {
        var gauges = new List<(float At, float Bars)>();
        var standing = new List<(float At, bool Up)>();
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            Probe = p =>
            {
                var scenario = (FruP5PandoraScenario)p.Game.ActiveScenario!;
                foreach (var at in new[] { 1f, 107.5f, 262.8f, 262.95f })
                    if (p.Crossed(at)) gauges.Add((at, scenario.LimitBreaks!.Gauge));
                foreach (var at in new[] { 269.5f, 270.0f })
                    if (p.Crossed(at)) standing.Add((at, scenario.State!.Pandora is { Dead: false }));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(gauges.Select(g => g.Bars), Is.EqualTo(new[] { 3f, 3f, 1.14f, 3f }).Within(0.02f));
            Assert.That(standing, Is.EqualTo(new[] { (269.5f, true), (270.0f, false) }));
        });
    }

    [TestCase(FruP5PandoraPart.ParadiseRegained, 3f)]
    [TestCase(FruP5PandoraPart.PolarizingStrikes, 3f)]
    [TestCase(FruP5PandoraPart.PandorasBox, 3f)]
    [TestCase(FruP5PandoraPart.SecondCycle, 0.065f)]
    [TestCase(FruP5PandoraPart.ThirdCycle, 0.728f)]
    public void ALaterStartFindsHerUpInTheMiddleAndTheGaugeAsTheClearsLeaveIt(FruP5PandoraPart part, float bars)
    {
        var targetable = false;
        Vector2 at = default;
        var gauge = -1f;
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 0.6f,
            Overrides = o => ((FruP5PandoraStateOverrides)o).StartFrom = part,
            Probe = p =>
            {
                if (!p.Crossed(0.1f)) return;
                var scenario = (FruP5PandoraScenario)p.Game.ActiveScenario!;
                var pandora = scenario.State!.Pandora!;
                targetable = pandora.Targetable;
                at = new(pandora.Position.X, pandora.Position.Z);
                gauge = scenario.LimitBreaks!.Gauge;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(targetable, Is.True);
            Assert.That(at.Length(), Is.LessThan(0.1f));
            Assert.That(gauge, Is.EqualTo(bars).Within(0.01f));
        });
    }

    [TestCase(21.7f, -3f, 18.5f, ActionId.PathOfLightFirst)]
    [TestCase(21.7f, -3f, 14.5f, ActionId.PathOfDarknessFirst)]
    [TestCase(24.2f, 5f, 5f, ActionId.PathOfLightRest)]
    [TestCase(24.2f, -3f, 9.5f, ActionId.PathOfDarknessRest)]
    [TestCase(225.5f, -3f, 18.5f, ActionId.PathOfLightFirst)]
    public void StandingInAnExalineDies(float at, float x, float z, uint strip)
        => P5(MainTank)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(strip, MainTank);

    [Test]
    public void AkhMornShortABodyKillsStackers()
        => P5(ShieldHealer)
            .TeleportAt(37.7f, to: new(0, 15))
            .ShouldKill(ActionId.AkhMornPandoraLeft, OffTank, MeleeDpsB, CasterDps);

    [Test]
    public void AkhMornStacksOverlappingKillEveryoneInBoth()
        => P5(PhysRangedDps)
            .TeleportAt(37.6f, to: new(-7, 2))
            .TeleportAt(38.0f, to: new(3.5f, 6))
            .ShouldKill(ActionId.AkhMornPandoraRight, PhysRangedDps, OffTank, ShieldHealer, MeleeDpsB, CasterDps);

    [TestCase(ShieldHealer, 56.6f, 3f, 12f)]
    [TestCase(CasterDps, 60.1f, 6f, -10f)]
    [TestCase(PhysRangedDps, 63.6f, -6f, -10f)]
    [TestCase(ShieldHealer, 173.9f, 3f, 12f)]
    public void ATowerSoakedAloneWipes(PartyRole leaver, float at, float x, float z)
        => P5(leaver)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(ActionId.ParadiseTowerFailure, PerRole.All);

    [Test]
    public void SoakingTwoTowersDies()
        => P5(RegenHealer)
            .TeleportAt(60.1f, to: new(6.1f, -3.5f))
            .ShouldKill(ActionId.ParadiseTowerExplosion, RegenHealer);

    [TestCase(56.6f, -7f, -4f, ActionId.WingsCleaveDark)]
    [TestCase(60.1f, -7f, 4f, ActionId.WingsCleaveLight)]
    // 7.5 degrees inside each edge.
    [TestCase(56.6f, -7.93f, 1.04f, ActionId.WingsCleaveDark)]
    [TestCase(56.6f, 7.39f, 3.06f, ActionId.WingsCleaveDark)]
    [TestCase(60.1f, -7.93f, -1.04f, ActionId.WingsCleaveLight)]
    [TestCase(60.1f, 10.16f, -4.21f, ActionId.WingsCleaveLight)]
    public void ANonTankInAWingCleaveDies(float at, float x, float z, uint cleave)
        => P5(MeleeDpsA)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(cleave, MeleeDpsA);

    // M1 is a bot, which walks on to its next spot.
    [TestCase(56.6f, -7.39f, 3.06f)]
    [TestCase(60.1f, -7.39f, -3.06f)]
    public void StandingFiftyDegreesPastTheTankIsOutsideAWingCleave(float at, float x, float z)
    {
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MeleeDpsB,
            WriteArtifactsOnFailure = false,
            StopAt = 65f,
            Overrides = o => Pin((FruP5PandoraStateOverrides)o),
            Takeovers = [new Takeover(at, new Vector2(x, z), Bot: MeleeDpsA)],
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void OneTankTakingBothCleavesDies()
        => P5(MainTank)
            .TeleportAt(60.1f, to: new(-7, 4))
            .ShouldKill(ActionId.WingsCleaveLight, MainTank);

    [TestCase(57.4f, 0.3f, 0.3f, ActionId.WingsBusterDark)]
    [TestCase(60.9f, 0f, -18f, ActionId.WingsBusterLight)]
    public void ANonTankTakingAWingBusterDies(float at, float x, float z, uint buster)
        => P5(MeleeDpsA)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(buster, MeleeDpsA);

    [Test]
    public void ACruelPathShortABodyKillsItsStackers()
        => P5(PhysRangedDps)
            .TeleportAt(77.92f, to: new(-8, 0))
            .ShouldKill(ActionId.CruelPathOfLight, MainTank, RegenHealer, MeleeDpsA);

    [Test]
    public void TheFrontBaitTakingOneColourTwiceDies()
        => P5(MainTank)
            .TeleportAt(82.6f, to: new(-6, 6))
            .ShouldKill(ActionId.CruelPathOfLight, MainTank)
            .ShouldKill(ActionId.CruelPathOfDarkness, MeleeDpsB, ShieldHealer, CasterDps);

    [TestCase(78.02f)]
    [TestCase(190.02f)]
    public void StandingInBothLinesDies(float at)
        => P5(RegenHealer)
            .TeleportAt(at, to: new(0, 1))
            .ShouldKill(ActionId.CruelPathOfDarkness, RegenHealer);

    [Test]
    public void StandingInAnEchoDies()
        => P5(RegenHealer)
            .TeleportAt(80.3f, to: new(-6, 6))
            .ShouldKill(ActionId.CruelPathOfLightEcho, RegenHealer);

    [Test]
    public void LeavingTheTankLimitBreakUnpressedWipesToPandorasBox()
        => Negative<FruP5PandoraScenario>(MainTank)
            .Overrides<FruP5PandoraStateOverrides>(OwnPresses)
            .ShouldKill(P5ActionId.PandorasBox, PerRole.All);

    [Test]
    public void ATankLimitBreakPressedTooLateWipesToPandorasBox()
        => Negative<FruP5PandoraScenario>(MainTank)
            .Overrides<FruP5PandoraStateOverrides>(OwnPresses)
            .At(114.0f, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MainTank)))
            .ShouldKill(P5ActionId.PandorasBox, PerRole.All);

    // LPDU's order: warrior, dark knight, paladin, gunbreaker. The other tank is the party's own warrior or paladin.
    [TestCase(MainTank, JobId.Warrior, MainTank)]
    [TestCase(MainTank, JobId.DarkKnight, MainTank)]
    [TestCase(MainTank, JobId.Paladin, MainTank)]
    [TestCase(MainTank, JobId.Gunbreaker, OffTank)]
    [TestCase(OffTank, JobId.DarkKnight, MainTank)]
    public void TheTanksJobsSayWhoPressesForTheBox(PartyRole player, JobId job, PartyRole presses)
    {
        FruP5PandoraState? state = null;
        ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, 1, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 1f,
            Overrides = _ => ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job,
            Probe = p => state ??= ((FruP5PandoraScenario)p.Game.ActiveScenario!).State,
        });
        Assert.That(state!.BoxTank, Is.EqualTo(presses));
    }

    // The off tank provokes her while the wings' bar runs and has her until the last tower, whoever the wings' tethers hold.
    [Test]
    public void TheOffTankHasHerThroughTheWings([Values] bool darkFirst)
    {
        var targets = new Dictionary<float, PartyRole?>();
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, 11, new ScenarioRunOptions
        {
            StopAt = 67f,
            Overrides = o => ((FruP5PandoraStateOverrides)o).DarkFirst = darkFirst,
            Probe = p =>
            {
                foreach (var at in new[] { 52f, 54f, 63f, 66f })
                    if (p.Crossed(at)) targets[at] = (Pandora(p)!.Target as ISimPartyMember)?.Role;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(targets, Is.EqualTo(new Dictionary<float, PartyRole?> { [52f] = MainTank, [54f] = OffTank, [63f] = OffTank, [66f] = MainTank }));
    }

    [Test]
    public void WithTheBoxGivenToTheOffTankNobodyElsePressesIt()
        => Negative<FruP5PandoraScenario>(OffTank)
            .Overrides<FruP5PandoraStateOverrides>(o =>
            {
                OwnPresses(o);
                o.BoxTank = OffTank;
            })
            .ShouldKill(P5ActionId.PandorasBox, PerRole.All);

    [Test]
    public void LeavingTheMeleeLimitBreakUnpressedWipesToParadiseLost()
        => Negative<FruP5PandoraScenario>(MeleeDpsA)
            .Overrides<FruP5PandoraStateOverrides>(OwnPresses)
            .ShouldKill(P5ActionId.ParadiseLostEnrage, PerRole.All);

    [Test]
    public void AMeleeLimitBreakOnSomeoneElseWipesToParadiseLost()
        => Negative<FruP5PandoraScenario>(MeleeDpsA)
            .Overrides<FruP5PandoraStateOverrides>(OwnPresses)
            .At(263.0f, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MeleeDpsA), () => p.Member(MainTank)))
            .ShouldKill(P5ActionId.ParadiseLostEnrage, PerRole.All);

    [Test]
    public void AMeleeLimitBreakPressedTooLateWipesToParadiseLost()
        => Negative<FruP5PandoraScenario>(MeleeDpsB)
            .Overrides<FruP5PandoraStateOverrides>(o =>
            {
                OwnPresses(o);
                o.LastLimitBreak = MeleeDpsB;
            })
            .At(266.0f, p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MeleeDpsB), () => Pandora(p)))
            .ShouldKill(P5ActionId.ParadiseLostEnrage, PerRole.All);

    [Test]
    public void AHumanPressingTheTankLimitBreakOnTheDLosesNobody()
        => AssertNobodyLost(MainTank, FruP5PandoraPart.PandorasBox, null, 107.7f,
            p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MainTank)));

    [Test]
    public void AHumanOffTankPressingForTheBoxLosesNobody()
        => AssertNobodyLost(OffTank, FruP5PandoraPart.PandorasBox, o => o.BoxTank = OffTank, 107.7f,
            p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(OffTank)));

    [Test]
    public void AHumanPressingTheMeleeLimitBreakOnPandoraAsTheGaugeFillsLosesNobody()
        => AssertNobodyLost(MeleeDpsA, FruP5PandoraPart.ThirdCycle, null, 263.0f,
            p => TopP6HumanLimitBreak.Press(p.World, 0f, LimitBreak3(MeleeDpsA), () => Pandora(p)));

    private static SimEnemy? Pandora(ScenarioProbe p) => ((FruP5PandoraScenario)p.Game.ActiveScenario!).State!.Pandora;

    private static void AssertNobodyLost(PartyRole seat, FruP5PandoraPart from, Action<FruP5PandoraStateOverrides>? tweak, float at,
        Action<ScenarioProbe> press)
    {
        var startsAt = FruP5PandoraParts.FightClock(from);
        var run = ScenarioRun.Execute(typeof(FruP5PandoraScenario), 0, 11 + (int)seat, new ScenarioRunOptions
        {
            PlayerRole = seat,
            Overrides = o =>
            {
                var overrides = (FruP5PandoraStateOverrides)o;
                OwnPresses(overrides);
                overrides.StartFrom = from;
                tweak?.Invoke(overrides);
            },
            Probe = p =>
            {
                if (p.Crossed(at - startsAt)) press(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
    }
}
