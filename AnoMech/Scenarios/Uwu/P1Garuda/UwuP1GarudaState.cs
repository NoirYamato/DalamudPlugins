using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu.P1Garuda;

// One run's setup, every roll drawn here in the fight's order from the phase's own fork, each whether or not it is
// forced, so forcing one leaves the others as the seed had them. Below the rolls, what the run learns as it plays (where
// the songs land, the puddles to come, the bubble), which the strat reads. Its times are on the phase's clock, which
// runs from the pull whatever part the run starts from.
public sealed class UwuP1GarudaState
{
    private const string GarudasRolls = "uwu-p1-garuda";
    public const int FeatherRains = 5;
    public const int FeatherRainTargets = 5;

    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] NonTanks = PerRole.All.Where(seat => !seat.IsTank()).ToArray();

    // Where the Satin Plumes come in, about 16.5 y out, each set on four of them at random. Compass: -Z is north.
    public static readonly Vector2[] SatinSpots =
    [
        new(4f, -16f), new(12f, -12f), new(16f, -4f), new(16f, 4f), new(12f, 12f), new(4f, 16f),
        new(-4f, 16f), new(-12f, 12f), new(-16f, 4f), new(-16f, -4f), new(-12f, -12f), new(-4f, -16f),
    ];

    public PartyRole MistralSongHealer { get; }
    public IReadOnlyList<Vector2> FirstSatins { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> FeatherRainBaits { get; }
    public IReadOnlyList<PartyRole> FrictionTargets { get; }
    public IReadOnlyList<Vector2> SecondSatins { get; }

    // The sisters' two cardinals (Suparna on the first, Chirada on the second) and the two non-tanks their songs mark,
    // Suparna's first.
    public IReadOnlyList<UwuP1Cardinal> SisterCardinals { get; }
    public IReadOnlyList<PartyRole> SistersSongTargets { get; }

    // The strat's picks the settings make.
    public PartyRole CleansesFirst { get; }
    public PartyRole CleansesSecond => CleansesFirst == PartyRole.MeleeDpsA ? PartyRole.MeleeDpsB : PartyRole.MeleeDpsA;
    public PartyRole TakesTheLight { get; }

    // Where the run starts (Start from), and when that is on the phase's clock.
    public UwuP1GarudaPart StartsWith { get; }
    public float StartsAt => UwuP1GarudaParts.FightClock(StartsWith);

    public List<Puddle> Puddles { get; } = [];
    public Vector2? Bubble { get; set; }
    public Vector2? BubbleWas { get; set; }
    public Vector2? SongLanded { get; set; }

    public readonly record struct Puddle(Vector2 Centre, float Radius, float From, float LandsAt);

    public UwuP1GarudaState(Rng rng, SimParty party, UwuP1GarudaStateOverrides overrides)
    {
        var rolls = rng.Fork(GarudasRolls);
        var songHealer = Healers[rolls.Next(Healers.Length)];
        var firstSatins = rolls.Shuffle(SatinSpots).Take(4).ToList();
        var featherRains = Enumerable.Range(0, FeatherRains).Select(_ => (IReadOnlyList<PartyRole>)rolls.Shuffle(PerRole.All).Take(FeatherRainTargets).ToList()).ToList();
        var frictions = new[] { rolls.NextRole(), rolls.NextRole() };
        var secondSatins = rolls.Shuffle(SatinSpots).Take(4).ToList();
        var cardinals = rolls.Shuffle(Enum.GetValues<UwuP1Cardinal>()).Take(2).ToList();
        var songOrder = rolls.Shuffle(NonTanks);

        MistralSongHealer = overrides.MistralSongHealer is { } healer ? healer == UwuP1Healer.H1 ? PartyRole.RegenHealer : PartyRole.ShieldHealer : songHealer;
        FirstSatins = firstSatins;
        FeatherRainBaits = overrides.FeatherRainBaitsPin ?? featherRains;
        FrictionTargets = overrides.FrictionTargetsPin ?? frictions;
        SecondSatins = secondSatins;
        SisterCardinals = overrides.Sisters is { } pair ? Cardinals(pair) : cardinals;
        SistersSongTargets = overrides.SistersSongTargetsPin ?? PickSongTargets(songOrder, overrides.SistersMistralSong.Resolve(party.PlayerRole));
        CleansesFirst = overrides.CleansesFirst == UwuP1Melee.M2 ? PartyRole.MeleeDpsB : PartyRole.MeleeDpsA;
        TakesTheLight = overrides.TakesTheLight == UwuP1Healer.H2 ? PartyRole.ShieldHealer : PartyRole.RegenHealer;
        StartsWith = StartFromSetting.Of(overrides.StartFrom, UwuP1GarudaParts.All);
    }

    // The asked seats first, in the roll's order, then the roll's others; a seat asked to go without is skipped.
    private static List<PartyRole> PickSongTargets(IReadOnlyList<PartyRole> order, IReadOnlyList<(PartyRole Role, bool Value)> asked)
    {
        var wants = asked.Where(choice => choice.Value && !choice.Role.IsTank()).Select(choice => choice.Role).ToHashSet();
        var refuses = asked.Where(choice => !choice.Value).Select(choice => choice.Role).ToHashSet();
        return order.Where(wants.Contains)
            .Concat(order.Where(seat => !wants.Contains(seat) && !refuses.Contains(seat)))
            .Concat(order.Where(refuses.Contains))
            .Take(2)
            .ToList();
    }

    private static List<UwuP1Cardinal> Cardinals(UwuP1SisterPair pair) => pair switch
    {
        UwuP1SisterPair.NorthEast => [UwuP1Cardinal.North, UwuP1Cardinal.East],
        UwuP1SisterPair.NorthSouth => [UwuP1Cardinal.North, UwuP1Cardinal.South],
        UwuP1SisterPair.NorthWest => [UwuP1Cardinal.North, UwuP1Cardinal.West],
        UwuP1SisterPair.EastSouth => [UwuP1Cardinal.East, UwuP1Cardinal.South],
        UwuP1SisterPair.EastWest => [UwuP1Cardinal.East, UwuP1Cardinal.West],
        _ => [UwuP1Cardinal.South, UwuP1Cardinal.West],
    };

    public static Vector2 Towards(UwuP1Cardinal cardinal) => cardinal switch
    {
        UwuP1Cardinal.North => new(0f, -1f),
        UwuP1Cardinal.East => new(1f, 0f),
        UwuP1Cardinal.South => new(0f, 1f),
        _ => new(-1f, 0f),
    };

    public void AddPuddle(Vector3 at, float radius, float from, float landsAt) => Puddles.Add(new Puddle(new Vector2(at.X, at.Z), radius, from, landsAt));
}
