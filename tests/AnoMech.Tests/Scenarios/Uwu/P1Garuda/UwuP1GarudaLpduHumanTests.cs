using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P1Garuda;
using Human = AnoMech.Tests.UwuP1GarudaHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat (UwuP1GarudaHuman has how it plays), from the first frame. Run k of
// a case pins the opening song on H1 on even runs and H2 on odd ones, the sisters on a pair that moves on with the seat
// and the run, the human's seat on Suparna's song on run 0 and on Chirada's on run 1 (a non-tank), M1 cleansing first on
// even runs and H1 taking the light on runs 0 and 1; the rest of each roll is the seed's.
//
// Nobody may die where the human plays the strat in any seat, walking or sprinting, on time or up to half a second late,
// and Garuda must wake, fall and leave her light, and it must set off on every step it meant to take.
public class UwuP1GarudaLpduHumanTests
{
    private const int UsualSeeds = 4;
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static IEnumerable<(int Seed, int Run)> Seeds => Enumerable.Range(1, HumanSeeds).Select(i => (37 * i, i - 1));

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    private static IEnumerable<TestCaseData> EverySeatAtEitherPaceOnTimeOrLate()
        => from seat in PerRole.All
           from pace in Enum.GetValues<UwuP1HumanPace>()
           from late in new[] { 0f, 0.25f, 0.5f }
           select new TestCaseData(seat, pace, late).SetName($"{{m}}({seat}, {pace}, {Secs(late)}s late)");

    [TestCaseSource(nameof(EverySeatAtEitherPaceOnTimeOrLate))]
    public void AHumanPlayingGarudaLosesNobody(PartyRole seat, UwuP1HumanPace pace, float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in Seeds)
        {
            var (run, human) = Human.Play(new UwuP1GarudaHumanPlay(seat, pace, late), seed, o => Pin(o, k, seat));
            runs.Add($"seed {seed}, {seat} {pace} {Secs(late)}s late, {Describe(k, seat)}", run, Faults(run, human));
        }

        runs.AssertNoneLostBut();
    }

    // The melee it falls to never steps into the bubble, so Garuda takes three charges of four and stays asleep: the run
    // fails as her woken moves would begin, and nobody dies.
    [Test]
    public void AMeleeThatNeverStepsIntoTheBubbleLeavesGarudaAsleepAndFails([Values(PartyRole.MeleeDpsA, PartyRole.MeleeDpsB)] PartyRole seat)
    {
        var problems = new List<string>();
        foreach (var (seed, k) in Seeds)
        {
            var cleansesFirst = k % 2 == 0 ? PartyRole.MeleeDpsA : PartyRole.MeleeDpsB;
            var itsBeat = seat == cleansesFirst ? TheFirstCleanse : TheSecondCleanse;
            var play = new UwuP1GarudaHumanPlay(seat, UwuP1HumanPace.Walk, 0f) { Skips = new HashSet<float> { itsBeat } };
            var (run, _) = Human.Play(play, seed, o => Pin(o, k, seat), mayLose: true);
            var context = $"seed {seed}, {seat}, {Describe(k, seat)}";
            if (run.Failure is not null || run.Deaths.Count > 0) problems.Add($"{context}: {run}");
            else if (run.MechanicFailures is not [{ } failure] || MathF.Abs(failure.Time - GarudaStaysAsleep) > 0.1f)
                problems.Add($"{context}: not one failure at {Secs(GarudaStaysAsleep)}: {run}");
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    private const float TheFirstCleanse = 58.0f;
    private const float TheSecondCleanse = 61.6f;
    private const float GarudaStaysAsleep = 137.0f;

    private static readonly UwuP1SisterPair[] Pairs = Enum.GetValues<UwuP1SisterPair>();

    private static void Pin(UwuP1GarudaStateOverrides o, int run, PartyRole seat)
    {
        o.MistralSongHealer = run % 2 == 0 ? UwuP1Healer.H1 : UwuP1Healer.H2;
        o.Sisters = Pairs[(run + (int)seat) % Pairs.Length];
        o.CleansesFirst = run % 2 == 0 ? UwuP1Melee.M1 : UwuP1Melee.M2;
        o.TakesTheLight = run / 2 % 2 == 0 ? UwuP1Healer.H1 : UwuP1Healer.H2;
        if (run < 2 && !seat.IsTank())
        {
            var other = PerRole.All.First(role => !role.IsTank() && role != seat);
            o.SistersSongTargetsPin = run == 0 ? [seat, other] : [other, seat];
        }
    }

    private static string Describe(int run, PartyRole seat)
        => $"song on {(run % 2 == 0 ? "H1" : "H2")}, sisters {Pairs[(run + (int)seat) % Pairs.Length]}, "
           + $"{(run % 2 == 0 ? "M1" : "M2")} cleansing first, light on {(run / 2 % 2 == 0 ? "H1" : "H2")}"
           + (run < 2 && !seat.IsTank() ? $", its seat on {(run == 0 ? "Suparna" : "Chirada")}'s song" : "");

    // A human that lived must have set off on every step it meant to take.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human)
    {
        if (run.Deaths.Any(death => death.Role == human.Seat)) yield break;
        foreach (var step in human.StepsNeverTaken) yield return $"the human never took its step at {step}";
    }
}
