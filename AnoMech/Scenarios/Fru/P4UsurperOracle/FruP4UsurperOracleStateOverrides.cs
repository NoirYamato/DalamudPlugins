using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using AnoMech.Scenarios.Fru.P4DarklitDragonsong;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

// User-forced rolls for FruP4UsurperOracleState; a null roll stays random.
public sealed class FruP4UsurperOracleStateOverrides
{
    // Where the run starts; null plays the whole phase from the pull.
    public FruP4UsurperOraclePart? StartFrom { get; set; }

    // Where the Oracle fell in P3, A (true) or C: the Usurper comes on the other.
    public bool? OracleFellOnA { get; set; }

    // Darklit Dragonsong: whether the player is chained and holds a Dark Water, the side Hallowed Wings cleaves and who
    // Spirit Taker jumps on.
    public bool? PlayerChained { get; set; }
    public bool? PlayerWater { get; set; }
    public bool? EastWing { get; set; }
    public PartyRole? DarklitSpiritTaker { get; set; }

    // The tank who baits Somber Dance, and who solos each Akh Morn; null for the first and second Akh Morn leaves
    // them to the tank not on Somber Dance first and the Somber Dance tank second.
    public PartyRole? SomberDanceTank { get; set; }
    public PartyRole? FirstAkhMornTank { get; set; }
    public PartyRole? SecondAkhMornTank { get; set; }

    // Crystallize Time: the player gets one of these debuffs; the slowed hourglasses, the corner the Tidal Lights leave
    // safe last, who Spirit Taker jumps on.
    public IReadOnlyList<CrystallizeDebuff>? PlayerDebuffs { get; set; }
    public bool? SlowNorthwest { get; set; }
    public CrystallizeCorner? Corner { get; set; }
    public PartyRole? CrystallizeSpiritTaker { get; set; }

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal PartyRole? ChainedTankPin { get; set; }
    internal PartyRole? ChainedHealerPin { get; set; }
    internal IReadOnlyList<PartyRole>? DpsOrderPin { get; set; }
    internal int? ShapePin { get; set; }
    internal int? TetherWaterIndexPin { get; set; }
    internal int? FreeWaterIndexPin { get; set; }
    internal IReadOnlyDictionary<PartyRole, CrystallizeDebuff>? DebuffsPin { get; set; }
    internal IReadOnlyList<PartyRole>? QuietusPin { get; set; }

    public FruP4DarklitDragonsongStateOverrides Darklit() => new()
    {
        EastWing = EastWing,
        ChainedTank = ChainedTankPin,
        ChainedHealer = ChainedHealerPin,
        DpsOrder = DpsOrderPin,
        Shape = ShapePin,
        TetherWaterIndex = TetherWaterIndexPin,
        FreeWaterIndex = FreeWaterIndexPin,
        SpiritTakerTarget = DarklitSpiritTaker,
    };

    public FruP4CrystallizeTimeStateOverrides Crystallize() => new()
    {
        PlayerDebuffs = PlayerDebuffs,
        SlowNorthwest = SlowNorthwest,
        Corner = Corner,
        Debuffs = DebuffsPin,
        Quietus = QuietusPin,
        SpiritTakerTarget = CrystallizeSpiritTaker,
    };
}
