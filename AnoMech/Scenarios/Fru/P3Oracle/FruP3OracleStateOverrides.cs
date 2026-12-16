using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P3Apocalypse;
using AnoMech.Scenarios.Fru.P3UltimateRelativity;

namespace AnoMech.Scenarios.Fru.P3Oracle;

// User-forced rolls for FruP3OracleState; a null roll stays random.
public sealed class FruP3OracleStateOverrides
{
    // Where the run starts; null plays the whole phase from Junction.
    public FruP3OraclePart? StartFrom { get; set; }

    // Ultimate Relativity's Dark Blizzard on the long DPS (true) or the short support (false).
    public bool? DpsIce { get; set; }

    // Apocalypse: the spokes whose lights go up first (eighths from north, 0-3), the way they turn, and who Spirit
    // Taker jumps on.
    public int? FirstLights { get; set; }
    public bool? Clockwise { get; set; }
    public PartyRole? SpiritTaker { get; set; }

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal IReadOnlyDictionary<PartyRole, RelativityDebuff>? DebuffsPin { get; set; }
    internal int? NorthPin { get; set; }
    internal int? ClockwiseMaskPin { get; set; }
    internal IReadOnlyList<PartyRole>? DarknessPin { get; set; }
    internal PartyRole? ShellCrusherTargetPin { get; set; }
    // Indexed by PartyRole: 0 = no Dark Water, else its duration slot 1-3; two of each.
    internal IReadOnlyList<int>? WaterDurationsPin { get; set; }

    public FruP3UltimateRelativityStateOverrides Relativity() => new()
    {
        DpsIce = DpsIce,
        Debuffs = DebuffsPin,
        North = NorthPin,
        ClockwiseMask = ClockwiseMaskPin,
        Darkness = DarknessPin,
        ShellCrusherTarget = ShellCrusherTargetPin,
    };

    public FruP3ApocalypseStateOverrides Apocalypse() => new()
    {
        Rotation = FirstLights,
        Clockwise = Clockwise,
        SpiritTakerTarget = SpiritTaker,
        WaterDurations = WaterDurationsPin,
    };
}
