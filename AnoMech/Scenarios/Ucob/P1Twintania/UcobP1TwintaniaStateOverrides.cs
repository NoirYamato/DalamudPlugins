using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ucob.P1Twintania;

// The party's picks for the phase, and the rolls a headless run pins. Null leaves a pick at its default and a roll to
// the run.
public sealed class UcobP1TwintaniaStateOverrides
{
    // The healer who stays out of the first Fireball's stack.
    public PartyRole? FirstFireballOut { get; set; }

    // Where the run starts; null plays the whole phase from the pull.
    public UcobP1TwintaniaPart? StartFrom { get; set; }

    // Each twister set's four players.
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? Twisters { get; set; }

    internal PartyRole? FirstFireball { get; set; }
    internal PartyRole? LateFireball { get; set; }

    // Each Generate's marked players: one each for the first two, two each for the last three.
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? Hatches { get; set; }

    internal PartyRole? TargetedLiquidHell { get; set; }
}
