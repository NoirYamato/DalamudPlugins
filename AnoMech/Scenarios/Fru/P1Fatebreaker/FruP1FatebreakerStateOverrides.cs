using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P1Fatebreaker;

public enum FruP1Element { Fire, Lightning }

// The axis both of whose ends Utopian Sky leaves safe, named by its ends.
public enum FruP1Axis { NorthSouth, NortheastSouthwest, EastWest, SoutheastNorthwest }

public enum FruP1Side { West, East }

// User-forced rolls for FruP1FatebreakerState; a null roll stays random.
public sealed class FruP1FatebreakerStateOverrides
{
    public FruP1Element? FirstCyclonicBreak { get; set; }
    public FruP1Element? UtopianSky { get; set; }
    public FruP1Axis? SafeAxis { get; set; }
    public FruP1Element? SecondCyclonicBreak { get; set; }
    public FruP1Element? TurnOfTheHeavens { get; set; }
    public FruP1Side? SmallHalos { get; set; }
    public FruP1Element? BurntStrike { get; set; }
    public FruP1Side? Towers { get; set; }

    // Where the run starts; null plays the whole phase from the pull.
    public FruP1FatebreakerPart? StartFrom { get; set; }

    // Tests pin these. Internal, so settings sync, the summary and a kept setup skip them.
    internal IReadOnlyList<PartyRole>? BoundOfFaithPin { get; set; }
    internal IReadOnlyList<PartyRole>? FallOfFaithPin { get; set; }
    internal IReadOnlyList<FruP1Element>? FallOfFaithElementsPin { get; set; }
    internal IReadOnlyList<int>? TowerCountsPin { get; set; }
}
