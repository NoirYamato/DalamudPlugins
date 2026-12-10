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
        var (stack, waiting) = TeaP4PerfectAlexanderLpduAi.TheJudgmentsSquares(first);
        var alone = TeaP4Judgment.Squares(first).First(square => square.Length() < 19f && Vector2.Distance(square, stack) > P4Geometry.GraceRadius + 1f);
        var run = Play(AtJudgment(first, first, PhysRangedDps), PhysRangedDps, seed, stopAt: AJudgment + 22f,
            takeovers: [new Takeover(0.06f, Stage.UptimeLayout[PhysRangedDps]), new Takeover(AJudgment + 0.5f, waiting), new Takeover(AJudgment + 14.3f, alone)]);

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { PhysRangedDps }), $"{run}{Environment.NewLine}seed {seed}");
        Assert.That(run.Deaths[0].Cause, Does.Contain(TeaP4Judgment.TooFewInGrace), $"seed {seed}");
    }

    [Test]
    public void AGraceTargetThatStandsWhereTheBotsStandLives([Values(0, 1, 2)] int first)
    {
        var seed = Random.Shared.Next();
        var (stack, waiting) = TeaP4PerfectAlexanderLpduAi.TheJudgmentsSquares(first);
        var run = Play(AtJudgment(first, first, PhysRangedDps), PhysRangedDps, seed, stopAt: AJudgment + 22f,
            takeovers: [new Takeover(0.06f, Stage.UptimeLayout[PhysRangedDps]), new Takeover(AJudgment + 0.5f, waiting), new Takeover(AJudgment + 14.3f, stack)]);

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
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
