using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

// King Thordan, his knights and the dragons that serve him, and how they come and go: a warp hides or shows one where he
// stands, one who arrives from nowhere rises, and one who leaves for good fades with his own timeline.
public static class DsrKnights
{
    // UNVERIFIED: the layout instances left out.
    public static readonly DsrActor KingThordan = new("King Thordan", 12604, BNpcNameId.KingThordan);
    public static readonly DsrActor KingThordanP5 = new("King Thordan", BNpcBaseId.KingThordanP5, BNpcNameId.KingThordan, 0x87E014, 0x10);

    public static readonly DsrActor Adelphel = new("Ser Adelphel", 12601, 3634);
    public static readonly DsrActor Janlenoux = new("Ser Janlenoux", 12632, 3635);
    public static readonly DsrActor Grinnaux = new("Ser Grinnaux", 12602, 3639, 0x875BF5);
    public static readonly DsrActor Charibert = new("Ser Charibert", 12603, 3642, 0x875BF1);
    public static readonly DsrActor Zephirin = new("Ser Zephirin", 12592, 3633, 0x875C22);
    public static readonly DsrActor Vellguine = new("Ser Vellguine", 12633, 3636, 0x87C994);
    public static readonly DsrActor Paulecrain = new("Ser Paulecrain", 12634, 3637, 0x87C98D);
    public static readonly DsrActor Ignasse = new("Ser Ignasse", 12635, 3638, 0x87C98E);
    public static readonly DsrActor Hermenost = new("Ser Hermenost", 12636, 3640);
    public static readonly DsrActor Guerrique = new("Ser Guerrique", 12637, 3641, 0x87C98F);
    public static readonly DsrActor Haumeric = new("Ser Haumeric", 12638, 3643);
    public static readonly DsrActor Noudenet = new("Ser Noudenet", 12639, 3644, 0x87C991);

    public static readonly DsrActor Vedrfolnir = new("Vedrfolnir", 12646, BNpcNameId.Vedrfolnir, 0x88AD0A, 0x10);
    public static readonly DsrActor Vidofnir = new("Vidofnir", 12631, BNpcNameId.Vidofnir, 0x88AD11);
    public static readonly DsrActor Darkscale = new("Darkscale", 12630, BNpcNameId.Darkscale, 0x88AD10);

    // King Thordan once the Light of Ascalon is his.
    public static EnemySpawnConfig KingThordanInTheLight(Placement at)
        => KingThordanP5.At(at) with { Statuses = [new SpawnStatus(StatusId.LightOfAscalon, 1)], AnimationState = 0x11 };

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
