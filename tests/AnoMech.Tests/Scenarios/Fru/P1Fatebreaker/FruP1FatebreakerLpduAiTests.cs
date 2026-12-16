using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P1Fatebreaker;
using NUnit.Framework;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class FruP1FatebreakerLpduAiTests
{
    private const int Lpdu = 0;

    private static ScenarioRun Run(int seed, Action<FruP1FatebreakerStateOverrides> set, FruP1FatebreakerPart? from = null)
        => ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), Lpdu, seed, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (FruP1FatebreakerStateOverrides)o;
                overrides.StartFrom = from;
                set(overrides);
            },
        });

    private static void Clears(ScenarioRun run) => Assert.That(run.Passed, Is.True, run.ToString());

    [Test]
    public void ClearsBothCyclonicBreaksInEveryPairOfElements(
        [Values] FruP1Element first, [Values] FruP1Element second)
    {
        foreach (var seed in new[] { 1, 2 })
            Clears(Run(seed, o =>
            {
                o.FirstCyclonicBreak = first;
                o.SecondCyclonicBreak = second;
            }));
    }

    [Test]
    public void ClearsUtopianSkyOnEverySafeAxisInBothElements([Values] FruP1Axis axis, [Values] FruP1Element sky)
    {
        foreach (var seed in new[] { 3, 4 })
            Clears(Run(seed, o =>
            {
                o.SafeAxis = axis;
                o.UtopianSky = sky;
            }, FruP1FatebreakerPart.UtopianSky));
    }

    private static IEnumerable<TestCaseData> BoundOfFaithPairs()
    {
        PartyRole[][] pairs =
        [
            [MainTank, RegenHealer], [MeleeDpsA, PhysRangedDps], [RegenHealer, MeleeDpsA],
            [OffTank, ShieldHealer], [CasterDps, MeleeDpsB], [ShieldHealer, CasterDps],
            [MainTank, OffTank], [RegenHealer, ShieldHealer],
        ];
        foreach (var side in Enum.GetValues<FruP1Side>())
            foreach (var pair in pairs)
                yield return new TestCaseData(side, pair).SetName($"BoundOfFaith {side} {pair[0]}+{pair[1]}");
    }

    [TestCaseSource(nameof(BoundOfFaithPairs))]
    public void ClearsBoundOfFaithOnEitherSideWhoeverItTethers(FruP1Side side, PartyRole[] preys)
    {
        foreach (var seed in new[] { 5, 6 })
            Clears(Run(seed, o =>
            {
                o.SmallHalos = side;
                o.BoundOfFaithPin = preys;
            }, FruP1FatebreakerPart.UtopianSky));
    }

    [Test]
    public void ClearsFallOfFaithInEveryOrderOfElements()
    {
        var failures = new List<string>();
        for (var mask = 0; mask < 16; mask++)
        {
            var elements = Enumerable.Range(0, 4).Select(bit => (mask >> bit & 1) == 0 ? FruP1Element.Fire : FruP1Element.Lightning).ToList();
            var run = Run(7 + mask, o => o.FallOfFaithElementsPin = elements, FruP1FatebreakerPart.FallOfFaith);
            if (!run.Passed) failures.Add($"{string.Join(", ", elements)}: {run}");
        }
        Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures));
    }

    private static readonly int[][] TowerCounts =
    [
        [1, 1, 4], [1, 4, 1], [4, 1, 1],
        [1, 2, 3], [1, 3, 2], [2, 1, 3], [2, 3, 1], [3, 1, 2], [3, 2, 1],
        [2, 2, 2],
    ];

    [Test]
    public void ClearsEveryTowerCountInBothElementsOnBothSides([Values] FruP1Element element, [Values] FruP1Side side)
    {
        var failures = new List<string>();
        foreach (var counts in TowerCounts)
        {
            var run = Run(31, o =>
            {
                o.BurntStrike = element;
                o.Towers = side;
                o.TowerCountsPin = counts;
            }, FruP1FatebreakerPart.Towers);
            if (!run.Passed) failures.Add($"{string.Join("-", counts)}: {run}");
        }
        Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures));
    }
}
