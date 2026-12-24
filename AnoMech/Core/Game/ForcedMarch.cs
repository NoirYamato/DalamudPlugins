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
    private const float PacesAhead = 0.75f, PacesEvery = 0.1f;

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

    // The human's client walks at its own 6y/s. With `atItsPace` the mark walks ahead at the march's own, so that it gets
    // nowhere sooner than a bot does.
    public void SetOff(float heading, float distance, float seconds, Func<bool>? goesOn = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0, bool atItsPace = false)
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
            var stands = member.Position;
            Lead(atItsPace ? PacesAhead : distance);
            player.ForceFollow(mark);
            if (atItsPace)
                for (var step = PacesEvery; step < seconds; step += PacesEvery)
                {
                    var ahead = MathF.Min(distance, PacesAhead + distance / seconds * step);
                    world.Events.Add(step, () => Lead(ahead), file, line);
                }

            void Lead(float ahead) => mark.SetPosition(new Placement(stands + way * (stopsShort + ahead), heading));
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
