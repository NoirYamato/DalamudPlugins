using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.P1Garuda;

public enum UwuP1Healer { H1, H2 }

public enum UwuP1Melee { M1, M2 }

public enum UwuP1Cardinal { North, East, South, West }

public enum UwuP1SisterPair { NorthEast, NorthSouth, NorthWest, EastSouth, EastWest, SouthWest }

// User-forced rolls and the strat's seat picks for UwuP1GarudaState; a null roll stays random.
public sealed class UwuP1GarudaStateOverrides
{
    public UwuP1Healer? MistralSongHealer { get; set; }
    public UwuP1SisterPair? Sisters { get; set; }
    public PerRoleSetting<bool> SistersMistralSong { get; set; } = new();
    public UwuP1Melee CleansesFirst { get; set; } = UwuP1Melee.M1;
    public UwuP1Healer TakesTheLight { get; set; } = UwuP1Healer.H1;

    // Where the run starts; null plays the whole phase from the pull.
    public UwuP1GarudaPart? StartFrom { get; set; }

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? FeatherRainBaitsPin { get; set; }
    internal IReadOnlyList<PartyRole>? FrictionTargetsPin { get; set; }
    internal IReadOnlyList<PartyRole>? SistersSongTargetsPin { get; set; }

    // A local run knows no seat but the player's, whose own row can't conflict. The sisters' songs mark two non-tanks.
    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        var nonTanks = PerRole.All.Where(seat => !seat.IsTank()).ToList();
        conflicts.AtMost(2, nonTanks.Where(seat => SistersMistralSong[seat] == true).ToList(), "a sisters' Mistral Song");
        conflicts.AtLeast(2, nonTanks.Where(seat => SistersMistralSong[seat] == false).ToList(), nonTanks.Count, "a sisters' Mistral Song");
        conflicts.Forbidden(PerRole.All.Where(seat => seat.IsTank() && SistersMistralSong[seat] == true).ToList(), "take a sisters' Mistral Song");
        return conflicts;
    }
}
