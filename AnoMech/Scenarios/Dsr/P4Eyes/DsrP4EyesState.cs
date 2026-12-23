using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P4Eyes;

// Clawbound, to the left eye, and Fangbound, to the right one.
public enum DsrP4Chain
{
    Red,
    Blue,
}

// Where a red player stands for the dives, from north to south; the far ones are the farther from the middle.
public enum DsrP4RedSpot
{
    NorthFar,
    NorthNear,
    SouthNear,
    SouthFar,
}

// Whom a pair of dives lands on.
public enum DsrP4DivePair
{
    BothNorth,
    BothFar,
    NorthFarSouthNear,
    NorthNearSouthFar,
    BothNear,
    BothSouth,
}

public sealed class DsrP4EyesState
{
    public const int RedChains = 4;
    public const int Dives = 4;

    public DsrP4EyesPart StartsWith { get; }
    public float StartsAt => DsrP4EyesParts.FightClock(StartsWith);

    // Whoever Hatebound deals red.
    public IReadOnlyList<PartyRole> FirstReds { get; }
    public PartyRole MarkedForFriendship { get; }
    public IReadOnlyList<DsrP4DivePair> DivePairs { get; }
    public bool SteepInRageLands { get; }

    // What the run has out right now.
    public DsrP4Chains Chains { get; internal set; } = null!;
    public DsrP4Orbs Orbs { get; internal set; } = null!;
    public SimEnemy? LeftEye { get; internal set; }
    public SimEnemy? RightEye { get; internal set; }
    public SimEnemy? Alphinaud { get; internal set; }
    // Every pair of dives so far, as it went off.
    public List<IReadOnlyList<PartyRole>> DivesTaken { get; } = [];

    public DsrP4EyesState(Rng rng, PartyRole playerRole, DsrP4EyesStateOverrides overrides)
    {
        StartsWith = overrides.Parts ?? StartFromSetting.Of(overrides.StartFrom, DsrP4EyesParts.All);

        var picks = overrides.FirstChain.Resolve(playerRole);
        var deals = DsrP4EyesStateOverrides.Deals(picks, overrides.TradesBeforeTheOrbs);
        if (deals.Count == 0)
        {
            Plugin.Log.Warning("[DSR P4] The picked chains can't be dealt with that many trades; the number of trades is left to the roll.");
            deals = DsrP4EyesStateOverrides.Deals(picks, null);
        }
        if (deals.Count == 0) deals = DsrP4EyesStateOverrides.Deals([], null);
        FirstReds = deals[rng.Next(deals.Count)];

        var marked = PerRole.All[rng.Next(PerRole.All.Length)];
        MarkedForFriendship = overrides.MarkedForFriendship ?? marked;

        DivePairs = overrides.Dives.Select(forced =>
        {
            var rolled = (DsrP4DivePair)rng.Next(6);
            return forced ?? rolled;
        }).ToList();

        SteepInRageLands = overrides.SteepInRageLands ?? true;
    }

    // The yellow orbs' seats in the strat, which want a red chain first.
    internal static bool PopsYellow(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    // The more northern spot first.
    public static (DsrP4RedSpot North, DsrP4RedSpot South) SpotsOf(DsrP4DivePair pair) => pair switch
    {
        DsrP4DivePair.BothNorth => (DsrP4RedSpot.NorthFar, DsrP4RedSpot.NorthNear),
        DsrP4DivePair.BothFar => (DsrP4RedSpot.NorthFar, DsrP4RedSpot.SouthFar),
        DsrP4DivePair.NorthFarSouthNear => (DsrP4RedSpot.NorthFar, DsrP4RedSpot.SouthNear),
        DsrP4DivePair.NorthNearSouthFar => (DsrP4RedSpot.NorthNear, DsrP4RedSpot.SouthFar),
        DsrP4DivePair.BothNear => (DsrP4RedSpot.NorthNear, DsrP4RedSpot.SouthNear),
        _ => (DsrP4RedSpot.SouthNear, DsrP4RedSpot.SouthFar),
    };

    // Who stands where once the blue orbs are popped: the red spots by DsrP4RedSpot, then the blue eye's four places.
    public static readonly PartyRole[] DiveSeats =
    [
        PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.CasterDps,
        PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB,
    ];

    // Who stands where and which pairs were dived on once every hand-over of a clean run is done: the tanks relieve the
    // first pair, the melee the second, and the first pair the third, the more northern of each the more northern.
    internal (PartyRole[] Seats, List<IReadOnlyList<PartyRole>> Dived) AfterTheDives()
    {
        var seats = DiveSeats.ToArray();
        var dived = new List<IReadOnlyList<PartyRole>>();
        IReadOnlyList<PartyRole> tanks = [PartyRole.MainTank, PartyRole.OffTank];
        IReadOnlyList<PartyRole> melee = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];
        for (var dive = 0; dive < Dives; dive++)
        {
            var (north, south) = SpotsOf(DivePairs[dive]);
            IReadOnlyList<PartyRole> hit = [seats[(int)north], seats[(int)south]];
            dived.Add(hit);
            if (dive == Dives - 1) break;
            var reliefs = dive switch { 0 => tanks, 1 => melee, _ => dived[0] };
            for (var i = 0; i < hit.Count; i++)
            {
                var from = System.Array.IndexOf(seats, hit[i]);
                var to = System.Array.IndexOf(seats, reliefs[i]);
                (seats[from], seats[to]) = (seats[to], seats[from]);
            }
        }
        return (seats, dived);
    }
}
