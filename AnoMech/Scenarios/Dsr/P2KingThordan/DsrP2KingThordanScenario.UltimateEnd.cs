using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// Ultimate End with all twelve knights round the wall, then two Broad Swings: 120 degrees to one side, to the other, and
// behind him.
public sealed partial class DsrP2KingThordanScenario
{
    private const float ThordanWalksAt = 6.2f;
    private const float SwingTurn = 60f;
    private static readonly IReadOnlyList<float> SwingsAfterTheBar = [3.83f, 4.77f, 5.79f];
    private static readonly IReadOnlyList<float> RightFirstAt = [174.30f, 182.82f];
    private static readonly IReadOnlyList<float> LeftFirstAt = [174.60f, 182.82f];

    private void UltimateEnd()
    {
        clock.Add(151.05f, () =>
        {
            keepsHisFacing = true;
            ThordanAppears(P2Geometry.ThordanAtTheEdge, SpawnVisibility.Visible, fights: false);
        });
        clock.Add(151.30f, () => world.Map.DirectorUpdate(DirectorCheckpoint, 0x0, P2DirectorStep.UltimateEnd));
        clock.Add(151.38f, () => DsrKnights.OnceThere(world, thordan, () =>
        {
            thordan?.SetTargetable(true);
            thordan?.SetVisibleInEnemyList(true);
            thordan?.SetTarget(MainTank, follow: false, ThordanRunsAt);
            thordan?.SetModelState(P2ModelState.ThordanPrays);
        }));
        clock.Add(151.47f, () => DsrKnights.OnceThere(world, thordan, () => thordan?.Cast(P2ActionId.ThordanReappears, animationLock: 2.1f)));

        clock.Add(156.21f, () =>
        {
            foreach (var (knight, stands) in UltimateEndKnights) Comes(knight, new Placement(stands, 0f).Face(Vector3.Zero));
        });
        clock.Add(156.44f, () =>
        {
            foreach (var knight in RoundTheWall()) DsrKnights.OnceThere(world, knight, () => knight.SetModelState(P2ModelState.KnightPrays));
        });
        clock.Add(156.53f, () =>
        {
            foreach (var knight in RoundTheWall()) DsrKnights.Rises(world, knight);
        });
        clock.Add(156.54f, () => thordan?.Cast(P2ActionId.UltimateEnd, animationLock: 5.1f));
        clock.Add(161.58f, () =>
        {
            foreach (var knight in RoundTheWall()) knight.PlayActionTimeline(P2TimelineId.UltimateEndPose);
        });
        clock.Add(164.95f, () => thordan?.CastFromHelper(DsrP2Actions.UltimateEnd, at: InTheMiddleFacingSouth));
        clock.Add(165.05f, () => thordan?.SetModelState(P2ModelState.ThordanRises));
        clock.Add(166.50f, () =>
        {
            foreach (var knight in RoundTheWall()) knight.Despawn();
            knights.Clear();
        });
        clock.Add(168.46f, () => thordan?.SetAnimationState(0, 0));
        clock.Add(168.54f, () => thordan?.AddStatus(P2StatusId.Discomposed));
        clock.Add(169.50f, () => thordan?.BattleTalk(P2BattleTalk.YouSurvived, 6000));
        clock.Add(170.72f, () =>
        {
            thordan?.Cast(P2ActionId.ThordanWalks, animationLock: 0.28f);
            thordan?.MoveTo(P2Geometry.ThordanSwingsAt, ThordanWalksAt);
        });
        clock.Add(172.90f, () => keepsHisFacing = false);

        BroadSwing(state.FirstSwing == DsrP2Swing.RightFirst ? RightFirstAt[0] : LeftFirstAt[0], state.FirstSwing);
        BroadSwing(state.SecondSwing == DsrP2Swing.RightFirst ? RightFirstAt[1] : LeftFirstAt[1], state.SecondSwing);
    }

    private IEnumerable<SimEnemy> RoundTheWall()
    {
        foreach (var (knight, _) in UltimateEndKnights)
            if (Here(knight) is { } here) yield return here;
    }

    // Aimed by the way he faces as the bar starts, which the bar and its lock hold until the last one.
    private void BroadSwing(float at, DsrP2Swing swing)
    {
        clock.Add(at, () =>
        {
            state.Swinging = swing;
            thordan?.Cast(swing == DsrP2Swing.RightFirst ? P2ActionId.BroadSwingRight : P2ActionId.BroadSwingLeft, animationLock: 3.2f);
        });
        var first = swing == DsrP2Swing.RightFirst ? -SwingTurn : SwingTurn;
        var turns = new[] { first, -first, 180f };
        for (var i = 0; i < turns.Length; i++)
        {
            var turn = Radians(turns[i]);
            clock.Add(at + SwingsAfterTheBar[i], () =>
            {
                if (thordan is { } he) he.CastFromHelper(DsrP2Actions.BroadSwing, at: new Placement(he.Position, he.Rotation + turn));
            });
        }
        clock.Add(at + SwingsAfterTheBar[^1] + 0.6f, () => state.Swinging = null);
    }
}
