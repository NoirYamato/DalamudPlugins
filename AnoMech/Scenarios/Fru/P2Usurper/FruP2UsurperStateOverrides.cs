using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P2LightRampant;

namespace AnoMech.Scenarios.Fru.P2Usurper;

// Where the two red mirrors stand from the blue one, in eighths clockwise: always a quarter apart, and never both
// more than a quarter from it.
public enum FruP2RedMirrors
{
    EitherSideOfBlue,
    ClockwiseQuarterAndOpposite,
    OppositeAndCounterclockwiseQuarter,
    BothClockwiseOfBlue,
    BothCounterclockwiseOfBlue,
}

public enum FruP2Banish { Pairs, Spread }

// User-forced rolls for FruP2UsurperState; a null roll stays random. Octants are eighths clockwise from north.
public sealed class FruP2UsurperStateOverrides
{
    // Where the run starts; null plays the whole phase from the Usurper's arrival.
    public FruP2UsurperPart? StartFrom { get; set; }

    // Diamond Dust: Axe Kick (out) or Scythe Kick (in), Twin Stillness or Silence, the first icicles on FirstIcicle
    // and FirstIcicle + 4, Frigid Stone on the supports or the DPS, the oracle's reflection and the gaze.
    public bool? Axe { get; set; }
    public bool? Stillness { get; set; }
    public int? FirstIcicle { get; set; }
    public bool? SupportsMarked { get; set; }
    public int? ReflectionOctant { get; set; }
    public int? GazeOctant { get; set; }

    public int? BlueMirror { get; set; }
    public FruP2RedMirrors? RedMirrors { get; set; }
    public FruP2Banish? FirstBanish { get; set; }

    public bool? NorthOrbsFirst { get; set; }
    public FruP2Banish? SecondBanish { get; set; }
    // Bait = one of Light Rampant's two Luminous Hammer baiters; Tether = one of the six chained.
    public PerRoleSetting<LightRampantDuty> Duty { get; set; } = new();

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal PartyRole? HallowedRayPin { get; set; }
    internal bool? FirstBanishOnSupportsPin { get; set; }
    internal bool? SecondBanishOnSupportsPin { get; set; }
    internal IReadOnlyList<PartyRole>? InitiallySteepedPin { get; set; }
    internal int? WeightSlotPin { get; set; }
    // The crystals of light's order of falling, as eighths (0 north, 2 east, 4 south, 6 west).
    internal IReadOnlyList<int>? LightCrystalsFallPin { get; set; }

    public FruP2LightRampantStateOverrides LightRampant() => new()
    {
        NorthOrbsFirst = NorthOrbsFirst,
        Pairs = SecondBanish is { } banish ? banish == FruP2Banish.Pairs : null,
        SupportPairs = SecondBanishOnSupportsPin,
        InitiallySteeped = InitiallySteepedPin,
        WeightSlot = WeightSlotPin,
        Duty = Duty,
    };

    public SettingsConflicts Validate() => LightRampant().Validate();
}
