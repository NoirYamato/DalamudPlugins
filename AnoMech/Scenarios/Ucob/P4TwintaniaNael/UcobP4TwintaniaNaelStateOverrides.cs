using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ucob.P4TwintaniaNael;

// Nael's P4 quotes, each three moves (UcobQuotes' NpcYell rows 1968 to 196B in this order).
public enum UcobP4Quote { ChariotBeamDive, ChariotDiveBeam, DynamoDiveBeam, DynamoChariotDive }

public enum UcobP4Hatch { Hatch, NoHatch }

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a roll to the run.
public sealed class UcobP4TwintaniaNaelStateOverrides
{
    // Where the run starts; null plays the whole phase from Bahamut Prime's favour.
    public UcobP4TwintaniaNaelPart? StartFrom { get; set; }

    // The second quote always opens with the other move: Iron Chariot after a Lunar Dynamo quote, and the other way round.
    public UcobP4Quote? Quote1 { get; set; }
    public UcobP4Quote? Quote2 { get; set; }

    // Whether a seat takes a hatch in each Generate. Generate marks three of the four DPS.
    public PerRoleSetting<UcobP4Hatch> Hatch1 { get; set; } = new();
    public PerRoleSetting<UcobP4Hatch> Hatch2 { get; set; } = new();

    // Each Generate's three marked players.
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? HatchesPin { get; set; }

    // Each twister set's four players.
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? Twisters { get; set; }

    // Each quote's Raven Dive and Thermionic Beam targets.
    internal IReadOnlyList<PartyRole>? RavenDives { get; set; }
    internal IReadOnlyList<PartyRole>? Beams { get; set; }

    internal PerRoleSetting<UcobP4Hatch> Hatch(int set) => set == 0 ? Hatch1 : Hatch2;

    public static bool OpensWithDynamo(UcobP4Quote quote) => quote is UcobP4Quote.DynamoDiveBeam or UcobP4Quote.DynamoChariotDive;

    // Both quotes set to open alike can't be played. The per-seat rows clash only with several seats set.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (Quote1 is { } first && Quote2 is { } second && OpensWithDynamo(first) == OpensWithDynamo(second))
            conflicts.Add(OpensWithDynamo(first)
                ? "Both quotes open with Lunar Dynamo, but the second always opens with Iron Chariot after a Dynamo quote."
                : "Both quotes open with Iron Chariot, but the second always opens with Lunar Dynamo after a Chariot quote.");
        if (!PerRole.SeatsActive) return conflicts;
        for (var set = 0; set < UcobP4TwintaniaNaelState.Generates; set++)
        {
            var what = $"a hatch in the {(set == 0 ? "first" : "second")} Generate";
            var setting = Hatch(set);
            var takers = Seats(setting, UcobP4Hatch.Hatch);
            conflicts.Forbidden(takers.Where(seat => !UcobP4TwintaniaNaelState.Dps.Contains(seat)).ToList(), "take a hatch: Generate marks three of the four DPS");
            conflicts.AtMost(UcobP4TwintaniaNaelState.HatchesPerGenerate, takers.Where(UcobP4TwintaniaNaelState.Dps.Contains).ToList(), what);
            conflicts.AtLeast(UcobP4TwintaniaNaelState.HatchesPerGenerate,
                Seats(setting, UcobP4Hatch.NoHatch).Where(UcobP4TwintaniaNaelState.Dps.Contains).ToList(), UcobP4TwintaniaNaelState.Dps.Count, what);
        }
        return conflicts;
    }

    private static List<PartyRole> Seats(PerRoleSetting<UcobP4Hatch> setting, UcobP4Hatch value)
        => PerRole.All.Where(seat => setting[seat] == value).ToList();
}
