using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tfv;

// How many Flameborn the party lets fuse: a pair, two pairs, or three into one.
public enum TfvFlamePlan { OneMerge, TwoMerges, TripleMerge }

public enum TfvChainSpots { Uptime, Safety }

public enum TfvWall { North, South }

public enum TfvWallArrows { Inward, Outward }

public enum TfvBlade { MiddleFirst, SidesFirst, MiddleSecond, SidesSecond }

public enum TfvGriefsPart { Fire, Chains }

public enum TfvRing { Light, Dark }

public enum TfvSide { West, East }

public enum TfvBoss { EminentGrief, DevouredEater }

public sealed class TfvStateOverrides
{
    public TfvPart? StartFrom { get; set; }

    public TfvFlamePlan? FlamePlan { get; set; }
    public TfvChainSpots? ChainSpots { get; set; }

    // The wall the first and the third Scourging Blaze leave safe; the second and the fourth leave the other.
    public TfvWall? FirstSafeWall { get; set; }
    public TfvWall? ThirdSafeWall { get; set; }

    public TfvWallArrows? FirstBounds { get; set; }
    public TfvWallArrows? SecondBounds { get; set; }
    public TfvWallArrows? FourthBounds { get; set; }
    public TfvWallArrows? FifthBounds { get; set; }

    public TfvBlade? FirstBlade { get; set; }
    public TfvBlade? SecondBlade { get; set; }
    public TfvBlade? ThirdBlade { get; set; }
    public TfvBlade? FourthBlade { get; set; }
    // What Grief adds to the first and the third Blade; to the second and the fourth he adds the other.
    public TfvGriefsPart? FirstAdds { get; set; }
    public TfvGriefsPart? ThirdAdds { get; set; }

    // The tank's ring and the healer's.
    public TfvRing? FirstRings { get; set; }
    public TfvRing? SecondRings { get; set; }
    public TfvRing? ThirdRings { get; set; }
    public TfvRing? FourthRings { get; set; }

    // Whom the tank is chained to; the healer gets the other.
    public PartyRole? FirstChains { get; set; }
    public PartyRole? SecondChains { get; set; }
    public PartyRole? ThirdChains { get; set; }

    public PartyRole? FirstSpinelash { get; set; }
    public PartyRole? SecondSpinelash { get; set; }
    public PartyRole? ThirdSpinelash { get; set; }

    // The side the tail sweeps to.
    public TfvSide? FirstTail { get; set; }
    public TfvSide? SecondTail { get; set; }
    public TfvSide? ThirdTail { get; set; }

    public PartyRole? FirstSinBearer { get; set; }
    public TfvBoss? FirstDrain { get; set; }
    public TfvBoss? SecondDrain { get; set; }

    // Headless runs pin the part here. Internal, so settings sync, the summary and a kept setup skip it.
    internal TfvPart? Parts { get; set; }

    internal TfvPart Part => Parts ?? StartFromSetting.Of(StartFrom, TfvParts.All);

    internal IReadOnlyList<TfvWallArrows?> Bounds => [FirstBounds, SecondBounds, null, FourthBounds, FifthBounds];
    internal IReadOnlyList<TfvBlade?> Blades => [FirstBlade, SecondBlade, ThirdBlade, FourthBlade];
    internal IReadOnlyList<TfvRing?> Rings => [FirstRings, SecondRings, ThirdRings, FourthRings];
    internal IReadOnlyList<PartyRole?> Chains => [FirstChains, SecondChains, ThirdChains];
    internal IReadOnlyList<PartyRole?> Spinelashes => [FirstSpinelash, SecondSpinelash, ThirdSpinelash];
    internal IReadOnlyList<TfvSide?> Tails => [FirstTail, SecondTail, ThirdTail];
    internal IReadOnlyList<TfvBoss?> Drains => [FirstDrain, SecondDrain];

    // No two picks contradict each other.
    public SettingsConflicts Validate() => new();
}
