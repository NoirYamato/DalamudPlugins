using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tfv;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tfv.TfvConstants;
using static AnoMech.Tests.TfvScenarioTests;

namespace AnoMech.Tests;

// What the strat does with a part of the fight that hangs on what came before it, or that a clean run alone wouldn't tell
// apart from another way through.
public partial class TfvPartyFinderAiTests
{
    // Tank and melee, healer and ranged, or one of each at the third: always a light and a dark one close by, and the two pairs
    // well apart.
    [Test]
    public void TheRingsMeetInTwoPairs()
    {
        List<string> wrong = [];
        Play(null, Random.Shared.Next(), stopAt: 433.3f, probe: p =>
        {
            for (var time = 0; time < 4; time++)
            {
                if (!p.Crossed(new[] { 36.95f, 209.50f, 305.75f, 427.95f }[time] + TfvRings.GoOffAfter - 0.1f)) continue;
                var apart = Seats.SelectMany((one, i) => Seats.Skip(i + 1).Select(other => Vector2.Distance(At(p, one), At(p, other)))).Order().ToList();
                if (apart[1] > 1.7f || apart[2] < 2.2f) wrong.Add($"set {time + 1}: {string.Join(" ", apart.Select(far => far.ToString("F1")))}");
            }
        });
        Assert.That(wrong, Is.Empty);
    }

    // The tank and the melee touch rings under the last Spinelash's line, wherever in it the human melee stands.
    [Test]
    public void ThePairsMeetInTheLastLineWhereverAHumanStands([Values(MainTank, MeleeDpsA)] PartyRole human, [Values(-4f, -2f, -1f, 0.5f)] float z)
        => Beside(human, TfvPart.SecondTowers, 421.9f, 433.8f, _ => new(0f, z), pins: o => o.ThirdSpinelash = RegenHealer);

    // The first line taken in the middle or in the east, the human after that where the bots take it: each line finds a window
    // that is whole.
    [Test]
    public void EveryLineFindsAWholeWindowWhereverTheFirstWasTaken([ValueSource(nameof(Seats))] PartyRole human, [Values(1, 2)] int first)
    {
        var marked = human == RegenHealer ? MeleeDpsA : RegenHealer;
        var leads = human == MainTank ? MeleeDpsA : MainTank;
        var stands = human switch { MainTank => -4f, MeleeDpsA => 0.2f, RegenHealer => 1.6f, _ => 2.6f };
        List<int> broken = [];
        Beside(human, TfvPart.SearingChains, 79.7f, 433.8f, p => State(p).Fight.Now switch
        {
            < 94.5f => new((first - 1) * 13.6f, stands),
            > 262f and < 270f or > 424f => new(At(p, leads).X, State(p).Fight.Now > 424f && human == MeleeDpsA ? At(p, MainTank).Y + 1f : At(p, human).Y),
            _ => null,
        }, look: p =>
        {
            if (IsAfter(p, 79.7f)) DebugBotControl.Enabled = State(p).Fight.Now is > 94.5f and < 262f or > 270f and < 424f;
            broken = [.. Enumerable.Range(0, 3).Where(State(p).Fight.Spinelash.IsBroken)];
        }, pins: o => o.FirstSpinelash = o.SecondSpinelash = o.ThirdSpinelash = marked);
        Assert.That(broken, Is.EqualTo(new[] { 0, 1, 2 }));
    }

    // With the middle unsafe each goes to the side its tower is on, with the sides unsafe all stay in the middle.
    [Test]
    public void TheThirdComboIsLeftTowardTheTowers([Values(TfvBlade.MiddleSecond, TfvBlade.SidesSecond)] TfvBlade blade)
    {
        Dictionary<PartyRole, float> stood = [];
        Play(TfvPart.SecondTowers, Random.Shared.Next(), o => o.ThirdBlade = blade, stopAt: 9f, probe: p =>
        {
            if (p.Crossed(403f - 395.5f)) stood = Seats.ToDictionary(role => role, role => At(p, role).X);
        });
        foreach (var (role, x) in stood)
            if (blade == TfvBlade.SidesSecond) Assert.That(MathF.Abs(x), Is.LessThan(5f), $"{role}");
            else Assert.That(x * (role is MainTank or PhysRangedDps ? -1f : 1f), Is.GreaterThan(6f), $"{role}");
    }

    // The three of them in one: smaller in the middle, gone in the north-east.
    [Test]
    public void TheTripleMergeShrinksInTheMiddleAndBurstsInTheNorthEast()
    {
        (float At, Vector2 In)? shrinks = null;
        (float At, Vector2 In) last = default;
        var was = 0;
        Play(TfvPart.FeveredFlame, Random.Shared.Next(), o => o.FlamePlan = TfvFlamePlan.TripleMerge, stopAt: 40f, probe: p =>
        {
            if (State(p).Fight.Flames.Up.OrderByDescending(flame => flame.Size).FirstOrDefault() is not { } largest) return;
            if (was == TfvFlames.Largest && largest.Size < was) shrinks ??= (State(p).Fight.Now, largest.At);
            (was, last) = (largest.Size, (State(p).Fight.Now, largest.At));
        });
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(shrinks!.Value.In, TfvPuddle.LightMiddle.At), Is.LessThan(2.6f));
            Assert.That(shrinks.Value.At, Is.EqualTo(383.8f).Within(2f));
            Assert.That(Vector2.Distance(last.In, TfvPuddle.LightNorth.At), Is.LessThan(2.6f));
            Assert.That(last.At, Is.EqualTo(389f).Within(2.5f));
        });
    }

    // The last Flameborn is held where it is, so that it bursts after the third combo has begun.
    [Test]
    public void ALateFlamebornStillLeavesTimeForLight([Values] TfvFlamePlan plan)
    {
        TfvFlame? last = null;
        var goesOffAt = 0f;
        Play(TfvPart.FeveredFlame, Random.Shared.Next(), o => o.FlamePlan = plan, stopAt: 82f, probe: p =>
        {
            var up = State(p).Fight.Flames.Up;
            if (last is null && IsAfter(p, 380f) && up is [{ Size: 1 } one]) (last = one).StandsUntil = 393f;
            if (up.Count > 0) goesOffAt = State(p).Fight.Now;
        });
        Assert.That(goesOffAt, Is.InRange(393f, 402f));
    }

    [Test]
    public void AStartAtTheSecondTowersStandsInTheMiddle() => Play(TfvPart.SecondTowers, Random.Shared.Next(), stopAt: 1f, probe: p =>
    {
        foreach (var role in Seats) Assert.That(At(p, role).Length(), Is.LessThan(4f), $"{role} at {p.Time:F1}");
    });

    // Whoever has just been handed the sin has to be rid of its Doom, on a start of a moment after it too.
    [Test]
    public void AStartWithTheSinJustHandedOnHasItsDoom()
    {
        List<float> doom = [];
        Play(TfvPart.BoundsWithChains, Random.Shared.Next(), stopAt: 4f, probe: p =>
        {
            if (p.Crossed(0.25f)) doom = [.. Seats.SelectMany(role => p.Member(role)!.ActiveStatusSnapshot).Where(status => status.StatusId == StatusId.Doom).Select(status => status.RemainingTime)];
        });
        Assert.That(doom, Has.Count.EqualTo(1));
        Assert.That(doom[0], Is.EqualTo(3.5f).Within(0.2f));
    }
}
