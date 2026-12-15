using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ucob.P5Exaflares;

namespace AnoMech.Scenarios.Ucob.P5GoldenBahamut;

// One run's rolls and the party's picks. Each Morn Afah, the enrage's included, goes at a seat rolled from the run's own
// fork, and each Exaflare set rolls its direction and its lanes' order from a fork of its own, so pinning one roll leaves
// every other as the seed had it.
public sealed class UcobP5GoldenBahamutState
{
    public const int ExaflareSets = 4;
    public const int MornAfahs = 6;

    // On the run's clock, from 40 s after Teraflare.
    public static readonly IReadOnlyList<float> ExaflareCasts = [25.46f, 74.31f, 124.08f, 174.90f];

    public UcobP5ExaflareDodge ExaflareDodge { get; }
    public bool TankLimitBreak3ForMornAfah3 { get; }

    // Five Morn Afahs, then the enrage.
    public IReadOnlyList<PartyRole> MornAfahTargets { get; }

    public IReadOnlyList<UcobP5ExaflaresState> Exaflares { get; }

    // Where the run starts (Start from), and when that is on the phase's clock.
    public UcobP5GoldenBahamutPart StartsWith { get; }
    public float StartsAt => UcobP5GoldenBahamutParts.FightClock(StartsWith);

    // The run's Golden Bahamut, which the strat provokes; the scenario sets it.
    internal SimEnemy? Bahamut { get; set; }

    public UcobP5GoldenBahamutState(Rng rng, UcobP5GoldenBahamutStateOverrides overrides)
    {
        ExaflareDodge = overrides.ExaflareDodge ?? UcobP5ExaflareDodge.Wall;
        TankLimitBreak3ForMornAfah3 = overrides.TankLimitBreak3ForMornAfah3 ?? true;

        var targets = rng.Fork("ucob-p5-morn-afah");
        var rolled = Enumerable.Range(0, MornAfahs).Select(_ => targets.NextRole()).ToList();
        MornAfahTargets = overrides.MornAfahTargets is { Count: MornAfahs } pinned ? pinned : rolled;

        Exaflares = Enumerable.Range(0, ExaflareSets).Select(set =>
        {
            var pinned = new UcobP5ExaflaresStateOverrides
            {
                Direction = overrides.ExaflaresRollToward?[set],
                LaneOrder = overrides.ExaflareLaneOrders?[set],
            };
            return new UcobP5ExaflaresState(rng.Fork($"ucob-p5-exaflare-{set + 1}"), pinned, ExaflareCasts[set]);
        }).ToList();
        StartsWith = StartFromSetting.Of(overrides.StartFrom, UcobP5GoldenBahamutParts.All);
    }
}
