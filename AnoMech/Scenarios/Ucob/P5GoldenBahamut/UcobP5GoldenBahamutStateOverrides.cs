using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ucob.P5GoldenBahamut;

public enum UcobP5ExaflareDodge
{
    Wall,
    Middle,
}

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a pick at its default and a roll to
// the run.
public sealed class UcobP5GoldenBahamutStateOverrides
{
    // Where the run starts; null plays the whole phase.
    public UcobP5GoldenBahamutPart? StartFrom { get; set; }

    public UcobP5ExaflareDodge? ExaflareDodge { get; set; }

    // The third Morn Afah under the main tank's limit break 3.
    public bool? TankLimitBreak3ForMornAfah3 { get; set; }

    // Each Morn Afah's target, the enrage's last.
    internal IReadOnlyList<PartyRole>? MornAfahTargets { get; set; }

    // Each Exaflare's direction, where its lanes roll to, and its lanes in firing order, two per pair.
    internal IReadOnlyList<Direction>? ExaflaresRollToward { get; set; }
    internal IReadOnlyList<IReadOnlyList<float>>? ExaflareLaneOrders { get; set; }
}
