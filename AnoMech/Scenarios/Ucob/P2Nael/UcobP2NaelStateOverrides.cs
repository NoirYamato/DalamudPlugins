using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ucob.P2Nael;

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a roll to the run.
public sealed class UcobP2NaelStateOverrides
{
    // Each of her four quotes: false its first line, true its second (UcobQuotes pairs them).
    public bool?[] QuoteSecondLine { get; set; } = new bool?[UcobP2NaelState.Quotes];

    // Which rim spot (0 north, clockwise by 45°) each dragon flies to.
    internal IReadOnlyDictionary<UcobDragon, int>? Dragons { get; set; }

    internal IReadOnlyList<IReadOnlyList<PartyRole>>? MeteorStreams { get; set; }
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? Thunders { get; set; }

    // Each round's Dooms, the shortest timer first.
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? Dooms { get; set; }

    // Four different players, in the order the Fires land.
    internal IReadOnlyList<PartyRole>? Fires { get; set; }

    // Each sequence's Iceballs, in the order they land.
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? Ices { get; set; }

    internal IReadOnlyList<PartyRole>? Wings { get; set; }
    internal IReadOnlyList<PartyRole>? Beams { get; set; }
    internal PartyRole? RavenDive { get; set; }
    internal IReadOnlyList<PartyRole>? DiveMarkers { get; set; }
    internal IReadOnlyList<bool>? ConesOffset { get; set; }
}
