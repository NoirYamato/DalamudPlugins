using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using static AnoMech.Scenarios.Fru.P4CrystallizeTime.CrystallizeTimeAssignment;
using static AnoMech.Scenarios.Fru.P4CrystallizeTime.FruP4CrystallizeTimeRoutes;
using Route = System.Collections.Generic.IReadOnlyDictionary<AnoMech.Scenarios.Fru.P4CrystallizeTime.CrystallizeTimeAssignment, AnoMech.Scenarios.Fru.P4CrystallizeTime.CrystallizeTimeDestination>;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

// LPDU's fast dragon where its video guide parts from upstream's FruP4CrystallizeTimeRoutes. From the first Tidal Light
// on, the spots are an eastern corner's and mirrored for a western one, where Eruption trades with Darkness and Ice with
// Water. The two whose puddles the first wave reaches last stay with the party until its strips are by: run ahead of it
// past the third strip, they have no room left for a puddle somebody else still needs.
internal static class FruP4CrystallizeTimeFastDragon
{
    private const float Rim = 19.4f;
    private const float InFrontOfTheAero = 17.3f;
    private static readonly Vector3 WithTheParty = new(2.5f, 0f, -4.5f);
    private static readonly Vector3 Corner = new(8f, 0f, 11.4f);

    public static CrystallizeTimeAssignment PuddleOf(CrystallizeTimeAssignment blue) => blue switch
    {
        Eruption => IceWest,
        Darkness => IceEast,
        Ice => AeroWest,
        _ => AeroEast,
    };

    public static Route BesideTheSlowHourglass(bool slowNorthwest) => new Dictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination>
    {
        [AeroWest] = At(OnTheRim(-1, south: true, diamonds: 1)),
        [AeroEast] = At(OnTheRim(1, south: true, diamonds: 1)),
        [IceWest] = PRE_HG_1_NW[IceWest],
        [IceEast] = PRE_HG_1_NW[IceEast],
        [Eruption] = At(OnTheRim(slowNorthwest ? -1 : 1, south: false, diamonds: 1)),
        [Ice] = Huddled(Ice, OnTheRim(slowNorthwest ? 1 : -1, south: true, diamonds: 1)),
        [Darkness] = Huddled(Darkness, OnTheRim(slowNorthwest ? 1 : -1, south: true, diamonds: 1)),
        [Water] = Huddled(Water, OnTheRim(slowNorthwest ? 1 : -1, south: true, diamonds: 1)),
    };

    public static Route TowardTheFirstHourglass(bool slowNorthwest) => new Dictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination>
    {
        [AeroWest] = At(OnTheRim(-1, south: true, diamonds: 3)),
        [AeroEast] = At(OnTheRim(1, south: true, diamonds: 3)),
        [Eruption] = At(OnTheRim(slowNorthwest ? -1 : 1, south: false, diamonds: 2)),
        [Ice] = Huddled(Ice, OnTheRim(slowNorthwest ? 1 : -1, south: true, diamonds: 3, InFrontOfTheAero)),
        [Darkness] = Huddled(Darkness, OnTheRim(slowNorthwest ? 1 : -1, south: true, diamonds: 3, InFrontOfTheAero)),
        [Water] = Huddled(Water, OnTheRim(slowNorthwest ? 1 : -1, south: true, diamonds: 3, InFrontOfTheAero)),
    };

    // The second hourglasses leave the party's Aero alone, so only the other one waits them out in the south.
    public static Route AsTheAeroKnocksBack(bool slowNorthwest)
    {
        var partysAero = slowNorthwest ? AeroEast : AeroWest;
        return new Dictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination>(slowNorthwest ? POST_KB_NW : POST_KB_NE)
        {
            [partysAero] = HeadOf(partysAero),
        };
    }

    public static Route AfterTheSecondHourglass(bool slowNorthwest) => new Dictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination>(slowNorthwest ? POST_HG_2_NW : POST_HG_2_NE)
    {
        [AeroWest] = HeadOf(AeroWest),
        [AeroEast] = HeadOf(AeroEast),
    };

    public static Route NorthPastTheSecondStrip(bool east) => Toward(east, Everyone.Where(a => !IsAero(a)), new(-1.7f, 0f, -16.4f));

    // A blue one's spot beside its puddle is for when nobody has fed the head that drops it.
    public static Route IntoTheSecondStrip(bool east) => Merge(
        Toward(east, [IceWest, IceEast, Eruption, Ice], WithTheParty),
        Toward(east, [AeroWest, AeroEast], new(2.5f, 0f, 4.5f)),
        ToPuddles(Toward(east, [Darkness, Water], WithTheParty)));

    public static Route IntoTheThirdStrip(bool east) => Merge(
        Toward(east, [Eruption], new(-8f, 0f, -3f)),
        ToPuddles(Toward(east, [Ice, Darkness, Water], WithTheParty)));

    public static Route TowardTheCorner(CrystallizeCorner corner) => Toward(corner, Everyone, new(5.5f, 0f, 6.5f));

    public static Route IntoTheFourthStrip(bool east) => ToPuddles(Toward(east, [Eruption], WithTheParty));

    public static Route IntoTheCorner(CrystallizeCorner corner) => Toward(corner, Everyone, Corner);

    public static Route OffThePuddleIntoTheCorner(CrystallizeCorner corner) => Toward(corner, IsNorth(corner) ? [Darkness] : [Darkness, Water], Corner);

    // The second wave takes the corner's own end first. Whoever comes off a puddle with no time to reach the party there
    // waits across the line the next strip stops at.
    public static Route OffThePuddle(CrystallizeCorner corner) => IsNorth(corner)
        ? Merge(
            Toward(corner, [Darkness], new(5.5f, 0f, 6.5f)),
            Toward(corner, [Water], new(8f, 0f, -2f)),
            Toward(corner, [Eruption, Ice], new(-2f, 0f, -2f)))
        : Merge(
            Toward(corner, [Darkness, Water], new(5.5f, 0f, 6.5f)),
            Toward(corner, [Ice], new(-3f, 0f, 12.5f)),
            Toward(corner, [Eruption], new(1f, 0f, -2f)));

    // In the south the last puddle taken lies a step from the end the second wave starts on.
    public static float LeavesThePuddleNoSoonerThan(CrystallizeCorner corner, CrystallizeTimeAssignment blue)
        => !IsNorth(corner) && blue == (IsEast(corner) ? Ice : Water) ? 38.9f : 0f;

    private static readonly CrystallizeTimeAssignment[] Everyone = Enum.GetValues<CrystallizeTimeAssignment>();

    private static bool IsAero(CrystallizeTimeAssignment assignment) => assignment is AeroWest or AeroEast;
    private static bool IsNorth(CrystallizeCorner corner) => corner is CrystallizeCorner.NW or CrystallizeCorner.NE;
    private static bool IsEast(CrystallizeCorner corner) => corner is CrystallizeCorner.NE or CrystallizeCorner.SE;

    private static CrystallizeTimeDestination At(Vector3 spot) => new(spot);

    private static CrystallizeTimeDestination HeadOf(CrystallizeTimeAssignment aero) => new(new Vector3(aero == AeroWest ? -8.8f : 8.8f, 0f, 10f));

    // The rim's small diamonds stand 5 degrees apart, counted from the big one on the intercardinal.
    private static Vector3 OnTheRim(int east, bool south, int diamonds, float ring = Rim)
    {
        var (sin, cos) = MathF.SinCos((45f - 5f * diamonds) * MathF.PI / 180f);
        return new(east * ring * sin, 0f, (south ? 1 : -1) * ring * cos);
    }

    private static CrystallizeTimeDestination Huddled(CrystallizeTimeAssignment assignment, Vector3 spot)
    {
        var (sin, cos) = MathF.SinCos((int)assignment * MathF.PI / 4f);
        return new(spot + 0.15f * new Vector3(sin, 0f, cos));
    }

    private static Route Toward(bool east, IEnumerable<CrystallizeTimeAssignment> assignments, Vector3 spot)
        => assignments.Select(a => east ? a : Mirrored(a)).ToDictionary(a => a, a => Huddled(a, spot with { X = east ? spot.X : -spot.X }));

    private static Route Toward(CrystallizeCorner corner, IEnumerable<CrystallizeTimeAssignment> assignments, Vector3 southeastern)
        => Toward(IsEast(corner), assignments, southeastern with { Z = IsNorth(corner) ? -southeastern.Z : southeastern.Z });

    private static Route ToPuddles(Route route) => route.ToDictionary(r => r.Key, r => r.Value with { Puddle = PuddleOf(r.Key) });

    private static Route Merge(params Route[] routes) => routes.SelectMany(r => r).ToDictionary();

    private static CrystallizeTimeAssignment Mirrored(CrystallizeTimeAssignment assignment) => assignment switch
    {
        Eruption => Darkness,
        Darkness => Eruption,
        Ice => Water,
        Water => Ice,
        AeroWest => AeroEast,
        AeroEast => AeroWest,
        IceWest => IceEast,
        _ => IceWest,
    };
}
