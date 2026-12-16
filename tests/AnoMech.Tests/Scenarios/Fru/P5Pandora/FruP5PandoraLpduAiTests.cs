using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P5Pandora;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class FruP5PandoraLpduAiTests
{
    private const int Lpdu = 0;

    private static ScenarioRun Run(int seed, Action<FruP5PandoraStateOverrides> set, FruP5PandoraPart from, float? until = null)
        => ScenarioRun.Execute(typeof(FruP5PandoraScenario), Lpdu, seed, new ScenarioRunOptions
        {
            StopAt = until - FruP5PandoraParts.FightClock(from),
            Overrides = o =>
            {
                var overrides = (FruP5PandoraStateOverrides)o;
                overrides.StartFrom = from;
                set(overrides);
            },
        });

    private static void AllClear(IEnumerable<(string Case, ScenarioRun Run)> runs)
    {
        var failures = runs.Where(r => !r.Run.Passed).Select(r => $"{r.Case}: {r.Run}").ToList();
        Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures));
    }

    private static bool[] Inward(int mask) => [(mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0];

    [Test]
    public void ClearsEveryExalinePatternAndAkhMornPick([Values] bool mirrored)
        => AllClear(
            from pocket in Enumerable.Range(0, 4)
            from rotation in Enumerable.Range(0, 4)
            from inward in Enumerable.Range(0, 8)
            select ($"pocket {pocket}, turn {rotation}, inward {inward}, mirrored {mirrored}", Run(pocket * 32 + rotation * 8 + inward + 1, o =>
            {
                o.PocketIndex = pocket;
                o.RotationPin = rotation;
                o.Mirrored = mirrored;
                o.CardinalDarkInwardPin = Inward(inward);
                o.AkhMornLeftPickPin = inward % 4;
                o.AkhMornRightPickPin = (inward + rotation) % 4;
            }, FruP5PandoraPart.Pull, 40f)));

    [Test]
    public void ClearsTheThirdCyclesExalinesAndParadiseLost([Values(0, 1, 2, 3)] int pocket)
        => AllClear(
            from rotation in Enumerable.Range(0, 4)
            from mirrored in new[] { false, true }
            select ($"pocket {pocket}, turn {rotation}, mirrored {mirrored}", Run(pocket * 8 + rotation * 2 + (mirrored ? 1 : 0) + 500, o =>
            {
                o.PocketIndex = pocket;
                o.RotationPin = rotation;
                o.Mirrored = mirrored;
            }, FruP5PandoraPart.ThirdCycle)));

    [Test]
    public void ClearsParadiseRegainedAndPolarizingStrikesEveryWay([Values] bool secondCycle)
        => AllClear(
            from rotation in Enumerable.Range(0, 3)
            from eastSecond in new[] { false, true }
            from darkFirst in new[] { false, true }
            select ($"turn {rotation}, east second {eastSecond}, dark first {darkFirst}", Run(rotation * 4 + (eastSecond ? 2 : 0) + (darkFirst ? 1 : 0) + 300, o =>
            {
                o.TowerRotationPin = rotation;
                o.EastSecond = eastSecond;
                o.DarkFirst = darkFirst;
            }, secondCycle ? FruP5PandoraPart.SecondCycle : FruP5PandoraPart.ParadiseRegained, secondCycle ? 207f : 98f)));

    [Test]
    public void ClearsWhicheverTankTakesTheBoxAndWhicheverMeleeEndsIt()
        => AllClear(
            from tank in new[] { MainTank, OffTank }
            from melee in new[] { MeleeDpsA, MeleeDpsB }
            select ($"{tank} on the Box, {melee} on Paradise Lost", Run((int)tank * 2 + (int)melee + 400, o =>
            {
                o.BoxTank = tank;
                o.LastLimitBreak = melee;
            }, FruP5PandoraPart.PandorasBox)));

    [Test]
    public void ClearsWithTheHumanSeatInEveryRole()
        => AllClear(PerRole.All.Select(role => ($"{role}", ScenarioRun.Execute(typeof(FruP5PandoraScenario), Lpdu, (int)role + 600,
            new ScenarioRunOptions { PlayerRole = role }))));
}
