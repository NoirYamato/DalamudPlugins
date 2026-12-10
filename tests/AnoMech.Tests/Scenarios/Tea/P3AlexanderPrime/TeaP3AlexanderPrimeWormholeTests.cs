using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Tea.P3Wormhole;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.TeaConstants;
using static AnoMech.Tests.NegativeRun;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;
using Watch = AnoMech.Tests.TeaP2BjccScenarioTests.Watch;

namespace AnoMech.Tests;

// Wormhole as Alexander Prime's part, beside the strat's bots: its kills are upstream Wormhole's own actions, so its
// rule tests are upstream's TeaP3WormholeScenarioTests on the same pins at the same times, a start at Wormhole running on
// upstream's clock w (the run's from a start here; S - 132.45). Then what this part decides itself: the first living seat
// of each order the State rolled, the wormholes on their pair, Brute Justice's leap and ray, the markers, and the run's end.
//
// Every roll is pinned as upstream's are: Brute Justice north-west and the wormholes WNW/ESE; numbers 1 R2, 2 M2, 3 H1,
// 4 MT, 5 OT, 6 M1, 7 R1, 8 H2; the Enumerations on M2 and R1.
//
//    0.00  him on the off tank; Wormhole Formation at 1.00; 10.27 the robots and he on Wormhole's layout.
//   17.25  the numbers; 17.54 the chakrams come, 19.39 their bars; 20.33 the wormholes.
//   26.70  Super Jump on the farthest, and #1's Alpha Sword; the numbers' hits run 26.70 to 40.88, Repentance at 31.30 /
//          35.54 / 39.77; the ray aimed 28.79, hitting 29.74 to 34.01.
//   40.78  Incinerating Heat; 45.31 the Enumeration markers, 50.44 the Enumerations; 52.72 the part's end.
public class TeaP3AlexanderPrimeWormholeTests
{
    private const int Lpdu = 0;

    private static readonly PartyRole[] PinnedNumbers =
        [CasterDps, MeleeDpsB, RegenHealer, MainTank, OffTank, MeleeDpsA, PhysRangedDps, ShieldHealer];

    private static readonly PartyRole[] PinnedEnumerations = [MeleeDpsB, PhysRangedDps];

    private static void Pin(TeaP3AlexanderPrimeStateOverrides o, TeaP3AlexanderPrimePart first = Wormhole)
    {
        o.Parts = (first, Wormhole);
        o.BruteJusticeForWormhole = TeaP3RobotSide.West;
        o.Wormholes = TeaP3WormholePair.WestNorthWestAndEastSouthEast;
        o.LimitCutNumbersPin = PinnedNumbers;
        o.EnumerationsPin = PinnedEnumerations;
    }

    private static NegativeRun<TeaP3AlexanderPrimeScenario> AtWormhole(PartyRole player)
        => Negative<TeaP3AlexanderPrimeScenario>(player, Lpdu).Overrides<TeaP3AlexanderPrimeStateOverrides>(o => Pin(o));

    private static ScenarioRun Run(PartyRole player, int seed, Action<ScenarioProbe> probe, float? stopAt = null,
        TeaP3AlexanderPrimePart first = Wormhole)
        => ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Lpdu, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((TeaP3AlexanderPrimeStateOverrides)o, first),
            Probe = probe,
        });

    private static TeaP3AlexanderPrimeState State(ScenarioProbe p) => Stage.Scenario(p).State!;

    // -- Upstream's rules, on Alexander Prime's own run --

    [Test]
    public void DiesWalkingIntoWall()
        => AtWormhole(MeleeDpsB)
            .TeleportAt(4.8f, to: new(0, 20.5f))
            .ShouldKill(TheEnvironment, MeleeDpsB);

    // OT, #5 and already vulnerable, steps between Cruise Chaser and M2 as M2 takes the charge for #2.
    [Test]
    public void StandingInAnotherNumbersChargeWhileVulnerableDies()
        => AtWormhole(OffTank)
            .FreezeAt(27.8f)
            .At(27.9f, p =>
            {
                var offTank = p.Member(OffTank)!;
                offTank.AddStatus(StatusId.PhysicalVulnerabilityUp, 17f);
                offTank.SetPosition((Stage.Fight(p).CruiseChaser.Enemy!.Position + p.Member(MeleeDpsB)!.Position) / 2f);
            })
            .ShouldKill(ActionId.SuperBlasstyChargeP3, OffTank);

    // #5 waits on the west wall past the first soak, 11.7 y from the wormhole.
    [Test]
    public void UnsoakedWormholeWipesTheParty()
        => AtWormhole(OffTank)
            .TeleportAt(25.8f, to: new(-18.5f, 4.5f))
            .ShouldKill(ActionId.Confession, PerRole.All);

    // The same, in a run from Inception: Wormhole starts 92.42 s into it.
    [Test]
    public void UnsoakedWormholeWipesThePartyInARunFromInception()
        => Negative<TeaP3AlexanderPrimeScenario>(OffTank, Lpdu)
            .Overrides<TeaP3AlexanderPrimeStateOverrides>(o => Pin(o, Inception))
            .TeleportAt(92.42f + 25.8f, to: new(-18.5f, 4.5f))
            .ShouldKill(ActionId.Confession, PerRole.All);

    // #2 still carries the charge's Magic Vulnerability Up and steps into the east wormhole beside #6.
    [Test]
    public void SoakingOnMagicVulnerabilityDies()
        => AtWormhole(MeleeDpsB)
            .TeleportAt(31.0f, to: new(13.5f, 3f))
            .ShouldKill(ActionId.Repentance1, MeleeDpsB);

    // #1 stays north instead of joining the stack: either it is the stack and alone, or the seven without it are short of
    // eight.
    [Test]
    public void IncineratingHeatShortOfEightKills()
        => AtWormhole(CasterDps)
            .TeleportAt(42.8f, to: new(0, -15f))
            .ShouldKillSomeone(ActionId.IncineratingHeat);

    // OT stands between the two stacks and H2 leaves the west one, so each holds exactly three.
    [Test]
    public void StandingInBothEnumerationsDies()
        => AtWormhole(OffTank)
            .TeleportAt(49.0f, to: new(-0.4f, -0.3f))
            .MoveBotAt(49.0f, ShieldHealer, to: new(-6f, -8f))
            .ShouldKill(ActionId.Enumeration, OffTank);

    // -- What this part decides itself --

    // Each chakram comes facing the first living seat of its order: the k-th from the north, the other from Brute
    // Justice's side. The first seat of each order killed first, the next living one.
    [TestCase(false)]
    [TestCase(true)]
    public void EachChakramComesFacingTheFirstLivingSeatOfItsOrder(bool firstOfEachKilled)
    {
        var problems = new List<string>();
        for (var seed = 1; seed <= 6; seed++)
        {
            var killed = new List<PartyRole>();
            IReadOnlyList<(Vector2 At, float Facing)> chakrams = [];
            Dictionary<PartyRole, Vector2> stand = [];
            IReadOnlyList<IReadOnlyList<PartyRole>> aims = [];
            Run(MainTank, seed, stopAt: 17.7f, probe: p =>
            {
                if (firstOfEachKilled && p.Crossed(15.0f))
                    foreach (var order in State(p).ChakramAims)
                        if (!killed.Contains(order[0]) && p.Member(order[0])!.Die(SimCharacterDeathExtensions.Environment, "the test")) killed.Add(order[0]);
                if (!p.Crossed(17.54f)) return;
                aims = State(p).ChakramAims;
                chakrams = Stage.Fight(p).Wormhole.Chakrams.Select(chakram => (Stage.Flat(chakram.Position), chakram.Rotation)).ToList();
                stand = PerRole.All.ToDictionary(seat => seat, seat => Stage.Flat(p.Member(seat)!.Position));
            });

            Vector2[] spawns = [new(0f, -21.5f), new(-21.5f, 0f)];
            if (chakrams.Count != 2) problems.Add($"seed {seed}: {chakrams.Count} chakrams");
            for (var k = 0; k < Math.Min(2, chakrams.Count); k++)
            {
                var aim = aims[k].First(seat => !killed.Contains(seat));
                var toAim = stand[aim] - chakrams[k].At;
                var bearing = MathF.Atan2(toAim.X, toAim.Y);
                if (Vector2.Distance(chakrams[k].At, spawns[k]) > 0.05f) problems.Add($"seed {seed}: chakram {k} on {chakrams[k].At}");
                if (MathF.Abs(MathF.IEEERemainder(bearing - chakrams[k].Facing, 2f * MathF.PI)) > 0.05f)
                    problems.Add($"seed {seed}: chakram {k} faces {chakrams[k].Facing:F2}, {aim} lies on {bearing:F2}");
            }
        }

        Assert.That(problems, Is.Empty);
    }

    // Incinerating Heat's marker goes on the first living seat of its order; with that seat dead just before, on the next.
    [TestCase(false)]
    [TestCase(true)]
    public void IncineratingHeatGoesToTheFirstLivingSeatOfItsOrder(bool firstKilled)
    {
        for (var seed = 1; seed <= 4; seed++)
        {
            var watch = new Watch();
            var order = new List<PartyRole>();
            var run = Run(MainTank, seed, stopAt: 41.0f, probe: p =>
            {
                watch.See(p);
                if (p.Crossed(0.5f)) order = [.. State(p).IncineratingHeatOrder];
                if (firstKilled && p.Crossed(40.6f)) p.Member(order[0])!.Die(SimCharacterDeathExtensions.Environment, "the test");
            });

            var expected = order[firstKilled ? 1 : 0];
            var marked = PerRole.All.Where(seat => watch.ActorControls(watch.ActorOf(seat), 0x22)
                .Any(marker => marker.Argument == $"0x{LockonId.IncineratingHeat:X}")).ToList();
            Assert.That(marked, Is.EqualTo(new[] { expected }), $"seed {seed}: {run}");
        }
    }

    // A dead number's hit goes to the first living seat of its order: Cruise Chaser turns to it for #2's charge, M2 killed
    // just after #1's cleave.
    [Test]
    public void ADeadNumbersHitGoesToTheFirstLivingSeatOfItsOrder([Range(1, 4)] int seed)
    {
        var (bearing, facing) = (float.NaN, float.NaN);
        PartyRole standIn = default;
        Run(MainTank, seed, stopAt: 28.2f, probe: p =>
        {
            if (p.Crossed(27.0f)) p.Member(MeleeDpsB)!.Die(SimCharacterDeathExtensions.Environment, "the test");
            if (!p.Crossed(28.05f)) return;
            standIn = State(p).DeadNumbersHitsGoTo.First(seat => seat != MeleeDpsB);
            var cruiseChaser = Stage.Fight(p).CruiseChaser.Enemy!;
            var toIt = Stage.Flat(p.Member(standIn)!.Position) - Stage.Flat(cruiseChaser.Position);
            (bearing, facing) = (MathF.Atan2(toIt.X, toIt.Y), cruiseChaser.Rotation);
        });

        Assert.That(MathF.Abs(MathF.IEEERemainder(bearing - facing, 2f * MathF.PI)), Is.LessThan(0.05f), $"turned to {standIn}");
    }

    // Each size of wormhole is a pair on the rolled pair's spots, the next laid as the last bursts; none is left after the
    // third Repentance.
    [TestCase(TeaP3WormholePair.WestNorthWestAndEastSouthEast)]
    [TestCase(TeaP3WormholePair.WestSouthWestAndEastNorthEast)]
    public void TheWormholesLieOnTheirPairSizeBySize(TeaP3WormholePair pair)
    {
        var seen = new Dictionary<float, List<(uint EObj, Vector2 At)>>();
        var run = ScenarioRun.Execute(typeof(TeaP3AlexanderPrimeScenario), Lpdu, 5, new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            StopAt = 41.2f,
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                Pin((TeaP3AlexanderPrimeStateOverrides)o);
                ((TeaP3AlexanderPrimeStateOverrides)o).Wormholes = pair;
            },
            Probe = p =>
            {
                foreach (var at in new[] { 20.4f, 31.6f, 32.5f, 35.8f, 36.8f, 41.0f })
                    if (p.Crossed(at))
                        seen[at] = Stage.Fight(p).Wormhole.Wormholes.Select(w => (w.EObjRowId, Stage.Flat(w.Position))).ToList();
            },
        });

        var spots = TeaP3WormholeScenario.WormholeSpots(pair == TeaP3WormholePair.WestSouthWestAndEastNorthEast).Select(Stage.Flat).ToArray();
        IEnumerable<(uint, Vector2)> Pair(uint eobj) => spots.Select(spot => (eobj, spot));

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(seen[20.4f], Is.EquivalentTo(Pair(EObjId.Wormhole1)).Using<(uint, Vector2)>(Same));
            Assert.That(seen[31.6f], Is.EquivalentTo(Pair(EObjId.Wormhole1).Concat(Pair(EObjId.Wormhole2))).Using<(uint, Vector2)>(Same));
            Assert.That(seen[32.5f], Is.EquivalentTo(Pair(EObjId.Wormhole2)).Using<(uint, Vector2)>(Same));
            Assert.That(seen[35.8f], Is.EquivalentTo(Pair(EObjId.Wormhole2).Concat(Pair(EObjId.Wormhole3))).Using<(uint, Vector2)>(Same));
            Assert.That(seen[36.8f], Is.EquivalentTo(Pair(EObjId.Wormhole3)).Using<(uint, Vector2)>(Same));
            Assert.That(seen[41.0f], Is.Empty);
        });

        static bool Same((uint EObj, Vector2 At) a, (uint EObj, Vector2 At) b) => a.EObj == b.EObj && Vector2.Distance(a.At, b.At) < 0.05f;
    }

    // Brute Justice leaps onto where the player farthest from him stood as Super Jump went out, and the ray's five hits go
    // out from his spot toward whoever is farthest as it is aimed.
    [Test]
    public void BruteJusticeLeapsOntoTheFarthestAndRaysTheFarthest([Range(1, 4)] int seed)
    {
        var watch = new Watch();
        var (jumpedOn, landed, aimedAt, from) = (Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero);
        var run = Run(MainTank, seed, stopAt: 34.2f, probe: p =>
        {
            watch.See(p);
            var bruteJustice = Stage.Fight(p).BruteJustice.Enemy!;
            Vector2 Farthest() => PerRole.All.Select(seat => Stage.Flat(p.Member(seat)!.Position))
                .MaxBy(at => Vector2.Distance(at, Stage.Flat(bruteJustice.Position)));
            if (p.Crossed(26.69f)) jumpedOn = Farthest();
            if (p.Crossed(27.7f)) landed = Stage.Flat(bruteJustice.Position);
            if (p.Crossed(28.78f)) (aimedAt, from) = (Farthest(), Stage.Flat(bruteJustice.Position));
        });

        var rays = watch.Sent("ability", ActionId.ApocalypticRayHit);
        var toAim = aimedAt - from;
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(landed, jumpedOn), Is.LessThan(0.3f), "the leap");
            Assert.That(rays, Has.Count.EqualTo(5));
            foreach (var ray in rays)
            {
                Assert.That(Vector2.Distance(ray.Position, landed), Is.LessThan(0.05f), "from his spot");
                Assert.That(MathF.Abs(MathF.IEEERemainder(ray.Rotation - MathF.Atan2(toAim.X, toAim.Y), 2f * MathF.PI)), Is.LessThan(0.05f), "toward the farthest");
            }
        });
    }

    // The two marked get the Enumeration markers at 45.31, nobody else, and an Enumeration goes off round each at 50.44,
    // holding three; the part's timeline ends at 52.72 and the run reports a second later.
    [Test]
    public void TheMarkedPairsEnumerationsGoOffAndThePartEnds([Range(1, 3)] int seed)
    {
        var watch = new Watch();
        var run = Run(MainTank, seed, probe: watch.See);

        var marked = PerRole.All.Where(seat => watch.ActorControls(watch.ActorOf(seat), 0x22)
            .Any(marker => marker.Argument == $"0x{LockonId.Enumeration:X}" && MathF.Abs(marker.At - 45.31f) < 0.05f)).ToList();
        var enumerations = watch.Sent("ability", ActionId.Enumeration);
        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(marked, Is.EquivalentTo(PinnedEnumerations));
            Assert.That(enumerations.Select(each => each.At), Is.All.EqualTo(50.44f).Within(0.05f));
            Assert.That(enumerations, Has.Count.EqualTo(2));
            Assert.That(run.Elapsed, Is.InRange(52.72f, 54.5f));
        });
    }
}
