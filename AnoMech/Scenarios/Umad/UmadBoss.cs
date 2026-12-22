using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Umad;

// A boss of the fight as a whole phase holds it: on whichever tank last provoked it, or on the next one alive, turned to
// them, swinging at them on the fight's beats.
internal sealed class UmadBoss
{
    // UNVERIFIED: the auto-attacks' reach past both hitboxes.
    private const float AutoAttackReach = 3.5f;

    private readonly SimWorld world;
    private readonly PartyRole startsOn;
    private SimCharacter? held;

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
        if (turns) it.KeepFacing(on);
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

    public static SimCharacter? Living(SimCharacter? character) => character is not null && character.IsAlive() ? character : null;

    private SimCharacter? Next()
        => Living(world.Party.Get(startsOn)) ?? PerRole.All.Select(world.Party.Get).FirstOrDefault(member => Living(member) is not null);
}
