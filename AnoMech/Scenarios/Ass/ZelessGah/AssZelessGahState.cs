using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ass.ZelessGah;

// One of the four floor portals at Banishment: only the inward one of each half ends on the floor.
public readonly record struct AssFloorPortal(AssPortal Portal, bool IsInward);

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AssZelessGahState
{
    public AssZelessGahPart StartsWith { get; }
    public float StartsAt { get; }
    public bool PlaysTheLastWires { get; }

    // The southern half's upright portal and sideways one, then the northern half's.
    public IReadOnlyList<AssPortal> BallPortals { get; }
    // Whom the first and the second Firesteel Strike jump on.
    public IReadOnlyList<PartyRole> FirstStrikes { get; }

    public IReadOnlyList<AssWire> FirstWires { get; }
    public IReadOnlyDictionary<PartyRole, AssNumber> FirstNumbers { get; }
    public AssFontSide FirstFonts { get; }
    // The column no northern font stands before, and the row no western one does.
    public float SafeColumn { get; }
    public float SafeRow { get; }
    // How far from the south the first cone of a Cast Shadow points.
    public IReadOnlyList<float> ShadowsTurnBy { get; }

    public AssRodPair FirstRods { get; }
    public IReadOnlyDictionary<PartyRole, AssOwnPortal> OwnPortals { get; }
    public IReadOnlyList<AssFloorPortal> FloorPortals { get; }

    // The western font's portal, the eastern and the middle one.
    public IReadOnlyList<AssPortal> FontPortals { get; }
    public IReadOnlyList<PartyRole> LastStrikes { get; }

    public IReadOnlyList<AssWire> LastWires { get; }
    public IReadOnlyDictionary<PartyRole, AssNumber> LastNumbers { get; }
    // Where the rods of the fifth Infern Brand stand, in the order they go off.
    public IReadOnlyList<Vector2> LastRods { get; }

    // The run's own, for the strat to look at.
    internal SimEnemy? ZelessGah { get; set; }

    private const float ConesApart = MathF.PI / 3f;

    public AssZelessGahState(Rng rng, SimParty party, AssZelessGahStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AssZelessGahParts.FightClock(StartsWith);
        PlaysTheLastWires = overrides.LastWires == AssLastWires.Played;

        BallPortals = Balls(rng, overrides);
        FirstStrikes = Strikes(rng, party, overrides.FirstStrikes);

        FirstWires = WiresOfTheSecondBrand(WireOrders[rng.Next(WireOrders.Count)]);
        FirstNumbers = SeatDeal.Of(rng, party.Seats, Enum.GetValues<AssNumber>(), overrides.FirstNumbers.Resolve(party));
        var fonts = (AssFontSide)rng.Next(2);
        FirstFonts = overrides.FirstFonts ?? fonts;
        SafeColumn = Either(rng, -10f, 10f);
        SafeRow = Either(rng, -15f, 15f);
        ShadowsTurnBy = [Either(rng, ConesApart / 4f, ConesApart * 3f / 4f), Either(rng, ConesApart / 4f, ConesApart * 3f / 4f)];

        var rods = (AssRodPair)rng.Next(2);
        FirstRods = overrides.FirstRods ?? rods;
        OwnPortals = SeatDeal.Of(rng, party.Seats, Enum.GetValues<AssOwnPortal>(), overrides.OwnPortals.Resolve(party));
        FloorPortals = [.. InOneHalf(rng, north: true), .. InOneHalf(rng, north: false)];

        FontPortals = Fonts(rng, overrides);
        LastStrikes = Strikes(rng, party, overrides.LastStrikes);

        var orangesFirstEast = rng.Next(2) == 0;
        var bluesFirstSouth = rng.Next(2) == 0;
        LastWires = [.. WiresOfTheFifthBrand(AssWireColour.Orange, orangesFirstEast), .. WiresOfTheFifthBrand(AssWireColour.Blue, bluesFirstSouth)];
        LastNumbers = SeatDeal.Of(rng, party.Seats, Enum.GetValues<AssNumber>(), overrides.LastNumbers.Resolve(party));
        // UNVERIFIED: that either axis can come first.
        LastRods = RodsOfTheFifthBrand(sidewaysFirst: rng.Next(2) == 0, orangesFirstEast, bluesFirstSouth);
    }

    private static float Either(Rng rng, float one, float other) => rng.Next(2) == 0 ? one : other;

    private static bool Clockwise(AssArrows? picked, Rng rng)
    {
        var rolled = (AssArrows)rng.Next(2);
        return (picked ?? rolled) == AssArrows.Orange;
    }

    private const float BallsStandOut = 15f, SideBallsStandOut = 10f, SideBallsStandAside = 5f;

    // A ball that ends by the wall ends on the other side of its half than the one beside it, and the two sideways portals
    // start on opposite sides.
    private static List<AssPortal> Balls(Rng rng, AssZelessGahStateOverrides overrides)
    {
        var south = new AssPortal(new(0f, BallsStandOut), AssPortal.North, Clockwise(overrides.SouthArrows, rng));
        var north = new AssPortal(new(0f, -BallsStandOut), AssPortal.South, Clockwise(overrides.NorthArrows, rng));
        var rolled = (AssSideBalls)rng.Next(3);
        var side = Either(rng, -1f, 1f);
        var sideBalls = overrides.SideBalls ?? rolled;
        var southernSide = sideBalls switch
        {
            AssSideBalls.SouthernToTheWall => -MathF.Sign(south.CarriesTo.X),
            AssSideBalls.NorthernToTheWall => MathF.Sign(north.CarriesTo.X),
            _ => side,
        };
        return
        [
            south, Sideways(southernSide, SideBallsStandOut, toTheWall: sideBalls == AssSideBalls.SouthernToTheWall),
            north, Sideways(-southernSide, -SideBallsStandOut, toTheWall: sideBalls == AssSideBalls.NorthernToTheWall),
        ];
    }

    private static AssPortal Sideways(float side, float z, bool toTheWall)
    {
        var goesSouth = z > 0f == toTheWall;
        return new AssPortal(new(side * SideBallsStandAside, z), side > 0f ? AssPortal.West : AssPortal.East, Clockwise: side < 0f == goesSouth);
    }

    private static readonly AssStrike[] TwoAreJumpedOn = [AssStrike.First, AssStrike.Second, AssStrike.Neither, AssStrike.Neither];

    private static List<PartyRole> Strikes(Rng rng, SimParty party, PerRoleSetting<AssStrike> picks)
    {
        var strikes = SeatDeal.Of(rng, party.Seats, TwoAreJumpedOn, picks.Resolve(party));
        return [strikes.Single(one => one.Value == AssStrike.First).Key, strikes.Single(one => one.Value == AssStrike.Second).Key];
    }

    // Each number's corner, from the north-east wall in to the middle and on to the south-west wall.
    // UNVERIFIED: that these four are all there are.
    private static readonly IReadOnlyList<string> WireOrders = ["1432", "2341", "3421", "1243"];

    private static List<AssWire> WiresOfTheSecondBrand(string order) => order.SelectMany((digit, place) => new[]
    {
        new AssWire(AssWireColour.Orange, 3f - 2f * place, (AssNumber)(digit - '1')),
        new AssWire(AssWireColour.Blue, -3f + 2f * place, (AssNumber)(digit - '1')),
    }).ToList();

    private const float InnerWire = 3f, OuterWire = 5f;

    private static AssWire[] WiresOfTheFifthBrand(AssWireColour colour, bool firstToThePositive)
    {
        var side = firstToThePositive ? 1f : -1f;
        return
        [
            new(colour, side * InnerWire, AssNumber.First), new(colour, side * OuterWire, AssNumber.Second),
            new(colour, -side * InnerWire, AssNumber.Third), new(colour, -side * OuterWire, AssNumber.Fourth),
        ];
    }

    private const float LastRodsStandOut = 8f;

    // The first of two opposite rods is the one behind wires 1 and 2.
    private static List<Vector2> RodsOfTheFifthBrand(bool sidewaysFirst, bool orangesFirstEast, bool bluesFirstSouth)
    {
        var sideways = new Vector2(orangesFirstEast ? LastRodsStandOut : -LastRodsStandOut, 0f);
        var upright = new Vector2(0f, bluesFirstSouth ? LastRodsStandOut : -LastRodsStandOut);
        return sidewaysFirst ? [sideways, -sideways, upright, -upright] : [upright, -upright, sideways, -sideways];
    }

    private const float FloorPortalsStandOut = 15f, TheirInnerEnd = 3f, TheirOuterEnd = 13f;

    // UNVERIFIED: that either pair and either end can come, and which way the outward one turns out.
    private static AssFloorPortal[] InOneHalf(Rng rng, bool north)
    {
        var inwardIsWest = rng.Next(2) == 0;
        return [OnOneSide(west: true, inwardIsWest), OnOneSide(west: false, !inwardIsWest)];

        AssFloorPortal OnOneSide(bool west, bool isInward)
        {
            var pivotsOnItsWest = rng.Next(2) == 0;
            var x = west == pivotsOnItsWest ? TheirOuterEnd : TheirInnerEnd;
            var goesSouth = north == isInward;
            return new(new AssPortal(new(west ? -x : x, north ? -FloorPortalsStandOut : FloorPortalsStandOut),
                pivotsOnItsWest ? AssPortal.East : AssPortal.West, Clockwise: pivotsOnItsWest == goesSouth), isInward);
        }
    }

    private const float FontsStandAtTheRow = 5f;

    private static List<AssPortal> Fonts(Rng rng, AssZelessGahStateOverrides overrides)
    {
        var westRow = Either(rng, -FontsStandAtTheRow, FontsStandAtTheRow);
        var west = new AssPortal(new(AssZelessGahConstants.Geometry.WestWall, westRow), AssPortal.East, rng.Next(2) == 0);
        var east = new AssPortal(new(AssZelessGahConstants.Geometry.EastWall, -westRow), AssPortal.West, rng.Next(2) == 0);
        var rolled = (AssMiddleFont)rng.Next(2);
        var forward = rng.Next(2) == 0;
        var faces = (overrides.MiddleFont ?? rolled) == AssMiddleFont.AlongTheRow
            ? forward ? AssPortal.East : AssPortal.West
            : forward ? AssPortal.South : AssPortal.North;
        return [west, east, new AssPortal(Vector2.Zero, faces, rng.Next(2) == 0)];
    }
}
