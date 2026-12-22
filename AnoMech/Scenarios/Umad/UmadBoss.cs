using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Umad;

internal enum UmadBossStance
{
    Stands, // keeps its place, turned to its target
    Follows, // walks after its target
    Fixed, // keeps its place and the way it faces
}

// A boss of the fight as a whole phase holds it: on whichever tank last provoked it, or on the next one alive, turned to
// them or walking after them, swinging at them on the fight's beats.
internal sealed class UmadBoss
{
    // UNVERIFIED: the auto-attacks' reach past both hitboxes, wide enough for a swing whose target has just been thrown.
    private const float AutoAttackReach = 10f;

    private readonly SimWorld world;
    private readonly PartyRole startsOn;
    private SimCharacter? held;
    private SimCharacter? followed;
    private UmadBossStance stance = UmadBossStance.Stands;

    public UmadBoss(SimWorld world, SimEnemy? enemy, PartyRole startsOn)
    {
        this.world = world;
        this.startsOn = startsOn;
        Enemy = enemy;
        enemy?.SetProvokable(true);
    }

    public SimEnemy? Enemy { get; }

    public SimCharacter? Target => Living(Enemy?.Target);

    // Whom it was on before its current target.
    public SimCharacter? LastTarget { get; private set; }

    public UmadBossStance Stance
    {
        get => stance;
        set
        {
            stance = value;
            if (value != UmadBossStance.Follows) FollowOnly(null);
            if (value == UmadBossStance.Fixed) Enemy?.KeepFacing(null);
        }
    }

    // Without `turns` its facing is the caller's.
    public void Tick(bool turns = true)
    {
        if (Enemy is not { Targetable: true } it || it.PacketSpawnPending) return;
        if (Target is not { } on)
        {
            if (Next() is { } next) it.SetTarget(next, follow: false);
            return;
        }
        if (on != held) (LastTarget, held) = (held, on);
        if (stance == UmadBossStance.Follows) FollowOnly(on);
        if (turns && stance != UmadBossStance.Fixed) it.KeepFacing(on);
    }

    // A follow asked for again starts over, so only a change of target asks.
    private void FollowOnly(SimCharacter? target)
    {
        if (target == followed) return;
        followed = target;
        Enemy?.Follow(target);
    }

    public void Swing(EnemyAction swing, byte animationVariation = 0)
    {
        if (Enemy is not { Targetable: true } it || Target is not { } on) return;
        var reach = it.HitboxRadius + on.HitboxRadius + AutoAttackReach;
        if (Vector2.Distance(new(it.Position.X, it.Position.Z), new(on.Position.X, on.Position.Z)) > reach) return;
        it.Cast(swing, on, animationVariation);
    }

    // `line` is an index of the director's battle talk, which names its speaker by entity id.
    public void Say(uint line)
    {
        if (Enemy is { } it) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, UmadConstants.BNpcNameId.Kefka, it.EntityId);
    }

    public static void Shout(SimEnemy? kefka, (uint Yell, uint Voice) shout)
    {
        if (kefka is null) return;
        kefka.VoiceLine(shout.Voice);
        NpcYells.Say(shout.Yell, UmadConstants.BNpcNameId.Kefka, "Kefka");
    }

    public static SimCharacter? Living(SimCharacter? character) => character is not null && character.IsAlive() ? character : null;

    private SimCharacter? Next()
        => Living(world.Party.Get(startsOn)) ?? PerRole.All.Select(world.Party.Get).FirstOrDefault(member => Living(member) is not null);
}
