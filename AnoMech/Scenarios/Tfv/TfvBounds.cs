using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

// Bounds of Sin: everyone is drawn to the middle and bound there while icicles come down on a ring round them, each leaving a
// wall whose arrow tells whether the middle or all else goes off once the last has landed.
internal sealed class TfvBounds(TfvFight fight)
{
    private const float DrawnAfter = 0f, DrawnToTheMiddleIn = 0.3f;
    private const float IcicleFalls = 3.0f;
    private static readonly float[] TwosLandAfter = [7.87f, 8.18f, 8.50f, 8.81f, 9.07f, 9.39f];
    private const float FirstLandsAfter = 8.09f, LongGap = 0.22f, ShortGap = 0.18f;
    private const float EndsAfterTwos = 10.77f, EndsAfterOnes = 11.72f;
    // UNVERIFIED: when the walls go.
    private const float WallsGoAfterTheEnd = 0.3f;

    private readonly HashSet<int> standing = [];
    private readonly Dictionary<SimCharacter, Vector2> last = [];

    public static float LandsAfter(TfvBoundsRoll roll, int landing) =>
        roll.ByTwos ? TwosLandAfter[landing] : FirstLandsAfter + landing / 2 * (LongGap + ShortGap) + landing % 2 * LongGap;

    public static float EndsAfter(TfvBoundsRoll roll) => roll.ByTwos ? EndsAfterTwos : EndsAfterOnes;

    public bool Blocks(int wall) => standing.Contains(wall);

    public void Play(int time, float bar)
    {
        var roll = fight.State.Bounds[time];
        fight.Bar(bar, fight.Eater, ActionId.BoundsOfSin);
        fight.Clock.Add(bar + DrawnAfter, () => fight.Eater?.CastFromHelper(TfvActions.BoundsPull, at: TfvFight.FacingSouth(Vector2.Zero)));
        fight.Clock.Add(bar + DrawnAfter + TfvActions.BoundsPull.ReleasesAfter(), DrawEveryoneIn);

        for (var i = 0; i < roll.Landings.Count; i++)
        foreach (var wall in roll.Landings[i])
        {
            var lands = bar + LandsAfter(roll, i);
            var at = TfvBoundsRoll.WayOf(wall) * TfvBoundsRoll.Ring;
            fight.Clock.Add(lands - IcicleFalls, () => fight.Eater?.CastFromHelper(TfvActions.BoundsIcicle, at: TfvFight.FacingSouth(at)));
            var slot = (byte)((roll.GetOut ? MapEffect.FirstWallInward : MapEffect.FirstWallOutward) + wall);
            fight.Clock.Add(lands, () =>
            {
                fight.World.Map.AddEffect(MapEffect.WallComes, slot);
                standing.Add(wall);
            });
            fight.Clock.Add(bar + EndsAfter(roll) + WallsGoAfterTheEnd, () =>
            {
                fight.World.Map.AddEffect(MapEffect.WallGoes, slot);
                standing.Remove(wall);
            });
        }
        fight.Clock.Add(bar + EndsAfter(roll), () => fight.Eater?.CastFromHelper(roll.GetOut ? TfvActions.BoundsCircle : TfvActions.BoundsDonut, at: TfvFight.FacingSouth(Vector2.Zero)));
    }

    private void DrawEveryoneIn()
    {
        foreach (var (_, member) in fight.Living)
        {
            var from = member.Position.Flat();
            var way = -from;
            if (from.Length() > 0.05f) member.Push(MathF.Atan2(way.X, way.Y), from.Length(), DrawnToTheMiddleIn);
            fight.Binds.HoldAt(member, Vector2.Zero);
        }
    }

    // UNVERIFIED: that the client doesn't stop a player at a wall by itself, and what crossing one does.
    public void Tick()
    {
        foreach (var (_, member) in fight.Living)
        {
            var now = member.Position.Flat();
            if (standing.Count > 0 && last.TryGetValue(member, out var before) && before.Length() < TfvBoundsRoll.Ring != now.Length() < TfvBoundsRoll.Ring
                && !member.ConfusedChaseHeld && standing.Contains(TfvBoundsRoll.WallToward(now)))
            {
                var side = before.Length() < TfvBoundsRoll.Ring ? TfvBoundsRoll.Ring - 0.6f : TfvBoundsRoll.Ring + 0.6f;
                now = Vector2.Normalize(now) * side;
                member.TeleportTo(new Placement(now.OnTheFloor(), member.Rotation));
            }
            last[member] = now;
        }
    }
}
