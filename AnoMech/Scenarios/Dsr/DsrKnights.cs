using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

// One knight of the Heavens' Ward as the fight spawns him, and what he says in chat. `DressedByTheSheet`: in the gear the
// game's sheet has for him, with `Appearance` for what it leaves empty.
public sealed record DsrKnight(string Name, uint BNpcBaseId, uint NameId, uint LayoutId, NpcAppearance Appearance, bool DressedByTheSheet = false)
{
    public SimEnemy? Spawn(SimWorld world, Placement at, SpawnVisibility visibility = SpawnVisibility.Visible, bool targetable = false,
        EnemyListMode enemyList = EnemyListMode.Never)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId,
            NameId: NameId,
            Level: Level,
            Targetable: targetable,
            EnemyList: enemyList,
            Visibility: visibility,
            Placement: at,
            LayoutId: LayoutId,
            Appearance: DressedByTheSheet ? DsrKnights.DressedByTheSheet(BNpcBaseId, Appearance) : Appearance));

    public void Says(uint yell) => NpcYells.Say(yell, NameId, Name);
}

// The knights P1, P2 and the rewind share, and how they come and go: a warp hides or shows one where he stands, one who
// arrives from nowhere rises, and one who leaves for good fades with his own timeline.
public static class DsrKnights
{
    // UNVERIFIED: his layout instance (left out), and his gear, which the game's sheet gives; what it leaves out is built
    // as the others' is, with a Paladin's sword and shield.
    public static readonly DsrKnight Adelphel = new("Ser Adelphel", 12601, 3634, 0,
        new NpcAppearance(MainHand: 0x1000100C9, OffHand: 0x100010065, Equipment: [0x20001, 0x20001, 0x0, 0x20001]),
        DressedByTheSheet: true);
    public static readonly DsrKnight Grinnaux = new("Ser Grinnaux", DsrConstants.BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux,
        DsrConstants.LayoutId.SerGrinnaux, DsrConstants.Appearance.SerGrinnaux);
    public static readonly DsrKnight Charibert = new("Ser Charibert", DsrConstants.BNpcBaseId.SerCharibert, BNpcNameId.SerCharibert,
        DsrConstants.LayoutId.SerCharibert, DsrConstants.Appearance.SerCharibert);
    public static readonly DsrKnight Zephirin = new("Ser Zephirin", DsrConstants.BNpcBaseId.SerZephirin, BNpcNameId.SerZephirin,
        DsrConstants.LayoutId.SerZephirin, DsrConstants.Appearance.SerZephirin);

    // `known` in the weapons and gear the game's sheet has for the NPC, but for what the sheet leaves empty.
    public static NpcAppearance DressedByTheSheet(uint bnpcBaseId, NpcAppearance known) => Dressed(Natives.Data.BNpcBase(bnpcBaseId)?.Looks, known);

    internal static NpcAppearance Dressed(NpcAppearance? gear, NpcAppearance known) => gear is null ? known : known with
    {
        MainHand = gear.MainHand != 0 ? gear.MainHand : known.MainHand,
        OffHand = gear.OffHand != 0 ? gear.OffHand : known.OffHand,
        Equipment = gear.Equipment?.Any(piece => piece != 0) == true ? gear.Equipment : known.Equipment,
    };

    // Hidden but still there: a later WarpIn shows him wherever he has been put.
    public static void WarpOut(SimEnemy? knight) => knight?.PlayActionTimeline(ActionTimelineId.WarpStart);

    public static void WarpIn(SimWorld world, SimEnemy? knight) => Warps.Play(world, knight, ActionTimelineId.WarpEnd);

    public static void Rises(SimWorld world, SimEnemy? knight) => Warps.Play(world, knight, TimelineId.KnightAppears);

    public static void Leaves(SimWorld world, SimEnemy? knight) => Warps.OutAndAway(world, knight, TimelineId.KnightLeaves);

    // Whether the party can target him and has him on its enemy list.
    public static void InTheFight(SimEnemy? knight, bool inIt)
    {
        knight?.SetTargetable(inIt);
        knight?.SetVisibleInEnemyList(inIt);
    }
}
