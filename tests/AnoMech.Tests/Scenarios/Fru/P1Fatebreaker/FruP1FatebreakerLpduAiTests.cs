using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru;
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

    // Both elements take the same gaps: supports counterclockwise of their clock spot with the DPS partner clockwise of
    // theirs, who stands well behind for lightning.
    [TestCase(FruP1Element.Fire)]
    [TestCase(FruP1Element.Lightning)]
    public void PartnersMeetInTheSameGapWhateverTheElement(FruP1Element element)
    {
        var offTheGap = new Dictionary<PartyRole, float>();
        var apart = new List<float>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), Lpdu, 6, new ScenarioRunOptions
        {
            StopAt = 18f,
            Overrides = o => ((FruP1FatebreakerStateOverrides)o).FirstCyclonicBreak = element,
            Probe = p =>
            {
                if (!p.Crossed(16.85f)) return;
                foreach (var seat in PerRole.All)
                {
                    offTheGap[seat] = Degrees(Bearing(p, seat) - 45f * (FruLpdu.Clock(seat) + (seat.IsDps() ? 0.5f : -0.5f)));
                    apart.Add(Vector3.Distance(p.Member(seat)!.Position, p.Member(FruLpdu.Partner(seat))!.Position));
                }
            },
        });
        Clears(run);
        Assert.Multiple(() =>
        {
            Assert.That(offTheGap.Values, Has.All.EqualTo(0f).Within(3f), string.Join(", ", offTheGap));
            Assert.That(apart, element == FruP1Element.Fire ? Has.All.LessThan(1f) : Has.All.GreaterThan(7f));
        });
    }

    // Whoever holds him does it from the north, the main tank beside the off tank between the two Powder Mark Trails.
    [TestCase(10f, MainTank)]
    [TestCase(30f, OffTank)]
    [TestCase(120f, OffTank)]
    public void TheTankHoldingHimStandsNorth(float at, PartyRole holder)
    {
        PartyRole? target = null;
        var facing = float.NaN;
        var bearings = new Dictionary<PartyRole, float>();
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), Lpdu, 8, new ScenarioRunOptions
        {
            StopAt = at + 1f,
            Probe = p =>
            {
                if (!p.Crossed(at)) return;
                var him = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == FruP1Constants.P1BNpcBaseId.Fatebreaker);
                target = (him.Target as ISimPartyMember)?.Role;
                facing = Degrees(180f - him.Rotation * 180f / MathF.PI);
                foreach (var seat in new[] { MainTank, OffTank }) bearings[seat] = Degrees(Bearing(p, seat));
            },
        });
        Clears(run);
        Assert.Multiple(() =>
        {
            Assert.That(target, Is.EqualTo(holder));
            Assert.That(facing, Is.EqualTo(0f).Within(3f));
            Assert.That(bearings[holder], Is.EqualTo(0f).Within(3f));
            if (holder == OffTank) Assert.That(bearings[MainTank], Is.EqualTo(-22.5f).Within(3f));
        });
    }

    private static float Bearing(ScenarioProbe p, PartyRole seat)
    {
        var at = p.Member(seat)!.Position;
        return MathF.Atan2(at.X, -at.Z) * 180f / MathF.PI;
    }

    private static float Degrees(float angle) => MathF.IEEERemainder(angle, 360f);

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

    // Under Utopian Sky's fog each sees only the image beside them. Whoever's image raises its sword steps in toward the
    // middle and waits; the one across from them, whose end that sword's line also takes, steps in on seeing it. The
    // two ends of the safe axis stay out, and only then does each group gather on its end of it.
    [Test]
    public void EachRaisedSwordsSeatStepsInThenThePartnerAcrossDoes([Values] FruP1Axis axis)
    {
        HashSet<int>? raised = null;
        Dictionary<PartyRole, float>? first = null;
        Dictionary<PartyRole, float>? second = null;
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), Lpdu, 5, new ScenarioRunOptions
        {
            StopAt = 44f,
            Overrides = o => ((FruP1FatebreakerStateOverrides)o).SafeAxis = axis,
            Probe = p =>
            {
                if (p.Crossed(41.0f))
                    raised = p.World.Children.OfType<SimEnemy>()
                        .Where(e => e.BNpcBaseId == FruP1Constants.P1BNpcBaseId.FatebreakersImage && e.Proxy?.ModelState == FruP1Constants.SwordRaised)
                        .Select(e => ((int)MathF.Round(MathF.Atan2(e.Position.X, -e.Position.Z) / (MathF.PI / 4f)) + 8) % 8)
                        .ToHashSet();
                if (p.Crossed(41.8f)) first = Rings(p);
                if (p.Crossed(43.3f)) second = Rings(p);
            },
        });
        Clears(run);
        Assert.That(raised, Has.Count.EqualTo(3));
        Assert.Multiple(() =>
        {
            foreach (var seat in PerRole.All)
            {
                var beside = FruP1FatebreakerLpduAi.ImageBeside(seat);
                var own = raised!.Contains(beside);
                var across = raised.Contains((beside + 4) % 8);
                Assert.That(first![seat], Is.EqualTo(own ? 14f : 18f).Within(0.7f), $"{seat} as its own image raises its sword");
                Assert.That(second![seat], Is.EqualTo(own || across ? 14f : 18f).Within(0.7f), $"{seat} once the partners across have answered");
            }
        });
    }

    private static Dictionary<PartyRole, float> Rings(ScenarioProbe p) => PerRole.All.ToDictionary(seat => seat, seat =>
    {
        var at = p.Member(seat)!.Position;
        return MathF.Sqrt(at.X * at.X + at.Z * at.Z);
    });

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
