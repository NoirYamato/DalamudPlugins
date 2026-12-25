using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

// The two dartboards and the fire arms over the second.
public sealed partial class AaiStaticeScenario
{
    private const float FromTheBarToTheBoard = 2.98f;
    private const float BullsEyesLast = 18f;
    private const float DartsStayFor = 3f;

    private void Board(float comes, float goes)
    {
        clock.Add(comes, () => Turn(MapEffect.Appears));
        clock.Add(goes, () => Turn(MapEffect.Goes));

        void Turn(uint beat)
        {
            foreach (var slot in MapEffect.Dartboard) world.Map.AddEffect(beat, slot);
        }
    }

    private void DancingExplosives(float bar, float bullsEyes, float land)
    {
        Bar(bar, ActionId.DartboardOfDancingExplosives);
        Board(bar + FromTheBarToTheBoard, land + DartsStayFor);
        Darts(bullsEyes, land, state.FirstDarts, forbidden: null);
    }

    private void Darts(float bullsEyes, float land, IReadOnlyList<PartyRole> holders, AaiColour? forbidden)
    {
        var marked = new List<SimCharacter>();
        clock.Add(bullsEyes, () =>
        {
            marked.AddRange(holders.Select(world.Party.Living).OfType<SimCharacter>());
            foreach (var holder in marked) holder.AddStatus(StatusId.BullsEye, BullsEyesLast);
        });
        clock.Add(land, () =>
        {
            // One that went down with it has its dart land where it lies.
            var darts = marked.Select(holder => holder.Position).ToList();
            foreach (var dart in darts)
            {
                var stands = new Placement(dart, Geometry.South);
                statice?.CastFromHelper(AaiStaticeActions.DartLands, at: stands);
                if (SpawnProp(EObjId.Dart, stands) is { } prop) world.Events.Add(DartsStayFor, prop.FadeAway);
            }
            foreach (var colour in AaiDartboard.Faults(darts.Select(dart => dart.Flat()), forbidden))
                statice?.CastFromHelper(AaiStaticeActions.DartsMissTheirMark, at: new Placement(darts.First(dart => AaiDartboard.ColourAt(dart.Flat()) == colour), Geometry.South));
        });
    }

    // -- Pinwheeling Dartboard --

    // UNVERIFIED: how far out the homing pattern lies and when it comes.
    private const float PatternLiesOut = 8f;
    private const float FromTheBarToThePattern = 3.1f;

    private void PinwheelingDartboard(float bar, float bullsEyes, float armsMark, float arms, IReadOnlyList<float> steps, float land)
    {
        SimEnemy? pattern = null, ball = null;
        var goes = steps[^1] + GoesAfter;
        Bar(bar, ActionId.PinwheelingDartboard);
        Board(bar + FromTheBarToTheBoard, goes);
        clock.Add(bar + FromTheBarToThePattern, () => pattern = Bring(BNpcBaseId.HomingPattern, BNpcNameId.HomingPattern, new Placement(OnTheForbidden().OnTheFloor(), Geometry.South)));
        Darts(bullsEyes, land, state.LastDarts, state.Forbidden);

        clock.Add(armsMark - StandsThereBefore, () => ball = Bring(BNpcBaseId.BallOfFire, BNpcNameId.BallOfFire, new Placement(Vector3.Zero, Geometry.South)));
        clock.Add(armsMark, () => ball?.AttachLockonVfx(state.Arms.Turn == AaiTurn.Clockwise ? LockonId.ArmsTurnClockwise : LockonId.ArmsTurnCounterclockwise));
        clock.Add(arms, () =>
        {
            ball?.Cast(ActionId.FireSpread);
            Arms(AaiStaticeActions.FirstArm, step: 0);
        });
        for (var step = 1; step <= steps.Count; step++)
        {
            var on = step;
            clock.Add(steps[step - 1], () => Arms(AaiStaticeActions.NextArm, on));
        }
        clock.Add(goes, () =>
        {
            pattern?.FadeOut();
            ball?.FadeOut();
        });
    }

    private void Arms(EnemyAction burn, int step)
    {
        for (var arm = 0; arm < AaiArms.Count; arm++)
            statice?.CastFromHelper(burn, at: Geometry.Outward(state.Arms.Bearing(arm, step), Geometry.ArmsStartAt));
    }

    // The middle of the inner cell of its colour nearest the north.
    private Vector2 OnTheForbidden() => Enumerable.Range(0, 3).Select(slice => Geometry.At(30f * slice + 15f, PatternLiesOut)).First(spot => AaiDartboard.ColourAt(spot) == state.Forbidden);
}
