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
    public static readonly IReadOnlyList<int> DoomsPerRound = [2, 3, 3];
    public static readonly IReadOnlyList<int> WingsPerRound = [2, 3, 3];
    public const int ThunderRounds = 4;
    public const int Fireballs = 4;
    public const int IceSequences = 3;
    public const int Beams = 3;
    public const int DiveMarkerCount = 3;
    public const int ConeSets = 2;

    public IReadOnlyList<bool> QuoteSecondLine { get; }
    public IReadOnlyDictionary<UcobDragon, int> Dragons { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> MeteorStreams { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Thunders { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Dooms { get; }
    public IReadOnlyList<PartyRole> Fires { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Ices { get; }
    public IReadOnlyList<PartyRole> Wings { get; }
    public IReadOnlyList<PartyRole> BeamTargets { get; }
    public PartyRole RavenDive { get; }
    public IReadOnlyList<PartyRole> DiveMarkerOrder { get; }

    // Each Thermionic Burst set's eight cones: false on the cardinals and intercardinals, true turned 20 degrees off
    // them on the four diagonals' sides (20, 70, 110, 160, ...).
    public IReadOnlyList<bool> ConesOffset { get; }

    // The run's Nael and what the strat reads of the arena; the scenario sets them.
    internal SimEnemy? Nael { get; set; }
    internal UcobLightPatches LightPatches { get; } = new();
    internal UcobNeurolinks Neurolinks { get; } = new();
    internal UcobPuddles? Hypernovas { get; set; }

    // Each divebomb's marked player as the marker is dealt, and the spot its dragons lock on.
    internal PartyRole?[] DiveMarked { get; } = new PartyRole?[DiveMarkerCount];
    internal System.Numerics.Vector3?[] DiveLocked { get; } = new System.Numerics.Vector3?[DiveMarkerCount];

    // The dragons' rim spots in the order they dive: clockwise from north.
    public IReadOnlyList<UcobDragon> DiveOrder => Dragons.OrderBy(dragon => dragon.Value).Select(dragon => dragon.Key).ToList();

    public UcobP2NaelState(Rng rng, UcobP2NaelStateOverrides overrides)
    {
        var quotes = rng.Fork("ucob-p2-quotes");
        QuoteSecondLine = Enumerable.Range(0, Quotes).Select(i =>
        {
            var rolled = quotes.NextBool();
            return overrides.QuoteSecondLine.ElementAtOrDefault(i) ?? rolled;
        }).ToList();

        var dragons = rng.Fork("ucob-p2-dragons");
        var spots = dragons.Shuffle(Enumerable.Range(0, RimSpots)).Take(5).ToList();
        var kinds = dragons.Shuffle(System.Enum.GetValues<UcobDragon>());
        var rolledDragons = kinds.Select((kind, i) => (kind, spot: spots[i])).ToDictionary(x => x.kind, x => x.spot);
        Dragons = overrides.Dragons is { Count: 5 } pinnedDragons ? pinnedDragons : rolledDragons;

        MeteorStreams = Split(rng.Fork("ucob-p2-meteor-streams"), [4, 4], overrides.MeteorStreams);
        Thunders = Split(rng.Fork("ucob-p2-thunders"), Enumerable.Repeat(2, ThunderRounds).ToList(), overrides.Thunders);
        Dooms = Split(rng.Fork("ucob-p2-dooms"), DoomsPerRound, overrides.Dooms);

        var fires = rng.Fork("ucob-p2-fires");
        var rolledFires = fires.Shuffle(PerRole.All).Take(Fireballs).ToList();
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

        // The second set takes the other layout three times in four.
        var cones = rng.Fork("ucob-p2-cones");
        var firstOffset = cones.NextBool();
        var rolledCones = new[] { firstOffset, cones.NextDouble() < 0.75 ? !firstOffset : firstOffset };
        ConesOffset = overrides.ConesOffset is { Count: ConeSets } pinnedCones ? pinnedCones : rolledCones;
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
