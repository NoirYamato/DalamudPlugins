using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amr.Gorai.AmrGoraiConstants;

namespace AnoMech.Scenarios.Amr.Gorai;

public enum AmrColour { Orange, Blue }

// A hand's or a tower's colour and the wave it is due in, counted from zero.
public readonly record struct AmrHand(AmrColour Colour, int Wave);

public readonly record struct AmrTower(Vector2 Spot, AmrHand Takes);

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AmrGoraiState
{
    public AmrGoraiPart StartsWith { get; }
    public float StartsAt { get; }

    public AmrSeal FirstSeal { get; }
    public AmrCorner LoneBall { get; }

    public IReadOnlyDictionary<PartyRole, AmrFirstHand> FirstHands { get; }
    // Two for each of the four waves.
    public IReadOnlyList<AmrTower> FirstTowers { get; }
    public IReadOnlyList<PartyRole> FirstTethers { get; }

    public AmrBolts Bolts { get; }
    public bool SpreadsGoOffFirst { get; }
    public IReadOnlyList<PartyRole> LaterStacks { get; }

    public IReadOnlyDictionary<PartyRole, AmrNumber> Numbers { get; }

    // The way from the middle to the half of the room with the orange towers.
    public Vector2 ToTheOrangeHalf { get; }
    public IReadOnlyDictionary<PartyRole, AmrLastHand> LastHands { get; }
    // The set ones, four for each of the first two waves.
    public IReadOnlyList<AmrTower> LastTowers { get; }
    public AmrFlicker Flicker { get; }

    public AmrSeal LastSeal { get; }

    // The run's own, for the strat to look at.
    internal SimEnemy? Gorai { get; set; }
    internal List<SimTether> Purgations { get; } = [];
    internal List<AmrTower> DroppedTowers { get; } = [];

    public AmrGoraiState(Rng rng, SimParty party, AmrGoraiStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AmrGoraiParts.FightClock(StartsWith);

        FirstSeal = Seal(rng, party, overrides.FirstRocks, overrides.FirstBallad ?? Other(overrides.LastBallad), overrides.FirstSparks);
        LoneBall = rng.NextValue(overrides.LoneBall);

        FirstHands = SeatDeal.Of(rng, party.Seats, Enum.GetValues<AmrFirstHand>(), overrides.FirstHands.Resolve(party));
        FirstTowers = RollFirstTowers(rng);
        FirstTethers = rng.Shuffle(party.Seats.Roles.ToList()).Take(2).ToList();

        Bolts = new AmrBolts(rng.NextValue(overrides.Lanes), Mirrored(rng, overrides.LanesMirrored));
        SpreadsGoOffFirst = rng.NextValue(overrides.FirstToGoOff) == AmrFirstSparks.Spreads;
        LaterStacks = Stacks(rng, party, overrides.LaterSparks);

        Numbers = SeatDeal.Of(rng, party.Seats, Enum.GetValues<AmrNumber>(), overrides.Numbers.Resolve(party));

        ToTheOrangeHalf = Way(rng.NextValue(overrides.OrangeHalf));
        LastHands = RollLastHands(rng, party, overrides);
        LastTowers = [.. SetTowers(InnerTowersOf, 0), .. SetTowers(CornerTowersOf, 1)];
        Flicker = new AmrFlicker(rng.Next(2) == 0, rng.Next(2) == 0);

        // UNVERIFIED: that the two seals never bring the same rocks, and that each other layout is as likely.
        var others = Enum.GetValues<AmrRocks>().Where(rocks => rocks != FirstSeal.Rocks).ToList();
        var lastRocks = others[rng.Next(others.Count)];
        LastSeal = Seal(rng, party, overrides.LastRocks ?? lastRocks, Other(FirstSeal.Ballad), overrides.LastSparks);
    }

    // The two seals never bring the same ballad.
    private static AmrBallad? Other(AmrBallad? ballad) => ballad switch
    {
        AmrBallad.Red => AmrBallad.Blue,
        AmrBallad.Blue => AmrBallad.Red,
        _ => null,
    };

    private static AmrSeal Seal(Rng rng, SimParty party, AmrRocks? rocks, AmrBallad? ballad, PerRoleSetting<AmrSpark> sparks) =>
        new(rng.NextValue(rocks), rng.NextValue(ballad), Stacks(rng, party, sparks));

    private static readonly AmrSpark[] TwoCarryAStack = [AmrSpark.Stack, AmrSpark.Stack, AmrSpark.None, AmrSpark.None];

    private static List<PartyRole> Stacks(Rng rng, SimParty party, PerRoleSetting<AmrSpark> picks) =>
        SeatDeal.Of(rng, party.Seats, TwoCarryAStack, picks.Resolve(party)).Where(held => held.Value == AmrSpark.Stack).Select(held => held.Key).Order().ToList();

    private static bool Mirrored(Rng rng, bool? pinned)
    {
        var rolled = rng.Next(2) == 0;
        return pinned ?? rolled;
    }

    public static Vector2 Way(AmrSide side) => side switch
    {
        AmrSide.North => new(0f, -1f),
        AmrSide.East => new(1f, 0f),
        AmrSide.South => new(0f, 1f),
        _ => new(-1f, 0f),
    };

    public static Vector2 Way(AmrCorner corner) => corner switch
    {
        AmrCorner.NorthWest => new(-1f, -1f),
        AmrCorner.NorthEast => new(1f, -1f),
        AmrCorner.SouthWest => new(-1f, 1f),
        _ => new(1f, 1f),
    };

    // The four in the corners and two nearer the middle, each out of the lone one's reach.
    public IReadOnlyList<Vector2> BallsOfLevin
    {
        get
        {
            var lone = Way(LoneBall);
            return
            [
                .. Enum.GetValues<AmrCorner>().Select(corner => Way(corner) * 15f),
                new(-lone.X * 10f, lone.Y * 5f), new(lone.X * 5f, -lone.Y * 10f),
            ];
        }
    }

    // -- The first Reincarnation --

    public static IReadOnlyList<AmrHand> Hands(AmrFirstHand hand) => hand switch
    {
        AmrFirstHand.OrangeOneBlueThree => [new(AmrColour.Orange, 0), new(AmrColour.Blue, 2)],
        AmrFirstHand.BlueOneOrangeThree => [new(AmrColour.Blue, 0), new(AmrColour.Orange, 2)],
        AmrFirstHand.OrangeTwoBlueFour => [new(AmrColour.Orange, 1), new(AmrColour.Blue, 3)],
        _ => [new(AmrColour.Blue, 1), new(AmrColour.Orange, 3)],
    };

    // Each colour takes each of its four places once, and the first wave's two are 135 degrees apart.
    private static List<AmrTower> RollFirstTowers(Rng rng)
    {
        var blue = rng.Shuffle(Enum.GetValues<AmrSide>().ToList());
        var farCorners = Enum.GetValues<AmrCorner>().Where(corner => Vector2.Dot(Way(corner), Way(blue[0])) < 0f).ToList();
        var first = farCorners[rng.Next(farCorners.Count)];
        List<AmrCorner> orange = [first, .. rng.Shuffle(Enum.GetValues<AmrCorner>().Where(corner => corner != first).ToList())];
        return Enumerable.Range(0, 4).SelectMany(wave => new[]
        {
            new AmrTower(Vector2.Normalize(Way(orange[wave])) * Geometry.FirstTowersStandOut, new(AmrColour.Orange, wave)),
            new AmrTower(Way(blue[wave]) * Geometry.FirstTowersStandOut, new(AmrColour.Blue, wave)),
        }).ToList();
    }

    // -- The last Reincarnation --

    public static IReadOnlyList<AmrColour> Hands(AmrLastHand hand) => hand switch
    {
        AmrLastHand.OrangeOrangeBlue => [AmrColour.Orange, AmrColour.Orange, AmrColour.Blue],
        AmrLastHand.OrangeOrangeOrange => [AmrColour.Orange, AmrColour.Orange, AmrColour.Orange],
        AmrLastHand.BlueBlueBlue => [AmrColour.Blue, AmrColour.Blue, AmrColour.Blue],
        _ => [AmrColour.Blue, AmrColour.Blue, AmrColour.Orange],
    };

    public static AmrColour Other(AmrColour colour) => colour == AmrColour.Orange ? AmrColour.Blue : AmrColour.Orange;

    // The tower a prayer drops is never of the colour its holder's third hand is.
    public static AmrColour Prayer(AmrLastHand hand) => Other(Hands(hand)[2]);

    private static readonly IReadOnlyDictionary<AmrHandsMix, AmrLastHand[]> Mixes = new Dictionary<AmrHandsMix, AmrLastHand[]>
    {
        [AmrHandsMix.Full] = [AmrLastHand.OrangeOrangeBlue, AmrLastHand.OrangeOrangeBlue, AmrLastHand.BlueBlueOrange, AmrLastHand.BlueBlueOrange],
        [AmrHandsMix.Half] = Enum.GetValues<AmrLastHand>(),
    };

    // Whether these can be held at once under a mix, or under either.
    public static bool Deals(AmrHandsMix? mix, IReadOnlyCollection<AmrLastHand> hands) => Mixes.Any(one => (mix is null || one.Key == mix)
        && hands.Distinct().All(hand => one.Value.Count(held => held == hand) >= hands.Count(held => held == hand)));

    private static IReadOnlyDictionary<PartyRole, AmrLastHand> RollLastHands(Rng rng, SimParty party, AmrGoraiStateOverrides overrides)
    {
        var picks = overrides.LastHands.Resolve(party);
        var rolled = rng.NextValue<AmrHandsMix>();
        var held = picks.Select(pick => pick.Value).ToList();
        var mix = overrides.LastHandsMix ?? (Deals(rolled, held) ? rolled : Enum.GetValues<AmrHandsMix>().Where(one => Deals(one, held)).Append(rolled).First());
        return SeatDeal.Of(rng, party.Seats, Mixes[mix], picks);
    }

    public Vector2 HalfOf(AmrColour colour) => colour == AmrColour.Orange ? ToTheOrangeHalf : -ToTheOrangeHalf;

    // From one quarter of a half to the other: south or east.
    public Vector2 AlongTheHalves => new(MathF.Abs(ToTheOrangeHalf.Y), MathF.Abs(ToTheOrangeHalf.X));

    private IEnumerable<AmrTower> SetTowers(Func<Vector2, IEnumerable<Vector2>> of, int wave) =>
        new[] { AmrColour.Orange, AmrColour.Blue }.SelectMany(colour => of(HalfOf(colour)).Select(spot => new AmrTower(spot, new(colour, wave))));

    private IEnumerable<Vector2> InnerTowersOf(Vector2 half) => [(half - AlongTheHalves) * Geometry.InnerTowers, (half + AlongTheHalves) * Geometry.InnerTowers];
    private IEnumerable<Vector2> CornerTowersOf(Vector2 half) => [(half - AlongTheHalves) * Geometry.OuterTowers, (half + AlongTheHalves) * Geometry.OuterTowers];
}
