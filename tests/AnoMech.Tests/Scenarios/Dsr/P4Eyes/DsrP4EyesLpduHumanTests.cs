using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P4Eyes;
using static AnoMech.Tests.DsrP4EyesHuman;

namespace AnoMech.Tests;

// The LPDU strat beside a human in the player's seat (DsrP4EyesHuman has how it plays): from the pull and from each later
// start, across the rolls, on its spots or a yalm off them, up to half a second late. Nobody dies, nobody heals the blue
// eye, and every hand-over between two pairs of dives is done before the next.
public class DsrP4EyesLpduHumanTests
{
    private static int HumanSeeds => TestContext.Parameters.Get("HumanSeeds", 6);

    [Test]
    public void AHumanPlayingItsSeatLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values(0f, 0.25f, 0.5f)] float late)
        => Sweep(seat, late, 17, null);

    // Dealt either chain, with every number of pairs that can have to trade before the orbs.
    [Test]
    public void AHumanDealtEitherChainLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat, [Values] DsrP4Chain chain)
    {
        var runs = new TeaP1HumanRuns();
        for (var trades = 0; trades <= 4; trades++)
        {
            var goesFirst = DsrP4EyesState.PopsYellow(seat);
            if (goesFirst == (chain == DsrP4Chain.Red) ? trades == 4 : trades == 0) continue;
            foreach (var late in new[] { 0f, 0.5f })
            {
                var seed = 131 * trades + 7;
                var play = new DsrP4HumanPlay(seat, late, trades % 2, 90f * trades);
                var (run, human) = Play(play, seed, o =>
                {
                    o.FirstChain[seat] = chain;
                    o.TradesBeforeTheOrbs = trades;
                });
                runs.Add($"seed {seed}, {seat} {chain}, {trades} trades, {late}s late", run, human.Problems);
            }
        }
        runs.AssertNoneLostBut();
    }

    // Whoever is hit first, both sides or one, the human's seat among them or among those relieving.
    [Test]
    public void AHumanThroughEveryFirstPairOfDivesLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat,
        [Values] DsrP4DivePair first)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var third in Enum.GetValues<DsrP4DivePair>())
        {
            var k = (int)third;
            var play = new DsrP4HumanPlay(seat, 0.5f * (k % 3) / 2f, k % 2, 60f * k, Sprinting: k >= 3);
            var seed = 211 * k + (int)first;
            var (run, human) = Play(play, seed, o =>
            {
                o.StartFrom = DsrP4EyesPart.MirageDive;
                o.FirstDive = first;
                o.SecondDive = (DsrP4DivePair)((k + (int)first) % 6);
                o.ThirdDive = third;
            });
            runs.Add($"seed {seed}, {seat}, {first} then {third}, {play}", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }

    [Test]
    public void AHumanFromALaterStartLosesNobody([ValueSource(typeof(PerRole), nameof(PerRole.All))] PartyRole seat,
        [Values(DsrP4EyesPart.Hatebound, DsrP4EyesPart.MirageDive, DsrP4EyesPart.SteepInRage)] DsrP4EyesPart from)
        => Sweep(seat, 0.5f, 43, from);

    private static void Sweep(PartyRole seat, float late, int salt, DsrP4EyesPart? from)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var k in Enumerable.Range(0, HumanSeeds))
        {
            var seed = 101 * k + salt;
            var play = new DsrP4HumanPlay(seat, late, k % 2, 90f * k + 45f, Sprinting: k % 3 == 2);
            var (run, human) = Play(play, seed, o => o.StartFrom = from);
            runs.Add($"seed {seed}, {play}", run, human.Problems);
        }
        runs.AssertNoneLostBut();
    }
}
