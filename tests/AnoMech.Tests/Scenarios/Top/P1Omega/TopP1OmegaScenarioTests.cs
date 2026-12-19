using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P1Omega;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned. Program Loop and Pantokrator both deal MT and OT #1, the healers #2, the melee #3 and the
// ranged #4. The towers come at 14 and 194, then 104 and 284, then 76 and 256, then 166 and 346 (each pair's first
// goes to the seat higher in LPDU's priority); the flames start north and turn clockwise; the first Wave Cannon
// Kyrios marks H1, M1 and R1.
//
//   28.68 towers 1 (MT 14, OT 194)   28.78 Blaster on the #3s     37.71 towers 2   37.74 Blaster on the #4s
//   74.66 the first flames decide (0 and 180), then each pair 2 s on, 30 degrees clockwise
//   78.49 the first puddles under everyone (decide 81.19)   80.94 missiles on the #1s, beams toward the #3s
//  107.64 Wave Cannon Kyrios on H1, M1 and R1, and the first Diffuse cones at the two farthest from Omega
public class TopP1OmegaScenarioTests
{
    private const uint Holmgang = 43;

    private static void Pin(TopP1OmegaStateOverrides o)
    {
        o.ProgramLoopPin = [1, 1, 2, 2, 3, 3, 4, 4];
        o.PantokratorPin = [1, 1, 2, 2, 3, 3, 4, 4];
        o.TowerPairs = [(14f, 194f), (104f, 284f), (76f, 256f), (166f, 346f)];
        o.FlameThrowerStart = 0f;
        o.FlameThrowerRotation = TopP1Rotation.Clockwise;
        o.WaveCannonFirst = [RegenHealer, MeleeDpsA, PhysRangedDps];
    }

    private static Vector2 OnTheRing(float bearing, float radius)
    {
        var p = TopP1OmegaScenario.OnTheRing(bearing, radius);
        return new Vector2(p.X, p.Z);
    }

    private static NegativeRun<TopP1OmegaScenario> Omega(PartyRole player, Action<TopP1OmegaStateOverrides>? set = null)
        => Negative<TopP1OmegaScenario>(player)
            .Overrides<TopP1OmegaStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    private static ScenarioRun Run(PartyRole player, float? stopAt = null, bool mitigationChecks = false,
        Action<TopP1OmegaStateOverrides>? set = null, Action<ScenarioProbe>? probe = null, Takeover[]? takeovers = null)
        => ScenarioRun.Execute(typeof(TopP1OmegaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = mitigationChecks,
            Overrides = o =>
            {
                var overrides = (TopP1OmegaStateOverrides)o;
                Pin(overrides);
                set?.Invoke(overrides);
            },
            Probe = probe,
            Takeovers = takeovers ?? [],
        });

    // ---- Program Loop

    [Test]
    public void ATowerLeftEmptyWipesTheParty()
        => Omega(MainTank)
            .TeleportAt(20f, to: new(0f, 15f))
            .ShouldKill(ActionId.StorageViolationObliteration, PerRole.All);

    [Test]
    public void ASecondTowerOnTwiceComeRuinKills()
        => Omega(RegenHealer)
            .TeleportAt(26f, to: OnTheRing(14f, 12.37f))
            .TeleportAt(35f, to: OnTheRing(104f, 12.37f))
            .ShouldKill(ActionId.StorageViolationSolo, RegenHealer);

    [Test]
    public void BlasterOnAPlayerStillCarryingTheTowersRuinKills()
        => Omega(MainTank)
            .TeleportAt(30f, to: new(8f, -14f))
            .ShouldKill(ActionId.Blaster_7B0A, MainTank);

    [Test]
    public void EverySoakEndsItsPlayersLooperAndNumber()
    {
        var carrying = new List<string>();
        var run = Run(RegenHealer, stopAt: 57f, probe: p =>
        {
            if (!p.Crossed(56.9f)) return;
            foreach (var role in PerRole.All)
                if (p.World.Party.Get(role) is { } member
                    && (member.HasStatus(StatusId.Looper) || AnoMech.Scenarios.Top.TopP1Constants.P1StatusId.InLine.Any(member.HasStatus)))
                    carrying.Add(role.ToString());
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(carrying, Is.Empty);
    }

    // ---- Pantokrator

    [Test]
    public void TheFirstFlamesKillWhoeverStandsInThem()
        => Omega(RegenHealer)
            .TeleportAt(72f, to: new(0f, -10f))
            .ShouldKill(ActionId.FlameThrower_7B0D, RegenHealer);

    [Test]
    public void APuddleDroppedUnderAPlayerWhoStaysKillsThem()
        => Omega(RegenHealer)
            .TeleportAt(81.3f, to: new(9.66f, -2.59f))
            .ShouldKill(ActionId.BallisticImpact, RegenHealer);

    [Test]
    public void ABeamTakenAloneKillsItsTarget()
        => Omega(MeleeDpsA)
            .TeleportAt(79.2f, to: new(0f, -18f))
            .ShouldKill(ActionId.CondensedWaveCannonKyrios, MeleeDpsA);

    // ---- Wave Cannon

    [Test]
    public void StandingInAnotherPlayersWaveCannonKyriosKills()
        => Omega(CasterDps)
            .TeleportAt(105f, to: new(-5f, 0f))
            .ShouldKill(ActionId.WaveCannonKyrios, CasterDps);

    [Test]
    public void ANonTankFartherFromOmegaThanTheTanksTakesADiffuseConeAndDies()
        => Omega(ShieldHealer)
            .TeleportAt(105f, to: new(19.5f, 0f))
            .ShouldKill(ActionId.DiffuseWaveCannonKyrios, ShieldHealer, MeleeDpsB);

    [Test]
    public void AHumanTankWithoutItsInvulnerabilityDiesToTheDiffuseCones()
        => Omega(MainTank)
            .WithMitigationChecks()
            .TeleportAt(102f, to: OnTheRing(350f, 15f))
            .ShouldKill(ActionId.DiffuseWaveCannonKyrios, MainTank);

    [Test]
    public void AHumanTankUnderItsInvulnerabilityLivesThroughTheDiffuseCones()
    {
        var run = Run(MainTank, mitigationChecks: true,
            probe: p => { if (p.Crossed(106.9f)) TopP6HumanMitigation.PressNow(p.World, [Holmgang]); },
            takeovers: [new Takeover(102f, OnTheRing(350f, 15f))]);

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void OmegaFallsAfterTheLastWaveCannons()
    {
        var fell = false;
        var run = Run(RegenHealer, probe: p =>
        {
            if (p.Crossed(TopP1OmegaScenario.OmegaFalls + 0.1f))
                fell = p.World.Children.OfType<SimEnemy>().Where(enemy => enemy.BNpcBaseId == AnoMech.Scenarios.Top.TopP1Constants.OmegaBase).All(enemy => enemy.Dead);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(fell, Is.True, "Omega still stood after its fall");
    }

    // ---- the strat, bots alone, over every flame start and turn

    [Test]
    public void TheStratClearsEveryFlameStartAndTurn(
        [Values(0f, 30f, 60f, 90f, 120f, 150f)] float start,
        [Values(TopP1Rotation.Clockwise, TopP1Rotation.CounterClockwise)] TopP1Rotation turn)
    {
        var run = ScenarioRun.Execute(typeof(TopP1OmegaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                var overrides = (TopP1OmegaStateOverrides)o;
                overrides.FlameThrowerStart = start;
                overrides.FlameThrowerRotation = turn;
            },
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheStratClearsEveryTowerPairAfterEveryOther(
        [Range(0, 11)] int first)
    {
        var pairs = AnoMech.Scenarios.Top.P1Omega.TopP1OmegaState.TowerPairsShown;
        var a = pairs[first];
        var next = pairs.Where(pair => new[] { pair.A, pair.B }.Intersect([a.A, a.B]).Count() != 1).ToList();
        foreach (var b in next)
        {
            var run = ScenarioRun.Execute(typeof(TopP1OmegaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
            {
                WriteArtifactsOnFailure = false,
                StopAt = 60f,
                Overrides = o => ((TopP1OmegaStateOverrides)o).TowerPairs = [a, b, a, b],
            });
            Assert.That(run.Passed, () => $"towers {a} then {b}: {run}");
        }
    }
}
