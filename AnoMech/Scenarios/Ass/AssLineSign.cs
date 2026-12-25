using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ass;

// The sign of a line at one player: an action of its own, whose animation runs from its caster's body to the player. A
// plain helper has no body the client draws, so nothing would show from one. UNVERIFIED in game that it shows from this one.
public sealed class AssLineSign(SimWorld world)
{
    private SimEnemy? caster;

    // The client drops what is sent to an actor it doesn't have yet, so this goes well before the first sign.
    public void Come() => caster = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BossRoom.HelperBase, Targetable: false, EnemyList: EnemyListMode.Never,
        ModelCharaId: EnemySpawnConfig.UnseenBody));

    public void Show(uint actionId, SimEnemy? from, SimCharacter at)
    {
        if (from is null) return;
        caster?.SetPosition(new Placement(from.Position, from.Rotation));
        caster?.Cast(actionId, at);
    }
}
