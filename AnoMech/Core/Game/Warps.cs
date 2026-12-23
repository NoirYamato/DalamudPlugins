using System;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game;

// A boss's warp out and back in, by the warp timelines its model takes (ActionTimelineId's plain or 2s).
public static class Warps
{
    private const float LookEvery = 0.05f;
    private const int Looks = 40;
    // The warp's own animation has hidden the model by then; the fade takes the actor away.
    private const float FadesAfterItsWarp = 1.0f;

    // Plays `timeline` once the client has the actor. A warp's end then shows a model spawned HiddenUntilShown as it lands.
    public static void Play(SimWorld world, SimEnemy? enemy, ushort timeline) => OnceThere(world, enemy, () => enemy!.PlayActionTimeline(timeline));

    // `act` once the client has the actor, now if it has: it drops an actor control or a cast sent before it has made
    // one, so this looks every 0.05 s for up to 2 s until the spawn has landed.
    public static void OnceThere(SimWorld world, SimEnemy? enemy, Action act) => OnceThere(world, enemy, act, Looks);

    // Warps out where it stands, and fades away once the warp has hidden it.
    public static void OutAndAway(SimWorld world, SimEnemy? enemy, ushort timeline = ActionTimelineId.WarpStart)
    {
        if (enemy is null) return;
        enemy.PlayActionTimeline(timeline);
        world.Events.Add(FadesAfterItsWarp, enemy.FadeOut);
    }

    private static void OnceThere(SimWorld world, SimEnemy? enemy, Action act, int looksLeft)
    {
        if (enemy is null || enemy.PacketSpawnFailed || !enemy.IsActive) return;
        if (!enemy.PacketSpawnPending) act();
        else if (looksLeft > 0) world.Events.Add(LookEvery, () => OnceThere(world, enemy, act, looksLeft - 1));
    }
}
