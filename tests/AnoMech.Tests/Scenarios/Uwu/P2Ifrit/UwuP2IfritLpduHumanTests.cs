using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P2Ifrit;
using Human = AnoMech.Tests.UwuP2IfritHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat (UwuP2IfritHuman has how it plays), from the first frame. Run k of a
// case pins Ifrit's opening dash and the nails' layout turning on with the seat and the run, the first Searing Wind on H1
// on even runs and H2 on odd ones, the second on H1 on runs 0 and 1, R1 baiting from the south-east on runs 0 and 1, the
// blue Ifrit moving on with the seat and the run, and a non-healer human's seat on the first Flaming Crush on run 0 and on
// the second on run 1; the rest of each roll is the seed's.
//
// Nobody may die where the human plays the strat in any seat, walking or sprinting, on time or up to half a second late,
// Ifrit must wake, and the human must set off on every step it meant to take.
public class UwuP2IfritLpduHumanTests
{
    private const int UsualSeeds = 4;
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static IEnumerable<(int Seed, int Run)> Seeds => Enumerable.Range(1, HumanSeeds).Select(i => (41 * i, i - 1));

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    private static IEnumerable<TestCaseData> EverySeatAtEitherPaceOnTimeOrLate()
        => from seat in PerRole.All
           from pace in Enum.GetValues<UwuP2HumanPace>()
           from late in new[] { 0f, 0.25f, 0.5f }
           select new TestCaseData(seat, pace, late).SetName($"{{m}}({seat}, {pace}, {Secs(late)}s late)");

    [TestCaseSource(nameof(EverySeatAtEitherPaceOnTimeOrLate))]
    public void AHumanPlayingIfritLosesNobody(PartyRole seat, UwuP2HumanPace pace, float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in Seeds)
        {
            var (run, human) = Human.Play(new UwuP2IfritHumanPlay(seat, pace, late), seed, o => Pin(o, k, seat));
            runs.Add($"seed {seed}, {seat} {pace} {Secs(late)}s late, {Describe(k, seat)}", run, Faults(run, human));
        }

        runs.AssertNoneLostBut();
    }

    private static readonly PartyRole[] NonHealers = PerRole.All.Where(seat => seat is not (PartyRole.RegenHealer or PartyRole.ShieldHealer)).ToArray();

    private static void Pin(UwuP2IfritStateOverrides o, int run, PartyRole seat)
    {
        o.OpeningDash = (UwuP2Cardinal)((run + (int)seat) % 4);
        o.Nails = (UwuP2Nails)((run + 2 * (int)seat) % 4);
        o.FirstSearingWind = run % 2 == 0 ? UwuP2Healer.H1 : UwuP2Healer.H2;
        o.SecondSearingWindPin = run / 2 % 2 == 0 ? UwuP2Healer.H1 : UwuP2Healer.H2;
        o.EruptionSides = run / 2 % 2 == 0 ? UwuP2RangedSide.R1SouthEast : UwuP2RangedSide.R1SouthWest;
        o.BlueDash = (run + 3 * (int)seat) % 4;
        if (run < 2 && NonHealers.Contains(seat))
        {
            var other = NonHealers.First(role => role != seat);
            o.FlamingCrushTargetsPin = run == 0 ? [seat, other] : [other, seat];
        }
    }

    private static string Describe(int run, PartyRole seat)
        => $"dash from {(UwuP2Cardinal)((run + (int)seat) % 4)}, nails {(UwuP2Nails)((run + 2 * (int)seat) % 4)}, "
           + $"first wind on {(run % 2 == 0 ? "H1" : "H2")}, second on {(run / 2 % 2 == 0 ? "H1" : "H2")}, "
           + $"R1 {(run / 2 % 2 == 0 ? "south-east" : "south-west")}, blue dash {(run + 3 * (int)seat) % 4 + 1}"
           + (run < 2 && NonHealers.Contains(seat) ? $", its seat on the {(run == 0 ? "first" : "second")} Flaming Crush" : "");

    // A human that lived must have set off on every step it meant to take.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human)
    {
        if (run.Deaths.Any(death => death.Role == human.Seat)) yield break;
        foreach (var step in human.StepsNeverTaken) yield return $"the human never took its step at {step}";
    }
}
