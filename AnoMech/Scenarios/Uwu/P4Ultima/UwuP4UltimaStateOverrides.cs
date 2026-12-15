using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

public enum UwuP4Corner { NorthEast, SouthEast, SouthWest, NorthWest }

public enum UwuP4Cardinal { North, East, South, West }

public enum UwuP4Healer { H1, H2 }

public enum UwuP4Melee { M1, M2 }

public enum UwuP4Ranged { R1, R2 }

public enum UwuP4Side { West, East }

public enum UwuP4SuppressionDuty { LightPillar, MistralSong, Eruption, Gaol }

public enum UwuP4Tank { MT, OT }

// The six non-tanks' order along the north-west wall before Suppression's Eruptions, west to north.
public enum UwuP4Lineup { HealersMeleeRanged, HealersRangedMelee, MeleeRangedHealers, RangedMeleeHealers }

public enum UwuP4Primal { Garuda, Ifrit, Titan }

// The roulette's three orders, as the plan's sources give them.
public enum UwuP4Roulette { GarudaIfritTitan, IfritGarudaTitan, TitanIfritGaruda }

// User-forced rolls and the strat's seat picks for UwuP4UltimaState; a null roll stays random.
public sealed class UwuP4UltimaStateOverrides
{
    // Where the run starts; null plays the whole phase from Beyond Limits.
    public UwuP4Part? StartFrom { get; set; }

    public UwuP4Corner? GarudaCorner { get; set; }
    public UwuP4Corner? UltimaCorner { get; set; }
    public UwuP4Corner? IfritCorner { get; set; }
    public UwuP4Cardinal? TitanCardinal { get; set; }

    public UwuP4Side? AnnihilationTitan { get; set; }
    public UwuP4Healer? SearingWind { get; set; }

    // The player's own duty in Suppression; a tank's seat has none.
    public UwuP4SuppressionDuty? YourSuppressionDuty { get; set; }

    public UwuP4Roulette? Roulette { get; set; }

    public UwuP4Healer TakesGarudasLight { get; set; } = UwuP4Healer.H1;
    public UwuP4Ranged TakesIfritsLight { get; set; } = UwuP4Ranged.R2;
    public UwuP4Melee TakesTitansLight { get; set; } = UwuP4Melee.M1;
    public UwuP4Melee AnnihilationMelee { get; set; } = UwuP4Melee.M1;
    public UwuP4Tank TankLimitBreak { get; set; } = UwuP4Tank.MT;
    public UwuP4Lineup SuppressionLineup { get; set; } = UwuP4Lineup.HealersMeleeRanged;

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal (UwuP4Part First, UwuP4Part Last)? Parts { get; set; }
    internal int? TitanShiftSidePin { get; set; }
    internal PartyRole? FettersDpsPin { get; set; }
    internal int? FirstBombPin { get; set; }
    internal IReadOnlyList<PartyRole>? LandslideTargetsPin { get; set; }
    // Predation's, then Active 2's two.
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? FeatherRainsPin { get; set; }
    internal PartyRole? FlamingCrushPin { get; set; }
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? WeightsPin { get; set; }
    internal IReadOnlyList<IReadOnlyList<PartyRole>>? AnnihilationFeatherRainsPin { get; set; }
    // Light Pillar, both Mistral Songs, both Eruptions, the gaol.
    internal IReadOnlyList<PartyRole>? SuppressionDutiesPin { get; set; }
    internal IReadOnlyList<uint>? LasersPin { get; set; }
    internal PartyRole? SuppressionCrushPin { get; set; }
    internal PartyRole? SuppressionLandslidePin { get; set; }
    // The roulette's three Viscous holders, in the order theirs run out.
    internal IReadOnlyList<PartyRole>? RouletteViscousPin { get; set; }
    internal IReadOnlyList<PartyRole>? RouletteFeatherRainPin { get; set; }
    // A headless run's player seat presses its own limit breaks, which a test then scripts.
    internal bool PlayerPressesItsOwnLimitBreaks { get; set; }

    public SettingsConflicts Validate() => new();
}
