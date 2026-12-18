using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru;
using AnoMech.Scenarios.Fru.P2LightRampant;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P2Usurper;
using NUnit.Framework;

namespace AnoMech.Tests;

public class FruP2UsurperLpduAiTests
{
    private const int Lpdu = 0;
    private const float DiamondDustEnds = 76.5f;
    private const float FirstBanishEnds = 125.0f;
    private const float LightRampantEnds = 173.0f;

    private static ScenarioRun Run(int seed, Action<FruP2UsurperStateOverrides> set, FruP2UsurperPart? from = null, float? stopAt = null)
        => ScenarioRun.Execute(typeof(FruP2UsurperScenario), Lpdu, seed, new ScenarioRunOptions
        {
            StopAt = stopAt,
            Overrides = o =>
            {
                var overrides = (FruP2UsurperStateOverrides)o;
                overrides.StartFrom = from;
                set(overrides);
            },
        });

    private static void AllClear(IEnumerable<(string Case, ScenarioRun Run)> runs)
    {
        var failures = runs.Where(r => !r.Run.Passed).Select(r => $"{r.Case}: {r.Run}").ToList();
        Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures));
    }

    [Test]
    public void ClearsDiamondDustsKicksAndStonesFromEveryFirstIcicle([Values] bool axe, [Values] bool supportsMarked)
        => AllClear(Enumerable.Range(0, 4).Select(icicle => ($"icicle {icicle}", Run(icicle + 1, o =>
        {
            o.Axe = axe;
            o.SupportsMarked = supportsMarked;
            o.FirstIcicle = icicle;
        }, FruP2UsurperPart.DiamondDust, DiamondDustEnds))));

    [Test]
    public void ClearsTheTwinsWhereverTheReflectionStands([Values] bool stillness)
        => AllClear(
            from icicle in Enumerable.Range(0, 4)
            from reflection in Enumerable.Range(0, 8)
            select ($"icicle {icicle}, reflection {reflection}", Run(icicle * 8 + reflection, o =>
            {
                o.Stillness = stillness;
                o.FirstIcicle = icicle;
                o.ReflectionOctant = reflection;
            }, FruP2UsurperPart.DiamondDust, DiamondDustEnds)));

    // The party ends Diamond Dust bunched by one waymark and stacks the Hallowed Ray on it: a line from her through the
    // waymark, the main tank in front.
    [Test]
    public void StacksTheHallowedRayOnTheWaymarkThePartyEndsDiamondDustBy([Values] bool stillness)
    {
        var failures = new List<string>();
        foreach (var reflection in Enumerable.Range(0, 8))
        {
            Vector3? waymark = null;
            var off = new List<string>();
            var run = ScenarioRun.Execute(typeof(FruP2UsurperScenario), Lpdu, 300 + reflection, new ScenarioRunOptions
            {
                StopAt = 85f,
                Overrides = o =>
                {
                    var overrides = (FruP2UsurperStateOverrides)o;
                    overrides.Stillness = stillness;
                    overrides.ReflectionOctant = reflection;
                },
                Probe = p =>
                {
                    if (p.Crossed(76.5f))
                    {
                        var ends = PerRole.All.Select(seat => p.Member(seat)!.Position).Aggregate(Vector3.Zero, (sum, at) => sum + at) / 8f;
                        waymark = FruLpdu.Waymarks.Markers.Select(mark => mark.Offset)
                            .MaxBy(mark => Vector3.Dot(Vector3.Normalize(mark), Vector3.Normalize(ends)));
                    }
                    if (!p.Crossed(83.8f) || waymark is not { } mark) return;
                    var along = Vector3.Normalize(mark);
                    foreach (var seat in PerRole.All)
                    {
                        var at = p.Member(seat)!.Position;
                        var out_ = Vector3.Dot(at, along);
                        var aside = (at - along * out_).Length();
                        if (aside > 1.6f || MathF.Abs(out_ - mark.Length()) > 1.6f)
                            off.Add($"{seat} ({at.X:F1}, {at.Z:F1})");
                    }
                },
            });
            if (!run.Passed || off.Count > 0)
                failures.Add($"reflection {reflection}, waymark {waymark}: {string.Join(", ", off)} {(run.Passed ? "" : run.ToString())}");
        }
        Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures));
    }

    [Test]
    public void ClearsMirrorMirrorInEveryLayout([Values] FruP2Banish banish, [Values] bool onSupports)
        => AllClear(
            from blue in Enumerable.Range(0, 8)
            from reds in Enum.GetValues<FruP2RedMirrors>()
            select ($"blue {blue}, {reds}", Run(blue * 5 + (int)reds, o =>
            {
                o.BlueMirror = blue;
                o.RedMirrors = reds;
                o.FirstBanish = banish;
                o.FirstBanishOnSupportsPin = onSupports;
            }, FruP2UsurperPart.MirrorMirror, FirstBanishEnds)));

    private static IEnumerable<(PartyRole, PartyRole)> BaiterPairs()
        => from first in PerRole.All
           from second in PerRole.All
           where first < second
           select (first, second);

    [Test]
    public void ClearsLightRampantWhoeverBaitsTheHammers([Values] bool northOrbsFirst)
        => AllClear(BaiterPairs().Select((pair, i) => ($"{pair.Item1}+{pair.Item2}", Run(i + 1, o =>
        {
            foreach (var seat in PerRole.All)
                o.Duty[seat] = seat == pair.Item1 || seat == pair.Item2 ? LightRampantDuty.Bait : LightRampantDuty.Tether;
            o.NorthOrbsFirst = northOrbsFirst;
            o.SecondBanish = i % 2 == 0 ? FruP2Banish.Pairs : FruP2Banish.Spread;
            o.SecondBanishOnSupportsPin = i % 4 < 2;
        }, FruP2UsurperPart.LightRampant, LightRampantEnds))));

    [Test]
    public void ClearsLightRampantWhicheverNeighboursCarryTheWeight([Values] FruP2Banish banish, [Values] bool onSupports)
        => AllClear(Enumerable.Range(0, 6).Select(slot => ($"weight slot {slot}", Run(slot + 40, o =>
        {
            o.WeightSlotPin = slot;
            o.SecondBanish = banish;
            o.SecondBanishOnSupportsPin = onSupports;
        }, FruP2UsurperPart.LightRampant, LightRampantEnds))));

    private static IEnumerable<int[]> Orders(int[] items)
        => items.Length == 1
            ? [items]
            : items.SelectMany(first => Orders(items.Where(item => item != first).ToArray()).Select(rest => (int[])[first, .. rest]));

    [Test]
    public void ClearsTheCrystalsInEveryOrderTheyFall()
        => AllClear(Orders([0, 2, 4, 6]).Select((order, i) => (string.Join("-", order), Run(i + 60,
            o => o.LightCrystalsFallPin = order, FruP2UsurperPart.Intermission))));
}
