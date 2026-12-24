using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game;

// One member's forced march, along one heading at one speed. A bot walks it. The human's client is sent a forced approach to
// an unseen mark the march's length ahead, which it walks itself, its own walk drawn; should it not have set off once the
// march is under way, it is pushed the rest of the way instead. UNVERIFIED how a fight walks it: it shows the status and
// sends no push.
public sealed class ForcedMarch
{
    private const uint Unseen = 9020;
    private const float SetsOffWithin = 0.5f;
    private const float HasSetOff = 1.0f;

    private readonly SimWorld world;
    private readonly SimCharacter member;
    private readonly SimEnemy? mark;

    private ForcedMarch(SimWorld world, SimCharacter member)
    {
        this.world = world;
        this.member = member;
        if (member is SimPlayer) mark = SpawnMark();
    }

    // Some time before it sets off: the client drops what reaches an actor it does not yet have.
    public static ForcedMarch Ready(SimWorld world, SimCharacter member) => new(world, member);

    public void SetOff(float heading, float distance, float seconds, Func<bool>? goesOn = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (member is not (SimPlayer or SimNetworkPuppet))
        {
            member.March(heading, distance, seconds);
            return;
        }
        if (member is SimPlayer player && mark is not null)
        {
            var way = new Vector3(MathF.Sin(heading), 0f, MathF.Cos(heading));
            var stopsShort = player.HitboxRadius + mark.HitboxRadius;
            mark.SetPosition(new Placement(member.Position + way * (distance + stopsShort), heading));
            player.ForceFollow(mark);
        }
        var from = member.Position.Flat();
        world.Events.Add(SetsOffWithin, () =>
        {
            if (!member.IsAlive() || goesOn?.Invoke() == false) return;
            if (Vector2.Distance(member.Position.Flat(), from) >= HasSetOff) return;
            (member as SimPlayer)?.ForceFollow(null);
            member.Push(heading, distance, seconds - SetsOffWithin);
        }, file, line);
    }

    public void End()
    {
        (member as SimPlayer)?.ForceFollow(null);
        mark?.Despawn();
    }

    private SimEnemy? SpawnMark() => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: Unseen,
        Targetable: false,
        EnemyList: EnemyListMode.Never,
        Visibility: SpawnVisibility.InvisibleHelper,
        Placement: new Placement(Vector3.Zero, 0f)));
}
