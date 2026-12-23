using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Top.P1Omega;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Every roll is pinned. Program Loop's tethers go to MT and OT first. Program Loop and Pantokrator both deal MT and OT #1, the healers #2, the melee #3 and the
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
        o.TethersGoTo = PerRole.All.ToList();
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
    public void ASecondTowerAfterItsOwnDoesNothingToAPlayer()
    {
        var run = Run(MainTank, stopAt: 45f, takeovers: [new Takeover(33f, OnTheRing(104f, 12.37f))]);

        Assert.That(run.Passed, run.ToString);
    }

    // H1 soaks round 1's tower beside its own player, then holds its own of round 2 alone, its Looper gone.
    [Test]
    public void ATowerHeldOnlyByAPlayerWhoAlreadySoakedOneWipesTheParty()
    {
        var alone = false;
        Omega(RegenHealer)
            .TeleportAt(26f, to: OnTheRing(14f, 12.37f))
            .TeleportAt(33f, to: OnTheRing(104f, 12.37f))
            .At(37.6f, p =>
            {
                var inIt = PerRole.All.Where(role => Vector2.Distance(Flat(p.Member(role)!.Position), OnTheRing(104f, 12.37f)) < 3f).ToList();
                alone = inIt.SequenceEqual([RegenHealer]) && !p.Member(RegenHealer)!.HasStatus(StatusId.Looper);
            })
            .ShouldKill(ActionId.StorageViolationObliteration, PerRole.All);
        Assert.That(alone, Is.True);
    }

    [Test]
    public void ATowerSoakedOnABlastersRuinKills()
        => Omega(MeleeDpsA, o => o.TowerPairs = [(104f, 284f), (14f, 194f), (76f, 256f), (166f, 346f)])
            .TeleportAt(35f, to: OnTheRing(14f, 12.37f))
            .ShouldKill(ActionId.StorageViolationSolo, MeleeDpsA);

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

    // MT holds one in the south-west and H1 one at C as they appear: the #3s step into both before anyone leaves.
    [Test]
    public void TheFirstTethersPassFromWhoeverTheyLandOnToTheThirds()
    {
        List<PartyRole>? first = null, later = null;
        var run = Run(RegenHealer, stopAt: 25f, set: o => o.TethersGoTo = [MainTank, RegenHealer, .. PerRole.All.Except([MainTank, RegenHealer])],
            probe: p =>
            {
                if (p.Crossed(TopP1OmegaScenario.TethersAt + 0.01f)) first = Holders(p);
                if (p.Crossed(22.5f)) later = Holders(p);
            });

        Assert.That(run.Passed, run.ToString);
        Assert.That(first, Does.Contain(MainTank));
        Assert.That(later, Is.EquivalentTo(new[] { MeleeDpsA, MeleeDpsB }));
    }

    private static List<PartyRole> Holders(ScenarioProbe p)
        => PerRole.All.Where(role => StateOf(p).Tethers.Any(tether => tether.A == p.Member(role))).ToList();

    private static TopP1OmegaState StateOf(ScenarioProbe p) => ((TopP1OmegaScenario)p.Game.ActiveScenario!).State!;

    // ---- Omega

    // On the main tank at waymark 3 until his last swing, the way he faced then through the whole loop, and north from
    // Pantokrator's bar until he leaves, wherever the main tank goes.
    [Test]
    public void OmegaTurnsOnlyBeforeTheLoopAndBeforePantokrator()
    {
        var faced = new Dictionary<float, float>();
        var run = Run(RegenHealer, probe: p =>
        {
            foreach (var at in new[] { 9f, 25f, 35f, 50f, 58f, 64f, 80f, 95f, 110f })
                if (p.Crossed(at)) faced[at] = (180f - OmegaIn(p)!.Rotation * 180f / MathF.PI + 360f) % 360f;
        });

        Assert.That(run.Passed, run.ToString);
        foreach (var at in new[] { 9f, 25f, 35f, 50f, 58f }) Assert.That(faced[at], Is.EqualTo(225f).Within(3f), $"at {at}");
        foreach (var at in new[] { 64f, 80f, 95f, 110f }) Assert.That((faced[at] + 180f) % 360f, Is.EqualTo(180f).Within(3f), $"at {at}");
    }

    [TestCase(TopP1OmegaPart.Pantokrator)]
    [TestCase(TopP1OmegaPart.WaveCannon)]
    public void ALaterStartSpawnsHimTargetable(TopP1OmegaPart part)
    {
        bool? targetable = null;
        var run = Run(RegenHealer, stopAt: 1f, set: o => o.StartFrom = part,
            probe: p => targetable ??= OmegaIn(p)?.SpawnConfig.Targetable);

        Assert.That(run.Passed, run.ToString);
        Assert.That(targetable, Is.True);
    }

    // ---- Pantokrator

    // Each beam's status runs out as that number's beam goes off, two snaps on from its missile's.
    [Test]
    public void EachNumbersBeamRunsOutAsItsBeamGoesOff()
    {
        var runsOut = new Dictionary<PartyRole, float>();
        var run = Run(RegenHealer, stopAt: 100f, probe: p =>
        {
            foreach (var role in PerRole.All)
                if (p.Time > 70f && !runsOut.ContainsKey(role) && p.Member(role) is { } member
                    && !AnoMech.Scenarios.Top.TopP1Constants.P1StatusId.Beam.Any(member.HasStatus)) runsOut[role] = p.Time;
        });

        Assert.That(run.Passed, run.ToString);
        foreach (var role in PerRole.All)
        {
            var number = (int)role / 2 + 1;
            Assert.That(runsOut[role], Is.EqualTo(TopP1OmegaScenario.SnapsAt[(number + 1) % 4]).Within(0.1f), $"{role}, #{number}");
        }
    }

    [Test]
    public void EachPairOfFlamesButTheFirstShowsOnlyAsTheOneBeforeItGoesOff()
    {
        var apart = TopP1OmegaScenario.FlamePairsApart;
        Assert.That(TopP1Actions.FlameThrowerFirst.Cast.OmenDelay, Is.Zero);
        Assert.That(TopP1Actions.FlameThrower.Cast.OmenDelay, Is.EqualTo(TopP1OmegaScenario.FlameDecidesAfter - apart).Within(0.31f)
            .And.GreaterThanOrEqualTo(TopP1OmegaScenario.FlameDecidesAfter - apart));
    }

    [Test]
    public void ATankLivesThroughOneFlameWithADamageDown()
    {
        var down = false;
        var run = Run(MainTank, stopAt: 76.6f, takeovers: [new Takeover(72f, new(0f, -10f))],
            probe: p => down |= p.Member(MainTank)!.HasStatus(AnoMech.Scenarios.Top.TopP1Constants.P1StatusId.DamageDown));

        Assert.That(run.Passed, run.ToString);
        Assert.That(down, Is.True);
    }

    // Tank, then melee, then ranged goes over; a healer never does; and both light parties end with every number once.
    [Test]
    public void EveryDealOfTheNumbersSplitsByLpdusFlex()
    {
        for (var seed = 0; seed < 400; seed++)
        {
            var state = new TopP1OmegaState(new Rng(seed), new TopP1OmegaStateOverrides(), RegenHealer);
            var groups = TopP1OmegaLpduAi.PantokratorGroups(state);
            foreach (var group in new[] { 0, 1 })
                Assert.That(groups.Where(pair => pair.Value == group).Select(pair => state.PantokratorNumber(pair.Key)), Is.EquivalentTo(new[] { 1, 2, 3, 4 }), $"seed {seed}");
            Assert.That((groups[RegenHealer], groups[ShieldHealer]), Is.EqualTo((0, 1)), $"seed {seed}");
        }
    }

    [Test]
    public void ProgramLoopsTowersShowOnEveryOneOfTheEightSpotsOnce()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var state = new TopP1OmegaState(new Rng(seed), new TopP1OmegaStateOverrides(), RegenHealer);
            Assert.That(state.TowerPairs.SelectMany(pair => new[] { pair.A, pair.B }), Is.EquivalentTo(
                new[] { 14f, 104f, 194f, 284f, 76f, 166f, 256f, 346f }), $"seed {seed}");
        }
    }

    [Test]
    public void TheFirstFlamesKillWhoeverStandsInThem()
        => Omega(RegenHealer)
            .TeleportAt(72f, to: new(0f, -10f))
            .ShouldKill(ActionId.FlameThrower_7B0D, RegenHealer);

    [Test]
    public void APuddleDroppedUnderAPlayerWhoStaysKillsThem()
        => Omega(RegenHealer)
            .TeleportAt(82f, to: OnTheRing(230f, 17f))
            .ShouldKill(ActionId.BallisticImpact, RegenHealer);

    [Test]
    public void ABeamTakenAloneKillsItsTarget()
        => Omega(MeleeDpsA)
            .TeleportAt(79.2f, to: new(0f, -18f))
            .ShouldKill(ActionId.CondensedWaveCannonKyrios, MeleeDpsA);

    // A tank its invulnerability spares still makes up the three each beam's line needs.
    [Test]
    public void ATankUnderItsInvulnerabilityStillCountsInItsBeamsLine()
    {
        var run = Run(MainTank, stopAt: 100f, probe: p =>
        {
            if (p.Crossed(80f)) p.Member(MainTank)!.AddStatus(TankPresses.InvulnerabilityStatusOf(Holmgang)!.Value, 20f);
        });

        Assert.That(run.Passed, run.ToString);
    }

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

    // Whatever job either tank plays, both stand together in the north and take every cone under an invulnerability.
    [Test]
    public void BothTanksTakeEveryConeTheSameWayOnEveryJob(
        [Values(MainTank, OffTank)] PartyRole seat,
        [Values(JobId.Warrior, JobId.DarkKnight, JobId.Gunbreaker, JobId.Paladin, JobId.WhiteMage)] JobId job)
    {
        var notReady = new List<string>();
        var run = ScenarioRun.Execute(typeof(TopP1OmegaScenario), 0, 5, new ScenarioRunOptions
        {
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = true,
            Overrides = o =>
            {
                Pin((TopP1OmegaStateOverrides)o);
                ((TopP1OmegaStateOverrides)o).StartFrom = TopP1OmegaPart.WaveCannon;
                ((FakeBattleCharas)Natives.BattleCharas).Player.ClassJob = (byte)job;
            },
            Probe = p =>
            {
                foreach (var at in TopP1OmegaScenario.DiffuseConesAt)
                    foreach (var tank in new[] { MainTank, OffTank })
                        if (p.Crossed(at - TopP1OmegaParts.FightClock(TopP1OmegaPart.WaveCannon) - 0.02f)
                            && (!TankPresses.InvulnerabilityUp(p.Member(tank)!) || Vector2.Distance(new(0f, -15f), Flat(p.Member(tank)!.Position)) > 1f))
                            notReady.Add($"{tank} at {at}");
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(notReady, Is.Empty);
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    [Test]
    public void OmegaLeavesWithoutDyingAfterTheLastWaveCannons()
    {
        bool? targetable = null, dead = null;
        var run = Run(RegenHealer, probe: p =>
        {
            if (!p.Crossed(TopP1OmegaScenario.OmegaLeaves + 0.1f)) return;
            targetable = OmegaIn(p)?.Targetable;
            dead = OmegaIn(p)?.Dead;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That((targetable, dead), Is.EqualTo(((bool?)false, (bool?)false)));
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

    // Every way the two sets split into pairs, dealt over the rounds in every order.
    [Test]
    public void TheStratClearsEveryDealOfTheTowers([Range(0, 2)] int splitA, [Range(0, 2)] int splitB, [Range(0, 3)] int part)
    {
        (float A, float B)[] pairs = [.. Split([14f, 104f, 194f, 284f], splitA), .. Split([76f, 166f, 256f, 346f], splitB)];
        var orders = Orders([0, 1, 2, 3]).Where((_, i) => i % 4 == part);
        foreach (var order in orders)
        {
            var towers = order.Select(i => pairs[i]).ToList();
            var run = ScenarioRun.Execute(typeof(TopP1OmegaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
            {
                WriteArtifactsOnFailure = false,
                StopAt = 60f,
                Overrides = o => ((TopP1OmegaStateOverrides)o).TowerPairs = towers,
            });
            Assert.That(run.Passed, () => $"towers {string.Join(" ", towers)}: {run}");
        }
    }

    private static IEnumerable<(float A, float B)> Split(float[] set, int with)
    {
        var left = Enumerable.Range(1, 3).Where(i => i != with + 1).ToArray();
        return [(set[0], set[with + 1]), (set[left[0]], set[left[1]])];
    }

    private static IEnumerable<int[]> Orders(int[] of)
        => of.Length == 1 ? [of] : of.SelectMany(first => Orders(of.Where(i => i != first).ToArray()).Select(rest => (int[])[first, .. rest]));

    private static SimEnemy? OmegaIn(ScenarioProbe p)
        => p.World.Children.OfType<SimEnemy>().FirstOrDefault(enemy => enemy.BNpcBaseId == AnoMech.Scenarios.Top.TopP1Constants.OmegaBase);
}
