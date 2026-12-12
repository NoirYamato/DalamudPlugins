using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P4Ultima;
using NUnit.Framework;
using Human = AnoMech.Tests.UwuP4UltimaHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat (UwuP4UltimaHuman has how it plays), from the first frame, through
// the parts that have moves. Run k of a case pins Predation's layout moving on with the seat and the run: Garuda's
// corner, Ultima's (never Ifrit's), Ifrit's and Titan's cardinal; Annihilation's Titan side, Searing Wind healer and
// orb melee likewise, Suppression's duty (a non-tank's) and lineup, and the roulette's order; the rest of each roll is
// the seed's.
//
// Nobody may die where the human plays the strat in any seat, walking or sprinting, on time or up to half a second late,
// and the human must set off on every step it meant to take.
public class UwuP4UltimaLpduHumanTests
{
    private const int UsualSeeds = 4;
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static IEnumerable<(int Seed, int Run)> Seeds => Enumerable.Range(1, HumanSeeds).Select(i => (47 * i, i - 1));

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    private static IEnumerable<TestCaseData> EverySeatAtEitherPaceOnTimeOrLate()
        => from seat in PerRole.All
           from pace in Enum.GetValues<UwuP4HumanPace>()
           from late in new[] { 0f, 0.25f, 0.5f }
           select new TestCaseData(seat, pace, late).SetName($"{{m}}({seat}, {pace}, {Secs(late)}s late)");

    [TestCaseSource(nameof(EverySeatAtEitherPaceOnTimeOrLate))]
    public void AHumanPlayingUltimaLosesNobody(PartyRole seat, UwuP4HumanPace pace, float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in Seeds)
        {
            var (run, human) = Human.Play(new UwuP4UltimaHumanPlay(seat, pace, late), seed, o => Pin(o, k, seat));
            runs.Add($"seed {seed}, {seat} {pace} {Secs(late)}s late, {Describe(k, seat)}", run, Faults(run, human));
        }

        runs.AssertNoneLostBut();
    }

    [TestCaseSource(nameof(EverySeatAtEitherPaceOnTimeOrLate))]
    public void AHumanPlayingAnnihilationLosesNobody(PartyRole seat, UwuP4HumanPace pace, float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in Seeds)
        {
            var (run, human) = Human.Play(new UwuP4UltimaHumanPlay(seat, pace, late), seed, o => PinAnnihilation(o, k, seat));
            runs.Add($"seed {seed}, {seat} {pace} {Secs(late)}s late, {DescribeAnnihilation(k, seat)}", run, Faults(run, human));
        }

        runs.AssertNoneLostBut();
    }

    [TestCaseSource(nameof(EverySeatAtEitherPaceOnTimeOrLate))]
    public void AHumanPlayingSuppressionLosesNobody(PartyRole seat, UwuP4HumanPace pace, float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in Seeds)
        {
            var (run, human) = Human.Play(new UwuP4UltimaHumanPlay(seat, pace, late), seed, o => PinSuppression(o, k, seat));
            runs.Add($"seed {seed}, {seat} {pace} {Secs(late)}s late, {DescribeSuppression(k, seat)}", run, Faults(run, human));
        }

        runs.AssertNoneLostBut();
    }

    [TestCaseSource(nameof(EverySeatAtEitherPaceOnTimeOrLate))]
    public void AHumanPlayingTheRouletteLosesNobody(PartyRole seat, UwuP4HumanPace pace, float late)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in Seeds)
        {
            var (run, human) = Human.Play(new UwuP4UltimaHumanPlay(seat, pace, late), seed, o => PinRoulette(o, k, seat));
            runs.Add($"seed {seed}, {seat} {pace} {Secs(late)}s late, roulette {RouletteOf(k, seat)}", run, Faults(run, human));
        }

        runs.AssertNoneLostBut();
    }

    private static UwuP4Roulette RouletteOf(int run, PartyRole seat) => (UwuP4Roulette)((run + (int)seat) % 3);

    private static void PinRoulette(UwuP4UltimaStateOverrides o, int run, PartyRole seat)
    {
        o.Parts = (UwuP4Part.AethericBoom, UwuP4Part.AethericBoom);
        o.Roulette = RouletteOf(run, seat);
    }

    private static UwuP4SuppressionDuty Duty(int run, PartyRole seat) => (UwuP4SuppressionDuty)((run + (int)seat) % 4);

    private static UwuP4Lineup LineupOf(int run, PartyRole seat) => (UwuP4Lineup)((run + (int)seat / 2) % 4);

    private static void PinSuppression(UwuP4UltimaStateOverrides o, int run, PartyRole seat)
    {
        o.Parts = (UwuP4Part.Suppression, UwuP4Part.Suppression);
        o.YourSuppressionDuty = Duty(run, seat);
        o.SuppressionLineup = LineupOf(run, seat);
    }

    private static string DescribeSuppression(int run, PartyRole seat) => $"duty {Duty(run, seat)}, lineup {LineupOf(run, seat)}";

    private static UwuP4Side TitanSide(int run, PartyRole seat) => (UwuP4Side)((run + (int)seat) % 2);

    private static UwuP4Healer SearingWind(int run, PartyRole seat) => (UwuP4Healer)((run / 2 + (int)seat) % 2);

    private static UwuP4Melee OrbMelee(int run, PartyRole seat) => (UwuP4Melee)((run + (int)seat / 2) % 2);

    private static void PinAnnihilation(UwuP4UltimaStateOverrides o, int run, PartyRole seat)
    {
        o.Parts = (UwuP4Part.Annihilation, UwuP4Part.Annihilation);
        o.AnnihilationTitan = TitanSide(run, seat);
        o.SearingWind = SearingWind(run, seat);
        o.AnnihilationMelee = OrbMelee(run, seat);
    }

    private static string DescribeAnnihilation(int run, PartyRole seat)
        => $"Titan {TitanSide(run, seat)}, Searing Wind {SearingWind(run, seat)}, orb melee {OrbMelee(run, seat)}";

    private static UwuP4Corner Garuda(int run, PartyRole seat) => (UwuP4Corner)((run + (int)seat) % 4);

    private static UwuP4Corner Ifrit(int run, PartyRole seat) => (UwuP4Corner)((run + 2 * (int)seat) % 4);

    private static UwuP4Corner Ultima(int run, PartyRole seat) => (UwuP4Corner)(((int)Ifrit(run, seat) + 1 + (run + (int)seat) % 3) % 4);

    private static UwuP4Cardinal Titan(int run, PartyRole seat) => (UwuP4Cardinal)((3 * run + (int)seat) % 4);

    private static void Pin(UwuP4UltimaStateOverrides o, int run, PartyRole seat)
    {
        o.Parts = (UwuP4Part.BeyondLimits, UwuP4Part.Predation);
        o.GarudaCorner = Garuda(run, seat);
        o.UltimaCorner = Ultima(run, seat);
        o.IfritCorner = Ifrit(run, seat);
        o.TitanCardinal = Titan(run, seat);
    }

    private static string Describe(int run, PartyRole seat)
        => $"Garuda {Garuda(run, seat)}, Ultima {Ultima(run, seat)}, Ifrit {Ifrit(run, seat)}, Titan {Titan(run, seat)}";

    // A human that lived must have set off on every step it meant to take.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human)
    {
        if (run.Deaths.Any(death => death.Role == human.Seat)) yield break;
        foreach (var step in human.StepsNeverTaken) yield return $"the human never took its step at {step}";
    }
}
