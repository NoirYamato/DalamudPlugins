using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P3Nidhogg;

// The battle to the south, out of reach, for as long as Nidhogg stands: six pairs of dragons and soldiers, all but the
// nearest fighting each other.
internal sealed class DsrP3BackgroundBattle(SimWorld world)
{
    private const uint Attack = 870;
    private const uint NameId = 108;
    private const float SwingsEvery = 3.03f;

    // `Body` is a soldier's customize bytes; its gear and weapons are its NPC's own (BNpcBaseRow.Gear). The one pair
    // with no first swing never fights.
    private readonly record struct Fighter(uint BNpcBaseId, Vector3 At, float Facing, bool IsHostile, float? FirstSwingAt, byte[]? Body = null);

    // Each beside the one it faces. When each starts to swing is different every pull.
    private static readonly Fighter[] Fighters =
    [
        new(13563, new(14.27f, 0f, 38.27f), -1.9648f, IsHostile: true, FirstSwingAt: null),
        new(13570, new(5.05f, 0f, 36.09f), 1.6123f, IsHostile: false, FirstSwingAt: null,
            Body: [1, 0, 1, 50, 1, 1, 1, 1, 17, 54, 4, 0, 0, 1, 0, 54, 130, 0, 0, 0, 0, 75, 0, 50, 0, 1]),
        new(13563, new(20.40f, 0f, 52.58f), -2.5895f, IsHostile: true, FirstSwingAt: 3.9f),
        new(13565, new(17.20f, 0f, 47.39f), 0.5520f, IsHostile: false, FirstSwingAt: 1.5f,
            Body: [2, 1, 1, 50, 3, 201, 201, 129, 9, 171, 9, 25, 0, 1, 0, 171, 0, 0, 0, 0, 0, 50, 1, 50, 0, 1]),
        new(13564, new(4.02f, 0f, 50.28f), -1.6369f, IsHostile: true, FirstSwingAt: 3.5f),
        new(13566, new(-3.47f, 0f, 49.78f), 1.5046f, IsHostile: false, FirstSwingAt: 1.6f,
            Body: [2, 0, 1, 50, 3, 205, 204, 1, 177, 152, 248, 0, 0, 0, 0, 152, 0, 0, 0, 128, 1, 50, 1, 0, 0, 0]),
        new(13563, new(-12.79f, 0f, 51.67f), 1.9498f, IsHostile: true, FirstSwingAt: 1.3f),
        new(13567, new(-7.11f, 0f, 49.41f), -1.1919f, IsHostile: false, FirstSwingAt: 2.8f,
            Body: [2, 0, 1, 75, 3, 2, 105, 1, 0, 146, 143, 0, 0, 0, 0, 146, 2, 3, 2, 0, 1, 100, 3, 50, 0, 0]),
        new(13569, new(9.74f, 0f, 87.86f), 2.6332f, IsHostile: false, FirstSwingAt: 1.7f),
        new(13564, new(16.07f, 0f, 76.50f), -0.5084f, IsHostile: true, FirstSwingAt: 2.6f),
        new(13568, new(-4.38f, 0f, 105.88f), -2.6804f, IsHostile: false, FirstSwingAt: 3.3f),
        new(13564, new(-12.84f, 0f, 88.86f), 0.4612f, IsHostile: true, FirstSwingAt: 2.1f),
    ];

    private readonly List<SimEnemy?> spawned = [];

    public void Arrive()
    {
        foreach (var fighter in Fighters)
            spawned.Add(world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: fighter.BNpcBaseId,
                NameId: NameId,
                Level: 1,
                EnemyList: EnemyListMode.Never,
                Placement: new Placement(fighter.At, fighter.Facing),
                IsHostile: fighter.IsHostile,
                Appearance: fighter.Body is { } body ? Dressed(fighter.BNpcBaseId, body) : null)));
    }

    private static NpcAppearance Dressed(uint bnpcBaseId, byte[] body)
        => (Natives.Data.BNpcBase(bnpcBaseId)?.Gear ?? new NpcAppearance()) with { Customize = body };

    public void SwingUntil(PhaseClock clock, float end)
    {
        for (var i = 0; i < Fighters.Length; i++)
        {
            if (Fighters[i].FirstSwingAt is not { } first) continue;
            var (swinger, other) = (i, i ^ 1);
            for (var at = first; at < end; at += SwingsEvery)
                clock.Add(at, () =>
                {
                    if (spawned.Count == Fighters.Length) spawned[swinger]?.Cast(Attack, spawned[other]);
                });
        }
    }
}
