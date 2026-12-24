using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using static AnoMech.Scenarios.Ass.ZelessGah.AssZelessGahConstants;

namespace AnoMech.Scenarios.Ass.ZelessGah;

public sealed partial class AssZelessGahPartyFinderAi
{
    private sealed record Box(float West, float East, float North, float South) : IArenaShape
    {
        public bool IsOutside(Vector3 local) => local.X < West || local.X > East || local.Z < North || local.Z > South;
    }

    private const float SeesACutAfter = 0.4f;
    private const float WaitsOffTheWires = 4.6f, TheNextWaitsBehind = 1.8f;
    private const float KeepsOffTheWires = 4.2f;

    private int cutsSeen;
    private float lastCutSeenAt;

    private AssWire? NextToCut(IReadOnlyList<AssWire> wires, AssWireColour colour)
    {
        var cuts = wires.Count(wire => wire.IsCut);
        if (cuts != cutsSeen) (cutsSeen, lastCutSeenAt) = (cuts, clock.Now);
        return wires.Where(wire => wire.Colour == colour && !wire.IsCut).MinBy(wire => wire.Number);
    }

    private bool HasSeenTheLastCut => clock.Now - lastCutSeenAt >= SeesACutAfter;

    private bool IsVulnerable(PartyRole role) => world.Party.Get(role)?.HasStatus(StatusId.MagicVulnerabilityUp) == true;

    private void SecondBrand()
    {
        cutsSeen = 0;
        lastCutSeenAt = float.NegativeInfinity;
        var first = state.FirstFonts == AssFontSide.North ? AssWireColour.Orange : AssWireColour.Blue;
        var second = first == AssWireColour.Orange ? AssWireColour.Blue : AssWireColour.Orange;
        Look(85.4f, 101.7f, () => CutInOrder(first, from: 95.4f, waits: role => WaitsInTheirCorner(first, role), then: role => ClearOf(role, first, shadow: null)), every: 0.2f);
        Look(102.2f, 106.9f, () => CutInOrder(first, from: 95.4f, waits: role => WaitsInTheirCorner(first, role), then: role => ClearOf(role, first, ActionId.FirstShadow)), every: 0.2f);
        Look(107.05f, 108.9f, () => Spots(role => ClearOf(role, first, ActionId.SecondShadow)));
        Look(109.1f, 119.6f, () => CutInOrder(second, from: 109.1f, waits: role => WaitsWhereTheyAre(second, role), then: _ => null) is var cutting
            && state.FirstWires.All(wire => wire.IsCut) ? ClearOfTheFontsAndTheFracture(second) : cutting, every: 0.2f);
        moves.Move(120.5f, AroundHim);
    }

    private IAiMove CutInOrder(AssWireColour colour, float from, Func<PartyRole, Vector2> waits, Func<PartyRole, Vector2?> then)
    {
        var next = NextToCut(state.FirstWires, colour);
        return Spots(role =>
        {
            if (next is null) return then(role);
            if (state.FirstNumbers[role] != next.Number || clock.Now < from || !HasSeenTheLastCut || IsVulnerable(role)) return waits(role);
            var beside = waits(role);
            return colour == AssWireColour.Orange ? new Vector2(next.At, beside.Y) : new Vector2(beside.X, next.At);
        });
    }

    private bool IsInTheNorthEast(PartyRole role) => TheirWire(role).At > 0f;

    private AssWire TheirWire(PartyRole role) => state.FirstWires.Single(wire => wire.Colour == AssWireColour.Orange && wire.Number == state.FirstNumbers[role]);

    private Vector2 TheirCorner(PartyRole role) => IsInTheNorthEast(role) ? new(1f, -1f) : new(-1f, 1f);

    private float WaitsOut(PartyRole role) => MathF.Abs(TheirWire(role).At) > 2f ? WaitsOffTheWires : WaitsOffTheWires + TheNextWaitsBehind;

    private Vector2 WaitsInTheirCorner(AssWireColour colour, PartyRole role)
    {
        var (off, along) = (WaitsOut(role), WaitsOut(role) + 2f);
        return TheirCorner(role) * (colour == AssWireColour.Orange ? new Vector2(off, along) : new Vector2(along, off));
    }

    private Vector2 WaitsWhereTheyAre(AssWireColour colour, PartyRole role)
    {
        var corner = TheirCorner(role);
        return colour == AssWireColour.Orange
            ? new Vector2(corner.X * WaitsOut(role), state.SafeRow)
            : new Vector2(state.SafeColumn, corner.Y * WaitsOut(role));
    }

    private Box TheSafeStrip(AssWireColour colour) => colour == AssWireColour.Orange
        ? new Box(state.SafeColumn - 5f, state.SafeColumn + 5f, Geometry.NorthWall, Geometry.SouthWall)
        : new Box(Geometry.WestWall, Geometry.EastWall, state.SafeRow - 5f, state.SafeRow + 5f);

    private Box TheirPartOfTheStrip(AssWireColour cut, PartyRole role)
    {
        var strip = TheSafeStrip(cut);
        var northEast = IsInTheNorthEast(role);
        if (cut == AssWireColour.Orange) return northEast ? strip with { South = -KeepsOffTheWires } : strip with { North = KeepsOffTheWires };
        return northEast ? strip with { West = KeepsOffTheWires } : strip with { East = -KeepsOffTheWires };
    }

    private Vector2? ClearOf(PartyRole role, AssWireColour cut, uint? shadow)
    {
        var part = TheirPartOfTheStrip(cut, role);
        var middle = new Vector2((part.West + part.East) / 2f, (part.North + part.South) / 2f);
        var wish = cut == AssWireColour.Orange
            ? middle with { Y = TheirCorner(role).Y * (WaitsOut(role) + 3f) }
            : middle with { X = TheirCorner(role).X * (WaitsOut(role) + 3f) };
        var areas = Fonts(cut == AssWireColour.Orange ? AssFontSide.North : AssFontSide.West).ToList();
        if (shadow is { } cones) areas.AddRange(Shadows(cones, state.ShadowsTurnBy[0]));
        return new ClearFloor(areas, part, wish, reach: 6f, step: 0.5f, Margin).Nearest(wish);
    }

    private IEnumerable<AoeQuery> Fonts(AssFontSide side) => side == AssFontSide.North
        ? new[] { 0f, -state.SafeColumn }.Select(column => new AoeQuery(ActionId.BlazingBenifice, new Placement(new Vector3(column, 0f, Geometry.NorthWall), AssPortal.South)))
        : new[] { -5f, 5f, -state.SafeRow }.Select(row => new AoeQuery(ActionId.BlazingBenifice, new Placement(new Vector3(Geometry.WestWall, 0f, row), AssPortal.East)));

    private IEnumerable<AoeQuery> Shadows(uint cones, float turned) => Enumerable.Range(0, 6).Select(cone => new AoeQuery(cones,
        new Placement(Him.OnTheFloor(), turned + cone * MathF.PI / 3f + (cones == ActionId.SecondShadow ? MathF.PI / 6f : 0f)), size: MathF.PI / 12f));

    private IAiMove ClearOfTheFontsAndTheFracture(AssWireColour second)
    {
        var tanksEnd = TheirCorner(PartyRole.MainTank);
        Vector2 Wish(PartyRole role) => second == AssWireColour.Orange
            ? new(state.SafeColumn, tanksEnd.Y * (role == PartyRole.MainTank ? 11f : -3f - WaitsOut(role)))
            : new(tanksEnd.X * (role == PartyRole.MainTank ? 12f : 2f - WaitsOut(role)), state.SafeRow);
        return OutOfTheFracture(Wish, Fonts(second == AssWireColour.Orange ? AssFontSide.North : AssFontSide.West).ToList(), TheSafeStrip(second));
    }

    private const float FlamesLit = 279.2f, FirstWave = 280.28f, SecondWave = 290.25f, PuddlesDrop = 292.1f, PuddlesLand = 295.2f, ThirdWave = 300.3f,
        FirstConesLand = 305.1f, SecondConesLand = 307.1f, FourthWave = 310.3f;

    private void LastWires()
    {
        moves.Move(262.0f, AroundHim);
        Look(269.6f, FirstConesLand - 0.1f, () => EveryWireIsCut ? OutOfTheLastShadow(ActionId.FirstShadow) : Spots(WhereTheWiresHaveThem), every: 0.2f);
        Look(FirstConesLand + 0.1f, SecondConesLand - 0.1f, () => OutOfTheLastShadow(ActionId.SecondShadow));
        Look(SecondConesLand + 0.1f, FourthWave + 0.05f, () => Spots(role => Turned(LastNumber(role) switch
        {
            AssNumber.First => new(-4.5f, -9f),
            AssNumber.Second => new(4.5f, -9f),
            AssNumber.Third => new(-4.5f, 8f),
            _ => new(4.5f, 8f),
        })));
        moves.Move(310.7f, AroundHim);
        Fracture(312.20f);
        moves.Move(318.0f, AroundHim);
    }

    private AssNumber LastNumber(PartyRole role) => state.LastNumbers[role];

    private bool EveryWireIsCut => state.LastWires.All(wire => wire.IsCut);

    private Vector2 TowardTheFirstRod => Vector2.Normalize(state.LastRods[0]);
    private Vector2 TowardTheThirdRod => Vector2.Normalize(state.LastRods[2]);

    private Vector2 Turned(Vector2 spot) => TowardTheFirstRod * spot.X + TowardTheThirdRod * spot.Y;

    private bool IsCut(bool firstAxis, AssNumber number)
    {
        var colour = firstAxis == (state.LastRods[0].X != 0f) ? AssWireColour.Orange : AssWireColour.Blue;
        return state.LastWires.Single(wire => wire.Colour == colour && wire.Number == number).IsCut;
    }

    private Vector2? WhereTheWiresHaveThem(PartyRole role)
    {
        NextToCut(state.LastWires, AssWireColour.Orange);
        var number = LastNumber(role);
        var side = number is AssNumber.First or AssNumber.Third ? -1f : 1f;
        return Turned(number <= AssNumber.Second ? TheFirstTwo(role, number, side) : TheLastTwo(role, number, side));
    }

    private Vector2 TheFirstTwo(PartyRole role, AssNumber number, float side)
    {
        var now = clock.Now;
        var (inner, outer) = (AssNumber.First, AssNumber.Second);
        if (!IsCut(true, AssNumber.Fourth))
        {
            if (number == inner && !IsCut(true, inner) && now >= FlamesLit) return new(3f, side);
            if (number == outer && !IsCut(true, outer) && IsCut(true, inner) && HasSeenTheLastCut && now >= FirstWave + 0.2f) return new(5f, side);
            return new(1.3f, side);
        }
        if (now < SecondWave + 0.15f) return new(-9f, side * 1.8f);
        if (now < PuddlesDrop) return new(-11.8f, side * 1.7f);
        if (now < PuddlesLand) return new(-1.2f, side);
        if (number == inner && !IsCut(false, inner)) return new(-1.2f, 3f);
        if (number == outer && !IsCut(false, outer) && IsCut(false, inner) && HasSeenTheLastCut) return new(1.2f, 5f);
        return new(side * 1.2f, -1.3f);
    }

    private Vector2 TheLastTwo(PartyRole role, AssNumber number, float side)
    {
        var now = clock.Now;
        var (inner, outer) = (AssNumber.Third, AssNumber.Fourth);
        if (now < FirstWave + 0.15f || !IsCut(true, AssNumber.Second) || !IsCut(true, number) && IsVulnerable(role)) return new(9f, side * 1.8f);
        if (!IsCut(true, outer))
        {
            if (number == inner && !IsCut(true, inner)) return new(-3f, side);
            if (number == outer && IsCut(true, inner) && HasSeenTheLastCut) return new(-5f, side);
            return new(-1.2f, side);
        }
        if (now < PuddlesDrop) return new(11.8f, side * 1.7f);
        if (now < PuddlesLand || !IsCut(false, AssNumber.Second)) return new(1.2f, side);
        if (now < ThirdWave + 0.15f) return new(side * 5f, 9f);
        if (IsVulnerable(role) || number == outer && !IsCut(false, inner)) return new(side * 1.5f, 0.5f);
        if (number == inner && !IsCut(false, inner)) return new(-1.5f, -3f);
        if (number == outer && !IsCut(false, outer) && HasSeenTheLastCut) return new(1.5f, -5f);
        return new(side * 1.5f, -1f);
    }

    private IAiMove OutOfTheLastShadow(uint cones)
    {
        var areas = Shadows(cones, state.ShadowsTurnBy[1]).ToList();
        return Spots(role => new ClearFloor(areas, AssZone.ZelessGahsRoom.Arena, Spot(role), reach: 6f, step: 0.5f, Margin).Nearest(Spot(role)));
    }
}
