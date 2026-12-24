using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game;

// What the phases before a later start would have shown in the fight's actors, so that anything that follows the fight by
// them takes up the phase the run starts in: `opener`, the enemy the pull is on, stands in the fight for a moment and is
// gone, and whoever has fallen since is down to a last point of health. The stand-ins are unseen, on no list and far
// beneath the floor, out of the player's reach.
public sealed class FightSoFar(SimWorld world, uint opener)
{
    private static readonly Placement OutOfReach = new(new Vector3(0f, -60f, 0f), 0f);
    // The helpers' model, which has no mesh.
    private const uint UnseenModel = 480;
    // UNVERIFIED: how soon after its spawn the client has one targetable.
    private const float OpenerStands = 0.5f;
    // A few frames, at a low frame rate too: each phase is passed on a frame of its own.
    private const float PhasesPass = 0.2f;
    private const float LookEvery = 0.05f;
    private const int Looks = 40;

    // The bosses, by BNpcBase, that fell in the phases between the opener's and this one.
    public IReadOnlyList<uint> Fallen { get; init; } = [];

    // One that is there from the pull to the end of the fight, whatever the phase.
    public uint? Throughout { get; init; }

    // Once the client has `here`, the phase's own bosses. Those of them in `spent` end the phase before on their last point
    // of health and are healed for this one. `then` runs once it is all over.
    public void Show(IReadOnlyList<SimEnemy?> here, IReadOnlyList<SimEnemy?>? spent = null, Action? then = null)
    {
        if (Throughout is { } always) StandIn(always);
        var fallen = Fallen.Select(StandIn).ToList();
        var first = StandIn(opener);
        OnceTheyLand([first, .. fallen, .. here], Looks, () =>
        {
            foreach (var enemy in fallen.Concat(spent ?? [])) enemy?.ShowHealth(LastPointOf(enemy));
            first?.SetTargetable(true);
            world.Events.Add(OpenerStands, () => first?.Despawn());
            world.Events.Add(OpenerStands + PhasesPass, () =>
            {
                foreach (var enemy in fallen) enemy?.Despawn();
                foreach (var enemy in spent ?? []) enemy?.ShowHealth(1f);
                then?.Invoke();
            });
        });
    }

    private SimEnemy? StandIn(uint bnpcBaseId) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: bnpcBaseId,
        Level: 1,
        EnemyList: EnemyListMode.Never,
        ModelCharaId: UnseenModel,
        Placement: OutOfReach));

    // Half a point over, which the bar's whole points drop.
    private static float LastPointOf(SimEnemy enemy) => enemy.Proxy is { MaxHealth: > 0 and var most } ? 1.5f / most : 1f;

    // Goes on without one that never comes, so `then` always runs.
    private void OnceTheyLand(IReadOnlyList<SimEnemy?> enemies, int looksLeft, Action act)
    {
        if (looksLeft == 0 || !enemies.Any(enemy => enemy is { PacketSpawnPending: true })) act();
        else world.Events.Add(LookEvery, () => OnceTheyLand(enemies, looksLeft - 1, act));
    }
}
