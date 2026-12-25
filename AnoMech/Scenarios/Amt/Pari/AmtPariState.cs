using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Amt.Pari;

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AmtPariState
{
    public const int FlamesMarked = 2;

    private const int CutsASet = 4, PillarsInTheFight = 8;

    public AmtPariPart StartsWith { get; }
    public float StartsAt { get; }

    public AmtArm FireflightArm { get; }
    // The wall she rides to second; her last ride goes straight across from it.
    public AmtSide FireflightSide { get; }
    public AmtShare FireflightShare { get; }
    public PartyRole FireflightStackOn { get; }

    public AmtArm WheelArm { get; }
    public AmtCorner WheelCorner { get; }
    public AmtShare WheelShare { get; }
    public IReadOnlyList<AmtClone> Wheel { get; }
    // UNVERIFIED: whom Kindled Flame's two stacks go at.
    public IReadOnlyList<PartyRole> WheelStacks { get; }

    public AmtArm NightsArm { get; }
    public IReadOnlyList<AmtHalf> Nights { get; }
    public IReadOnlyList<AmtBait> Baits { get; }
    // Which of the three who don't bait each Fire Well goes at, by their seats' order (UNVERIFIED: whom it picks).
    public IReadOnlyList<int> FireWells { get; }

    public IReadOnlyDictionary<PartyRole, AmtCurse> Curses { get; }
    public AmtBurning Burning { get; }
    public AmtShuffle Shuffle { get; }

    public AmtStains Stains { get; }
    // Four waves of four.
    public IReadOnlyList<IReadOnlyList<Vector2>> StainsAt { get; }
    // Two at a time; where they stand as the bar starts is where the pillars rise.
    public IReadOnlyList<PartyRole> Pillars { get; }
    public AmtChained Chained { get; }
    public IReadOnlyList<(PartyRole One, PartyRole Other, AmtLetter Letter)> Chains { get; }

    public AmtDoubles Doubles { get; }
    // The first two move first.
    public IReadOnlyList<AmtDouble> Clones { get; }
    // Two sets of four, a tower in each quarter of the floor.
    public IReadOnlyList<IReadOnlyList<Vector2>> Towers { get; }

    public AmtKindled Kindled { get; }
    public IReadOnlyList<PartyRole> Flames { get; }

    public AmtArm CharmedArm { get; }
    public IReadOnlyList<AmtHalf> CharmedNights { get; }
    // Four sets of two, lit in the order they go off.
    public IReadOnlyList<IReadOnlyList<Vector2>> Baubles { get; }

    // The run's own, for the strat to look at: her, the pillars' fires, whom each clone at Doubling is on, and where each of them
    // goes once its spot is set.
    internal SimEnemy? Pari { get; set; }
    internal List<Vector2> PillarsBurn { get; } = [];
    internal Dictionary<AmtDouble, PartyRole> CloneIsOn { get; } = [];
    internal Dictionary<AmtDouble, Vector2> CloneGoesTo { get; } = [];

    public AmtPariState(Rng rng, SimParty party, AmtPariStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AmtPariParts.FightClock(StartsWith);
        var seats = party.Seats.Roles;

        FireflightArm = Picked(overrides.FireflightArm, rng);
        FireflightSide = Picked(overrides.FireflightSide, rng);
        FireflightShare = Picked(overrides.FireflightShare, rng);
        FireflightStackOn = seats[rng.Next(seats.Count)];

        WheelArm = Picked(overrides.WheelArm, rng);
        WheelCorner = Picked(overrides.WheelCorner, rng);
        WheelShare = Picked(overrides.WheelShare, rng);
        Wheel = AmtPariPlaces.Wheel(WheelArm, WheelCorner);
        WheelStacks = rng.Next(2) == 0 ? [MainTank, RegenHealer] : [MeleeDpsA, PhysRangedDps];

        NightsArm = Picked(overrides.NightsArm, rng);
        Nights = Halves(Picked(overrides.NightsFirst, rng), Picked(overrides.NightsChange, rng));
        Baits = Of(Picked(overrides.NightsBaits, rng));
        FireWells = Enumerable.Range(0, CutsASet).Select(_ => rng.Next(seats.Count - 1)).ToList();

        Burning = Picked(overrides.Burning, rng);
        Curses = SeatDeal.Of(rng, party.Seats, Enum.GetValues<AmtCurse>(), overrides.Curses.Resolve(party));
        var shuffles = AmtShuffle.All.Where(one => one.CloneArm == (overrides.CurseClone ?? one.CloneArm)).ToList();
        var shuffle = rng.Next(AmtShuffle.All.Count);
        Shuffle = overrides.Shuffle is { } asked ? AmtShuffle.All[asked] : shuffles[shuffle % shuffles.Count];

        Stains = Picked(overrides.Stains, rng);
        StainsAt = WavesOfNorthThenEast.Select(wave => (IReadOnlyList<Vector2>)wave.Select(stain => stain * Stains.Way()).ToList()).ToList();
        var pillars = Enumerable.Range(0, PillarsInTheFight / 2).SelectMany(_ => Shuffled(seats, rng).Take(2)).ToList();
        Pillars = overrides.Pillars ?? pillars;
        Chained = Picked(overrides.Chained, rng);
        var tanksLetter = (AmtLetter)rng.Next(2);
        var tanks = Chained switch { AmtChained.TankWithHealer => RegenHealer, AmtChained.TankWithMelee => MeleeDpsA, _ => PhysRangedDps };
        var others = seats.Where(role => role != MainTank && role != tanks).ToList();
        Chains = [(MainTank, tanks, tanksLetter), (others[0], others[1], tanksLetter == AmtLetter.Alpha ? AmtLetter.Beta : AmtLetter.Alpha)];

        Doubles = Picked(overrides.Doubles, rng);
        Clones = Doubles.Clones();
        var bySideWalls = rng.Next(1 << 4);
        bySideWalls = overrides.TowersBySideWalls ?? bySideWalls;
        Towers = Enumerable.Range(0, 2).Select(set => (IReadOnlyList<Vector2>)Enum.GetValues<AmtCorner>()
            .Select(corner => AmtPariPlaces.Tower(corner.Way(), (bySideWalls >> (int)corner & 1) != set)).ToList()).ToList();

        var kindled = rng.Next(AmtKindled.All.Count);
        Kindled = AmtKindled.All[overrides.Kindled ?? kindled];
        Flames = SeatDeal.Of(rng, party.Seats, [AmtFlame.Marked, AmtFlame.Marked, AmtFlame.Unmarked, AmtFlame.Unmarked], overrides.Flames.Resolve(party))
            .Where(held => held.Value == AmtFlame.Marked).Select(held => held.Key).Order().ToList();

        CharmedArm = Picked(overrides.CharmedArm, rng);
        CharmedNights = Halves(Picked(overrides.CharmedFirst, rng), Picked(overrides.CharmedChange, rng));
        var baubles = rng.Next(CharmedBaubles.Count);
        Baubles = CharmedBaubles[overrides.Baubles ?? baubles];
    }

    public bool Burns(PartyRole role) => Curses.TryGetValue(role, out var held) && (held == AmtCurse.FirstSolitude
        || (Burning == AmtBurning.BothSolitudes) == (held == AmtCurse.SecondSolitude));

    public IReadOnlyList<(AmtDouble Clone, PartyRole On)> ClonesOn(int set)
        => Clones.Skip(set * 2).Take(2).Where(CloneIsOn.ContainsKey).Select(clone => (clone, CloneIsOn[clone])).ToList();

    private static List<AmtHalf> Halves(AmtHalf first, AmtChange change)
        => Enumerable.Range(0, CutsASet).Select(cut => cut <= (int)change ? first : first.Other()).ToList();

    private static IReadOnlyList<AmtBait> Of(AmtBaits baits) => baits switch
    {
        AmtBaits.NearNearFarFar => [AmtBait.Near, AmtBait.Near, AmtBait.Far, AmtBait.Far],
        AmtBaits.NearFarFarNear => [AmtBait.Near, AmtBait.Far, AmtBait.Far, AmtBait.Near],
        AmtBaits.FarNearNearFar => [AmtBait.Far, AmtBait.Near, AmtBait.Near, AmtBait.Far],
        _ => [AmtBait.Far, AmtBait.Far, AmtBait.Near, AmtBait.Near],
    };

    private static readonly IReadOnlyList<Vector2[]> WavesOfNorthThenEast =
    [
        [new(-15f, 5f), new(-5f, 15f), new(5f, 15f), new(15f, -5f)],
        [new(-15f, -5f), new(-5f, -5f), new(-5f, 5f), new(5f, 5f)],
        [new(-15f, -15f), new(-5f, -15f), new(15f, -15f), new(15f, 15f)],
        [new(-15f, 15f), new(5f, -15f), new(5f, -5f), new(15f, 5f)],
    ];

    private static readonly IReadOnlyList<IReadOnlyList<Vector2[]>> CharmedBaubles =
    [
        [[new(-5f, -10f), new(15f, -20f)], [new(-15f, -10f), new(5f, -20f)], [new(-5f, -20f), new(15f, -10f)], [new(-15f, -20f), new(5f, -10f)]],
        [[new(-15f, -20f), new(-5f, -10f)], [new(5f, -10f), new(15f, -20f)], [new(5f, -20f), new(15f, -10f)], [new(-15f, -10f), new(-5f, -20f)]],
        [[new(5f, -10f), new(15f, -20f)], [new(-15f, -20f), new(-5f, -10f)], [new(-15f, -10f), new(-5f, -20f)], [new(5f, -20f), new(15f, -10f)]],
        [[new(-15f, -20f), new(5f, -10f)], [new(-5f, -20f), new(15f, -10f)], [new(-15f, -10f), new(5f, -20f)], [new(-5f, -10f), new(15f, -20f)]],
    ];

    private static T Picked<T>(T? picked, Rng rng) where T : struct, Enum
    {
        var all = Enum.GetValues<T>();
        var rolled = all[rng.Next(all.Length)];
        return picked ?? rolled;
    }

    private static List<T> Shuffled<T>(IReadOnlyList<T> cards, Rng rng)
    {
        var left = cards.ToList();
        var order = new List<T>();
        while (left.Count > 0)
        {
            var at = rng.Next(left.Count);
            order.Add(left[at]);
            left.RemoveAt(at);
        }
        return order;
    }
}
