using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ass.Gladiator;

// One Specter of Might: how often the mirage at the west corner glows and the one at the east, never the same.
public readonly record struct AssSpecters(AssGlows West, AssGlows East);

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AssGladiatorState
{
    public const int Waves = 4;

    private const float ShortOf = 0.9f, PastByAGlow = 5.35f;

    public AssGladiatorPart StartsWith { get; }
    public float StartsAt { get; }

    public IReadOnlyList<AssSpecters> Specters { get; }

    public IReadOnlyDictionary<PartyRole, AssCurse> Curses { get; }
    public bool SpreadsFirst { get; }
    public AssGlows Ring { get; }

    public AssVisages Hateful { get; }
    public AssVisages Accursed { get; }
    public IReadOnlyDictionary<PartyRole, AssFate> Fates { get; }

    // Where Sundered Remains' first pair goes off after the middle, and the axis of the first two towers.
    public AssAxis FirstCircles { get; }
    public AssAxis FirstTowers { get; }
    public IReadOnlyDictionary<PartyRole, AssLine> Lines { get; }

    // The run's own, for the strat to look at.
    internal SimEnemy? Gladiator { get; set; }

    public AssGladiatorState(Rng rng, SimParty party, AssGladiatorStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AssGladiatorParts.FightClock(StartsWith);
        Specters = Enumerable.Range(0, Waves).Select(wave => Glows(overrides.Wave(wave), (AssSpecterGlows)rng.Next(SpecterGlows.Count))).ToList();
        Curses = Deal(rng, party.Seats, CursesDealt, overrides.Curse.Resolve(party), CanHold);
        var spreadsFirst = rng.Next(2) == 0;
        SpreadsFirst = overrides.SpreadsFirst ?? spreadsFirst;
        var ring = (AssGlows)rng.Next(3);
        Ring = overrides.Ring ?? ring;
        var (hateful, accursed) = TwoOf(rng, overrides);
        Hateful = AssVisages.All[hateful];
        Accursed = AssVisages.All[accursed];
        Fates = Deal(rng, party.Seats, FatesDealt, overrides.Fate.Resolve(party), (_, _) => true);
        var circles = (AssAxis)rng.Next(2);
        FirstCircles = overrides.FirstCircles ?? circles;
        var towers = (AssAxis)rng.Next(2);
        FirstTowers = overrides.FirstTowers ?? towers;
        Lines = Deal(rng, party.Seats, LinesDealt, overrides.Line.Resolve(party), (_, _) => true);
    }

    private static readonly IReadOnlyDictionary<AssSpecterGlows, AssSpecters> SpecterGlows = new Dictionary<AssSpecterGlows, AssSpecters>
    {
        [AssSpecterGlows.OneAndTwo] = new(AssGlows.One, AssGlows.Two),
        [AssSpecterGlows.TwoAndOne] = new(AssGlows.Two, AssGlows.One),
        [AssSpecterGlows.OneAndThree] = new(AssGlows.One, AssGlows.Three),
        [AssSpecterGlows.ThreeAndOne] = new(AssGlows.Three, AssGlows.One),
        [AssSpecterGlows.TwoAndThree] = new(AssGlows.Two, AssGlows.Three),
        [AssSpecterGlows.ThreeAndTwo] = new(AssGlows.Three, AssGlows.Two),
    };

    private static AssSpecters Glows(AssSpecterGlows? picked, AssSpecterGlows rolled) => SpecterGlows[picked ?? rolled];

    // Two casts never bring the same visages.
    private static (int Hateful, int Accursed) TwoOf(Rng rng, AssGladiatorStateOverrides overrides)
    {
        var rolled = rng.Next(AssVisages.All.Count);
        var further = 1 + rng.Next(AssVisages.All.Count - 1);
        var accursed = (int?)overrides.Accursed;
        var hateful = (int?)overrides.Hateful ?? (rolled == accursed ? Turned(rolled) : rolled);
        return (hateful, accursed ?? Turned(hateful));

        int Turned(int one) => (one + further) % AssVisages.All.Count;
    }

    // How far past the middle, along its diagonal, a mirage's rush ends.
    public static float RunsPast(AssGlows glows) => glows == AssGlows.One ? -ShortOf : PastByAGlow * (int)glows - ShortOf;

    // The first two waves' mirages come at the two north corners, then the two south ones, and so do the last two's.
    public static bool FromTheNorth(int wave) => wave % 2 == 0;

    public static float RingReaches(AssGlows glows) => 8f + 5f * (int)glows;

    // UNVERIFIED: that the stack never goes to the tank.
    public static bool CanHold(PartyRole role, AssCurse curse) => curse != AssCurse.Stack || !role.IsTank();

    private static readonly AssCurse[] CursesDealt = [AssCurse.Stack, AssCurse.Puddle, AssCurse.SpreadAlone, AssCurse.SpreadAlone];
    private static readonly AssFate[] FatesDealt = [AssFate.GildedTwice, AssFate.SilveredTwice, AssFate.OneOfEach, AssFate.OneOfEach];
    private static readonly AssLine[] LinesDealt = [AssLine.First, AssLine.First, AssLine.Second, AssLine.Second];

    // Every deal of the four cards the seats may hold is as likely as the next. A pick no deal can give along with the seats'
    // before it is left out.
    private static IReadOnlyDictionary<PartyRole, T> Deal<T>(Rng rng, PartySeats seats, T[] cards, IReadOnlyList<(PartyRole Role, T Card)> picks,
        Func<PartyRole, T, bool> canHold) where T : struct, Enum
    {
        var deals = Orders(cards)
            .Select(order => seats.Roles.Zip(order).ToDictionary(pair => pair.First, pair => pair.Second))
            .Where(deal => deal.All(held => canHold(held.Key, held.Value)))
            .ToList();
        foreach (var (role, card) in picks)
            if (deals.Where(deal => deal[role].Equals(card)).ToList() is { Count: > 0 } left) deals = left;
        return deals[rng.Next(deals.Count)];
    }

    private static IEnumerable<IReadOnlyList<T>> Orders<T>(IReadOnlyList<T> cards)
    {
        if (cards.Count == 0) return [[]];
        return cards.Distinct().SelectMany(first =>
        {
            var rest = cards.ToList();
            rest.Remove(first);
            return Orders(rest).Select(order => (IReadOnlyList<T>)[first, .. order]);
        });
    }
}
