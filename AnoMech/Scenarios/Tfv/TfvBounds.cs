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
// wall whose arrow tells whether the middle or all else goes off once the last has landed. An icicle faces as its arrow will.
internal sealed class TfvBounds(TfvFight fight)
{
    private const float DrawnAfter = 0f, DrawnToTheMiddleIn = 0.3f;
    private const float IcicleFalls = 3.0f;
    private static readonly float[] TwosLandAfter = [7.87f, 8.18f, 8.50f, 8.81f, 9.07f, 9.39f];
    private const float FirstLandsAfter = 8.09f, LongGap = 0.22f, ShortGap = 0.18f;
    private const float EndsAfterTwos = 10.77f, EndsAfterOnes = 11.72f;
    // How near its middle a wall lets anybody.
    public const float WallHolds = 2.5f;

    private readonly HashSet<int> standing = [];
    private readonly Dictionary<SimCharacter, Vector2> last = [];

    public static float LandsAfter(TfvBoundsRoll roll, int landing) =>
        roll.ByTwos ? TwosLandAfter[landing] : FirstLandsAfter + landing / 2 * (LongGap + ShortGap) + landing % 2 * LongGap;

    public bool AnyStands => standing.Count > 0;

    public static float EndsAfter(TfvBoundsRoll roll) => roll.ByTwos ? EndsAfterTwos : EndsAfterOnes;

    public void Play(int time, float bar)
    {
        var roll = fight.State.Bounds[time];
        fight.Bar(bar, () => fight.Eater, ActionId.BoundsOfSin);
        fight.Clock.Add(bar + DrawnAfter, () => fight.Eater?.CastFromHelper(TfvActions.BoundsPull, at: TfvFight.FacingSouth(Vector2.Zero)));
        fight.Clock.Add(bar + DrawnAfter + TfvActions.BoundsPull.ReleasesAfter(), DrawEveryoneIn);

        for (var i = 0; i < roll.Landings.Count; i++)
        foreach (var wall in roll.Landings[i])
        {
            var lands = bar + LandsAfter(roll, i);
            var at = TfvBoundsRoll.WayOf(wall) * TfvBoundsRoll.Ring;
            var facing = TfvFight.FacingSouth(at).Face((roll.GetOut ? Vector2.Zero : at * 2f).OnTheFloor());
            fight.Clock.Add(lands - IcicleFalls, () => fight.Eater?.CastFromHelper(TfvActions.BoundsIcicle, at: facing));
            var slot = (byte)((roll.GetOut ? MapEffect.FirstWallInward : MapEffect.FirstWallOutward) + wall);
            fight.Clock.Add(lands, () =>
            {
                fight.World.Map.AddEffect(MapEffect.WallComes, slot);
                standing.Add(wall);
            });
            fight.Clock.Add(bar + EndsAfter(roll), () =>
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

    // UNVERIFIED: that the client doesn't stop a player at a wall by itself.
    public void Tick()
    {
        foreach (var (_, member) in fight.Living)
        {
            var now = member.Position.Flat();
            if (standing.Count > 0 && !member.ConfusedChaseHeld && last.TryGetValue(member, out var before) && StoppedAt(before, now) is var stopped && stopped != now)
                member.TeleportTo(new Placement((now = stopped).OnTheFloor(), member.Rotation));
            last[member] = now;
        }
    }

    // Where a step ends that the walls let go no farther: beside the one it ran into, or where it began between two of them.
    // Whoever stood there as a wall came walks out freely.
    private Vector2 StoppedAt(Vector2 before, Vector2 now)
    {
        var inTheWay = standing.Select(wall => TfvBoundsRoll.WayOf(wall) * TfvBoundsRoll.Ring).Where(wall => Vector2.Distance(before, wall) >= WallHolds - 0.01f).ToList();
        foreach (var wall in inTheWay)
        {
            if (Vector2.Distance(OnTheWay(before, now, wall), wall) >= WallHolds - 0.005f) continue;
            var side = Vector2.Distance(now, wall) < WallHolds && Vector2.Dot(now - wall, before - wall) > 0f ? now - wall : before - wall;
            now = wall + Vector2.Normalize(side) * WallHolds;
        }
        return inTheWay.Any(wall => Vector2.Distance(now, wall) < WallHolds - 0.01f) ? before : now;
    }

    // The point of a step nearest to `wall`.
    private static Vector2 OnTheWay(Vector2 before, Vector2 now, Vector2 wall)
    {
        var step = now - before;
        return step.LengthSquared() < 1e-6f ? now : before + step * Math.Clamp(Vector2.Dot(wall - before, step) / step.LengthSquared(), 0f, 1f);
    }
}
