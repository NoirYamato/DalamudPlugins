using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using MissileCommandRoll = AnoMech.Tests.TeaP2BjccMissileCommandLpduMarginTests.Roll;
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

    // -- A run from J Kick, as the first water goes off, against a start at Missile Command --

    private const float TheRead = 55.4f;

    // Where Missile Command begins on a run from J Kick's clock; the targets are read 0.55 s into the part in both runs,
    // since a start there gives them at 0.5.
    private static readonly float MissileCommandBegins = new TeaP2BjccParts(TeaP2BjccPart.Chakrams, TeaP2BjccPart.MissileCommand).Start(TeaP2BjccPart.MissileCommand);
    private const float TheTargetsAreRead = 0.55f;
    private const float TheStartIsRead = 0.05f;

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

    // Read at 55.4 (K 53.4), bots alone, on the run from J Kick into Missile Command. The fight's own state, whatever the
    // players did: the first holders' Nisi ran out at 54.0 and each first-pass copy, made between 39.0 and 39.5, has 19.6 to
    // 20.1 s left, on the four of the group that did not start with them; the water on the first seat of its order that it
    // hit but its old carrier, and the lightning on the main tank, each moved at 53.87 with 29 s; each Resistance Down on its
    // old carrier since 53.825, for 31 s; the tornado within 0.35 y of where the water went off, checking first at 57.89;
    // Brute Justice on the main tank's seat and Cruise Chaser on the off tank's. As the strat plays it, both bosses within
    // 0.6 y and 10 degrees, and every seat within 0.6 y of its spot, 0.9 y for one whose spot hangs off a boss: the main tank
    // on (0, -15.9), the off tank 4 y from Cruise Chaser on his 100, the lightning's carrier on the 18 y circle 5 y from the
    // main tank (east for M1 or R2 after north-east / south-west and east / west chakrams, west otherwise), each other melee
    // on its spot off Brute Justice, and the water's members 9 y from the tornado: its old carrier on 80, the other healer on
    // 0, R1 on 180 and R2 on 130.
    //
    // A start at Missile Command on the same seed and roll, read at 0.05, hands over the same: both bosses within 0.6 y and
    // 10 degrees, the tornado within 0.5 y, checking first at the part's 2.39 in both, the Nisi's holders and colours
    // exactly, each copy's seconds within 0.35 s (the run's copies come between 39.0 and 39.5, the start's as at 39.2),
    // both carriers and both Resistance Downs on the same seats with the same seconds, every seat within 0.6 y, 0.9 y off a
    // boss, and the same targets 0.55 s into the part. Seconds and checks are held on the part's clock.
    [TestCaseSource(nameof(EachAxisWithEachGroup))]
    public void ARunFromJKickHandsOverWhatAStartAtMissileCommandBeginsWith(Roll roll, PartyRole player)
    {
        var seed = Random.Shared.Next();
        TeaP2BjccSnapshot? read = null;
        TeaP2BjccState? state = null;
        Vector3? wentOff = null;
        (PartyRole?, PartyRole?)? targets = null;
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = MissileCommandBegins + TheTargetsAreRead + 0.1f,
            Overrides = o => PinFor(roll, (TeaP2BjccStateOverrides)o, TeaP2BjccPart.Chakrams, TeaP2BjccPart.MissileCommand),
            Probe = p =>
            {
                if (p.Crossed(53.25f)) wentOff = Stage.Fight(p).Compressed.WaterLastWentOffAt;
                if (p.Crossed(MissileCommandBegins + TheTargetsAreRead)) targets = Targets(p);
                if (!p.Crossed(TheRead)) return;
                read = TeaP2BjccSnapshot.Of(p);
                state = Stage.Scenario(p).State;
            },
        });
        TeaP2BjccSnapshot? begins = null;
        (PartyRole?, PartyRole?)? targetsAtTheStart = null;
        var start = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = TheTargetsAreRead + 0.1f,
            Overrides = o => PinFor(roll, (TeaP2BjccStateOverrides)o, TeaP2BjccPart.MissileCommand, TeaP2BjccPart.MissileCommand),
            Probe = p =>
            {
                if (p.Crossed(TheStartIsRead)) begins = TeaP2BjccSnapshot.Of(p);
                if (p.Crossed(TheTargetsAreRead)) targetsAtTheStart = Targets(p);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(start.Passed, start.ToString);
        Assert.That(read, Is.Not.Null, "read at 55.4");
        Assert.That(begins, Is.Not.Null, "the start read at 0.05");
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

        var b = begins!;
        var onThePart = (Run: TheRead - MissileCommandBegins, Start: TheStartIsRead);
        float ToThePartsStart(float secondsLeft, float readAt) => secondsLeft + readAt;
        foreach (var (name, ran, started) in new[] { ("Brute Justice", s.BruteJustice, b.BruteJustice), ("Cruise Chaser", s.CruiseChaser, b.CruiseChaser) })
        {
            At($"{name} against the start's", ran.At, started.At);
            Near($"{name}'s facing against the start's", Degrees(BearingOf(ran.Facing), BearingOf(started.Facing)), 0f, 10f);
        }
        if (s.Tornadoes.Count != 1 || b.Tornadoes.Count != 1) problems.Add($"{s.Tornadoes.Count} tornadoes in the run, {b.Tornadoes.Count} in the start");
        else
        {
            At("the tornado against the start's", s.Tornadoes[0].Centre, b.Tornadoes[0].Centre, 0.5f);
            Near("the tornado's first check on the part's clock, the run's against the start's", ToThePartsStart(s.Tornadoes[0].NextCheckIn, onThePart.Run),
                ToThePartsStart(b.Tornadoes[0].NextCheckIn, onThePart.Start), 0.05f);
        }
        if (!s.Nisi.Keys.ToHashSet().SetEquals(b.Nisi.Keys)) problems.Add($"the Nisi on {string.Join(",", s.Nisi.Keys)} in the run, on {string.Join(",", b.Nisi.Keys)} in the start");
        foreach (var (seat, nisi) in s.Nisi.Where(pair => b.Nisi.ContainsKey(pair.Key)))
        {
            if (nisi.Colour != b.Nisi[seat].Colour) problems.Add($"{seat} holds {nisi.Colour} in the run, {b.Nisi[seat].Colour} in the start");
            Near($"{seat}'s copy's seconds at the part's start, the run's against the start's", ToThePartsStart(nisi.SecondsLeft, onThePart.Run),
                ToThePartsStart(b.Nisi[seat].SecondsLeft, onThePart.Start), 0.35f);
        }
        foreach (var (what, ran, started) in new[] { ("compressed", s.Compressed, b.Compressed), ("Resistance Down", s.ResistanceDown, b.ResistanceDown) })
        foreach (var element in Enum.GetValues<TeaP2Element>())
        {
            if (!ran.TryGetValue(element, out var inTheRun) || !started.TryGetValue(element, out var inTheStart))
            {
                problems.Add($"{element} {what}: {(ran.ContainsKey(element) ? "" : "none in the run ")}{(started.ContainsKey(element) ? "" : "none in the start")}");
                continue;
            }
            if (inTheRun.Seat != inTheStart.Seat) problems.Add($"{element} {what} on {inTheRun.Seat} in the run, on {inTheStart.Seat} in the start");
            Near($"{element} {what}'s seconds at the part's start, the run's against the start's", ToThePartsStart(inTheRun.SecondsLeft, onThePart.Run),
                ToThePartsStart(inTheStart.SecondsLeft, onThePart.Start), 0.05f);
        }
        foreach (var seat in PerRole.All) At($"{seat} against the start's", s.Seats[seat], b.Seats[seat], OffABoss(seat, roll) ? 0.9f : 0.6f);
        if (targets != targetsAtTheStart || targetsAtTheStart != (MainTank, OffTank))
            problems.Add($"the targets 0.55 s into the part: {targets} in the run, {targetsAtTheStart} in the start");

        TestContext.Out.WriteLine($"from the table: Brute Justice {F(Vector2.Distance(s.BruteJustice.At, bosses.BruteJustice))}, Cruise Chaser "
                                  + $"{F(Vector2.Distance(s.CruiseChaser.At, bosses.CruiseChaser))}; "
                                  + string.Join(", ", spots.Select(pair => $"{pair.Key} {F(Vector2.Distance(s.Seats[pair.Key], pair.Value))}")));
        TestContext.Out.WriteLine("the copies at the part's start, the run's against the start's: "
                                  + string.Join(", ", s.Nisi.Where(pair => b.Nisi.ContainsKey(pair.Key)).Select(pair
                                      => $"{pair.Key} {F(ToThePartsStart(pair.Value.SecondsLeft, onThePart.Run))} / {F(ToThePartsStart(b.Nisi[pair.Key].SecondsLeft, onThePart.Start))}")));
        Assert.That(problems, Is.Empty, () => $"{roll}, player {player}, seed {seed}:{Environment.NewLine}{string.Join(Environment.NewLine, problems)}");
    }

    private static void PinFor(Roll roll, TeaP2BjccStateOverrides overrides, TeaP2BjccPart first, TeaP2BjccPart last)
    {
        roll.Stage.Pin(overrides);
        overrides.Parts = (first, last);
    }

    private static (PartyRole?, PartyRole?) Targets(ScenarioProbe p)
        => (TeaP2BjccScenarioTests.Seat(Stage.Fight(p).BruteJustice.Target), TeaP2BjccScenarioTests.Seat(Stage.Fight(p).CruiseChaser.Target));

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

    // -- A run from Missile Command, as the part ends --

    private const float TheEndIsRead = 22.85f;
    private const float MissileCommandEnds = 22.9f;

    // Where Brute Justice rests once an iced main tank is back at the north wall, by the chakrams' axis: 7.9 y short of the
    // main tank at its drop, where his walk after it left him, within his set-off of its spot at the wall. With the off
    // tank's ice he never leaves his rest.
    private static readonly Dictionary<TeaP2ChakramAxis, Vector2> BruteJusticeAfterTheMainTanksIce = new()
    {
        [TeaP2ChakramAxis.NorthSouth] = new(-2.76f, -9.93f),
        [TeaP2ChakramAxis.NortheastSouthwest] = new(-2.60f, -9.20f),
        [TeaP2ChakramAxis.EastWest] = new(-2.65f, -9.36f),
        [TeaP2ChakramAxis.SoutheastNorthwest] = new(-2.67f, -9.47f),
    };

    // Where Cruise Chaser rests 7.5 y short of the off tank on its spot for the second pass, from his walk after it east
    // through the mines.
    private static readonly Vector2 CruiseChaserAtTheEnd = new(0.5f, 10.5f);

    // Each pair's own colour back on group A at the part's end: seconds left from its second pass, by the pair and the ice
    // tank. The healers' pairs pass as Enumeration goes off; the main tank's waits for the main tank's ice to come back,
    // and the off tank's for both mines, the off tank's own ice taking it through them later.
    private static float ThePassTwoCopysSecondsAtTheEnd(PartyRole damageDealer, PartyRole iceOn) => damageDealer switch
    {
        MeleeDpsA => iceOn == MainTank ? 29.95f : 28.2f,
        PhysRangedDps => iceOn == MainTank ? 29.3f : 29.55f,
        _ => 26.75f,
    };

    private static readonly (PartyRole First, PartyRole Second)[] EnumerationPairs =
        [(MeleeDpsA, MeleeDpsB), (MeleeDpsA, PhysRangedDps), (MeleeDpsA, CasterDps), (MeleeDpsB, PhysRangedDps), (MeleeDpsB, CasterDps), (PhysRangedDps, CasterDps)];

    // Every pair of Enumeration markers with each ice tank, the axis by turns so that each axis comes with each ice tank,
    // and the Nisi's group, the first water's healer, the lightning and whom the water moves to changing from one to the
    // next, the player's seat by turns.
    private static IEnumerable<TestCaseData> EachPairWithEachIceTank()
    {
        var axes = Enum.GetValues<TeaP2ChakramAxis>();
        for (var i = 0; i < 12; i++)
        {
            var roll = new MissileCommandRoll(axes[i % 4], i % 2 == 0, i < 6 ? MainTank : OffTank, EnumerationPairs[i % 6], i % 3 == 0 ? RegenHealer : ShieldHealer,
                TeaP2BjccPlan.DamageDealers[(i + 1) % 4], PerRole.All[(3 * i + 1) % 8]);
            var player = PerRole.All[(i + 5) % 8];
            yield return new TestCaseData(roll, player).SetName($"{{m}}({roll}, player {player})");
        }
    }

    // Read at 22.85 (K 76.35), a start at Missile Command with bots alone played on with the Verdict part pinned, so that
    // the grown ice's leaving is scheduled. What a start at Verdict will have to put in place, the fight's own state first:
    // the tornado frozen as the small ice settled, its Gelid Gaol on its centre from 15.5 and the tornado gone from 16.5;
    // the ice landed on the ice tank's drop, 8.8 y from the tornado on its 22 (the main tank's) or 173 (the off tank's), the
    // small puddle gone and the grown one standing, to leave at 23.8; group A each carrying its own first colour back from
    // the second pass, with the seconds the pass leaves it, and group B none; the second water on its carrier and the
    // lightning on the main tank, and each Resistance Down on its last carrier, with what the fight's constants leave them;
    // Brute Justice on the main tank's seat and Cruise Chaser on the off tank's. As the strat plays it, Brute Justice within
    // 0.6 y of where the main tank's ice left him or on his rest, and Cruise Chaser of his rest east, each within 10 degrees
    // of facing its tank; every seat within 0.6 y of its spot for the second water and lightning: the main tank on
    // (-0.21, -14.87) after its ice or (0, -15.9), the off tank on (8.0, 11.1), the first water's healer 4.3 y east of
    // the main tank, the second water's carrier on B, the other healer on B + (-2.9, 3.3), R1 on
    // B + (1.6, 3.9) and R2 on whichever of the two its carrier leaves, M1 on (-0.56, -3.95) and M2 on (-2.11, -2.04), each
    // moved straight away from where the ice landed to 10.85 y when nearer; each pass-two copy within 0.6 s of the seconds
    // its pair's second pass leaves.
    [TestCaseSource(nameof(EachPairWithEachIceTank))]
    public void ARunFromMissileCommandStandsAsTheVerdictPartWillHaveToStartIt(MissileCommandRoll roll, PartyRole player)
    {
        var seed = Random.Shared.Next();
        TeaP2BjccSnapshot? read = null;
        float? gaolStoodAt = null, tornadoLeftAt = null, grownIceLeftAt = null;
        Vector2? tornadoStoodOn = null;
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = 24.0f,
            Overrides = o =>
            {
                var overrides = (TeaP2BjccStateOverrides)o;
                roll.Stage.Pin(overrides);
                overrides.Parts = (TeaP2BjccPart.MissileCommand, TeaP2BjccPart.Verdict);
            },
            Probe = p =>
            {
                var fight = Stage.Fight(p);
                if (gaolStoodAt is null && fight.Gaol.StandsOn is not null) gaolStoodAt = p.Time;
                if (fight.Tornadoes.FirstOrDefault() is { } tornado)
                {
                    tornadoStoodOn ??= Stage.Flat(tornado.Centre);
                    if (tornadoLeftAt is null && tornado.Gone) tornadoLeftAt = p.Time;
                }
                if (read is not null && grownIceLeftAt is null && !fight.Ice.GrownStands) grownIceLeftAt = p.Time;
                if (!p.Crossed(TheEndIsRead)) return;
                read = TeaP2BjccSnapshot.Of(p);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(read, Is.Not.Null, "read at 22.85");
        var problems = new List<string>();
        void Near(string what, float? value, float expected, float within)
        {
            if (value is not { } got || MathF.Abs(got - expected) > within) problems.Add($"{what}: {(value is { } v ? F(v) : "none")}, not {F(expected)} within {F(within)}");
        }
        void At(string what, Vector2? value, Vector2 expected, float within)
        {
            if (value is not { } got || Vector2.Distance(got, expected) > within)
                problems.Add($"{what}: on {value}, {(value is { } v ? F(Vector2.Distance(v, expected)) : "-")} y from {expected}");
        }

        var s = read!;
        var tornadoWasOn = tornadoStoodOn ?? Stage.D;
        Near("the gaol standing", gaolStoodAt, 15.5f, 0.05f);
        At("the gaol", s.Gaol, tornadoWasOn, 0.05f);
        Near("the tornado leaving", tornadoLeftAt, 16.5f, 0.05f);
        if (s.Tornadoes.Count != 0) problems.Add($"{s.Tornadoes.Count} tornadoes standing");
        var drop = Off(tornadoWasOn, 8.8f, roll.IceOn == MainTank ? 22f : 173f);
        At("where the ice landed", s.Ice?.LandedOn, drop, 0.2f);
        if (s.Ice is not { Small: false, Grown: true }) problems.Add($"the ice: {s.Ice}, not the grown puddle alone");
        Near("the grown ice leaving, from the read", grownIceLeftAt - TheEndIsRead, 23.8f - TheEndIsRead, 0.05f);

        var group = roll.NisiOnSupports ? TeaP2BjccState.Supports : TeaP2BjccState.DamageDealers;
        var colours = roll.Stage.Nisi.ToDictionary(nisi => nisi.Seat, nisi => nisi.Colour);
        foreach (var seat in PerRole.All)
        {
            if (!group.Contains(seat))
            {
                if (s.Nisi.ContainsKey(seat)) problems.Add($"{seat}, of the group the first pass copied to, still holds {s.Nisi[seat].Colour}");
                continue;
            }
            var damageDealer = TeaP2BjccPlan.DamageDealers.Contains(seat) ? seat : TeaP2BjccPlan.DamageDealers.Single(each => TeaP2BjccPlan.PassPartner(each) == seat);
            if (!s.Nisi.TryGetValue(seat, out var nisi)) problems.Add($"{seat} holds no Nisi");
            else if (nisi.Colour != colours[seat]) problems.Add($"{seat} holds {nisi.Colour}, not its own {colours[seat]}");
            else Near($"{seat}'s copy's seconds at the part's end", nisi.SecondsLeft - (MissileCommandEnds - TheEndIsRead), ThePassTwoCopysSecondsAtTheEnd(damageDealer, roll.IceOn), 0.6f);
        }

        // On the part's clock the first water and lightning went off at -2.3: the debuffs moved 0.67 s on for 29 s, and each
        // Resistance Down landed 0.625 s on for 31 s.
        var firstWater = roll.Water;
        var other = firstWater == RegenHealer ? ShieldHealer : RegenHealer;
        var carrier = roll.Stage.SecondWater;
        const float wentOff = -2.3f;
        foreach (var (element, seat) in new[] { (TeaP2Element.Water, carrier), (TeaP2Element.Lightning, MainTank) })
        {
            if (!s.Compressed.TryGetValue(element, out var carried) || carried.Seat != seat) problems.Add($"{element} not on {seat}");
            else Near($"{element}'s seconds left", carried.SecondsLeft, wentOff + 0.67f + 29f - TheEndIsRead, 0.05f);
        }
        foreach (var (element, seat) in new[] { (TeaP2Element.Water, firstWater), (TeaP2Element.Lightning, roll.Lightning) })
        {
            if (!s.ResistanceDown.TryGetValue(element, out var carried) || carried.Seat != seat) problems.Add($"{element} Resistance Down not on {seat}");
            else Near($"{element} Resistance Down's seconds left", carried.SecondsLeft, wentOff + 0.625f + 31f - TheEndIsRead, 0.05f);
        }
        if ((s.BruteJustice.Target, s.CruiseChaser.Target) != (MainTank, OffTank)) problems.Add($"the targets: {s.BruteJustice.Target} and {s.CruiseChaser.Target}");

        var bruteJustice = roll.IceOn == MainTank ? BruteJusticeAfterTheMainTanksIce[roll.Axis] : Stage.AtTheFirstWater[roll.Axis].BruteJustice;
        At("Brute Justice", s.BruteJustice.At, bruteJustice, 0.6f);
        At("Cruise Chaser", s.CruiseChaser.At, CruiseChaserAtTheEnd, 0.6f);
        Near("Brute Justice's facing off the main tank", Degrees(BearingOf(s.BruteJustice.Facing), Bearing(s.BruteJustice.At, s.Seats[MainTank])), 0f, 10f);
        Near("Cruise Chaser's facing off the off tank", Degrees(BearingOf(s.CruiseChaser.Facing), Bearing(s.CruiseChaser.At, s.Seats[OffTank])), 0f, 10f);

        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = Stage.MainTanksSpotOnceTheIceIsDown(roll.IceOn), [OffTank] = Stage.OffTanksPassSpot,
            [firstWater] = Stage.BesideTheMainTank(Stage.MainTanksSpotOnceTheIceIsDown(roll.IceOn)), [carrier] = Stage.B,
            [MeleeDpsA] = Stage.MeleeOnesEndClearOf(s.Ice?.LandedOn), [MeleeDpsB] = Stage.MeleeTwosEndClearOf(s.Ice?.LandedOn),
        };
        if (other != carrier) spots[other] = Stage.WestSlot;
        if (carrier != PhysRangedDps) spots[PhysRangedDps] = Stage.EastSlot;
        if (carrier != CasterDps) spots[CasterDps] = carrier == other ? Stage.WestSlot : Stage.EastSlot;
        foreach (var (seat, spot) in spots) At(seat.ToString(), s.Seats[seat], spot, 0.6f);

        TestContext.Out.WriteLine($"Brute Justice on {s.BruteJustice.At} ({F(Vector2.Distance(s.BruteJustice.At, bruteJustice))} from the table), Cruise Chaser on "
                                  + $"{s.CruiseChaser.At} ({F(Vector2.Distance(s.CruiseChaser.At, CruiseChaserAtTheEnd))}); the copies at the end: "
                                  + string.Join(", ", s.Nisi.Select(pair => $"{pair.Key} {F(pair.Value.SecondsLeft - (MissileCommandEnds - TheEndIsRead))}"))
                                  + "; off their spots: " + string.Join(", ", spots.Select(pair => $"{pair.Key} {F(Vector2.Distance(s.Seats[pair.Key], pair.Value))}")));
        Assert.That(problems, Is.Empty, () => $"{roll}, player {player}, seed {seed}:{Environment.NewLine}{string.Join(Environment.NewLine, problems)}");
    }

    // A start at Missile Command plays what it played as the part was built. Each row was taken from that build, in a real
    // run of the seed, read at 22.85 (K 76.35), before the Verdict part's first move: the part's two rolls, the run's own
    // stream by its next draw, the jitter stream's next draw and where five seats stand. A change meant to alter the part
    // has to retake the rows.
    [TestCase(1, "OT M1,M2", 248668, 63734, "0.000 -15.900; 8.015 11.220; 4.316 -16.025; -1.983 -1.987; 10.137 -5.276")]
    [TestCase(2, "OT M2,R1", 771093, 702897, "0.000 -15.900; 8.135 11.163; 13.038 -8.692; -2.074 -2.290; 9.724 -5.341")]
    [TestCase(3, "OT M1,R1", 293519, 135264, "0.000 -15.900; 7.885 11.083; 4.378 -15.882; -2.209 -2.316; 12.561 -8.518")]
    [TestCase(7, "MT M1,M2", 383220, 74933, "-0.371 -14.920; 8.094 11.193; 12.835 -8.567; -1.693 -1.493; 9.912 -5.172")]
    [TestCase(1234567, "MT R1,R2", 779105, 634930, "-0.137 -14.910; 7.968 11.054; 12.674 -8.619; -1.856 -1.595; 9.836 -5.020")]
    public void ARunFromMissileCommandPlaysASeedAsItDidWhenThePartWasBuilt(int seed, string theRolls, int theStreamsNextDraw, int theJitterStreamsNextDraw,
        string fiveSeatsStand)
    {
        var (rolls, next, jitter, stand) = ("", -1, -1, "");
        var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            StopAt = TheEndIsRead + 0.1f,
            Overrides = o => ((TeaP2BjccStateOverrides)o).StartFrom = TeaP2BjccPart.MissileCommand,
            Probe = p =>
            {
                if (!p.Crossed(TheEndIsRead)) return;
                var state = Stage.Scenario(p).State!;
                rolls = $"{Short(state.IceOn)} {string.Join(",", state.EnumerationOn.Select(Short))}";
                stand = string.Join("; ", new[] { MainTank, OffTank, RegenHealer, MeleeDpsB, CasterDps }.Select(seat => Stands(p, seat)));
                next = p.World.Rng.Next(1_000_000);
                jitter = p.World.Stream("ai-jitter").Next(1_000_000);
            },
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That((rolls, next, jitter, stand), Is.EqualTo((theRolls, theStreamsNextDraw, theJitterStreamsNextDraw, fiveSeatsStand)),
            $"[TestCase({seed}, \"{rolls}\", {next}, {jitter}, \"{stand}\")]");
    }
}
