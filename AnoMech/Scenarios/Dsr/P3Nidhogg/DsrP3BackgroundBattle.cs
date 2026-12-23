using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P3Nidhogg;

// Two pairs of dragons fighting far out to the south for as long as Nidhogg stands. Retail has four more dragons and
// four soldiers fighting nearer in: they are left out, as the soldiers' gear is not known and their dragons would bite
// at nothing.
internal sealed class DsrP3BackgroundBattle(SimWorld world)
{
    private const uint Attack = 870;
    private const uint NameId = 108;
    private const float SwingsEvery = 3.03f;

    private readonly record struct Dragon(uint BNpcBaseId, Vector3 At, float Facing, bool IsHostile, float FirstSwingAt);

    // Each beside the one it fights. UNVERIFIED: which beat each swings on; it differs from pull to pull.
    private static readonly Dragon[] Dragons =
    [
        new(13569, new(9.74f, 0f, 87.86f), 2.6332f, IsHostile: false, FirstSwingAt: 1.7f),
        new(13564, new(16.07f, 0f, 76.50f), -0.5084f, IsHostile: true, FirstSwingAt: 2.6f),
        new(13568, new(-4.38f, 0f, 105.88f), -2.6804f, IsHostile: false, FirstSwingAt: 3.3f),
        new(13564, new(-12.84f, 0f, 88.86f), 0.4612f, IsHostile: true, FirstSwingAt: 2.1f),
    ];

    private readonly List<SimEnemy?> spawned = [];

    public void Arrive()
    {
        foreach (var dragon in Dragons)
            spawned.Add(world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: dragon.BNpcBaseId,
                NameId: NameId,
                Level: 1,
                EnemyList: EnemyListMode.Never,
                Placement: new Placement(dragon.At, dragon.Facing),
                IsHostile: dragon.IsHostile)));
    }

    public void SwingUntil(PhaseClock clock, float end)
    {
        for (var i = 0; i < Dragons.Length; i++)
        {
            var (swinger, other) = (i, i ^ 1);
            for (var at = Dragons[i].FirstSwingAt; at < end; at += SwingsEvery)
                clock.Add(at, () =>
                {
                    if (spawned.Count == Dragons.Length) spawned[swinger]?.Cast(Attack, spawned[other]);
                });
        }
    }
}
