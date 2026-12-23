using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;
using Actions = AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Actions;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

// Hallowed Wings: Hraesvelgr strikes the half of the floor under the wing he raises, with a plume each on the two nearest
// or the two farthest from him. The first comes with Nidhogg's Cauterize down one of the halves across it, which leaves a
// quarter; the second with Hot Wing or Hot Tail.
public sealed partial class DsrP6NidhoggHraesvelgrScenario
{
    private const float NorthHalfStruckAfterBar = 8.28f;
    private const float SouthHalfStruckAfterBar = 8.64f;

    private void HallowedWings(int turn, float barAt)
    {
        var north = state.Wing[turn] == DsrP6Half.North;
        clock.Add(barAt, () => hraesvelgr?.Cast((north, state.Plumes[turn]) switch
        {
            (false, DsrP6Plumes.Near) => P6ActionId.LeftWingHeadDown,
            (false, _) => P6ActionId.LeftWingHeadUp,
            (true, DsrP6Plumes.Near) => P6ActionId.RightWingHeadDown,
            _ => P6ActionId.RightWingHeadUp,
        }, animationLock: 1.0f));
        clock.Add(barAt + (north ? NorthHalfStruckAfterBar : SouthHalfStruckAfterBar), () => TheWingStrikes(north, state.Plumes[turn]));
    }

    private void TheWingStrikes(bool north, DsrP6Plumes plumes)
    {
        if (hraesvelgr is not { } him) return;
        var nearestFirst = party.ActiveMembers().OrderBy(member => member.Position.FlatDistance(him.Position)).ToList();
        var marked = plumes == DsrP6Plumes.Near ? nearestFirst.Take(2) : nearestFirst.TakeLast(2);
        him.CastFromHelper(north ? Actions.RightWingHit : Actions.LeftWingHit,
            at: new Placement(new Vector3(P6Geometry.DragonsStand, 0f, north ? -P6Geometry.LaneCentre : P6Geometry.LaneCentre), -MathF.PI / 2f));
        foreach (var target in marked.ToList()) him.CastFromHelper(OathBroken ? Actions.ForswornPlume : Actions.HallowedPlume, target);
    }

    private void NidhoggDivesUnderTheFirstWings()
    {
        Flies(() => nidhogg, 40.96f, 42.16f, () => DiveStart(Lane(state.NidhoggDives), state.NidhoggDivesFrom));
        clock.Add(46.36f, () => nidhogg?.Cast(Actions.NidhoggCauterize));
        clock.Add(51.34f, () => nidhogg?.SetTargetable(false));
        ComesDown(() => nidhogg, 54.42f, () => NidhoggsPlace);
    }

    private static float Lane(DsrP6Side side) => side == DsrP6Side.West ? -P6Geometry.LaneCentre : P6Geometry.LaneCentre;
}
