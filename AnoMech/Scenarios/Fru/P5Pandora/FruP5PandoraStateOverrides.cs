using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P5FulgentBlade;
using AnoMech.Scenarios.Fru.P5ParadiseRegained;

namespace AnoMech.Scenarios.Fru.P5Pandora;

// User-forced rolls for FruP5PandoraState; a null roll stays random, and a forced one holds in every cycle.
public sealed class FruP5PandoraStateOverrides
{
    // Where the run starts; null plays the whole phase from the pull.
    public FruP5PandoraPart? StartFrom { get; set; }

    // Fulgent Blade: the exalines' starting pocket and whether the pattern is mirrored.
    public int? PocketIndex { get; set; }
    public bool? Mirrored { get; set; }

    // Paradise Regained: the first wing and the side of the second tower.
    public bool? DarkFirst { get; set; }
    public bool? EastSecond { get; set; }

    // The tank who presses limit break 3 for Pandora's Box, and the melee who presses it as Paradise Lost comes; null
    // leaves them to LPDU's picks (the main tank's warrior, the first melee).
    public PartyRole? BoxTank { get; set; }
    public PartyRole? LastLimitBreak { get; set; }

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal int? RotationPin { get; set; }
    internal bool[]? CardinalDarkInwardPin { get; set; }
    internal int? TowerRotationPin { get; set; }
    internal int? AkhMornLeftPickPin { get; set; }
    internal int? AkhMornRightPickPin { get; set; }

    // A headless run's player seat presses its own limit breaks, which a test then scripts.
    internal bool PlayerPressesItsOwnLimitBreaks { get; set; }

    public FruP5FulgentBladeStateOverrides FulgentBlade() => new()
    {
        PositionIndex = PocketIndex,
        RotationIndex = RotationPin,
        Mirrored = Mirrored,
        CardinalDarkInward = CardinalDarkInwardPin,
        AkhMornLeftPick = AkhMornLeftPickPin,
        AkhMornRightPick = AkhMornRightPickPin,
    };

    public FruP5ParadiseRegainedStateOverrides ParadiseRegained() => new()
    {
        Rotation = TowerRotationPin,
        EastSecond = EastSecond,
        DarkFirst = DarkFirst,
    };
}
