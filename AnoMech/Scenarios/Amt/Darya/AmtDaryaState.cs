using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

// The way a player marches from where it looks.
public enum AmtDaryaArrow { Forward, Back, Left, Right }

public static class AmtDaryaArrows
{
    public static float Turn(this AmtDaryaArrow arrow) => arrow switch
    {
        AmtDaryaArrow.Forward => 0f,
        AmtDaryaArrow.Back => 2f * Geometry.Quarter,
        AmtDaryaArrow.Left => Geometry.Quarter,
        _ => -Geometry.Quarter,
    };
}

public enum AmtDaryaMark { Yes, No }

public enum AmtDaryaAxis { NorthSouth, EastWest }

public enum AmtDaryaDiagonal { NorthEastSouthWest, NorthWestSouthEast }

public static class AmtDaryaAxes
{
    // One of the axis' two ways.
    public static float Facing(this AmtDaryaAxis axis) => axis == AmtDaryaAxis.NorthSouth ? Geometry.South : Geometry.East;

    public static float Facing(this AmtDaryaDiagonal diagonal) => diagonal == AmtDaryaDiagonal.NorthWestSouthEast ? Geometry.Quarter / 2f : -Geometry.Quarter / 2f;
}

// The two corners without a puddle.
public enum AmtDaryaFreeCorners { North, East, South, West, NorthWestSouthEast, NorthEastSouthWest }

public static class AmtDaryaCorners
{
    public static IReadOnlyList<AmtDaryaCorner> Both(this AmtDaryaFreeCorners free) => free switch
    {
        AmtDaryaFreeCorners.North => [AmtDaryaCorner.NorthWest, AmtDaryaCorner.NorthEast],
        AmtDaryaFreeCorners.East => [AmtDaryaCorner.NorthEast, AmtDaryaCorner.SouthEast],
        AmtDaryaFreeCorners.South => [AmtDaryaCorner.SouthEast, AmtDaryaCorner.SouthWest],
        AmtDaryaFreeCorners.West => [AmtDaryaCorner.SouthWest, AmtDaryaCorner.NorthWest],
        AmtDaryaFreeCorners.NorthWestSouthEast => [AmtDaryaCorner.NorthWest, AmtDaryaCorner.SouthEast],
        _ => [AmtDaryaCorner.NorthEast, AmtDaryaCorner.SouthWest],
    };
}

// An Alluring Order: everyone's arrow, and the two who take a Tidalspout after the march.
public sealed record AmtDaryaOrder(IReadOnlyDictionary<PartyRole, AmtDaryaArrow> Arrows, IReadOnlyList<PartyRole> Marked);

// Near Shore's two have to stay apart, Far Shore's together.
public enum AmtDaryaShackle { NearShore, FarShore }

// Two tied together, of whom one takes the last Hydrobullet.
public sealed record AmtDaryaPair(PartyRole Marked, PartyRole Other, AmtDaryaShackle Shackle)
{
    public IReadOnlyList<PartyRole> Both => [Marked, Other];
    public bool Has(PartyRole role) => role == Marked || role == Other;
    public PartyRole PartnerOf(PartyRole role) => role == Marked ? Other : Marked;
}

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AmtDaryaState
{
    public AmtDaryaPart StartsWith { get; }
    public float StartsAt { get; }

    public IReadOnlyList<AmtDaryaWave> FirstCall { get; }
    public AmtDaryaDiagonal FirstCones { get; }

    public AmtDaryaOrder FirstOrder { get; }
    // Where she looks as the puddles come.
    public AmtDaryaWall LooksTo { get; }
    public AmtDaryaFreeCorners FreeCorners { get; }

    public AmtDaryaCorner WallsStartAt { get; }
    public AmtDaryaAxis WallsCones { get; }

    public AmtDaryaOrder SecondOrder { get; }
    public AmtDaryaWall CrackedBubble { get; }
    public AmtDaryaAxis TreasuresCones { get; }

    public AmtDaryaLanes SecondCallsLanes { get; }
    public AmtDaryaLanes ThirdCallsLanes { get; }
    public IReadOnlyList<AmtDaryaWave> SecondCall { get; }
    public IReadOnlyList<AmtDaryaWave> ThirdCall { get; }
    public AmtDaryaDiagonal LastCones { get; }

    public IReadOnlyList<AmtDaryaPair> Shackles { get; }
    public AmtDaryaWall FirstBubbles { get; }

    // The run's own, for the strat to look at.
    internal SimEnemy? Darya { get; set; }
    internal List<AmtDaryaTile> DeadlyTiles { get; } = [];

    public AmtDaryaState(Rng rng, SimParty party, AmtDaryaStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AmtDaryaParts.FightClock(StartsWith);

        FirstCall = AmtDaryaFirstCall.Roll(rng, overrides.FirstWave);
        FirstCones = rng.NextValue(overrides.FirstCones);

        FirstOrder = RollAnOrder(rng, party, overrides.FirstArrow, overrides.FirstMark);
        LooksTo = rng.NextValue(overrides.LooksTo);
        FreeCorners = rng.NextValue(overrides.FreeCorners);

        WallsStartAt = rng.NextValue(overrides.WallsStartAt);
        WallsCones = rng.NextValue(overrides.WallsCones);

        SecondOrder = RollAnOrder(rng, party, overrides.SecondArrow, overrides.SecondMark);
        CrackedBubble = rng.NextValue(overrides.CrackedBubble);
        TreasuresCones = rng.NextValue(overrides.TreasuresCones);

        var animal = rng.Next(3);
        var second = rng.NextValue<AmtDaryaLanes>();
        var later = 1 + rng.Next(2);
        SecondCallsLanes = overrides.SecondCallsLanes ?? (overrides.ThirdCallsLanes is { } third && third == second ? third.Later(later) : second);
        ThirdCallsLanes = overrides.ThirdCallsLanes ?? SecondCallsLanes.Later(later);
        SecondCall = AmtDaryaLaneCalls.From(animal, SecondCallsLanes);
        ThirdCall = AmtDaryaLaneCalls.From(animal, ThirdCallsLanes);
        LastCones = rng.NextValue(overrides.LastCones);

        Shackles = RollTheShackles(rng, party, overrides);
        FirstBubbles = rng.NextValue(overrides.FirstBubbles);
    }

    public static readonly IReadOnlyList<AmtDaryaMark> TwoAreMarked = [AmtDaryaMark.Yes, AmtDaryaMark.Yes, AmtDaryaMark.No, AmtDaryaMark.No];

    private static AmtDaryaOrder RollAnOrder(Rng rng, SimParty party, PerRoleSetting<AmtDaryaArrow> arrows, PerRoleSetting<AmtDaryaMark> marks)
    {
        var picked = arrows.Resolve(party).ToDictionary(pick => pick.Role, pick => (AmtDaryaArrow?)pick.Value);
        var held = party.Seats.Roles.ToDictionary(role => role, role => rng.NextValue(picked.GetValueOrDefault(role)));
        var marked = SeatDeal.Of(rng, party.Seats, TwoAreMarked, marks.Resolve(party))
            .Where(mark => mark.Value == AmtDaryaMark.Yes).Select(mark => mark.Key).Order().ToList();
        return new AmtDaryaOrder(held, marked);
    }

    // Any two are tied together, each pair by either kind, and either of the two takes the Hydrobullet. A pick no deal can give along
    // with the seats' before it is left out.
    private static IReadOnlyList<AmtDaryaPair> RollTheShackles(Rng rng, SimParty party, AmtDaryaStateOverrides overrides)
    {
        var deals = EveryDeal(party.Seats.Roles).ToList();
        foreach (var (role, shackle) in overrides.Shackle.Resolve(party))
            Keep(deal => deal.Single(pair => pair.Has(role)).Shackle == shackle);
        foreach (var (role, mark) in overrides.LastMark.Resolve(party))
            Keep(deal => deal.Any(pair => pair.Marked == role) == (mark == AmtDaryaMark.Yes));
        return deals[rng.Next(deals.Count)];

        void Keep(Predicate<IReadOnlyList<AmtDaryaPair>> asPicked)
        {
            if (deals.FindAll(asPicked) is { Count: > 0 } left) deals = left;
        }
    }

    private static IEnumerable<IReadOnlyList<AmtDaryaPair>> EveryDeal(IReadOnlyList<PartyRole> roles)
    {
        foreach (var partner in roles.Skip(1))
        {
            var others = roles.Skip(1).Where(role => role != partner).ToList();
            foreach (var pair in EveryPair(roles[0], partner))
                foreach (var other in EveryPair(others[0], others[1]))
                    yield return [pair, other];
        }
    }

    private static IEnumerable<AmtDaryaPair> EveryPair(PartyRole one, PartyRole other) =>
        Enum.GetValues<AmtDaryaShackle>().SelectMany(shackle => new[] { new AmtDaryaPair(one, other, shackle), new AmtDaryaPair(other, one, shackle) });

    // -- The floor --

    public IReadOnlyList<Vector2> Puddles =>
    [
        Vector2.Zero,
        .. Enum.GetValues<AmtDaryaWall>().Select(wall => wall.Way() * PuddlesStandOut),
        .. Enum.GetValues<AmtDaryaCorner>().Except(FreeCorners.Both()).Select(corner => corner.Way() * CornerPuddlesStandOut),
    ];

    private const float PuddlesStandOut = 16f, CornerPuddlesStandOut = 12f;

    // Aqua Spear's nine: the middle and everything on the diagonals.
    public static IReadOnlyList<AmtDaryaTile> SpearsTiles { get; } = AmtDaryaTile.All.Where(tile => Math.Abs(tile.East) == Math.Abs(tile.South)).ToList();

    // The four a party that is past Aqua Spear as a run starts had put its own on.
    public static IReadOnlyList<AmtDaryaTile> ThePartysTiles { get; } = [new(-1, -2), new(2, -1), new(-1, 2), new(-2, 1)];
}
