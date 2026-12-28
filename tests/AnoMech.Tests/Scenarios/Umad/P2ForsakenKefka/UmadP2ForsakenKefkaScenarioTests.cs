using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P2ForsakenKefka;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadP2Constants;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Umad.UmadConstants.ActionId;
using LockonId = AnoMech.Scenarios.Umad.UmadConstants.LockonId;
using StatusId = AnoMech.Scenarios.Umad.UmadConstants.StatusId;

namespace AnoMech.Tests;

// Forsaken is pinned as its own tests pin it. The first Trines are the north, the south-east and the west one, the
// second the east one, and the middle one points east; the left wing glows, which is the west half with Kefka on MT in
// the north. MT takes the near Wings of Destruction.
//
//   11.96 Ultimate Embrace on MT and OT, north     20.46 Forsaken     133.8 Light of Judgment
//  152.0 the west half     157.84 the north, south-east and west Trines, everyone in the middle
//  159.85 the east one     161.85 the rest     162.34 Wings of Destruction, the party on the north Trine at (2.6,-13.4)
//  169.1 the second Embrace     178.9 the throw
public class UmadP2ForsakenKefkaScenarioTests
{
    private const uint Holmgang = 43;
    private const int Lpdu = 0;
    private const int Buddies = 1;

    private static void Pin(UmadP2ForsakenKefkaStateOverrides o)
    {
        UmadP2ForsakenScenarioTests.Pin(o.ForsakenPin);
        o.Trines = ([0, 2, 4], 1);
        o.MiddlePointsEast = true;
        o.Wing = UmadP2Wing.Left;
    }

    private static NegativeRun<UmadP2ForsakenKefkaScenario> Kefka(PartyRole player, Action<UmadP2ForsakenKefkaStateOverrides>? set = null)
        => Negative<UmadP2ForsakenKefkaScenario>(player)
            .Overrides<UmadP2ForsakenKefkaStateOverrides>(o => { Pin(o); set?.Invoke(o); });

    private static NegativeRun<UmadP2ForsakenKefkaScenario> Trines(PartyRole player, Action<UmadP2ForsakenKefkaStateOverrides>? set = null)
        => Kefka(player, o => { o.StartFrom = UmadP2ForsakenKefkaPart.Trines; set?.Invoke(o); });

    // A time on the phase's clock, on the clock of a run that starts at Trines.
    private static float At(float time) => time - UmadP2ForsakenKefkaParts.FightClock(UmadP2ForsakenKefkaPart.Trines);

    // ---- Forsaken's first towers

    [Test]
    public void BuddiesTakeTheirFirstTowerTogether([Values(LockonId.ForsakenChariot, LockonId.ForsakenCone)] uint supportLockon)
    {
        var towers = FirstTowers(Buddies, supportLockon);

        Assert.That(towers.Select(tower => tower.Seats), Is.EquivalentTo(new[] { new[] { MainTank, RegenHealer }, new[] { MeleeDpsA, PhysRangedDps } }));
    }

    // Seen from the towers' side, with Kefka ahead.
    [Test]
    public void TheSupportsStackTakesTheSameFirstTowerWhateverTheyDrew([Values(LockonId.ForsakenChariot, LockonId.ForsakenCone)] uint supportLockon)
    {
        var towers = FirstTowers(Lpdu, supportLockon);

        Assert.Multiple(() =>
        {
            Assert.That(towers.Single(tower => tower.Seats.Contains(MainTank)).West, Is.True);
            Assert.That(towers.Single(tower => tower.Seats.Contains(MeleeDpsA)).West, Is.False);
        });
    }

    // With the stacks on MT and M1.
    private static List<(bool West, PartyRole[] Seats)> FirstTowers(int strat, uint supportLockon)
    {
        const float justBefore = 40.4f;
        List<(bool, PartyRole[])> towers = [];
        UmadPlayed.Of<UmadP2ForsakenKefkaScenario, UmadP2ForsakenKefkaStateOverrides>(Random.Shared.Next(), o =>
        {
            o.SupportLockon = supportLockon;
            o.SupportStackRole = MainTank;
            o.DpsStackRole = MeleeDpsA;
        }, stopAt: justBefore + 0.2f, strat: strat, probe: p =>
        {
            if (!p.Crossed(justBefore)) return;
            var forsaken = ((UmadP2ForsakenKefkaScenario)p.Game.ActiveScenario!).State!.Forsaken!;
            var (first, second) = forsaken.GetTowers(0);
            var west = -Vector3.Cross(forsaken.NewNorthAt(0).Apply(Vector3.UnitZ), Vector3.UnitY);
            foreach (var tower in new[] { first, second }.Select(towards => towards.Apply(new Vector3(0f, 0f, -8f))))
                towers.Add((Vector3.Dot(tower, west) > 0f, PerRole.All.Where(seat => Vector3.Distance(p.Member(seat)!.Position, tower) < 4f).ToArray()));
        });
        return towers;
    }

    // ---- Ultimate Embrace

    [Test]
    public void UltimateEmbraceTakenByOneTankKillsThem()
        => Kefka(OffTank)
            .TeleportAt(11.8f, to: new(0f, 9f))
            .ShouldKill(ActionId.UltimateEmbrace, MainTank);

    [Test]
    public void ATankAloneUnderItsInvulnerabilityLivesThroughUltimateEmbrace([Values] bool resolvesItsOwnActions)
    {
        var run = ScenarioRun.Execute(typeof(UmadP2ForsakenKefkaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 14f,
            WriteArtifactsOnFailure = false,
            UserActionsEnabled = resolvesItsOwnActions,
            Probe = p => { if (p.Crossed(11f)) TopP6HumanMitigation.PressNow(p.World, [Holmgang]); },
            Takeovers = [new Takeover(11.5f, new(0f, -12f))],
        });

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void ADpsInUltimateEmbraceDies()
        => Kefka(MeleeDpsA)
            .TeleportAt(11.8f, to: new(0.5f, -2f))
            .ShouldKill(ActionId.UltimateEmbrace, MeleeDpsA);

    [Test]
    public void AHumanTankWithNothingUpDiesToASharedUltimateEmbrace()
        => Kefka(OffTank)
            .WithMitigationChecks()
            .FreezeAt(8f)
            .ShouldKill(ActionId.UltimateEmbrace, OffTank);

    // ---- Forsaken, on whoever holds him

    [Test]
    public void ForsakenGoesOnOnTheTankWhoProvokedHim()
    {
        var played = UmadPlayed.Of<UmadP2ForsakenKefkaScenario, UmadP2ForsakenKefkaStateOverrides>(Random.Shared.Next(), Pin, stopAt: 45f,
            probe: p =>
            {
                if (p.Crossed(14f) && p.World.Party.Get(OffTank) is ISimPartyMember tank)
                    tank.UseAction(JobActions.Provoke, p.World.Children.OfType<SimEnemy>().First(enemy => enemy.BNpcBaseId == UmadConstants.BNpcBaseId.GodKefka));
            });
        var swings = played.Abilities(ActionId.AutoAttack1).Where(row => UmadPlayed.Time(row) > 15f).Select(row => row["target_name"]).Distinct();

        Assert.That(swings, Has.Exactly(1).Items);
        Assert.That(swings.Single(), Is.Not.EqualTo(played.Abilities(ActionId.AutoAttack1).First()["target_name"]));
    }

    // ---- Trine

    [Test]
    public void ATrineBurstLeavesADamageDown([Values(0, 1, 2)] int set)
    {
        var run = Caught(UmadP2ForsakenKefkaScenario.BurstsAt[set], UmadP2TrineLattice.Bursts(set == 0 ? 0 : set == 1 ? 1 : 3, true)[0] * 0.95f, out var caught);

        Assert.That(run.Passed, run.ToString);
        Assert.That(caught, Is.True);
    }

    [Test]
    public void ATrineIsSafeOnceItHasBurst()
    {
        var run = Caught(UmadP2ForsakenKefkaScenario.BurstsAt[0] + 0.1f, UmadP2TrineLattice.Centre(4), out var caught);

        Assert.That(run.Passed, run.ToString);
        Assert.That(caught, Is.False);
    }

    // The caster on `spot` from just before `at` until the last Trines have burst.
    private static ScenarioRun Caught(float at, Vector2 spot, out bool caught)
    {
        var marked = false;
        var run = ScenarioRun.Execute(typeof(UmadP2ForsakenKefkaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            StopAt = At(162.2f),
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                Pin((UmadP2ForsakenKefkaStateOverrides)o);
                ((UmadP2ForsakenKefkaStateOverrides)o).StartFrom = UmadP2ForsakenKefkaPart.Trines;
            },
            Probe = p => marked |= p.World.Party.Get(CasterDps)!.HasStatus(StatusId.DamageDown),
            Takeovers = [new Takeover(At(at - 0.05f), spot)],
        });
        caught = marked;
        return run;
    }

    // Every burst of a roll whose first three lie on 130, 190 and 310 degrees, the middle one pointing west.
    [Test]
    public void TheTrinesBurstWhereTheyLie()
    {
        (int Slot, Vector2[] Bursts)[] trines =
        [
            (4, [new(-8.7f, 5f), new(-17.3f, 0f), new(-17.3f, 10f)]), (5, [new(-8.7f, -5f), new(-8.7f, -15f), new(-17.3f, -10f)]),
            (3, [new(-8.7f, 15f), new(0f, 20f), new(0f, 10f)]), (2, [new(8.7f, 15f), new(17.3f, 10f), new(8.7f, 5f)]),
            (0, [new(8.7f, -15f), new(0f, -20f), new(0f, -10f)]), (1, [new(8.7f, -5f), new(17.3f, 0f), new(17.3f, -10f)]),
            (UmadP2TrineLattice.Middle, [new(-5.8f, 0f), new(2.9f, 5f), new(2.9f, -5f)]),
        ];

        Assert.Multiple(() =>
        {
            foreach (var (slot, bursts) in trines)
                foreach (var burst in UmadP2TrineLattice.Bursts(slot, middlePointsEast: false))
                    Assert.That(bursts.Min(seen => Vector2.Distance(seen, burst)), Is.LessThan(0.1f), $"slot {slot} at {burst}");
        });
    }

    private const uint TrineThatPointsEast = 2015154;
    private const uint TrineThatPointsWest = 2015155;

    // The seven as the game lays them, by their middle on the floor.
    [Test]
    public void EveryTrineIsLaidAsTheOneThatBurstsThere([Values] bool middlePointsEast)
    {
        (float X, float Z, uint EObj, uint Layout)[] trines =
        [
            (2.89f, -15f, TrineThatPointsEast, 0xBC17E6), (14.43f, -5f, TrineThatPointsWest, 0xBC17E3),
            (11.55f, 10f, TrineThatPointsEast, 0xBC17F1), (-2.89f, 15f, TrineThatPointsWest, 0xBC17E0),
            (-14.43f, 5f, TrineThatPointsEast, 0xBC17ED), (-11.55f, -10f, TrineThatPointsWest, 0xBC17F5),
            (0f, 0f, middlePointsEast ? TrineThatPointsEast : TrineThatPointsWest, 0xBC17E1),
        ];

        var laid = LaidTrines(o => o.MiddlePointsEast = middlePointsEast).Laid;

        Assert.That(laid, Has.Count.EqualTo(trines.Length));
        Assert.Multiple(() =>
        {
            foreach (var (x, z, eObj, layout) in trines)
            {
                var there = laid.Where(prop => Vector2.Distance(Middle(prop), new Vector2(x, z)) < 0.02f).ToList();
                Assert.That(there, Has.Count.EqualTo(1), $"at {x}, {z}");
                Assert.That(there[0]["id"], Is.EqualTo($"{eObj}"), $"at {x}, {z}");
                Assert.That(there[0]["detail"], Does.Contain($"layout=0x{layout:X} event=0x800375D2 ").And.Contain("targetable=5 ")
                    .And.Contain("timeline_state=2 "), $"at {x}, {z}");
            }
        });
    }

    [Test]
    public void TheTrinesAreLaidInTheThreeSetsTheyBurstIn()
    {
        var laid = LaidTrines().Laid;

        Assert.Multiple(() =>
        {
            Assert.That(laid.Select(UmadPlayed.Time),
                Is.EqualTo(new[] { At(146.09f), At(146.09f), At(146.09f), At(148.1f), At(150.1f), At(150.1f), At(150.1f) }).Within(0.05f));
            Assert.That(laid.Select(prop => prop["detail"].Split("arg2=")[1]),
                Is.EqualTo(new[] { "0x410003", "0x420003", "0x430003", "0x440003", "0x450003", "0x460003", "0x470003" }));
            Assert.That(laid.Select(Middle).ToArray(), Is.EqualTo(new[] { 0, 2, 4, 1, 3, 5, UmadP2TrineLattice.Middle }.Select(UmadP2TrineLattice.Centre))
                .Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.02f));
        });
    }

    [Test]
    public void EachTrineFallsSettlesGoesOffAndLeaves()
    {
        var (played, laid) = LaidTrines();
        float[] burstsAt = [157.84f, 157.84f, 157.84f, 159.85f, 161.85f, 161.85f, 161.85f];

        Assert.That(laid, Has.Count.EqualTo(burstsAt.Length));
        Assert.Multiple(() =>
        {
            foreach (var (prop, burst) in laid.Zip(burstsAt))
            {
                var beats = played.BeatsOf(prop);
                Assert.That(beats.Select(beat => beat["kind"] == "ac" ? beat["p"] : beat["kind"]),
                    Is.EqualTo(new[] { (0x10u, 0x20u), (0x40u, 0x80u), (0x4u, 0x8u) }.Select(beat => SimTimeline.Params(beat.Item1, beat.Item2)).Append("despawn")));
                Assert.That(beats.Select(UmadPlayed.Time),
                    Is.EqualTo(new[] { At(burst - 10.6f), At(burst - 9.1f), At(burst - 0.1f), At(burst + 1.1f) }).Within(0.05f));
            }
        });
    }

    private static (UmadPlayed Played, List<Dictionary<string, string>> Laid) LaidTrines(Action<UmadP2ForsakenKefkaStateOverrides>? set = null)
    {
        var played = UmadPlayed.Of<UmadP2ForsakenKefkaScenario, UmadP2ForsakenKefkaStateOverrides>(Random.Shared.Next(), o =>
        {
            Pin(o);
            o.StartFrom = UmadP2ForsakenKefkaPart.Trines;
            set?.Invoke(o);
        }, stopAt: At(165f));
        return (played, [.. played.Props(TrineThatPointsEast).Concat(played.Props(TrineThatPointsWest)).OrderBy(prop => prop["detail"].Split("arg2=")[1])]);
    }

    private static Vector2 Middle(Dictionary<string, string> prop) => new(Coordinate(prop, "x") - 100f, Coordinate(prop, "z") - 100f);

    private static float Coordinate(Dictionary<string, string> row, string axis) => float.Parse(row[axis], CultureInfo.InvariantCulture);

    [TestCase(UmadP2TrinePattern.Apart, 0)]
    [TestCase(UmadP2TrinePattern.TwoAndOne, 1)]
    [TestCase(UmadP2TrinePattern.SideBySide, 2)]
    public void ThePickedPatternLaysThatManyTrinesSideBySide(UmadP2TrinePattern pattern, int neighbours)
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var state = new UmadP2ForsakenKefkaState(new Rng(seed), new UmadP2ForsakenKefkaStateOverrides { TrinePattern = pattern });
            var first = state.Trines[0];

            Assert.Multiple(() =>
            {
                Assert.That(first.Count(slot => first.Contains((slot + 1) % UmadP2TrineLattice.Ring)), Is.EqualTo(neighbours));
                Assert.That(state.Trines.SelectMany(set => set), Is.EquivalentTo(Enumerable.Range(0, 7)));
                Assert.That(state.Trines[2], Has.Count.EqualTo(3).And.Contain(UmadP2TrineLattice.Middle));
            });
        }
    }

    // ---- Wings of Destruction

    [TestCase(UmadP2Wing.Left, -3f, P2ActionId.WingsLeft)]
    [TestCase(UmadP2Wing.Right, 3f, P2ActionId.WingsRight)]
    public void TheHalfUnderTheGlowingWingKills(UmadP2Wing wing, float x, uint action)
        => Trines(CasterDps, o => o.Wing = wing)
            .TeleportAt(At(151.6f), to: new(x, 1f))
            .ShouldKill(action, CasterDps);

    [TestCase(UmadP2Wing.Left, P2ActionId.WingsLeft, MathF.PI / 2f)]
    [TestCase(UmadP2Wing.Right, P2ActionId.WingsRight, -MathF.PI / 2f)]
    public void TheWingsCastGoesTheWayOfItsHalf(UmadP2Wing wing, uint action, float turned)
    {
        SimTimeline? timeline = null;
        var run = ScenarioRun.Execute(typeof(UmadP2ForsakenKefkaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = At(165f),
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                var picks = (UmadP2ForsakenKefkaStateOverrides)o;
                (picks.StartFrom, picks.Wing) = (UmadP2ForsakenKefkaPart.Trines, wing);
            },
            Probe = p => timeline ??= p.Fake.Timeline,
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(timeline!.Rows.TurnedFromTheFacing(action), Is.EqualTo(new[] { turned }).Within(0.01f));
    }

    [Test]
    public void ADpsNearerThanTheCloseTankTakesTheBuster()
        => Trines(CasterDps)
            .TeleportAt(At(162.2f), to: new(0.5f, 0.5f))
            .ShouldKill(P2ActionId.WingsBuster, CasterDps);

    [Test]
    public void ADpsFurtherThanTheFarTankTakesTheBuster()
        => Trines(CasterDps)
            .TeleportAt(At(162.2f), to: new(19.6f, 0f))
            .ShouldKill(P2ActionId.WingsBuster, CasterDps);

    [Test]
    public void ADpsBesideTheFarTankDiesWithThem()
        => Trines(CasterDps, o => o.CloseTank = UmadP2CloseTank.OffTank)
            .At(At(162.2f), p =>
            {
                var far = p.World.Party.Get(MainTank)!.Position;
                p.World.Party.Get(CasterDps)!.SetPosition(new Placement(far * 0.8f, 0f));
            })
            .FreezeAt(At(162.2f))
            .ShouldKill(P2ActionId.WingsBuster, CasterDps);

    [Test]
    public void OneTankTakesTheNearBusterAndTheOtherTheFarOneWhateverTheTrines(
        [Values] UmadP2TrinePattern pattern, [Values] UmadP2CloseTank close)
    {
        var distances = new Dictionary<PartyRole, float>();
        var run = ScenarioRun.Execute(typeof(UmadP2ForsakenKefkaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            StopAt = At(165f),
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                var picks = (UmadP2ForsakenKefkaStateOverrides)o;
                (picks.StartFrom, picks.TrinePattern, picks.CloseTank) = (UmadP2ForsakenKefkaPart.Trines, pattern, close);
            },
            Probe = p =>
            {
                if (!p.Crossed(At(UmadP2ForsakenKefkaScenario.WingsBusterAt))) return;
                foreach (var seat in PerRole.All) distances[seat] = p.World.Party.Get(seat)!.Position.Length();
            },
        });
        var near = close == UmadP2CloseTank.OffTank ? OffTank : MainTank;

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(distances.MinBy(seat => seat.Value).Key, Is.EqualTo(near));
            Assert.That(distances.MaxBy(seat => seat.Value).Key, Is.EqualTo(near == MainTank ? OffTank : MainTank));
        });
    }

    // ---- the end

    [Test]
    public void AeroIIIAssaultThrowsEveryoneFifteenYalmsOut()
    {
        var landed = Vector3.Zero;
        var run = ScenarioRun.Execute(typeof(UmadP2ForsakenKefkaScenario), 0, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = CasterDps,
            WriteArtifactsOnFailure = false,
            Overrides = o => ((UmadP2ForsakenKefkaStateOverrides)o).StartFrom = UmadP2ForsakenKefkaPart.Trines,
            Probe = p => { if (p.Crossed(At(180.7f))) landed = p.World.Party.Get(CasterDps)!.Position; },
            Takeovers = [new Takeover(At(178f), new(0f, 3f))],
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(Vector3.Distance(landed, new Vector3(0f, 0f, 18f)), Is.LessThan(0.2f), $"landed at {landed}");
    }

    // ---- the whole phase

    [Test]
    public void ThePhasePlaysOutWithTheBotsInEverySeat([Values] PartyRole player, [Values(Lpdu, Buddies)] int strat)
    {
        var played = UmadPlayed.Of<UmadP2ForsakenKefkaScenario, UmadP2ForsakenKefkaStateOverrides>(Random.Shared.Next(), player: player, strat: strat);

        Assert.That(played.Gains(StatusId.DamageDown), Is.Empty);
    }

    [Test]
    public void ALaterStartPlaysAsAWholeRunDoes(
        [Values(UmadP2ForsakenKefkaPart.Forsaken, UmadP2ForsakenKefkaPart.Trines)] UmadP2ForsakenKefkaPart part,
        [Values(Lpdu, Buddies)] int strat)
    {
        var seed = Random.Shared.Next();
        var whole = UmadPlayed.Of<UmadP2ForsakenKefkaScenario, UmadP2ForsakenKefkaStateOverrides>(seed, player: MainTank, strat: strat);
        var later = UmadPlayed.Of<UmadP2ForsakenKefkaScenario, UmadP2ForsakenKefkaStateOverrides>(seed, o => o.StartFrom = part, MainTank, strat: strat);

        UmadPlayed.SameFrom(whole, later, UmadP2ForsakenKefkaParts.FightClock(part));
    }
}
