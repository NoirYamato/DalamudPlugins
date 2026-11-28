using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using Roll = AnoMech.Tests.TeaP2BjccChakramsLpduMarginTests.Roll;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The catalog's sunny day and its pause sweep play the default start, the Chakrams part, which a run from it plays on
// to the fall: every later start Start from offers plays here with bots alone, the player's seat by the seed, and again
// through pauses as the sweep makes them. A run from J Kick is read as the first water goes off for what a start at
// Missile Command has to put in place, and a seed's run is pinned as the Chakrams part was built.
public class TeaP2BjccHandoverTests
{
    [Test]
    public void EveryLaterStartClearsWithBotsAlone([Values(TeaP2BjccPart.MissileCommand, TeaP2BjccPart.Verdict, TeaP2BjccPart.SuperJump)] TeaP2BjccPart part,
        [Range(1, 10)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            Overrides = o => ((TeaP2BjccStateOverrides)o).StartFrom = part,
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(TeaP2BjccParts.Built, Does.Contain(part), "a part Start from offers");
    }

    // As GamePauseTests' sweep pauses a catalog run: a long pause early on, then a short one every 5 s from where the seed
    // picks; and a short one in each of the part's holds and looks: for Missile Command the baits, the step north, the
    // markers' moves, the looks after Enumeration and the freeze; for Verdict the drag, the break-up and the main tank's
    // drag or bait, Limit Cut's facing, the cone, the shield, the third pass, the line-up, the off tank's leaving and the
    // stand-down; for Super Jump the punch's decision and hold, Super Jump's bar, the landing's looks and the ray's turn.
    [Test]
    public void EveryLaterStartClearsWithBotsAloneThroughPauses([Values(TeaP2BjccPart.MissileCommand, TeaP2BjccPart.Verdict, TeaP2BjccPart.SuperJump)] TeaP2BjccPart part,
        [Range(1, 5)] int seed)
    {
        var offset = 0.5f + 4.5f * (float)new Random(seed).NextDouble();
        float[] itsOwn = part switch
        {
            TeaP2BjccPart.MissileCommand => [0.12f, 6.18f, 8.22f, 13.32f, 15.5f],
            TeaP2BjccPart.Verdict => [0.12f, 4.62f, 5.62f, 9.45f, 13.72f, 19.68f, 20.15f, 34.37f, 46.77f, 57.07f],
            _ => [12.7f, 14f, 17f, 20.25f, 22.55f],
        };
        var pauses = Enumerable.Range(0, 7).Select(i => offset + 5f * i).Concat(itsOwn).ToList();
        var paused = 0;
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            Overrides = o => ((TeaP2BjccStateOverrides)o).StartFrom = part,
            Probe = p =>
            {
                p.PauseFor(offset / 2f, 600);
                foreach (var at in pauses) p.PauseFor(at, 30);
                if (p.Game.UserPaused) paused++;
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(paused, Is.GreaterThanOrEqualTo(600), "frames paused");
    }

    // -- A run from J Kick, as the first water goes off --

    private const float TheRead = 55.4f;

    // By the chakrams' axis, where the bosses rest as the first water goes off, turned to their tanks, and each melee's
    // spot off Brute Justice's rest as the split predicted it.
    private static readonly Dictionary<TeaP2ChakramAxis, (Vector2 BruteJustice, Vector2 CruiseChaser, Vector2 M1, Vector2 M2)> AtTheFirstWater = new()
    {
        [TeaP2ChakramAxis.NorthSouth] = (new(4.4f, -9.3f), new(-7.3f, 6.9f), new(7.4f, -5.0f), new(10.0f, -9.6f)),
        [TeaP2ChakramAxis.NortheastSouthwest] = (new(-2.6f, -9.2f), new(0.8f, 10.0f), new(1.2f, -5.4f), new(-6.3f, -5.4f)),
        [TeaP2ChakramAxis.EastWest] = (new(0f, -9.6f), new(0f, 10.0f), new(3.8f, -5.8f), new(-3.8f, -5.8f)),
        [TeaP2ChakramAxis.SoutheastNorthwest] = (new(2.6f, -9.2f), new(-2.7f, 9.6f), new(5.3f, -4.7f), new(7.9f, -9.2f)),
    };

    // Each axis with each group the Nisi land on, the water, the lightning and the aims varied, the player's seat by turns.
    private static IEnumerable<TestCaseData> EachAxisWithEachGroup()
    {
        var i = 0;
        foreach (var axis in Enum.GetValues<TeaP2ChakramAxis>())
        foreach (var onSupports in new[] { true, false })
        {
            var roll = new Roll(axis, onSupports, i % 2 == 0 ? RegenHealer : ShieldHealer, TeaP2BjccPlan.DamageDealers[i % 4], PerRole.All[i % 8], PerRole.All[(3 * i + 5) % 8]);
            yield return new TestCaseData(roll, PerRole.All[(i + 3) % 8]).SetName($"{{m}}({roll}, player {PerRole.All[(i + 3) % 8]})");
            i++;
        }
    }

    // Read at 55.4 (K 53.4), bots alone. The fight's own state, whatever the players did: the first holders' Nisi ran out at
    // 54.0 and each first-pass copy, made between 39.0 and 39.5, has 19.6 to 20.1 s left, on the four of the group that did
    // not start with them; the water on the first seat of its order that it hit but its old carrier, and the lightning on
    // the main tank, each moved at 53.87 with 29 s; each Resistance Down on its old carrier since 53.825, for 31 s; the
    // tornado within 0.35 y of where the water went off, checking first at 57.89; Brute Justice on the main tank's seat
    // and Cruise Chaser on the off tank's. As the strat plays it, both bosses within 0.6 y and 10 degrees, and every
    // seat within 0.6 y of its spot, 0.9 y for one whose spot hangs off a boss: the main tank on (0, -15.9), the off tank
    // 4 y from Cruise Chaser on his 100, the lightning's carrier on the 18 y circle 5 y from the main tank (east for M1 or
    // R2 after north-east / south-west and east / west chakrams, west otherwise), each other melee on its spot off Brute
    // Justice, and the water's members 9 y from the tornado: its old carrier on 80, the other healer on 0, R1 on 180 and
    // R2 on 130.
    [TestCaseSource(nameof(EachAxisWithEachGroup))]
    public void ARunFromJKickStandsAtTheFirstWaterAsTheNextPartWillHaveToStartIt(Roll roll, PartyRole player)
    {
        TeaP2BjccSnapshot? read = null;
        TeaP2BjccState? state = null;
        Vector3? wentOff = null;
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = TheRead + 0.1f,
            Overrides = o => roll.Stage.Pin((TeaP2BjccStateOverrides)o),
            Probe = p =>
            {
                if (p.Crossed(53.25f)) wentOff = Stage.Fight(p).Compressed.WaterLastWentOffAt;
                if (!p.Crossed(TheRead)) return;
                read = TeaP2BjccSnapshot.Of(p);
                state = Stage.Scenario(p).State;
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(read, Is.Not.Null, "read at 55.4");
        var problems = new List<string>();
        void Near(string what, float value, float expected, float within)
        {
            if (MathF.Abs(value - expected) > within) problems.Add($"{what}: {F(value)}, not {F(expected)} within {F(within)}");
        }
        void At(string what, Vector2 value, Vector2 expected, float within = 0.6f)
        {
            if (Vector2.Distance(value, expected) > within) problems.Add($"{what}: on {value}, {F(Vector2.Distance(value, expected))} y from {expected}");
        }

        var s = read!;
        var group = roll.NisiOnSupports ? TeaP2BjccState.Supports : TeaP2BjccState.DamageDealers;
        var colours = roll.Stage.Nisi.ToDictionary(nisi => nisi.Seat, nisi => nisi.Colour);
        foreach (var seat in PerRole.All)
        {
            if (group.Contains(seat))
            {
                if (s.Nisi.ContainsKey(seat)) problems.Add($"{seat}, of the group the Nisi landed on, still holds {s.Nisi[seat].Colour}");
                continue;
            }
            if (!s.Nisi.TryGetValue(seat, out var nisi)) problems.Add($"{seat} holds no Nisi");
            else if (nisi.Colour != colours[TeaP2BjccPlan.PassPartner(seat)]) problems.Add($"{seat} holds {nisi.Colour}, not its pair's");
            else if (nisi.SecondsLeft is < 19.6f or > 20.1f) problems.Add($"{seat}'s copy has {F(nisi.SecondsLeft)} s left");
        }

        var firstWater = state!.FirstWater[0];
        var inTheWater = new[] { RegenHealer, ShieldHealer, PhysRangedDps, CasterDps }.Where(seat => seat != roll.Lightning).ToList();
        var waterMovedTo = state.FirstWaterMovesTo.First(seat => inTheWater.Contains(seat) && seat != firstWater);
        foreach (var (element, seat) in new[] { (TeaP2Element.Water, waterMovedTo), (TeaP2Element.Lightning, MainTank) })
        {
            if (!s.Compressed.TryGetValue(element, out var carried) || carried.Seat != seat) problems.Add($"{element} not on {seat}");
            else Near($"{element}'s seconds left", carried.SecondsLeft, 53.87f + 29f - TheRead, 0.05f);
        }
        foreach (var (element, seat) in new[] { (TeaP2Element.Water, firstWater), (TeaP2Element.Lightning, roll.Lightning) })
        {
            if (!s.ResistanceDown.TryGetValue(element, out var carried) || carried.Seat != seat) problems.Add($"{element} Resistance Down not on {seat}");
            else Near($"{element} Resistance Down's seconds left", carried.SecondsLeft, 53.825f + 31f - TheRead, 0.05f);
        }

        if (s.Tornadoes.Count != 1 || wentOff is not { } wave) problems.Add($"{s.Tornadoes.Count} tornadoes, the water went off on {wentOff}");
        else
        {
            At("the tornado", s.Tornadoes[0].Centre, Stage.Flat(wave), 0.35f);
            Near("the tornado's next check, from the read", s.Tornadoes[0].NextCheckIn, 53.2f + 4.69f - TheRead, 0.05f);
        }
        if ((s.BruteJustice.Target, s.CruiseChaser.Target) != (MainTank, OffTank)) problems.Add($"the targets: {s.BruteJustice.Target} and {s.CruiseChaser.Target}");

        var bosses = AtTheFirstWater[roll.Axis];
        At("Brute Justice", s.BruteJustice.At, bosses.BruteJustice);
        At("Cruise Chaser", s.CruiseChaser.At, bosses.CruiseChaser);
        Near("Brute Justice's facing off the main tank", Degrees(BearingOf(s.BruteJustice.Facing), Bearing(s.BruteJustice.At, s.Seats[MainTank])), 0f, 10f);
        Near("Cruise Chaser's facing off the off tank", Degrees(BearingOf(s.CruiseChaser.Facing), Bearing(s.CruiseChaser.At, s.Seats[OffTank])), 0f, 10f);

        var tornado = s.Tornadoes.Count > 0 ? s.Tornadoes[0].Centre : Stage.D;
        var other = firstWater == RegenHealer ? ShieldHealer : RegenHealer;
        var east = roll.Axis is TeaP2ChakramAxis.NortheastSouthwest or TeaP2ChakramAxis.EastWest && roll.Lightning is MeleeDpsA or CasterDps;
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = Stage.NorthWall, [OffTank] = Off(bosses.CruiseChaser, 4f, 100f),
            [firstWater] = Off(tornado, 9f, 80f), [other] = Off(tornado, 9f, 0f), [PhysRangedDps] = Off(tornado, 9f, 180f), [CasterDps] = Off(tornado, 9f, 130f),
            [MeleeDpsA] = bosses.M1, [MeleeDpsB] = bosses.M2,
        };
        spots[roll.Lightning] = new Vector2(east ? 4.79f : -4.79f, -17.35f);
        foreach (var (seat, spot) in spots) At(seat.ToString(), s.Seats[seat], spot, OffABoss(seat, roll) ? 0.9f : 0.6f);

        TestContext.Out.WriteLine($"from the table: Brute Justice {F(Vector2.Distance(s.BruteJustice.At, bosses.BruteJustice))}, Cruise Chaser "
                                  + $"{F(Vector2.Distance(s.CruiseChaser.At, bosses.CruiseChaser))}; "
                                  + string.Join(", ", spots.Select(pair => $"{pair.Key} {F(Vector2.Distance(s.Seats[pair.Key], pair.Value))}")));
        Assert.That(problems, Is.Empty, () => $"{roll}, player {player}:{Environment.NewLine}{string.Join(Environment.NewLine, problems)}");
    }

    // The off tank's spot and each melee's without the lightning are taken off a boss, whose rest spreads by a few tenths
    // with his tank's jitter, and carry that spread beside their own jitter.
    private static bool OffABoss(PartyRole seat, Roll roll) => seat == OffTank || (seat is MeleeDpsA or MeleeDpsB && seat != roll.Lightning);

    // A run from J Kick plays what it played as the part was built. Each row was taken from that build, in a real run of
    // the seed, read at 55.4 (K 53.4): the fork's rolls, the run's own stream by its next draw, the jitter stream's next
    // draw and where five seats stand. Nothing of the part draws from the run's own stream once the State is rolled; each
    // jittered move draws from the jitter stream, and where the five stand shows a change to any move. A change meant to
    // alter the part has to retake the rows; the Missile Command part's moves start after this read.
    [TestCase(1, "DamageDealers M1=Alpha,M2=Beta,R1=Gamma,R2=Delta H1,H2 R2,M2,R1,M1,MT,OT NorthSouth MT,R2,M2,OT,R1,H2,M1,H1 H1,H2,OT,MT,R2,R1,M2,M1 H2,OT,M2,H1,R2,R1,MT,M1", 248668, 509272, "0.006 -15.905; -3.387 7.687; -4.934 -1.316; 10.312 -9.513; -4.665 -17.283")]
    [TestCase(2, "Supports MT=Delta,OT=Gamma,H1=Beta,H2=Alpha H2,H1 R1,R2,M2,M1,MT,OT EastWest OT,M2,H1,R1,MT,H2,M1,R2 OT,MT,H1,R1,M2,M1,H2,R2 H2,M1,OT,R1,M2,MT,H1,R2", 771093, 792282, "-0.045 -15.795; 4.148 10.748; -13.856 -9.193; -3.835 -5.827; -6.792 5.555")]
    [TestCase(3, "DamageDealers M1=Beta,M2=Delta,R1=Alpha,R2=Gamma H1,H2 R1,M1,R2,M2,MT,OT SoutheastNorthwest H2,H1,R2,OT,M1,MT,M2,R1 MT,R1,M2,H1,M1,OT,H2,R2 M2,M1,R2,R1,OT,H1,MT,H2", 293519, 375213, "0.048 -15.779; 1.181 10.360; -4.653 -1.409; 8.249 -9.064; -6.928 5.878")]
    [TestCase(7, "Supports MT=Beta,OT=Alpha,H1=Gamma,H2=Delta H2,H1 M1,R2,M2,R1,MT,OT SoutheastNorthwest M2,M1,OT,H2,MT,R2,H1,R1 MT,R1,R2,M1,M2,H2,OT,H1 MT,H1,H2,R1,M1,M2,OT,R2", 383220, 824291, "0.020 -15.858; 1.246 10.075; -13.649 -8.933; 7.846 -9.049; -6.864 5.769")]
    [TestCase(1234567, "DamageDealers M1=Delta,M2=Beta,R1=Gamma,R2=Alpha H2,H1 M2,M1,R2,R1,MT,OT EastWest M2,H2,R2,OT,R1,H1,MT,M1 OT,R2,M1,H1,R1,H2,MT,M2 M1,H2,H1,MT,R1,R2,OT,M2", 779105, 545744, "-0.029 -15.759; 3.800 10.815; -13.753 -9.353; -4.661 -17.406; -7.079 5.405")]
    public void ARunFromJKickPlaysASeedAsItDidWhenThePartWasBuilt(int seed, string theRolls, int theStreamsNextDraw, int theJitterStreamsNextDraw, string fiveSeatsStand)
    {
        var (rolls, next, jitter, stand) = ("", -1, -1, "");
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            StopAt = TheRead + 0.1f,
            Probe = p =>
            {
                if (!p.Crossed(TheRead)) return;
                rolls = Rolls(Stage.Scenario(p).State!);
                stand = string.Join("; ", new[] { MainTank, OffTank, RegenHealer, MeleeDpsB, CasterDps }.Select(seat => Stands(p, seat)));
                next = p.World.Rng.Next(1_000_000);
                jitter = p.World.Stream("ai-jitter").Next(1_000_000);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That((rolls, next, jitter, stand), Is.EqualTo((theRolls, theStreamsNextDraw, theJitterStreamsNextDraw, fiveSeatsStand)),
            $"[TestCase({seed}, \"{rolls}\", {next}, {jitter}, \"{stand}\")]");
    }

    private static string Rolls(TeaP2BjccState s)
    {
        static string Seats(IEnumerable<PartyRole> seats) => string.Join(",", seats.Select(Short));
        return string.Join(" ", s.NisiStartOn, string.Join(",", s.FirstNisi.Select(nisi => $"{Short(nisi.Seat)}={nisi.Colour}")), Seats(s.FirstWater),
            Seats(s.FirstLightning), s.Chakrams, Seats(s.ChakramAims[0]), Seats(s.ChakramAims[1]), Seats(s.FirstWaterMovesTo));
    }

    private static string Short(PartyRole seat) => seat switch
    {
        MainTank => "MT", OffTank => "OT", RegenHealer => "H1", ShieldHealer => "H2", MeleeDpsA => "M1", MeleeDpsB => "M2", PhysRangedDps => "R1", _ => "R2",
    };

    private static string Stands(ScenarioProbe p, PartyRole seat)
    {
        var at = p.Member(seat)!.Position;
        return string.Create(CultureInfo.InvariantCulture, $"{at.X:F3} {at.Z:F3}");
    }
}
