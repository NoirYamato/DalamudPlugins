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
// Interference 2.0, the jails ready 7.01, Temporal Prison 10.14, one jail lighting every 5 s from 12.02 and jailing a
// player 8 s after it lights, healers first, and his fall at 28.24.
public class TeaP4PerfectAlexanderJudgmentTests
{
    private const float AJudgment = 24.06f;
    private const float TheFirstJailShuts = 10.14f + 1.88f + 8.0f;
    private const float TheSecondJailShuts = TheFirstJailShuts + 5.0f;
    private const float HisFall = 28.24f;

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

    // Slot 6 turns 0.58 s ahead of the second Judgment's bar, as on the clear, and his fall puts it back; nothing else
    // touches it.
    [Test]
    public void SlotSixTurnsAheadOfTheSecondJudgmentAndHisFallPutsItBack()
    {
        var seed = Random.Shared.Next();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = Play(new Stage { First = Judgment, Last = Prison }, MeleeDpsA, seed, probe: p => rows = p.Fake.Timeline.Rows);
        var prison = 303.59f - 206.8f;
        var slotSix = rows.Where(row => row["kind"] == "map_effect" && row["id"] == "6")
                          .Select(row => (At: float.Parse(row["t"], CultureInfo.InvariantCulture), Flags: row["detail"].Split(' ').Single(field => field.StartsWith("flags=", StringComparison.Ordinal))[6..]))
                          .Where(row => row.At > 1f).ToList();

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(slotSix.Select(row => row.Flags), Is.EqualTo(new[] { "0x20001", "0x40004" }), $"seed {seed}");
        Assert.That(slotSix[0].At, Is.InRange(69.25f, 69.3f), "ahead of the second Judgment");
        Assert.That(slotSix[1].At, Is.InRange(prison + HisFall + 0.1f, prison + HisFall + 0.15f), "as he falls");
    }

    // A start at the Prison finds slot 6 as the second Judgment left it, and his fall puts it back.
    [Test]
    public void APrisonStartFindsSlotSixTurnedAndHisFallPutsItBack()
    {
        var seed = Random.Shared.Next();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = Play(new Stage { First = Prison, Last = Prison }, MeleeDpsA, seed, probe: p => rows = p.Fake.Timeline.Rows);
        var slotSix = rows.Where(row => row["kind"] == "map_effect" && row["id"] == "6")
                          .Select(row => (At: float.Parse(row["t"], CultureInfo.InvariantCulture), Flags: row["detail"].Split(' ').Single(field => field.StartsWith("flags=", StringComparison.Ordinal))[6..]))
                          .ToList();

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(slotSix.Where(row => row.At <= 1f).Select(row => row.Flags).LastOrDefault(), Is.EqualTo("0x20001"), $"seed {seed}");
        Assert.That(slotSix.Where(row => row.At > 1f).Select(row => row.Flags), Is.EqualTo(new[] { "0x40004" }), $"seed {seed}");
        Assert.That(slotSix.Last().At, Is.InRange(HisFall + 0.1f, HisFall + 0.15f), "as he falls");
    }

    [Test]
    public void ThePrisonJailsBothHealersFirstAndLetsEveryoneGoAsHeFalls()
    {
        var seed = Random.Shared.Next();
        var stage = new Stage { First = Prison, Last = Prison };
        List<PartyRole>? afterOne = null, afterTwo = null, afterHisFall = null;
        var fallen = false;
        var run = Play(stage, MeleeDpsA, seed, probe: p =>
        {
            List<PartyRole> Jailed() => PerRole.All.Where(seat => p.Member(seat)!.HasStatus(P4StatusId.TemporalDisplacement)).ToList();
            if (p.Crossed(TheFirstJailShuts + 0.1f)) afterOne = Jailed();
            if (p.Crossed(TheSecondJailShuts + 0.1f)) afterTwo = Jailed();
            if (p.Crossed(HisFall + 0.1f))
            {
                afterHisFall = Jailed();
                fallen = Stage.Fight(p).Fallen;
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
            Assert.That(afterOne, Has.Count.EqualTo(1).And.One.Matches<PartyRole>(seat => seat is ShieldHealer or RegenHealer), $"seed {seed}");
            Assert.That(afterTwo, Is.EquivalentTo(new[] { ShieldHealer, RegenHealer }), $"seed {seed}");
            Assert.That(afterHisFall, Is.Empty, $"seed {seed}");
            Assert.That(fallen, Is.True, $"seed {seed}");
        });
    }
}
