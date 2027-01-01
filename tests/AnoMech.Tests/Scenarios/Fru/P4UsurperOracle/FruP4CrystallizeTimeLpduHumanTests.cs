using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using Human = AnoMech.Tests.FruP4CrystallizeTimeHuman;

namespace AnoMech.Tests;

// The LPDU strat through Crystallize Time beside a human in the player's seat (FruP4CrystallizeTimeHuman has how it plays),
// holding every debuff, in every corner, the slowed hourglasses on either side, at four frame rates.
public class FruP4CrystallizeTimeLpduHumanTests
{
    private const float RoomBeforeAStrip = 0.45f;
    private static readonly float[] FrameRates = [60f, 144f, 90f, 45f];

    private static IEnumerable<TestCaseData> EveryDebuffInEveryCorner()
        => from debuff in Enum.GetValues<CrystallizeDebuff>()
           from corner in Enum.GetValues<CrystallizeCorner>()
           select new TestCaseData(debuff, corner).SetName($"{{m}}({debuff}, {corner})");

    [TestCaseSource(nameof(EveryDebuffInEveryCorner))]
    public void AHumanPlayingItLosesNobody(CrystallizeDebuff debuff, CrystallizeCorner corner)
        => AssertNone(from play in Plays(debuff, corner, [(0f, 0f), (0.3f, 0f)], takesItsPuddle: true)
                      from fault in Deaths(play).Concat(TightStrips(play))
                      select fault);

    // Whoever holds Wyrmfang and hasn't fetched its puddle yet leaves it on the floor, where the bots have to walk round it.
    [TestCaseSource(nameof(EveryDebuffInEveryCorner))]
    public void AHumanWhoLeavesItsPuddleForLaterLosesNobody(CrystallizeDebuff debuff, CrystallizeCorner corner)
    {
        if (FruP4CrystallizeTimeState.IsRed(debuff)) Assert.Pass("A red one needs no puddle.");
        AssertNone(from play in Plays(debuff, corner, [(0f, 0f), (0.3f, 0f)], takesItsPuddle: false)
                   from fault in Deaths(play).Concat(TightStrips(play))
                   select fault);
    }

    // A human off the strat can cost the party its stack or a dragon head. It never leaves a bot standing in the waves.
    [TestCaseSource(nameof(EveryDebuffInEveryCorner))]
    public void AHumanOffTheStratLeavesNoBotToTidalLight(CrystallizeDebuff debuff, CrystallizeCorner corner)
        => AssertNone(from play in Plays(debuff, corner, [(0.6f, 0f), (0f, 1f), (0.3f, 0.7f)], takesItsPuddle: true)
                      from death in Deaths(play)
                      where death.Contains("Tidal Light") && !death.Contains($"Kill: {play.Play.Seat} ")
                      select death);

    private sealed record Played(FruP4CrystallizeTimePlay Play, int Seed, ScenarioRun Run, IReadOnlyList<TidalLightCut> Cuts);

    private static IEnumerable<Played> Plays(CrystallizeDebuff debuff, CrystallizeCorner corner, (float Late, float Aside)[] slips, bool takesItsPuddle)
    {
        var k = (int)debuff * 4 + (int)corner;
        foreach (var slowNorthwest in new[] { false, true })
        foreach (var (late, aside) in slips)
        {
            k++;
            var play = new FruP4CrystallizeTimePlay((PartyRole)(k * 3 % 8), debuff, corner, slowNorthwest, late, aside, k * MathF.PI / 2f + 0.4f, takesItsPuddle, FrameRates[k % 4]);
            var (run, cuts) = Human.Play(play, 700 + k);
            yield return new Played(play, 700 + k, run, cuts);
        }
    }

    private static IEnumerable<string> Deaths(Played played)
    {
        if (played.Run.Failure is { } failure) yield return $"{failure} ({played.Play}, seed {played.Seed})";
        foreach (var death in played.Run.Warnings.Where(w => w.Contains("Kill: ")).Distinct())
            yield return $"{death} ({played.Play}, seed {played.Seed})";
    }

    private static IEnumerable<string> TightStrips(Played played)
        => from cut in played.Cuts
           where cut.Role != played.Play.Seat && cut.Clear < RoomBeforeAStrip
           select $"{cut.Role} ({cut.Debuff}) has {cut.Clear:F2}s to spare from the {cut.Strip} at ({cut.At.X:F1}, {cut.At.Z:F1}) ({played.Play}, seed {played.Seed})";

    private static void AssertNone(IEnumerable<string> faults)
    {
        var found = faults.ToList();
        Assert.That(found, Is.Empty, string.Join("\n", found));
    }
}
