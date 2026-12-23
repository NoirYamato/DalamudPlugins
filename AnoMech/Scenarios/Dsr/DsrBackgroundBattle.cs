using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr;

// The battle to the south, out of reach, from Nidhogg's arrival to the end of the Eyes: Hraesvelgr lying there, and six
// pairs of dragons and soldiers, all but the nearest fighting each other. One per run; `beatsFrom`, on the phase's clock,
// is what their swings are counted from.
internal sealed class DsrBackgroundBattle(SimWorld world, PhaseClock clock, float beatsFrom = 0f)
{
    private const uint Attack = 870;
    private const uint NameId = 108;
    private const float SwingsEvery = 3.03f;

    private const byte Hraesvelgr = 8;
    private const uint HraesvelgrAppears = 0x00020001;
    private const uint HraesvelgrIsThere = 0x00010001;

    // The one pair with no first swing never fights.
    private readonly record struct Fighter(uint BNpcBaseId, Vector3 At, float Facing, bool IsHostile, float? FirstSwingAt);

    // Each beside the one it faces. When each starts to swing is different every pull.
    private static readonly Fighter[] Fighters =
    [
        new(13563, new(14.27f, 0f, 38.27f), -1.9648f, IsHostile: true, FirstSwingAt: null),
        new(13570, new(5.05f, 0f, 36.09f), 1.6123f, IsHostile: false, FirstSwingAt: null),
        new(13563, new(20.40f, 0f, 52.58f), -2.5895f, IsHostile: true, FirstSwingAt: 3.9f),
        new(13565, new(17.20f, 0f, 47.39f), 0.5520f, IsHostile: false, FirstSwingAt: 1.5f),
        new(13564, new(4.02f, 0f, 50.28f), -1.6369f, IsHostile: true, FirstSwingAt: 3.5f),
        new(13566, new(-3.47f, 0f, 49.78f), 1.5046f, IsHostile: false, FirstSwingAt: 1.6f),
        new(13563, new(-12.79f, 0f, 51.67f), 1.9498f, IsHostile: true, FirstSwingAt: 1.3f),
        new(13567, new(-7.11f, 0f, 49.41f), -1.1919f, IsHostile: false, FirstSwingAt: 2.8f),
        new(13569, new(9.74f, 0f, 87.86f), 2.6332f, IsHostile: false, FirstSwingAt: 1.7f),
        new(13564, new(16.07f, 0f, 76.50f), -0.5084f, IsHostile: true, FirstSwingAt: 2.6f),
        new(13568, new(-4.38f, 0f, 105.88f), -2.6804f, IsHostile: false, FirstSwingAt: 3.3f),
        new(13564, new(-12.84f, 0f, 88.86f), 0.4612f, IsHostile: true, FirstSwingAt: 2.1f),
    ];

    private readonly List<SimEnemy?> spawned = [];

    // `alreadyThere`: for a run that starts after they have come, with Hraesvelgr lying there from its first frame.
    public void Arrive(bool alreadyThere = false)
    {
        world.Map.AddEffect(alreadyThere ? HraesvelgrIsThere : HraesvelgrAppears, Hraesvelgr);
        foreach (var fighter in Fighters)
            spawned.Add(world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: fighter.BNpcBaseId,
                NameId: NameId,
                Level: 1,
                EnemyList: EnemyListMode.Never,
                Placement: new Placement(fighter.At, fighter.Facing),
                IsHostile: fighter.IsHostile,
                Appearance: Natives.Data.BNpcBase(fighter.BNpcBaseId)?.Looks)));
    }

    // Their swings between two times on the phase's clock, on the one beat however many times it is asked.
    public void Swing(float from, float until)
    {
        for (var i = 0; i < Fighters.Length; i++)
        {
            if (Fighters[i].FirstSwingAt is not { } first) continue;
            var (swinger, other) = (i, i ^ 1);
            var beats = MathF.Max(0f, MathF.Ceiling((from - beatsFrom - first) / SwingsEvery));
            for (var at = beatsFrom + first + beats * SwingsEvery; at < until; at += SwingsEvery)
                clock.Add(at, () =>
                {
                    if (spawned.Count == Fighters.Length) spawned[swinger]?.Cast(Attack, spawned[other]);
                });
        }
    }
}
