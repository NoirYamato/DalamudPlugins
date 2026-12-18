using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Scenarios.Tea.TeaP4Constants;
using static AnoMech.Tests.TeaP4PerfectAlexanderFinalWordLpduAiTests;
using Stage = AnoMech.Tests.TeaP4PerfectAlexanderStage;

namespace AnoMech.Tests;

// The Judgment part (t = P - 206.8): Ordained Capital Punishment 4.69 and Punishment 11.89 on the off tank under its
// invulnerability, the main tank Provoking after; Almighty Judgment 24.06, its waves telegraphed 6.12, 8.09 and 10.10 s
// into its bar and going off 14.13, 16.14 and 18.15 s in, each on its own squares of the 5 x 5 grid; Irresistible Grace
// 14.19 s into it, shared at its target; the second busters 50.38 and 57.58 on the main tank under its invulnerability,
// the off tank Provoking after; the second Judgment 69.83 and its Grace. The Prison part (t = P - 303.59): Temporal
// Interference 2.0, the jails ready 7.01, Temporal Prison 10.14 for its whole 41.7 s bar, one jail lighting every 5 s from
// 12.02, clockwise from the north-east round to the north, each shutting 8 s after it lights on whoever stands in it, the
// eighth at 53.40, as the enrage lands, and the run's end at 65.5 with the party jailed.
public class TeaP4PerfectAlexanderJudgmentTests
{
    private const float AJudgment = 24.06f;
    private const float TemporalPrison = 10.14f;
    private const float TheFirstJailLights = TemporalPrison + 1.88f;
    private const float TheFirstJailShuts = TheFirstJailLights + 8.0f;
    private const float TheLastJailShuts = TemporalPrison + 43.26f;
    private const float ThePrisonEnds = 65.5f;

    private static Stage AtJudgment(int first, int second, params PartyRole[] grace)
        => new() { First = Judgment, Last = Judgment, FirstWaves = [first, second], GraceTargets = grace.Length > 0 ? grace : [PhysRangedDps, RegenHealer] };

    [Test]
    public void TheThreeWavesCoverTheGridOnceAndNoSquareOfOneLiesInAnothersCircle()
    {
        var squares = Enumerable.Range(0, 3).SelectMany(wave => TeaP4Judgment.Squares(wave).Select(square => (wave, square))).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(squares.Select(s => s.square).Distinct().Count(), Is.EqualTo(25));
            foreach (var (wave, square) in squares)
                foreach (var other in squares.Where(other => other.wave != wave))
                    Assert.That(Vector2.Distance(square, other.square), Is.GreaterThan(P4Geometry.AlmightyJudgmentRadius), $"{square} and {other.square}");
        });
    }

    [Test]
    public void WithBotsAloneBothJudgmentsAndTheBustersAreCleared([Values(0, 1, 2)] int first, [Values(0, 1, 2)] int second)
    {
        var seed = Random.Shared.Next();
        var run = Play(AtJudgment(first, second), MeleeDpsA, seed);

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
    }

    // The box strat's 3-to-1 dodge: start on the third wave's square beside the first wave's, from the south side.
    [TestCase(0, 8f, 8f, 0f, 8f)]
    [TestCase(1, 0f, 8f, 0f, 0f)]
    [TestCase(2, 8f, 0f, 8f, 8f)]
    public void EachJudgmentIsDodgedFromTheThirdWaveOntoTheFirstInTheBox(int first, float startX, float startZ, float endX, float endZ)
    {
        var (stack, start) = TeaP4PerfectAlexanderLpduAi.TheJudgmentsSquares(first);

        Assert.Multiple(() =>
        {
            Assert.That(start, Is.EqualTo(new Vector2(startX, startZ)));
            Assert.That(stack, Is.EqualTo(new Vector2(endX, endZ)));
            Assert.That(TeaP4Judgment.Squares((first + 2) % 3), Has.Some.EqualTo(start));
            Assert.That(TeaP4Judgment.Squares(first), Has.Some.EqualTo(stack));
        });
    }

    [Test]
    public void TheBotsWaitOnTheStartAsTheFirstWaveGoesOffAndStackOnItsSquareForTheGrace([Values(0, 1, 2)] int first)
    {
        var seed = Random.Shared.Next();
        var (stack, start) = TeaP4PerfectAlexanderLpduAi.TheJudgmentsSquares(first);
        float? beforeTheFirstTelegraph = null, asTheFirstGoesOff = null, asTheThirdGoesOff = null;
        var run = Play(AtJudgment(first, first), MeleeDpsA, seed, stopAt: AJudgment + 20f, probe: p =>
        {
            float Farthest(Vector2 square) => PerRole.All.Where(seat => p.Member(seat) is not null).Max(seat => Vector2.Distance(At(p, seat), square));
            if (p.Crossed(AJudgment + P4Duration.AlmightyJudgmentTelegraphs[0])) beforeTheFirstTelegraph = Farthest(start);
            if (p.Crossed(AJudgment + P4Duration.AlmightyJudgmentGoesOff[0] - 0.02f)) asTheFirstGoesOff = Farthest(start);
            if (p.Crossed(AJudgment + P4Duration.AlmightyJudgmentGoesOff[2] - 0.02f)) asTheThirdGoesOff = Farthest(stack);
        });

        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
            Assert.That(beforeTheFirstTelegraph, Is.GreaterThan(5f), $"the main tank walks to the start only once the first telegraph shows; seed {seed}");
            Assert.That(asTheFirstGoesOff, Is.LessThan(1f), $"seed {seed}");
            Assert.That(asTheThirdGoesOff, Is.LessThan(1f), $"seed {seed}");
        });
    }

    [Test]
    public void AHumanLeftOnTheUptimeLayoutIsCaughtByAJudgment([Values(0, 1, 2)] int first)
    {
        var seed = Random.Shared.Next();
        var run = Play(AtJudgment(first, first), MeleeDpsA, seed, stopAt: AJudgment + 20f,
            takeovers: new Takeover(0.06f, Stage.UptimeLayout[MeleeDpsA]));

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MeleeDpsA }), $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(run.Deaths[0].Cause, Does.Contain(TeaP4Judgment.CaughtInAlmightyJudgment), $"seed {seed}");
    }

    [Test]
    public void AGraceTargetAwayFromTheStackDiesWithNobodyElse([Values(0, 1, 2)] int first)
    {
        var seed = Random.Shared.Next();
        var (stack, start) = TeaP4PerfectAlexanderLpduAi.TheJudgmentsSquares(first);
        var alone = TeaP4Judgment.Squares(first).First(square => square.Length() < 19f && Vector2.Distance(square, stack) > P4Geometry.GraceRadius + 1f);
        var run = Play(AtJudgment(first, first, PhysRangedDps), PhysRangedDps, seed, stopAt: AJudgment + 22f,
            takeovers: [new Takeover(0.06f, Stage.UptimeLayout[PhysRangedDps]), new Takeover(AJudgment + 0.5f, start), new Takeover(AJudgment + 14.3f, alone)]);

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { PhysRangedDps }), $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(run.Deaths[0].Cause, Does.Contain(TeaP4Judgment.TooFewInGrace), $"seed {seed}");
    }

    [Test]
    public void AGraceTargetThatStandsWhereTheBotsStandLives([Values(0, 1, 2)] int first)
    {
        var seed = Random.Shared.Next();
        var (stack, start) = TeaP4PerfectAlexanderLpduAi.TheJudgmentsSquares(first);
        var run = Play(AtJudgment(first, first, PhysRangedDps), PhysRangedDps, seed, stopAt: AJudgment + 22f,
            takeovers: [new Takeover(0.06f, Stage.UptimeLayout[PhysRangedDps]), new Takeover(AJudgment + 0.5f, start), new Takeover(AJudgment + 14.3f, stack)]);

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
    }

    // Slot 6 turns 0.58 s ahead of the second Judgment's bar, as on the clear, and holds through the prison: he never
    // falls, so nothing turns it back.
    [Test]
    public void SlotSixTurnsAheadOfTheSecondJudgmentAndHoldsThroughThePrison()
    {
        var seed = Random.Shared.Next();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = Play(new Stage { First = Judgment, Last = Prison }, MeleeDpsA, seed, probe: p => rows = p.Fake.Timeline.Rows);
        var slotSix = SlotSix(rows).Where(row => row.At > 1f).ToList();

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(slotSix.Select(row => row.Flags), Is.EqualTo(new[] { "0x20001" }), $"seed {seed}");
        Assert.That(slotSix[0].At, Is.InRange(69.25f, 69.3f), "ahead of the second Judgment");
    }

    // A start at the Prison finds slot 6 as the second Judgment left it, and nothing turns it back.
    [Test]
    public void APrisonStartFindsSlotSixTurnedAndItHolds()
    {
        var seed = Random.Shared.Next();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = Play(new Stage { First = Prison, Last = Prison }, MeleeDpsA, seed, probe: p => rows = p.Fake.Timeline.Rows);
        var slotSix = SlotSix(rows);

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(slotSix.Where(row => row.At <= 1f).Select(row => row.Flags).LastOrDefault(), Is.EqualTo("0x20001"), $"seed {seed}");
        Assert.That(slotSix.Where(row => row.At > 1f), Is.Empty, $"seed {seed}");
    }

    private static List<(float At, string Flags)> SlotSix(IReadOnlyList<Dictionary<string, string>> rows)
        => rows.Where(row => row["kind"] == "map_effect" && row["id"] == "6")
               .Select(row => (At: Float(row["t"]), Flags: row["detail"].Split(' ').Single(field => field.StartsWith("flags=", StringComparison.Ordinal))[6..]))
               .ToList();

    // The enrage to its end: each seat walks into its jail as it lights, in the plan's order, and each jail shuts on it,
    // the eighth as the enrage lands, nobody dying of it; his whole bar, and the run ending with the party jailed and him
    // standing.
    [Test]
    public void EachJailShutsOnTheSeatThePlanSendsIntoItAndTheLastAsTheEnrageLands()
    {
        var seed = Random.Shared.Next();
        var stage = new Stage { First = Prison, Last = Prison };
        var jailedAfter = new List<PartyRole>?[8];
        List<PartyRole>? beforeTheLast = null;
        var standing = false;
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = Play(stage, MeleeDpsA, seed, probe: p =>
        {
            rows = p.Fake.Timeline.Rows;
            List<PartyRole> Jailed() => PerRole.All.Where(seat => p.Member(seat)!.HasStatus(P4StatusId.TemporalDisplacement)).ToList();
            for (var jail = 0; jail < 8; jail++)
                if (p.Crossed(TheJailShuts(jail) + 0.1f)) jailedAfter[jail] = Jailed();
            if (p.Crossed(TheLastJailShuts - 0.1f)) beforeTheLast = Jailed();
            standing = Stage.Fight(p).Alexander.Enemy is { } alexander && alexander.IsAlive();
        });
        var alexanderRow = rows.First(row => row["kind"] == "spawn" && row["id"] == P4ActorId.PerfectAlexanderBase.ToString())["actor"];
        var bar = rows.Single(row => row["kind"] == "cast" && row["actor"] == alexanderRow && row["id"] == P4ActionId.TemporalPrison.ToString());

        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
            Assert.That(run.Deaths, Is.Empty, $"seed {seed}");
            for (var jail = 0; jail < 8; jail++)
                Assert.That(jailedAfter[jail], Is.EquivalentTo(TeaP4PerfectAlexanderPlan.JailOrder.Take(jail + 1)), $"after jail {jail + 1}, seed {seed}");
            Assert.That(beforeTheLast, Has.Count.EqualTo(7), $"seed {seed}");
            Assert.That(Float(bar["t"]), Is.EqualTo(TemporalPrison).Within(TimelineRun.FrameLate), "the bar from 10.14");
            Assert.That(bar["detail"], Does.StartWith("cast=41.7"), "its whole bar");
            Assert.That(standing, Is.True, "he never falls");
            Assert.That(run.Elapsed, Is.InRange(ThePrisonEnds + 0.9f, ThePrisonEnds + 1.1f), $"a second after the timeline ends with the party jailed, seed {seed}");
        });
    }

    // A jail takes whoever stands in it, not a seat: a human standing in the first jail is taken by it, and the shield
    // healer's bot, walking in behind it, with it.
    [Test]
    public void AJailTakesWhoeverStandsInIt()
    {
        var seed = Random.Shared.Next();
        List<PartyRole>? afterTheFirst = null;
        var run = Play(new Stage { First = Prison, Last = Prison }, MeleeDpsA, seed, probe: p =>
        {
            if (p.Crossed(TheJailShuts(0) + 0.1f))
                afterTheFirst = PerRole.All.Where(seat => p.Member(seat)!.HasStatus(P4StatusId.TemporalDisplacement)).ToList();
        }, stopAt: TheJailShuts(0) + 0.5f, takeovers: new Takeover(0f, P4Geometry.JailSpots[0]));

        Assert.That(run.Deaths, Is.Empty, () => $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(afterTheFirst, Is.EquivalentTo(new[] { ShieldHealer, MeleeDpsA }), $"seed {seed}");
    }

    // A jail that shuts on nobody wipes the party as it shuts: here the north jail, the last, which the main melee, held
    // in the middle, never walks into.
    [Test]
    public void AJailLeftEmptyWipesTheParty()
    {
        var seed = Random.Shared.Next();
        var run = Play(new Stage { First = Prison, Last = Prison }, MeleeDpsA, seed, takeovers: new Takeover(0f, Vector2.Zero));

        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(PerRole.All), () => $"{run}{Environment.NewLine}seed {seed}");
            Assert.That(run.Deaths.Select(death => death.Time), Has.All.EqualTo(TheLastJailShuts).Within(0.1f), run.ToString);
            Assert.That(run.Deaths.Select(death => death.Cause), Has.All.Contains(TeaP4Prison.AJailWasLeftEmpty), run.ToString);
        });
    }

    // The jails light one every 5 s from 12.02 and shut 8 s after, the eighth as the enrage lands, in the order the zone
    // spawns the arena's clocks: from its north-east clock clockwise round to its north one.
    [Test]
    public void TheJailsLightClockwiseFromTheNorthEastRoundToTheNorth()
    {
        var seed = Random.Shared.Next();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = Play(new Stage { First = Prison, Last = Prison }, MeleeDpsA, seed, probe: p => rows = p.Fake.Timeline.Rows);
        var layoutOf = rows.Where(row => row["kind"] == "eobj_spawn" && row["id"] == $"{TeaConstants.ArenaEObjId}")
                           .ToDictionary(row => row["actor"], row => Convert.ToUInt32(row["detail"].Split(' ').Single(field => field.StartsWith("layout=", StringComparison.Ordinal))[7..], 16));
        List<(float At, uint Layout)> Beats(string p) => rows.Where(row => row["kind"] == "ac" && row["id"] == "0x19D" && row["p"] == p)
                                                             .Select(row => (Float(row["t"]), layoutOf[row["actor"]])).ToList();
        var lighting = Beats("0x400,0x840");
        var shut = Beats("0x1000,0x2000");

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        Assert.Multiple(() =>
        {
            Assert.That(lighting.Select(beat => beat.Layout), Is.EqualTo(TheClocksClockwiseFromTheNorthEast), "lighting");
            Assert.That(shut.Select(beat => beat.Layout), Is.EqualTo(TheClocksClockwiseFromTheNorthEast), "shutting");
            Assert.That(lighting.Select(beat => beat.At), Is.EqualTo(Enumerable.Range(0, 8).Select(k => TheFirstJailLights + 5f * k)).Within(TimelineRun.FrameLate));
            Assert.That(shut.Select(beat => beat.At), Is.EqualTo(Enumerable.Range(0, 8).Select(TheJailShuts)).Within(TimelineRun.FrameLate));
        });
    }

    // Each jail's floor spot, 12 y out on its clock's bearing: north-east first, clockwise, the north last.
    [Test]
    public void TheJailsStandOnTheirClocksBearingsFromTheNorthEastRoundToTheNorth()
    {
        Assert.That(P4Geometry.JailSpots.Select(spot => (MathF.Round(spot.X, 2), MathF.Round(spot.Y, 2))), Is.EqualTo(new[]
        {
            (8.49f, -8.49f), (12f, 0f), (8.49f, 8.49f), (0f, 12f), (-8.49f, 8.49f), (-12f, 0f), (-8.49f, -8.49f), (0f, -12f),
        }));
    }

    private static float TheJailShuts(int jail) => jail == 7 ? TheLastJailShuts : TheFirstJailShuts + 5f * jail;

    // The arena's eight clocks by their layouts, as the zone spawns them: north-east first, clockwise, the north last.
    private static readonly uint[] TheClocksClockwiseFromTheNorthEast = [0x7C86C6, 0x7C86C8, 0x7C86C9, 0x7C86CA, 0x7C86CB, 0x7C86CC, 0x7C86CD, 0x7C86CE];

    private static float Float(string value) => float.Parse(value, CultureInfo.InvariantCulture);
}
