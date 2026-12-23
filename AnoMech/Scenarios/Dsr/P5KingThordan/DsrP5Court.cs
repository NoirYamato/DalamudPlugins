using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// The king, his knights and the three dragons that serve him, spawned once a run and played on by the phase and by the
// two Heavens' scenarios it hosts, each of which spawns its own when it plays alone.
internal sealed class DsrP5Court
{
    private static readonly (DsrActor Who, Vector3 At)[] Waiting =
    [
        (DsrKnights.Grinnaux, new(8f, 0f, -17f)),
        (DsrKnights.Charibert, new(0f, 0f, -30f)),
        (DsrKnights.Noudenet, new(9f, 0f, -0.2f)),
        (DsrKnights.Guerrique, new(0.5f, 0f, -0.2f)),
        (DsrKnights.Ignasse, new(-3.7f, 0f, -0.2f)),
        (DsrKnights.Paulecrain, new(-8.4f, 0f, -0.2f)),
        (DsrKnights.Vellguine, new(-12.5f, 0f, -0.2f)),
        (DsrKnights.Zephirin, new(22f, 0f, 0f)),
        (DsrKnights.Vedrfolnir, new(0f, 0f, 14f)),
        (DsrKnights.Vidofnir, new(-9.2f, 0f, 19.9f)),
        (DsrKnights.Darkscale, new(-19.8f, 0f, 19.9f)),
    ];

    private readonly Dictionary<DsrActor, SimEnemy?> servants;

    private DsrP5Court(SimEnemy? thordan, Dictionary<DsrActor, SimEnemy?> servants) => (Thordan, this.servants) = (thordan, servants);

    public SimEnemy? Thordan { get; }
    public SimEnemy? Grinnaux => this[DsrKnights.Grinnaux];
    public SimEnemy? Charibert => this[DsrKnights.Charibert];
    public SimEnemy? Noudenet => this[DsrKnights.Noudenet];
    public SimEnemy? Guerrique => this[DsrKnights.Guerrique];
    public SimEnemy? Ignasse => this[DsrKnights.Ignasse];
    public SimEnemy? Paulecrain => this[DsrKnights.Paulecrain];
    public SimEnemy? Vellguine => this[DsrKnights.Vellguine];
    public SimEnemy? Zephirin => this[DsrKnights.Zephirin];
    public SimEnemy? Vedrfolnir => this[DsrKnights.Vedrfolnir];
    public SimEnemy? Vidofnir => this[DsrKnights.Vidofnir];
    public SimEnemy? Darkscale => this[DsrKnights.Darkscale];

    public SimEnemy? this[DsrActor servant] => servants.GetValueOrDefault(servant);

    // Everyone unseen where they wait, but the king by `king` and those `standing` gives a place. Vedrfolnir can be
    // targeted as long as he stands by the king as he arrives.
    public static DsrP5Court Spawn(SimWorld world, EnemySpawnConfig king, Func<DsrActor, Placement?> standing)
        => new(world.SpawnEnemy(king), Waiting.ToDictionary(one => one.Who, one => standing(one.Who) is { } stands
            ? one.Who.Spawn(world, stands, targetable: one.Who == DsrKnights.Vedrfolnir, enemyList: EnemyListMode.Manual)
            : Unseen(world, one.Who, new Placement(one.At, 0f))));

    // For a Heavens on its own: the king in his light, and only those `lineUp` places, unseen there.
    public static DsrP5Court Spawn(SimWorld world, IReadOnlyDictionary<DsrActor, Placement> lineUp)
        => new(world.SpawnEnemy(DsrKnights.KingThordanInTheLight(new Placement(Vector3.Zero, 0f)) with { Targetable = true }),
            lineUp.ToDictionary(one => one.Key, one => Unseen(world, one.Key, one.Value)));

    private static SimEnemy? Unseen(SimWorld world, DsrActor servant, Placement at)
        => servant.Spawn(world, at, SpawnVisibility.HiddenUntilShown, enemyList: EnemyListMode.Manual);

    // Round the king as he calls a Heavens: those both have, and the three only one of them has.
    public static IReadOnlyDictionary<DsrActor, Placement> RoundTheKing(DsrActor southWest, DsrActor south, DsrActor southEast) => new Dictionary<DsrActor, Placement>
    {
        [DsrKnights.Grinnaux] = new(new Vector3(-8.49f, 0f, -8.49f), 0.79f),
        [DsrKnights.Charibert] = new(new Vector3(8.49f, 0f, -8.49f), -0.79f),
        [southWest] = new(new Vector3(-8.49f, 0f, 8.49f), 2.36f),
        [south] = new(new Vector3(0f, 0f, 12f), MathF.PI),
        [southEast] = new(new Vector3(8.49f, 0f, 8.49f), -2.36f),
        [DsrKnights.Vidofnir] = new(new Vector3(-15f, 0f, 0f), MathF.PI / 2f),
        [DsrKnights.Darkscale] = new(new Vector3(0f, 0f, -15f), 0f),
        [DsrKnights.Vedrfolnir] = new(new Vector3(15f, 0f, 0f), -MathF.PI / 2f),
    };

    public void LineUp(IReadOnlyDictionary<DsrActor, Placement> lineUp)
    {
        foreach (var (servant, at) in lineUp) this[servant]?.TeleportTo(at);
    }

    // The knights of `lineUp` rise and the dragons warp in.
    public void Appear(IReadOnlyDictionary<DsrActor, Placement> lineUp)
    {
        SimEnemy?[] dragons = [Vedrfolnir, Vidofnir, Darkscale];
        foreach (var knight in lineUp.Keys.Select(servant => this[servant]).Except(dragons)) knight?.PlayActionTimeline(TimelineId.Rises);
        Warp([Vedrfolnir], ActionTimelineId.WarpEnd);
        Warp([Vidofnir, Darkscale], ActionTimelineId.WarpEnd2);
    }

    public static void Warp(SimEnemy?[] actors, ushort timeline)
    {
        foreach (var actor in actors) actor?.PlayActionTimeline(timeline);
    }

    public static void ListInEnemyList(IEnumerable<SimEnemy?> actors, bool listed)
    {
        foreach (var actor in actors) actor?.SetVisibleInEnemyList(listed);
    }

    public static void Leave(SimEnemy? knight)
    {
        knight?.SetVisibleInEnemyList(false);
        knight?.PlayActionTimeline(TimelineId.KnightLeaves);
    }
}
