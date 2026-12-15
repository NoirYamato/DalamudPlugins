using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ucob.P2Nael;

public enum UcobDragon
{
    Firehorn,
    Iceclaw,
    Thunderwing,
    TailOfDarkness,
    FangOfLight,
}

// One run's rolls, each from a fork of its own, so pinning one leaves every other as the seed had it. Every player
// takes one Meteor Stream, one Thunder, one Doom and one Iceball in each sequence; the four Fires go to four players;
// each Wings of Salvation picks anyone, so one player can draw two.
public sealed class UcobP2NaelState
{
    public const int Quotes = 4;
    public const int RimSpots = 8;
    public const int Dragons = 5;
    public static readonly IReadOnlyList<int> DoomsPerRound = [2, 3, 3];
    public static readonly IReadOnlyList<int> WingsPerRound = [2, 3, 3];
    public const int ThunderRounds = 4;
    public const int Fireballs = 4;
    public const int IceSequences = 3;
    public const int Beams = 3;
    public const int DiveMarkerCount = 3;
    public const int ConeSets = 2;

    public IReadOnlyList<bool> QuoteSecondLine { get; }
    public IReadOnlyDictionary<UcobDragon, int> DragonSpots { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> MeteorStreams { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Thunders { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Dooms { get; }
    public IReadOnlyList<PartyRole> Fires { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Ices { get; }
    public IReadOnlyList<PartyRole> Wings { get; }
    public IReadOnlyList<PartyRole> BeamTargets { get; }
    public PartyRole RavenDive { get; }
    public IReadOnlyList<PartyRole> DiveMarkerOrder { get; }

    // The seats the settings deal a dive marker (its index) or none (null); the rest go down DiveMarkerOrder.
    public IReadOnlyDictionary<PartyRole, int?> ForcedDiveMarkers { get; }

    // Each Thermionic Burst set's eight cones: false on the cardinals and intercardinals, true turned 20 degrees off
    // them on the four diagonals' sides (20, 70, 110, 160, ...).
    public IReadOnlyList<bool> ConesOffset { get; }

    // Where the run starts (Start from), and when that is on the phase's clock, which runs from 6 s before Heavensfall.
    public UcobP2NaelPart StartsWith { get; }
    public float StartsAt => UcobP2NaelParts.FightClock(StartsWith);

    // Where the strat has the off tank stand as Dalamud Dive lands, so a later start puts her there; the strat sets it.
    internal System.Numerics.Vector3? DiveSpot { get; set; }

    // The run's Nael and what the strat reads of the arena; the scenario sets them.
    internal SimEnemy? Nael { get; set; }
    internal UcobLightPatches LightPatches { get; } = new();
    internal UcobNeurolinks Neurolinks { get; } = new();
    internal UcobPuddles? Hypernovas { get; set; }

    // Each divebomb's marked player as the marker is dealt, and the spot its dragons lock on.
    internal PartyRole?[] DiveMarked { get; } = new PartyRole?[DiveMarkerCount];
    internal System.Numerics.Vector3?[] DiveLocked { get; } = new System.Numerics.Vector3?[DiveMarkerCount];

    // The dragons' rim spots in the order they dive: clockwise from north.
    public IReadOnlyList<UcobDragon> DiveOrder => DragonSpots.OrderBy(dragon => dragon.Value).Select(dragon => dragon.Key).ToList();

    public UcobP2NaelState(Rng rng, UcobP2NaelStateOverrides overrides, PartyRole player)
    {
        var quotes = rng.Fork("ucob-p2-quotes");
        QuoteSecondLine = Enumerable.Range(0, Quotes).Select(i =>
        {
            var rolled = quotes.NextBool();
            return overrides.Quote(i) is { } line ? line == UcobP2QuoteLine.B : rolled;
        }).ToList();

        var dragons = rng.Fork("ucob-p2-dragons");
        var spots = dragons.Shuffle(Enumerable.Range(0, RimSpots)).Take(Dragons).ToList();
        var kinds = dragons.Shuffle(System.Enum.GetValues<UcobDragon>());
        if (overrides.PickedDragonSpots() is { } picked) spots = dragons.Shuffle(picked).ToList();
        var rolledDragons = kinds.Select((kind, i) => (kind, spot: spots[i])).ToDictionary(x => x.kind, x => x.spot);
        DragonSpots = overrides.DragonsPin is { Count: Dragons } pinnedDragons ? pinnedDragons : rolledDragons;

        MeteorStreams = Split(rng.Fork("ucob-p2-meteor-streams"), [4, 4], overrides.MeteorStreams);
        Thunders = overrides.Thunders is null
            ? Place(Split(rng.Fork("ucob-p2-thunders"), Enumerable.Repeat(2, ThunderRounds).ToList(), null),
                overrides.Thunder.Resolve(player).Select(forced => (forced.Role, (int)forced.Value, (int?)null)))
            : Split(rng.Fork("ucob-p2-thunders"), Enumerable.Repeat(2, ThunderRounds).ToList(), overrides.Thunders);
        Dooms = overrides.Dooms is null
            ? Place(Split(rng.Fork("ucob-p2-dooms"), DoomsPerRound, null),
                overrides.Doom.Resolve(player).Select(forced => (forced.Role, DoomSlot(forced.Value).Set, (int?)DoomSlot(forced.Value).Index)))
            : Split(rng.Fork("ucob-p2-dooms"), DoomsPerRound, overrides.Dooms);

        var fires = rng.Fork("ucob-p2-fires");
        var fireOrder = fires.Shuffle(PerRole.All);
        var rolledFires = PlaceFires(fireOrder, overrides.Fire.Resolve(player));
        Fires = overrides.Fires is { Count: Fireballs } pinnedFires ? pinnedFires : rolledFires;

        var ices = rng.Fork("ucob-p2-ices");
        var rolledIces = Enumerable.Range(0, IceSequences).Select(_ => ices.Shuffle(PerRole.All)).ToList();
        Ices = overrides.Ices is { Count: IceSequences } pinnedIces ? pinnedIces : rolledIces;

        var wings = rng.Fork("ucob-p2-wings");
        var rolledWings = Enumerable.Range(0, WingsPerRound.Sum()).Select(_ => wings.NextRole()).ToList();
        Wings = overrides.Wings is { Count: 8 } pinnedWings ? pinnedWings : rolledWings;

        var beams = rng.Fork("ucob-p2-beams");
        var rolledBeams = Enumerable.Range(0, Beams).Select(_ => beams.NextRole()).ToList();
        BeamTargets = overrides.Beams is { Count: Beams } pinnedBeams ? pinnedBeams : rolledBeams;

        var raven = rng.Fork("ucob-p2-raven-dive");
        var rolledRaven = raven.NextRole();
        RavenDive = overrides.RavenDive ?? rolledRaven;

        // The markers go down this order, passing over the tank she holds as each is dealt.
        var markers = rng.Fork("ucob-p2-dive-markers");
        var rolledMarkers = markers.Shuffle(PerRole.All);
        DiveMarkerOrder = overrides.DiveMarkers is { Count: > DiveMarkerCount } pinnedMarkers ? pinnedMarkers : rolledMarkers;
        ForcedDiveMarkers = overrides.DiveMarker.Resolve(player)
            .ToDictionary(forced => forced.Role, forced => forced.Value == UcobP2DiveMarker.None ? (int?)null : (int)forced.Value);

        // The second set takes the other layout three times in four.
        var cones = rng.Fork("ucob-p2-cones");
        var firstOffset = cones.NextBool();
        var rolledCones = new[] { firstOffset, cones.NextDouble() < 0.75 ? !firstOffset : firstOffset };
        ConesOffset = overrides.ConesOffset is { Count: ConeSets } pinnedCones ? pinnedCones : rolledCones;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, UcobP2NaelParts.All);
    }

    private static (int Set, int Index) DoomSlot(UcobP2Doom doom) => doom switch
    {
        UcobP2Doom.FirstSix => (0, 0), UcobP2Doom.FirstTen => (0, 1),
        UcobP2Doom.SecondSix => (1, 0), UcobP2Doom.SecondTen => (1, 1), UcobP2Doom.SecondSixteen => (1, 2),
        UcobP2Doom.ThirdSix => (2, 0), UcobP2Doom.ThirdTen => (2, 1), _ => (2, 2),
    };

    // Each forced seat trades places with whoever the roll put in its slot (any of its round's, with no index). A slot an
    // earlier seat was forced into stays theirs: the settings flag that as a conflict.
    private static IReadOnlyList<IReadOnlyList<PartyRole>> Place(IReadOnlyList<IReadOnlyList<PartyRole>> rolled,
        IEnumerable<(PartyRole Seat, int Set, int? Index)> forced)
    {
        var sets = rolled.Select(set => set.ToList()).ToList();
        var placed = new HashSet<PartyRole>();
        foreach (var (seat, set, index) in forced)
        {
            var from = sets.FindIndex(members => members.Contains(seat));
            if (from < 0) continue;
            var at = sets[from].IndexOf(seat);
            if (index is null && from == set)
            {
                placed.Add(seat);
                continue;
            }
            var to = index ?? sets[set].FindIndex(other => !placed.Contains(other));
            if (to < 0 || to >= sets[set].Count || placed.Contains(sets[set][to])) continue;
            (sets[from][at], sets[set][to]) = (sets[set][to], sets[from][at]);
            placed.Add(seat);
        }
        return sets.Select(set => (IReadOnlyList<PartyRole>)set).ToList();
    }

    // The rolled order's first four take the Fires, each forced seat in its own; a seat that refuses one hands it to
    // the next in the order who neither holds one nor refuses.
    private static List<PartyRole> PlaceFires(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, UcobP2Fire Value)> forced)
    {
        var fires = order.Take(Fireballs).ToList();
        var placed = new HashSet<PartyRole>();
        foreach (var (seat, fire) in forced.Where(pick => pick.Value != UcobP2Fire.None))
        {
            var slot = (int)fire;
            if (placed.Contains(fires[slot])) continue;
            var at = fires.IndexOf(seat);
            if (at >= 0) (fires[at], fires[slot]) = (fires[slot], fires[at]);
            else fires[slot] = seat;
            placed.Add(seat);
        }
        var refused = forced.Where(pick => pick.Value == UcobP2Fire.None).Select(pick => pick.Role).ToHashSet();
        for (var slot = 0; slot < fires.Count; slot++)
        {
            if (!refused.Contains(fires[slot])) continue;
            var stand = order.Where(other => !refused.Contains(other) && !fires.Contains(other)).Cast<PartyRole?>().FirstOrDefault();
            if (stand is { } other) fires[slot] = other;
        }
        return fires;
    }

    private static IReadOnlyList<IReadOnlyList<PartyRole>> Split(Rng rng, IReadOnlyList<int> sizes, IReadOnlyList<IReadOnlyList<PartyRole>>? pinned)
    {
        var order = rng.Shuffle(PerRole.All);
        var taken = 0;
        var rolled = sizes.Select(size =>
        {
            var set = (IReadOnlyList<PartyRole>)order.Skip(taken).Take(size).ToList();
            taken += size;
            return set;
        }).ToList();
        return pinned is { } sets && sets.Count == sizes.Count ? sets : rolled;
    }
}
