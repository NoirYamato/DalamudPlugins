using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ass.Silkie;

// Where a puff comes, in which colour, and to whom it is tethered.
public readonly record struct AssPuffComes(Vector2 Stands, AssSuds Colour, PartyRole? TetheredTo = null);

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AssSilkieState
{
    public const int Soaps = 3;

    public AssSilkiePart StartsWith { get; }
    public float StartsAt { get; }

    // The north puff, the south-western and the south-eastern.
    public IReadOnlyList<AssPuffComes> FirstPuffs { get; }
    public AssSide FirstSweep { get; }

    public AssSuds TethersTail { get; }
    // Clockwise from the north, or the north-east.
    public IReadOnlyList<AssPuffComes> TetheredPuffs { get; }
    public AssSuds SecondSoap { get; }

    public IReadOnlyList<PartyRole> SoapsOn { get; }

    // The north row west to east, then the south one.
    public IReadOnlyList<AssPuffComes> Rows { get; }
    // The one the water leaves dry.
    public AssColumn DryColumn { get; }

    // From the nearest to Silkie on.
    public IReadOnlyList<AssPuffComes> LastPuffs { get; }
    public AssSide LastSweep { get; }

    // The run's own, for the strat to look at: Silkie, her tail and the puffs as they are now.
    internal SimEnemy? Silkie { get; set; }
    internal AssSuds? Tail { get; set; }
    internal List<AssPuff> Puffs { get; } = [];

    public AssSilkieState(Rng rng, SimParty party, AssSilkieStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AssSilkieParts.FightClock(StartsWith);

        var north = BlueOrYellow(overrides.NorthPuff, rng);
        var southWest = BlueOrYellow(overrides.SouthWestPuff, rng);
        FirstPuffs =
        [
            new(new(0f, -10f), north),
            new(new(-12.5f, 7f), southWest),
            new(new(12.5f, 7f), southWest == AssSuds.Blue ? AssSuds.Yellow : AssSuds.Blue),
        ];
        var firstSweep = (AssSide)rng.Next(2);
        FirstSweep = overrides.FirstSweep ?? firstSweep;

        TethersTail = OneOf(overrides.TethersTail, AssSuds.Blue, AssSuds.Green, rng);
        TetheredPuffs = Tethered(rng, party, overrides);
        SecondSoap = OneOf(overrides.SecondSoap, AssSuds.Yellow, AssSuds.Green, rng);
        SoapsOn = [SoapOn(overrides.FirstSoapOn, rng), SoapOn(overrides.SecondSoapOn, rng), PartyRole.RegenHealer];

        var rows = (AssPuffRows)rng.Next(RowsSeen.Count);
        Rows = Row(RowsSeen[(int)(overrides.Rows ?? rows)]);
        var dry = (AssColumn)rng.Next(ColumnsAt.Count);
        DryColumn = overrides.DryColumn ?? dry;

        var last = SeatDeal.Of(rng, party.Seats, Enum.GetValues<AssLastPuff>(), overrides.LastPuff.Resolve(party));
        LastPuffs = Enum.GetValues<AssLastPuff>()
            .Select(puff => new AssPuffComes(new(0f, 5f * (int)puff), AssSuds.Blue, last.Single(held => held.Value == puff).Key))
            .ToList();
        var lastSweep = (AssSide)rng.Next(2);
        LastSweep = overrides.LastSweep ?? lastSweep;
    }

    // UNVERIFIED: that these four are all there are.
    private static readonly IReadOnlyList<string> RowsSeen = ["BYGYYYYB", "YBYYYYBG", "YBYYBYGY", "GYYBYBYY"];

    public static IReadOnlyList<float> ColumnsAt { get; } = [-12f, -4f, 4f, 12f];
    private const float RowsApart = 8f;

    private static List<AssPuffComes> Row(string colours) =>
        colours.Select((colour, place) => new AssPuffComes(new(ColumnsAt[place % 4], place < 4 ? -RowsApart / 2f : RowsApart / 2f), Colour(colour))).ToList();

    private static AssSuds Colour(char letter) => letter switch { 'B' => AssSuds.Blue, 'G' => AssSuds.Green, _ => AssSuds.Yellow };

    private const float SidesStandOut = 10f;

    private static readonly AssSuds[] TwoOfEach = [AssSuds.Blue, AssSuds.Blue, AssSuds.Yellow, AssSuds.Yellow];

    // Opposite puffs share their colour.
    private static List<AssPuffComes> Tethered(Rng rng, SimParty party, AssSilkieStateOverrides overrides)
    {
        var rolled = (AssTetheredPuffs)rng.Next(4);
        var puffs = overrides.TetheredPuffs ?? rolled;
        var colours = SeatDeal.Of(rng, party.Seats, TwoOfEach, overrides.TetheredTo.Resolve(party));
        var turnedAbout = new Dictionary<AssSuds, bool> { [AssSuds.Blue] = rng.Next(2) == 0, [AssSuds.Yellow] = rng.Next(2) == 0 };
        var inTheCorners = puffs is AssTetheredPuffs.CornersBlueNorthWest or AssTetheredPuffs.CornersBlueNorthEast;
        var bluesFirst = puffs is AssTetheredPuffs.SidesBlueNorthSouth or AssTetheredPuffs.CornersBlueNorthEast;
        return Enumerable.Range(0, 4).Select(place =>
        {
            var colour = place % 2 == 0 == bluesFirst ? AssSuds.Blue : AssSuds.Yellow;
            var pair = colours.Where(held => held.Value == colour).Select(held => held.Key).Order().ToList();
            return new AssPuffComes(inTheCorners ? Corner(place) : Side(place), colour, pair[place < 2 == turnedAbout[colour] ? 1 : 0]);
        }).ToList();
    }

    private static Vector2 Side(int quarter) => quarter switch
    {
        0 => new(0f, -SidesStandOut),
        1 => new(SidesStandOut, 0f),
        2 => new(0f, SidesStandOut),
        _ => new(-SidesStandOut, 0f),
    };

    private static Vector2 Corner(int quarter) => Side(quarter) + Side((quarter + 1) % 4);

    // UNVERIFIED: that the first two soaps never go at the tank.
    public static readonly PartyRole[] SoapGoesAt = [PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    private static PartyRole SoapOn(PartyRole? picked, Rng rng)
    {
        var rolled = SoapGoesAt[rng.Next(SoapGoesAt.Length)];
        return picked is { } pick && SoapGoesAt.Contains(pick) ? pick : rolled;
    }

    private static AssSuds BlueOrYellow(AssSuds? picked, Rng rng) => OneOf(picked, AssSuds.Blue, AssSuds.Yellow, rng);

    private static AssSuds OneOf(AssSuds? picked, AssSuds one, AssSuds other, Rng rng)
    {
        var rolled = rng.Next(2) == 0 ? one : other;
        return picked == one || picked == other ? picked.Value : rolled;
    }
}
