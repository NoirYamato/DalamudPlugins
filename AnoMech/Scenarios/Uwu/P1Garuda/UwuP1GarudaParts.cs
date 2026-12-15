using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Uwu.P1Garuda;

// Where Start from can begin Garuda's phase, in its order: the pull, the bubble from just before Mistral Shriek, the
// sisters from just before she calls them, the second plumes and Mesohighs, and her woken moves.
public enum UwuP1GarudaPart
{
    Pull,
    MistralShriek,
    Sisters,
    Mesohigh,
    Woken,
}

public static class UwuP1GarudaParts
{
    // Every part in the fight's order: what Start from offers.
    public static IReadOnlyList<UwuP1GarudaPart> All { get; } = Enum.GetValues<UwuP1GarudaPart>();

    // Where `part` starts on the phase's clock, which runs from the pull. Each comes once the moves before it are done:
    // the plumes fallen and Garuda landing for Mistral Shriek, Aerial Blast gone off, the sisters' songs and the
    // Feather Rain after them landed, the last Feather Rain landed with Garuda awake.
    public static float FightClock(UwuP1GarudaPart part) => part switch
    {
        UwuP1GarudaPart.Pull => 0f,
        UwuP1GarudaPart.MistralShriek => 36.3f,
        UwuP1GarudaPart.Sisters => 81.0f,
        UwuP1GarudaPart.Mesohigh => 105.2f,
        UwuP1GarudaPart.Woken => 136.6f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
