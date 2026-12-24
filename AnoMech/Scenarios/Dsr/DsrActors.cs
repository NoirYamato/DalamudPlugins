using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

// One of the fight's own as it spawns him, in the gear the game's sheet has for him, and what he says in chat.
public sealed record DsrActor(string Name, uint BNpcBaseId, uint NameId, uint LayoutId = 0, byte? ModeAttributeFlags = null)
{
    public EnemySpawnConfig At(Placement at) => new(
        BNpcBaseId: BNpcBaseId,
        NameId: NameId,
        Level: Level,
        Placement: at,
        InitialModeAttributeFlags: ModeAttributeFlags,
        LayoutId: LayoutId,
        Appearance: Natives.Data.BNpcBase(BNpcBaseId)?.Looks);

    public SimEnemy? Spawn(SimWorld world, Placement at, SpawnVisibility visibility = SpawnVisibility.Visible, bool targetable = false,
        EnemyListMode enemyList = EnemyListMode.Never)
        => world.SpawnEnemy(At(at) with { Visibility = visibility, Targetable = targetable, EnemyList = enemyList });

    public void Says(uint yell) => NpcYells.Say(yell, NameId, Name);
}

// Those more than one phase shows, beside King Thordan's court (DsrKnights).
public static class DsrActors
{
    public static readonly DsrActor Nidhogg = new("Nidhogg", 12605, BNpcNameId.Nidhogg, 0x87DFFD);
    // What every jump, tower and dive of his comes from.
    public static readonly DsrActor NidhoggClone = Nidhogg with { BNpcBaseId = 12606, LayoutId = 0x87DFFF };

    public static readonly DsrActor Estinien = new("Estinien", 13119, 11312);
    public static readonly DsrActor Alphinaud = new("Alphinaud", 13769, 4130);
    public static readonly DsrActor Haurchefant = new("Haurchefant", 13117, 1455);
    public static readonly DsrActor Ysayle = new("Ysayle", 13118, 11313);
}
