using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// The king, his knights and the three dragons that serve him, spawned once a run and played on by the phase and by the
// two Heavens' scenarios it hosts.
internal sealed class DsrP5Court
{
    public SimEnemy? Thordan { get; init; }
    public SimEnemy? Grinnaux { get; init; }
    public SimEnemy? Charibert { get; init; }
    public SimEnemy? Noudenet { get; init; }
    public SimEnemy? Guerrique { get; init; }
    public SimEnemy? Ignasse { get; init; }
    public SimEnemy? Paulecrain { get; init; }
    public SimEnemy? Vellguine { get; init; }
    public SimEnemy? Zephirin { get; init; }
    public SimEnemy? Vedrfolnir { get; init; }
    public SimEnemy? Vidofnir { get; init; }
    public SimEnemy? Darkscale { get; init; }

    // Everyone unseen where they wait, but the king by `king` and those `standing` gives a place. Vedrfolnir can be
    // targeted as long as he stands by the king as he arrives.
    public static DsrP5Court Spawn(SimWorld world, EnemySpawnConfig king, Func<DsrActor, Placement?> standing)
    {
        return new DsrP5Court
        {
            Thordan = world.SpawnEnemy(king),
            Grinnaux = Waits(DsrKnights.Grinnaux, 8f, -17f),
            Charibert = Waits(DsrKnights.Charibert, 0f, -30f),
            Noudenet = Waits(DsrKnights.Noudenet, 9f, -0.2f),
            Guerrique = Waits(DsrKnights.Guerrique, 0.5f, -0.2f),
            Ignasse = Waits(DsrKnights.Ignasse, -3.7f, -0.2f),
            Paulecrain = Waits(DsrKnights.Paulecrain, -8.4f, -0.2f),
            Vellguine = Waits(DsrKnights.Vellguine, -12.5f, -0.2f),
            Zephirin = Waits(DsrKnights.Zephirin, 22f, 0f),
            Vedrfolnir = Waits(DsrKnights.Vedrfolnir, 0f, 14f, targetable: true),
            Vidofnir = Waits(DsrKnights.Vidofnir, -9.2f, 19.9f),
            Darkscale = Waits(DsrKnights.Darkscale, -19.8f, 19.9f),
        };

        SimEnemy? Waits(DsrActor knight, float x, float z, bool targetable = false) => standing(knight) is { } stands
            ? knight.Spawn(world, stands, targetable: targetable, enemyList: EnemyListMode.Manual)
            : knight.Spawn(world, new Placement(new Vector3(x, 0f, z), 0f), SpawnVisibility.HiddenUntilShown, enemyList: EnemyListMode.Manual);
    }
}
