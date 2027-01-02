using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P3Oracle;
using AnoMech.Scenarios.Fru.P3UltimateRelativity;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P3Oracle.FruP3Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Pinned: Ultimate Relativity's short fire on M1 M2 MT, medium on R1 OT, long on H1 H2, Dark Blizzard on R2 (the long
// DPS), Unholy Darkness on H1 MT OT, its hourglasses unturned and all sweeping counterclockwise, Shell Crusher on MT;
// Apocalypse's lights from north turning clockwise, Dark Water 1 on MT M1, 2 on H1 M2, 3 on H2 R1, Spirit Taker on M1.
//
// On the phase's clock, whose 24.0 is Ultimate Relativity's cast, where a run starts.
//   46.82 Dark Fire on MT (0.1, -13.9), M1 (-9.5, 9.7), M2 (9.8, 9.8); Unholy Darkness on H1 with H2 OT R1 R2 at
//         (-1.1, -1.1). 51.97 wave 0 lasers from (6.7, -6.7) (-6.7, -6.7) (0, 9.5), their sweeps 54.00 on.
//   56.82 Dark Blizzard on R2 at (0, 1.3); fires on OT (-13.8, 0), R1 (13.8, 0).
//   78.80 Dark Eruption on MT (0, -8.7), OT (-8.7, 0), M1 (-6.6, 6.6), M2 (6.6, 6.6); Dark Water on R1 with H1 H2 R2
//         at (1.3, 0); Shadoweye from H1 H2 R2 around the centre.
//   83.19 Shell Crusher on MT at the centre. 91.00 Shockwave Pulsar. 99.17 Black Halo at MT (-1, -7) and OT (1, -7).
//  127.58 Dark Water: the supports at (-8.0, -4.7), the DPS at (8.0, 4.6). 129.58 Spirit Taker on M1 at (4.7, 7.1).
//  138.08 Apocalypse at the centre and N/S, the spokes rolling clockwise every 2 s (E/W at 142.08).
//  140.78 Dark Eruption: MT (-7.9, -8.4), OT (-12.0, -3.4), M1 (7.7, 8.4), M2 (12.2, 3.4).
//  146.57 Dark Water: the supports at (-3.7, 0.1), the DPS at (3.8, -0.1). 148.77 Darkest Dance on OT at (-16, 0.1).
//  151.57 its knockback from her at (-9.7, 0). 155.57 Dark Water: supports (-4.8, 5.0), DPS (-4.7, -4.8).
//  160.57 Shockwave Pulsar. 174.62 Memory's End. 178.08 she turns untargetable.
public class FruP3OracleScenarioTests
{
    private static readonly float RunStarts = FruP3OracleParts.FightClock(FruP3OraclePart.UltimateRelativity);

    private static float Run(float phaseTime) => phaseTime - RunStarts;

    private static NegativeRun<FruP3OracleScenario> Oracle(PartyRole player, Action<FruP3OracleStateOverrides>? tweak = null)
        => Negative<FruP3OracleScenario>(player)
            .Overrides<FruP3OracleStateOverrides>(o =>
            {
                Pin(o);
                tweak?.Invoke(o);
            });

    internal static void Pin(FruP3OracleStateOverrides o)
    {
        o.DebuffsPin = new Dictionary<PartyRole, RelativityDebuff>
        {
            [MeleeDpsA] = RelativityDebuff.ShortDps,
            [MeleeDpsB] = RelativityDebuff.ShortDps,
            [PhysRangedDps] = RelativityDebuff.MediumDps,
            [CasterDps] = RelativityDebuff.LongDps,
            [MainTank] = RelativityDebuff.ShortSupport,
            [OffTank] = RelativityDebuff.MediumSupport,
            [RegenHealer] = RelativityDebuff.LongSupport,
            [ShieldHealer] = RelativityDebuff.LongSupport,
        };
        o.DpsIce = true;
        o.NorthPin = 0;
        o.ClockwiseMaskPin = 0;
        o.DarknessPin = [RegenHealer, MainTank, OffTank];
        o.ShellCrusherTargetPin = MainTank;
        o.FirstLights = 0;
        o.Clockwise = true;
        o.SpiritTaker = MeleeDpsA;
        o.WaterDurationsPin = [1, 0, 2, 3, 1, 2, 3, 0];
    }

    private static readonly float[] SwingsInTheClears = [86.20f, 94.28f, 102.33f, 105.36f, 110.39f, 118.46f, 125.50f, 154.74f, 162.80f];

    [Test]
    public void SheSwingsWhereTheClearsDo()
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(FruP3OracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Probe = p => timeline ??= p.Fake.Timeline,
        });
        Assert.That(run.Passed, run.ToString);
        var swings = timeline!.Rows
            .Where(r => r["kind"] == "ability" && r["id"] == $"{P3ActionId.AutoAttack}")
            .Select(r => float.Parse(r["t"], CultureInfo.InvariantCulture))
            .Order()
            .ToArray();
        Assert.That(swings, Has.Length.EqualTo(SwingsInTheClears.Length), string.Join(", ", swings));
        Assert.Multiple(() =>
        {
            for (var i = 0; i < swings.Length; i++)
                Assert.That(swings[i], Is.EqualTo(Run(SwingsInTheClears[i])).Within(0.35f), $"swing {i + 1}");
        });
    }

    [Test]
    public void SheIsTargetableFromTheStartUntilMemorysEndIsOver()
    {
        var seen = new List<(float At, bool Targetable)>();
        var run = ScenarioRun.Execute(typeof(FruP3OracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            Probe = p =>
            {
                foreach (var at in new[] { 24.5f, 177.9f, 178.3f })
                    if (p.Crossed(Run(at))) seen.Add((at, OracleIn(p.World)!.Targetable));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Is.EqualTo(new[] { (24.5f, true), (177.9f, true), (178.3f, false) }));
    }

    [Test]
    public void TheHourglassesGoAsTimeComesBack()
    {
        var left = new List<int>();
        var run = ScenarioRun.Execute(typeof(FruP3OracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = Run(83f),
            Probe = p =>
            {
                foreach (var at in new[] { 81.0f, 82.0f })
                    if (p.Crossed(Run(at))) left.Add(p.World.Children.OfType<SimEnemy>().Count(e => e.BNpcBaseId == BNpcBaseId.SorrowsHourglassP3));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(left, Is.EqualTo(new[] { 8, 0 }));
    }

    [TestCase(FruP3OraclePart.UltimateRelativity)]
    [TestCase(FruP3OraclePart.Apocalypse)]
    public void ALaterStartFindsHerAtTheCentreOnTheMainTank(FruP3OraclePart part)
    {
        SimEnemy? oracle = null;
        var run = ScenarioRun.Execute(typeof(FruP3OracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = 1f,
            Overrides = o => ((FruP3OracleStateOverrides)o).StartFrom = part,
            Probe = p =>
            {
                if (p.Crossed(0.5f)) oracle = OracleIn(p.World);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(oracle!.Targetable, Is.True);
            Assert.That(new Vector2(oracle.Position.X, oracle.Position.Z).Length(), Is.LessThan(0.5f));
        });
    }

    private static SimEnemy? OracleIn(SimWorld world)
        => world.Children.OfType<SimEnemy>().SingleOrDefault(e => e.BNpcBaseId == BNpcBaseId.OracleP3);

    [Test]
    public void DarkFiresStackedDie()
        => Oracle(MeleeDpsA)
            .TeleportAt(Run(46.6f), to: new(9.8f, 9.8f))
            .ShouldKill(ActionId.DarkFire, MeleeDpsA, MeleeDpsB);

    [Test]
    public void UnholyDarknessShortABodyKillsStackers()
        => Oracle(PhysRangedDps)
            .TeleportAt(Run(46.6f), to: new(8, -4))
            .ShouldKill(ActionId.UnholyDarkness, RegenHealer, ShieldHealer, CasterDps, OffTank);

    [Test]
    public void FireHolderBaitingLaserDies()
        => Oracle(MainTank)
            .TeleportAt(Run(51.8f), to: new(7.5f, -7.5f))
            .ShouldKill(ActionId.SinboundMeltdownFirst, MainTank);

    // On the line of the NE hourglass's first sweep, facing 1.19 at 54.0.
    [Test]
    public void StandingInLaserSweepDies()
        => Oracle(OffTank)
            .TeleportAt(Run(52.3f), to: new(9.5f, -5.6f))
            .ShouldKill(ActionId.SinboundMeltdownRest, OffTank);

    [Test]
    public void StandingInDarkBlizzardRingDies()
        => Oracle(MeleeDpsA)
            .TeleportAt(Run(56.6f), to: new(0, -5))
            .ShouldKill(ActionId.DarkBlizzard, MeleeDpsA);

    [Test]
    public void DarkWaterShortABodyKillsHolder()
        => Oracle(PhysRangedDps)
            .TeleportAt(Run(78.6f), to: new(8, -4), facing: MathF.Atan2(8, -4))
            .ShouldKill(ActionId.DarkWater, PhysRangedDps);

    [Test]
    public void DarkEruptionsOverlappingDie()
        => Oracle(MeleeDpsA)
            .TeleportAt(Run(78.6f), to: new(6.6f, 6.6f), facing: MathF.Atan2(6.6f, 6.6f))
            .ShouldKill(ActionId.DarkEruption, MeleeDpsA, MeleeDpsB);

    [Test]
    public void LookingAtShadoweyeDies()
        => Oracle(MainTank)
            .TeleportAt(Run(78.6f), to: new(0, -8.7f), facing: 0f)
            .ShouldKill(ActionId.Shadoweye, MainTank);

    [Test]
    public void ShellCrusherShortABodyKillsStackers()
        => Oracle(OffTank)
            .TeleportAt(Run(82.9f), to: new(0, -12))
            .ShouldKill(ActionId.ShellCrusher, AllBut(OffTank));

    // Black Halo's marker stands on the tank her bar goes at, not on her, and shows as the bar does (20 of 20 public clears).
    [Test]
    public void BlackHalosMarkerIsOnTheMainTank()
    {
        SimTimeline? timeline = null;
        string? mainTank = null, her = null;
        var run = ScenarioRun.Execute(typeof(FruP3OracleScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = Run(100f),
            Probe = p =>
            {
                timeline ??= p.Fake.Timeline;
                mainTank ??= p.Member(MainTank)?.EntityId.ToString("X8");
                her ??= OracleIn(p.World)?.EntityId.ToString("X8");
            },
        });
        Assert.That(run.Passed, run.ToString);
        var marks = timeline!.Rows
            .Where(r => r["kind"].StartsWith("ac") && r["id"] == "0x22" && Convert.ToUInt32(r["p"].Split(',')[0], 16) == P3LockonId.BlackHalo)
            .ToList();
        Assert.That(marks, Has.Count.EqualTo(1), "one marker");
        Assert.Multiple(() =>
        {
            Assert.That(marks[0]["actor"], Is.EqualTo(mainTank).And.Not.EqualTo(her), "on the main tank");
            Assert.That($"{Convert.ToUInt64(marks[0]["p"].Split(',')[1], 16):X8}", Is.EqualTo(mainTank), "naming its bearer");
            Assert.That(float.Parse(marks[0]["t"], CultureInfo.InvariantCulture), Is.EqualTo(Run(94.46f)).Within(0.1f), "as her bar starts");
        });
    }

    [Test]
    public void StandingInBlackHaloWithoutATankDies()
        => Oracle(RegenHealer)
            .TeleportAt(Run(99.0f), to: new(-1, -6))
            .ShouldKill(P3ActionId.BlackHalo, RegenHealer);

    // The one leaving is never a holder, whose stack would leave with them.
    [Test]
    public void TheFirstDarkWaterShortABodyKillsStackers()
        => Oracle(ShieldHealer)
            .TeleportAt(Run(127.4f), to: new(-5, -14))
            .ShouldKill(ActionId.DarkWater, MainTank, RegenHealer, OffTank);

    [Test]
    public void SpiritTakerKnockbackIntoWallDies()
        => Oracle(MeleeDpsB)
            .TeleportAt(Run(129.4f), to: new(6, 8))
            .ShouldKill(TheEnvironment, MeleeDpsB);

    [TestCase(137.9f, 0f, -3f)]
    [TestCase(141.9f, 14f, 0f)]
    public void StandingInApocalypseDies(float at, float x, float z)
        => Oracle(MainTank)
            .TeleportAt(Run(at), to: new(x, z))
            .ShouldKill(ActionId.Apocalypse, MainTank);

    [Test]
    public void TheApocalypseDarkEruptionsOverlappingDie()
        => Oracle(MainTank)
            .TeleportAt(Run(140.6f), to: new(-12.0f, -3.4f))
            .ShouldKill(ActionId.DarkEruption, MainTank, OffTank);

    // Between the two stacks, OT counts towards both, so neither runs short.
    [Test]
    public void InBothWaterStacksDies()
        => Oracle(OffTank)
            .TeleportAt(Run(146.4f), to: new(0, 0))
            .ShouldKill(ActionId.DarkWater, OffTank);

    [Test]
    public void NonTankFarthestTakesDarkestDance()
        => Oracle(MeleeDpsA)
            .TeleportAt(Run(148.6f), to: new(18, 5))
            .ShouldKill(ActionId.DarkestDance, MeleeDpsA);

    [Test]
    public void DarkestDanceKnockbackIntoWallDies()
        => Oracle(MeleeDpsA)
            .TeleportAt(Run(151.4f), to: new(12, 0))
            .ShouldKill(TheEnvironment, MeleeDpsA);

    [Test]
    public void TheLastDarkWaterShortABodyKillsStackers()
        => Oracle(OffTank)
            .TeleportAt(Run(155.4f), to: new(-15, 5))
            .ShouldKill(ActionId.DarkWater, MainTank, RegenHealer, ShieldHealer);
}
