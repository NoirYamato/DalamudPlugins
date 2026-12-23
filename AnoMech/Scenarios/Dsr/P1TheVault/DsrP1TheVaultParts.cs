using System;
using System.Collections.Generic;

namespace AnoMech.Scenarios.Dsr.P1TheVault;

// Where Start from can begin P1, in its order: the pull, Hyperdimensional Slash, the knockback with Shining Blade,
// Heavensflame, the last raidwide with its Dimension, and the intermission, which Pure of Heart ends.
public enum DsrP1TheVaultPart
{
    Pull,
    HyperdimensionalSlash,
    ShiningBlade,
    Heavensflame,
    LastRaidwide,
    PureOfHeart,
}

public static class DsrP1TheVaultParts
{
    public static IReadOnlyList<DsrP1TheVaultPart> All { get; } = Enum.GetValues<DsrP1TheVaultPart>();

    // The second knight's fall, and Planar Prison, which the intermission counts from.
    public const float FirstFall = 104.7f;
    public const float LastFall = 105.9f;
    public const float PlanarPrison = 109.5f;

    // Where `part` starts on the phase's clock, which runs from the pull.
    public static float FightClock(DsrP1TheVaultPart part) => part switch
    {
        DsrP1TheVaultPart.Pull => 0f,
        DsrP1TheVaultPart.HyperdimensionalSlash => 36.4f,
        DsrP1TheVaultPart.ShiningBlade => 54.4f,
        DsrP1TheVaultPart.Heavensflame => 77.6f,
        DsrP1TheVaultPart.LastRaidwide => 97.0f,
        DsrP1TheVaultPart.PureOfHeart => 106.1f,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "no time for this part"),
    };
}
