using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Scenarios.Tea;

// A Liquid Rage's water: it hurts whoever stands in it, from HurtsAfter after it appeared.
public sealed record TeaLiquidRageWater(float Radius, float HurtsAfter);

// One Liquid Rage, a tornado, from its appearing until it leaves: P1's with the water round it, and P2's on none. It
// says whom its water holds; what that does to them is its owner's to say. Its ids are read where it first appears, in
// TeaP1Constants: the tornado's are the same in every phase.
public sealed class TeaLiquidRage
{
    // Bots walk round the water, or round the circle a tornado with none keeps them out of, this much wider than it.
    private const float BotsKeepClearBy = 0.2f;
    private const float WaterFadeSeconds = 1.3f;

    private readonly SimWorld world;
    private readonly TeaLiquidRageWater? water;
    private readonly SimEventObject? puddle;
    private readonly CircleObstacle obstacle;
    private readonly float appearedAt;
    private bool left;

    // With its water, which bots walk round.
    public TeaLiquidRage(SimWorld world, Vector3 centre, TeaLiquidRageWater water)
        : this(world, centre, water, water.Radius)
    {
    }

    // With no water: bots walk round the circle of `botsKeepOutOf` round its centre.
    public TeaLiquidRage(SimWorld world, Vector3 centre, float botsKeepOutOf)
        : this(world, centre, null, botsKeepOutOf)
    {
    }

    private TeaLiquidRage(SimWorld world, Vector3 centre, TeaLiquidRageWater? water, float botsKeepOutOf)
    {
        this.world = world;
        this.water = water;
        Centre = centre;
        appearedAt = world.Events.Elapsed;
        Enemy = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P1BNpcBaseId.LiquidRage,
            NameId: P1BNpcNameId.LiquidRage,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.Visible,
            Placement: new Placement(centre, 0f)));
        if (water is not null)
            puddle = world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = P1EObjId.LiquidRagePuddle,
                Placement = new Placement(centre, 0f),
            });
        obstacle = world.Obstacles.Add(new CircleObstacle(new Vector2(centre.X, centre.Z), botsKeepOutOf + BotsKeepClearBy));
    }

    public Vector3 Centre { get; }

    public SimEnemy? Enemy { get; }

    // How far from its centre the bots walk round it.
    public float BotsWalkRound => obstacle.Radius;

    // The tornado and its water fade, the water hurts nobody from then on, and bots no longer walk round it.
    public void Leave()
    {
        if (left) return;
        left = true;
        Enemy?.FadeOut();
        if (puddle is not null)
        {
            puddle.FadeOut();
            world.Events.Add(WaterFadeSeconds, puddle.Despawn);
        }
        world.Obstacles.Remove(obstacle);
    }

    // Whether its water hurts whoever stands at `position` now.
    public bool Wets(Vector3 position)
        => water is not null && !left && world.Events.Elapsed >= appearedAt + water.HurtsAfter && TeaParty.Apart(position, Centre) <= water.Radius;
}
