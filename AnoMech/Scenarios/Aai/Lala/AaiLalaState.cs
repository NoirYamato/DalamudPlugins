using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Lala.AaiLalaConstants;

namespace AnoMech.Scenarios.Aai.Lala;

// The side her bar opens and the sign that turns it before it goes off.
public readonly record struct AaiLalaBlight(AaiLalaSide Opens, AaiLalaSign Sign)
{
    public AaiLalaSide Leaves => Opens.Turned(Sign.Turn);
}

// An Unseen side and the sign that turns it later on.
public readonly record struct AaiLalaUnseen(AaiLalaSide Side, AaiLalaSign Sign)
{
    public AaiLalaSide Turned => Side.Turned(Sign.Turn);
}

// Each orb goes off as the pulses reach its tile: the first on the second beat of one run, the other at the end of the other run.
public sealed record AaiLalaAnalysis(IReadOnlyDictionary<PartyRole, AaiLalaUnseen> Unseens, AaiLalaArray Array, int FirstOrbOnRun, int LastOrbsBeat)
{
    public const int FirstOrbsBeat = 1;

    public AaiLalaTile FirstOrb => Array.Run(FirstOrbOnRun)[FirstOrbsBeat];
    public AaiLalaTile LastOrb => Array.Run(1 - FirstOrbOnRun)[LastOrbsBeat];
}

// Every roll of the fight, drawn whether or not a pick replaces it, so that one pick never moves another roll.
public sealed class AaiLalaState
{
    public AaiLalaPart StartsWith { get; }
    public float StartsAt { get; }

    // In the fight's order: before the first Analysis, at its orbs, after Spatial Tactics and at the second Analysis' orbs.
    public IReadOnlyList<AaiLalaBlight> Blights { get; }

    public AaiLalaAnalysis FirstAnalysis { get; }
    public AaiLalaAnalysis SecondAnalysis { get; }

    public AaiLalaCorner MineGap { get; }
    public IReadOnlyDictionary<PartyRole, AaiLalaMines> Mines { get; }
    public IReadOnlyDictionary<PartyRole, AaiLalaSign> MarchSigns { get; }
    public IReadOnlyList<PartyRole> MineMarkers { get; }

    public AaiLalaArray SpatialArray { get; }
    public IReadOnlyDictionary<PartyRole, AaiLalaHits> Hits { get; }

    public AaiLalaPlot Plot { get; }
    public AaiLalaGolemRows GolemRows { get; }

    // The run's own, for the strat to look at.
    internal SimEnemy? Lala { get; set; }
    internal List<AaiLalaTile> MinesLeft { get; } = [];
    internal List<(AaiLalaTile Tile, float DeadlyFrom)> BlueTiles { get; } = [];

    public static readonly IReadOnlyList<AaiLalaMines> MineCards = [AaiLalaMines.One, AaiLalaMines.Two, AaiLalaMines.Two, AaiLalaMines.Three];
    private static readonly AaiLalaMarker[] TwoAreMarked = [AaiLalaMarker.Yes, AaiLalaMarker.Yes, AaiLalaMarker.No, AaiLalaMarker.No];

    public AaiLalaState(Rng rng, SimParty party, AaiLalaStateOverrides overrides)
    {
        StartsWith = overrides.Part;
        StartsAt = AaiLalaParts.FightClock(StartsWith);

        Blights = Enumerable.Range(0, 4).Select(_ => RollABlight(rng, overrides.BlightsLeave)).ToList();

        FirstAnalysis = RollAnAnalysis(rng, party, overrides.FirstUnseen, overrides.FirstTurn, overrides);

        MineGap = rng.NextValue(overrides.MineGap);
        Mines = SeatDeal.Of(rng, party.Seats, MineCards, overrides.Mines.Resolve(party));
        MarchSigns = RollSigns(rng, party, overrides.MarchTurn);
        MineMarkers = SeatDeal.Of(rng, party.Seats, TwoAreMarked, overrides.MineMarkers.Resolve(party))
            .Where(held => held.Value == AaiLalaMarker.Yes).Select(held => held.Key).Order().ToList();

        SpatialArray = new AaiLalaArray((int)rng.NextValue(overrides.OrbAt));
        Hits = SeatDeal.Of(rng, party.Seats, Enum.GetValues<AaiLalaHits>(), overrides.Hits.Resolve(party));

        Plot = new AaiLalaPlot(((int)rng.NextValue(overrides.BrightCorner) - (int)AaiLalaCorner.NorthEast + 4) % 4);
        GolemRows = rng.NextValue(overrides.GolemRows);

        SecondAnalysis = RollAnAnalysis(rng, party, overrides.LastUnseen, overrides.LastTurn, overrides);
    }

    private static AaiLalaSign RollASign(Rng rng, AaiLalaTurn? turns = null)
    {
        var isFive = rng.NextBool();
        return AaiLalaSign.That(rng.NextValue(turns), isFive);
    }

    private static AaiLalaBlight RollABlight(Rng rng, AaiLalaSide? leaves)
    {
        var rolled = new AaiLalaBlight(rng.NextValue<AaiLalaSide>(), RollASign(rng));
        return leaves is { } side ? rolled with { Opens = Enum.GetValues<AaiLalaSide>().Single(opens => opens.Turned(rolled.Sign.Turn) == side) } : rolled;
    }

    private static Dictionary<PartyRole, AaiLalaSign> RollSigns(Rng rng, SimParty party, PerRoleSetting<AaiLalaTurn> picks)
    {
        var picked = picks.Resolve(party).ToDictionary(pick => pick.Role, pick => (AaiLalaTurn?)pick.Value);
        return party.Seats.Roles.ToDictionary(role => role, role => RollASign(rng, picked.GetValueOrDefault(role)));
    }

    // UNVERIFIED: that the last orb is as likely on either run, and how much rarer it goes off a beat early.
    private static AaiLalaAnalysis RollAnAnalysis(Rng rng, SimParty party, PerRoleSetting<AaiLalaSide> sides, PerRoleSetting<AaiLalaTurn> turns, AaiLalaStateOverrides pins)
    {
        var dealt = SeatDeal.Of(rng, party.Seats, Enum.GetValues<AaiLalaSide>(), sides.Resolve(party));
        var signs = RollSigns(rng, party, turns);
        var turned = rng.Next(2);
        var firstOrbOnRun = rng.Next(2);
        var early = rng.Next(12) == 0;
        return new AaiLalaAnalysis(dealt.ToDictionary(held => held.Key, held => new AaiLalaUnseen(held.Value, signs[held.Key])),
            new AaiLalaArray(pins.ArraysTurned ?? turned), pins.FirstOrbOnRun ?? firstOrbOnRun, pins.LastOrbIsEarly ?? early ? 8 : 9);
    }

    // -- Planar Tactics --

    public static AaiLalaTile TileOf(AaiLalaCorner corner) => corner switch
    {
        AaiLalaCorner.NorthWest => new(-1, -1),
        AaiLalaCorner.NorthEast => new(1, -1),
        AaiLalaCorner.SouthEast => new(1, 1),
        _ => new(-1, 1),
    };

    public IReadOnlyList<AaiLalaTile> MinesLaid => AaiLalaTile.Inner.Where(tile => tile != TileOf(MineGap)).ToList();

    // -- Spatial Tactics --

    // With the orb by the north wall: where each cube stands and the beat that reaches it.
    private static readonly (int Run, int Beat)[] CubesAt = [(1, 1), (1, 3), (0, 6), (1, 7), (0, 9), (1, 9)];

    public AaiLalaTile SpatialOrb => SpatialArray.Run(0)[AaiLalaAnalysis.FirstOrbsBeat];
    public IReadOnlyList<(AaiLalaTile Tile, int Beat)> Cubes => CubesAt.Select(cube => (SpatialArray.Run(cube.Run)[cube.Beat], cube.Beat)).ToList();

    // -- Symmetric Surge --

    // With the bright corner in the north-east the golems stand past the west wall.
    public IReadOnlyList<int> UnturnedGolemRows => GolemRows == AaiLalaGolemRows.FirstAndThird ? [-2, -1, 1] : [-2, 0, 2];

    public IReadOnlyList<AnoMech.Core.Game.Placement> Golems => UnturnedGolemRows
        .Select(row => new AnoMech.Core.Game.Placement(new(-Geometry.GolemsStandOut, 0f, row * Geometry.TileWide), Geometry.East)
            .RotateAroundOrigin(Plot.Quarters * Geometry.Quarter)).ToList();
}
