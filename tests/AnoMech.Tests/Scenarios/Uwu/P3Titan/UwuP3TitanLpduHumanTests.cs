using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P3Titan;
using Human = AnoMech.Tests.UwuP3TitanHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat (UwuP3TitanHuman has how it plays), from the first frame. Run k of a
// case pins Titan's first jump moving on with the seat and the run and his second a quarter, a half or three quarters
// on from it, H1's gaol on even runs and H2's on odd ones, the merry-go-round's first bomb moving on with the seat and
// the run, and a human's seat in the gaols on run 0 and out of them on run 1 (never the main tank's); the rest of each
// roll is the seed's.
//
// Nobody may die where the human plays the strat in any seat, walking or sprinting, on time or up to half a second late,
// Titan must wake, and the human must set off on every step it meant to take.
public class UwuP3TitanLpduHumanTests
{
    private const int UsualSeeds = 4;
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static IEnumerable<(int Seed, int Run)> Seeds => Enumerable.Range(1, HumanSeeds).Select(i => (43 * i, i - 1));

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    private static IEnumerable<TestCaseData> EverySeatAtEitherPaceOnTimeOrLate()
        => from seat in PerRole.All
           from pace in Enum.GetValues<UwuP3HumanPace>()
           from late in new[] { 0f, 0.25f, 0.5f }
           select new TestCaseData(seat, pace, late).SetName($"{{m}}({seat}, {pace}, {Secs(late)}s late)");

    [TestCaseSource(nameof(EverySeatAtEitherPaceOnTimeOrLate))]
    public void AHumanPlayingTitanLosesNobody(PartyRole seat, UwuP3HumanPace pace, float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in Seeds)
        {
            var (run, human) = Human.Play(new UwuP3TitanHumanPlay(seat, pace, late), seed, o => Pin(o, k, seat));
            runs.Add($"seed {seed}, {seat} {pace} {Secs(late)}s late, {Describe(k, seat)}", run, Faults(run, human));
        }

        runs.AssertNoneLostBut();
    }

    private static UwuP3Cardinal FirstJump(int run, PartyRole seat) => (UwuP3Cardinal)((run + (int)seat) % 4);

    private static UwuP3Cardinal SecondJump(int run, PartyRole seat)
        => (UwuP3Cardinal)(((int)FirstJump(run, seat) + 1 + (run + 2 * (int)seat) % 3) % 4);

    private static void Pin(UwuP3TitanStateOverrides o, int run, PartyRole seat)
    {
        o.FirstJump = FirstJump(run, seat);
        o.SecondJump = SecondJump(run, seat);
        o.HealerGaol = run % 2 == 0 ? UwuP3Healer.H1 : UwuP3Healer.H2;
        o.FirstMerryGoRoundBombPin = (run + 3 * (int)seat) % 4;
        if (run < 2 && seat != PartyRole.MainTank) o.Gaol.Mine = run == 0;
    }

    private static string Describe(int run, PartyRole seat)
        => $"jumps {FirstJump(run, seat)} then {SecondJump(run, seat)}, {(run % 2 == 0 ? "H1" : "H2")}'s gaol, "
           + $"first bomb {(run + 3 * (int)seat) % 4 + 1}"
           + (run < 2 && seat != PartyRole.MainTank ? $", its seat {(run == 0 ? "in" : "out of")} the gaols" : "");

    // A human that lived must have set off on every step it meant to take.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human)
    {
        if (run.Deaths.Any(death => death.Role == human.Seat)) yield break;
        foreach (var step in human.StepsNeverTaken) yield return $"the human never took its step at {step}";
    }
}
