using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Scenarios.Tea;

// What a Liquid Rage's water does to whoever enters it: it kills, from KillsAfter after it appeared, with Reason.
public sealed record TeaLiquidRageWater(float Radius, float KillsAfter, string Reason);

// One Liquid Rage, a tornado, and the water round it, from its appearing until it leaves. Its ids are read where it
// first appears, in TeaP1Constants: the tornado's are the same in every phase. UNVERIFIED: that a later phase's tornado
// stands on the same water object.
public sealed class TeaLiquidRage
{
    // Bots walk round the water this much wider than it.
    private const float BotsKeepClearBy = 0.2f;
    private const float WaterFadeSeconds = 1.3f;

    private readonly SimWorld world;
    private readonly TeaLiquidRageWater water;
    private readonly SimEventObject? puddle;
    private readonly CircleObstacle obstacle;
    private readonly float appearedAt;
    private HashSet<SimCharacter> inside = [];
    private bool left;

    public TeaLiquidRage(SimWorld world, Vector3 centre, TeaLiquidRageWater water)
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
        puddle = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = P1EObjId.LiquidRagePuddle,
            Placement = new Placement(centre, 0f),
        });
        obstacle = world.Obstacles.Add(new CircleObstacle(new Vector2(centre.X, centre.Z), water.Radius + BotsKeepClearBy));
    }

    public Vector3 Centre { get; }

    public SimEnemy? Enemy { get; }

    // The tornado and its water fade, the water kills nobody from then on, and bots no longer walk round it.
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

    // Whoever the water already holds as it starts to kill counts as entering it then, and godmode hears of an entry
    // once however long it lasts.
    public void KillWhoeverEntersItsWater()
    {
        if (left || world.Events.Elapsed < appearedAt + water.KillsAfter) return;
        var now = world.Party.ActiveMembers()
            .Where(member => TeaParty.Apart(member.Position, Centre) <= water.Radius)
            .ToHashSet();
        foreach (var entered in now.Where(member => !inside.Contains(member)).ToList())
            entered.Die(SimCharacterDeathExtensions.Environment, water.Reason);
        inside = now;
    }
}
