using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using Human = AnoMech.Tests.TeaP3AlexanderPrimeHuman;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat (TeaP3AlexanderPrimeHuman has how it plays): each part from its own
// start with the human there from the first frame, the Stasis on into Inception, and Wormhole on into Judgment with the
// human taking its seat as the Enumeration markers show. Run k of a case pins Temporal Stasis's futures so the human's
// seat holds each of the four on runs 0 to 3, Brute Justice west on even runs, him north for Inception on runs 0 and 1,
// and the human on an orb on runs 1 and 2; the rest of each roll is the seed's.
//
// Nobody may die where the human plays the strat in any seat, walking or sprinting, on time or up to half a second late,
// and it must set off on every step it meant to take. The cases a rule of the fight kills are each their own test and say
// who dies.
public class TeaP3AlexanderPrimeLpduHumanTests
{
    // HumanSeeds asks for more, as SunnySeeds does for the soak.
    private const int UsualSeeds = 4;
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", UsualSeeds);
    private static IEnumerable<(int Seed, int Run)> Seeds => Enumerable.Range(1, HumanSeeds).Select(i => (31 * i, i - 1));
    private static IEnumerable<(int Seed, int Run)> HalfTheSeeds => Seeds.Take(Math.Max(2, HumanSeeds / 2));

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    private static IEnumerable<TestCaseData> EverySeatAtEitherPaceOnTimeOrLate(TeaP3AlexanderPrimePart part)
        => from seat in PerRole.All
           from pace in Enum.GetValues<TeaP3HumanPace>()
           from late in new[] { 0f, 0.25f, 0.5f }
           select new TestCaseData(seat, pace, late).SetName($"{{m}}({seat}, {pace}, {Secs(late)}s late)");

    private static IEnumerable<TestCaseData> AtTheStasis() => EverySeatAtEitherPaceOnTimeOrLate(Stasis);
    private static IEnumerable<TestCaseData> AtInception() => EverySeatAtEitherPaceOnTimeOrLate(Inception);
    private static IEnumerable<TestCaseData> AtJudgment() => EverySeatAtEitherPaceOnTimeOrLate(Judgment);

    // -- Each part from its own start --

    [TestCaseSource(nameof(AtTheStasis))]
    public void AHumanPlayingTheStasisLosesNobody(PartyRole seat, TeaP3HumanPace pace, float late)
        => NobodyDies(new TeaP3AlexanderPrimeHumanPlay(seat, pace, late), Stasis, Stasis, Seeds);

    [TestCaseSource(nameof(AtInception))]
    public void AHumanPlayingInceptionLosesNobody(PartyRole seat, TeaP3HumanPace pace, float late)
        => NobodyDies(new TeaP3AlexanderPrimeHumanPlay(seat, pace, late), Inception, Inception, Seeds);

    [TestCaseSource(nameof(AtJudgment))]
    public void AHumanPlayingJudgmentLosesNobody(PartyRole seat, TeaP3HumanPace pace, float late)
        => NobodyDies(new TeaP3AlexanderPrimeHumanPlay(seat, pace, late), Judgment, Judgment, Seeds);

    // -- Across the parts --

    // Walking, a quarter second late.
    [Test]
    public void AHumanPlayingTheStasisOnIntoInceptionLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
        => NobodyDies(new TeaP3AlexanderPrimeHumanPlay(seat, TeaP3HumanPace.Walk, 0.25f), Stasis, Inception, Seeds);

    [Test]
    public void AHumanTakingItsSeatAsTheEnumerationMarkersShowPlaysOnThroughJudgment(
        [ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] TeaP3HumanPace pace)
        => NobodyDies(new TeaP3AlexanderPrimeHumanPlay(seat, pace, 0.25f) { TakesOverAt = Human.EnumerationMarkersShow(new TeaP3AlexanderPrimeParts(Wormhole, Judgment)) },
            Wormhole, Judgment, Seeds);

    // The whole run, the bots playing the human's seat until the Enumeration markers show.
    [Test]
    public void AWholeRunWithAHumanFromTheEnumerationMarkersLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat)
        => NobodyDies(new TeaP3AlexanderPrimeHumanPlay(seat, TeaP3HumanPace.Walk, 0.25f) { TakesOverAt = Human.EnumerationMarkersShow(new TeaP3AlexanderPrimeParts(Stasis, Judgment)) },
            Stasis, Judgment, HalfTheSeeds);

    // -- Mistakes, each its own test --

    // On each part's own clock, from its own start: when each death shows.
    private const float TheFirstHeatsFirstSpearKills = 35.45f;
    private const float TheCrystalsShatter = 32.90f;
    private const float SolidarityKills = 57.88f;
    private const float TheSecondHeatsFirstSpearKills = 84.85f;
    private const float AtItsTime = 0.1f;

    [Test]
    public void AMainTankThatNeverPressesItsInvulnerabilityForTheFirstHeatDiesAloneOfItsFirstSpear()
        => Loses(MainTank, Stasis, "its invulnerability for the first Heat", (_, _) => [(MainTank, TeaP3Busters.DivineSpearOnAVulnerable, TheFirstHeatsFirstSpearKills)]);

    [Test]
    public void AnOffTankThatNeverPressesItsInvulnerabilityForTheSecondSpearsDiesAloneOfTheFirst()
        => Loses(OffTank, Inception, "its invulnerability for the second spears", (_, _) => [(OffTank, TeaP3Busters.DivineSpearOnAVulnerable, TheSecondHeatsFirstSpearKills)]);

    // He keeps the main tank, who takes the second Heat and, with no invulnerability of its own, dies of its first spear,
    // with whoever beside it the spear's cone takes in.
    [Test]
    public void AnOffTankThatNeverProvokesForTheSecondHeatLosesTheMainTankToItsFirstSpear()
        => Loses(OffTank, Inception, "its Provoke for the second Heat", (_, _) => [(MainTank, TeaP3Busters.DivineSpearOnAVulnerable, TheSecondHeatsFirstSpearKills)],
            orAlso: (TeaP3Busters.NonTankInDivineSpear, TheSecondHeatsFirstSpearKills));

    // The crystals' blasts, each harder the nearer it goes off, add up past the hit points of a healer left among them.
    [Test]
    public void AHealerOnACrystalThatNeverRunsTowardHimDiesAloneOfTheCrystals([Values(RegenHealer, ShieldHealer)] PartyRole seat)
        => Loses(seat, Inception, "its run toward him", (_, _) => [(seat, TeaP3TrueHeart.ShattersAddedUp, TheCrystalsShatter)]);

    // A tank there lives through them on its own mitigation, which nothing asks of it with "Require tank mitigation" off.
    [Test]
    public void ATankOnACrystalThatNeverRunsTowardHimLosesNobody([Values(MainTank, OffTank)] PartyRole seat)
        => Loses(seat, Inception, "its run toward him", (_, _) => []);

    // Left round the middle as the others take their sides, it takes Plaint of Solidarity alone.
    [Test]
    public void ASharedSentenceThatStaysRoundTheMiddleDiesAloneOfSolidarity()
        => Loses(PhysRangedDps, Inception, "its Sacrament side", (_, _) => [(PhysRangedDps, TeaPlaints.SharedSentenceTooFew, SolidarityKills)]);

    // -- The runs --

    private static void Pin(TeaP3AlexanderPrimeStateOverrides o, int run, PartyRole seat)
    {
        o.StasisDeal = Stage.Rotation(run % 4 + (seat.IsDps() ? 4 : 0));
        o.BruteJusticeOn = run % 2 == 0 ? TeaP3RobotSide.West : TeaP3RobotSide.East;
        o.AlexanderPrimeForInception = run / 2 % 2 == 0 ? TeaP3InceptionSide.North : TeaP3InceptionSide.South;
        o.Plasmasphere.Mine = (run + 1) / 2 % 2 == 1;
    }

    private static string Describe(int run, PartyRole seat)
        => $"its future {Stage.Rotation(run % 4 + (seat.IsDps() ? 4 : 0))[seat]}, Brute Justice {(run % 2 == 0 ? "west" : "east")}, "
           + $"him {(run / 2 % 2 == 0 ? "north" : "south")} for Inception, {((run + 1) / 2 % 2 == 1 ? "an orb" : "a crystal")}";

    private static void NobodyDies(TeaP3AlexanderPrimeHumanPlay play, TeaP3AlexanderPrimePart first, TeaP3AlexanderPrimePart last,
        IEnumerable<(int Seed, int Run)> seeds)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var (seed, k) in seeds)
        {
            var (run, human) = Human.Play(play, seed, first, last, o => Pin(o, k, play.Seat));
            runs.Add($"seed {seed}, {play.Seat} {play.Pace} {Secs(play.Late)}s late, {Describe(k, play.Seat)}", run, Faults(run, human));
        }

        runs.AssertNoneLostBut();
    }

    // Each run, walking on time, loses exactly the deaths `expected` names from the human's seat and the run's index, each
    // of its reason at its time; `orAlso`, a death that comes besides them now and then. Inception's runs keep the stage's
    // pins (the orbs on the damage dealers, Shared Sentence on R1), its side and Sacrament spot by turns.
    private static void Loses(PartyRole seat, TeaP3AlexanderPrimePart part, string skips,
        Func<PartyRole, int, (PartyRole Seat, string Because, float At)[]> expected, (string Because, float At)? orAlso = null)
    {
        var problems = new List<string>();
        var runs = 0;
        foreach (var (seed, k) in Seeds)
        {
            var play = new TeaP3AlexanderPrimeHumanPlay(seat, TeaP3HumanPace.Walk, 0f) { Skips = new HashSet<string> { skips } };
            var (run, _) = Human.Play(play, seed, part, part, o =>
            {
                new Stage { First = part, Last = part, HeNorth = k % 2 == 0, SacramentSpot = k % TeaP3Constants.P3Rules.SacramentSpots }.Pin(o);
                if (part == Stasis) Pin(o, k, seat);
            }, mayLose: true);
            runs++;
            problems.AddRange(Lost(run, expected(seat, k), orAlso).Select(problem => $"seed {seed}, {seat}, run {k}: {problem}"));
        }

        TestContext.Out.WriteLine($"{runs} runs");
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    private static IEnumerable<string> Lost(ScenarioRun run, (PartyRole Seat, string Because, float At)[] deaths, (string Because, float At)? orAlso)
    {
        if (run.Failure is not null)
        {
            yield return run.ToString();
            yield break;
        }
        var named = deaths.Select(death => death.Seat).ToHashSet();
        if (!named.SetEquals(run.Deaths.Select(death => death.Role).Where(named.Contains)) || run.Deaths.Count(death => named.Contains(death.Role)) != named.Count)
        {
            yield return $"not {string.Join(", ", named)} died: {run}";
            yield break;
        }
        foreach (var (seat, because, at) in deaths)
        {
            var death = run.Deaths.Single(d => d.Role == seat);
            if (Why(death) != because || MathF.Abs(death.Time - at) > AtItsTime)
                yield return $"{seat} died at {Secs(death.Time)} of {Why(death)}, not at {Secs(at)} of {because}: {run}";
        }
        foreach (var other in run.Deaths.Where(death => !named.Contains(death.Role)))
            if (orAlso is not { } also || Why(other) != also.Because || MathF.Abs(other.Time - also.At) > AtItsTime)
                yield return $"{other.Role} died too, at {Secs(other.Time)} of {Why(other)}: {run}";
    }

    private static string Why(Death death) => death.Cause[(death.Cause.IndexOf('(') + 1)..^1];

    // A human that lived must have set off on every step it meant to take.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human)
    {
        if (run.Deaths.Any(death => death.Role == human.Seat)) yield break;
        foreach (var step in human.StepsNeverTaken) yield return $"the human never took its step: {step}";
    }
}
