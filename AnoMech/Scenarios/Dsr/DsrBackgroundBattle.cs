using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr;

// The battle to the south, out of reach. One per run; `beatsFrom`, on the phase's clock, is what their swings are
// counted from.
internal sealed class DsrBackgroundBattle(SimWorld world, PhaseClock clock, DsrBackgroundBattle.Battle battle, float beatsFrom = 0f)
{
    private const uint Attack = 870;
    private const uint CastersAttack = 872;
    private const uint Blizzard = 29751;

    private const byte Hraesvelgr = 8;
    private const uint HraesvelgrAppears = 0x00020001;
    private const uint HraesvelgrIsThere = 0x00010001;

    // Two by two, each beside the one it faces; one with nobody to fight comes last.
    internal sealed record Battle(bool HraesvelgrLies, IReadOnlyList<Fighter> Fighters);

    internal readonly record struct Fighter(uint BNpcBaseId, Vector3 At, float Facing, bool IsHostile, params Blow[] Blows)
    {
        public uint NameId { get; init; } = DsrConstants.BNpcNameId.Unnamed;
    }

    // What one does at the one it faces, over and over.
    internal readonly record struct Blow(uint ActionId, float FirstAt, float Every);

    // When each starts to swing is different every pull.
    private static Blow Swings(float firstAt) => new(Attack, firstAt, 3.03f);

    // From Nidhogg's arrival to the end of the Eyes, Hraesvelgr lying behind them. The first pair never fights.
    public static readonly Battle WhileHraesvelgrLies = new(HraesvelgrLies: true,
    [
        new(13563, new(14.27f, 0f, 38.27f), -1.9648f, IsHostile: true),
        new(13570, new(5.05f, 0f, 36.09f), 1.6123f, IsHostile: false),
        new(13563, new(20.40f, 0f, 52.58f), -2.5895f, IsHostile: true, Swings(3.9f)),
        new(13565, new(17.20f, 0f, 47.39f), 0.5520f, IsHostile: false, Swings(1.5f)),
        new(13564, new(4.02f, 0f, 50.28f), -1.6369f, IsHostile: true, Swings(3.5f)),
        new(13566, new(-3.47f, 0f, 49.78f), 1.5046f, IsHostile: false, Swings(1.6f)),
        new(13563, new(-12.79f, 0f, 51.67f), 1.9498f, IsHostile: true, Swings(1.3f)),
        new(13567, new(-7.11f, 0f, 49.41f), -1.1919f, IsHostile: false, Swings(2.8f)),
        new(13569, new(9.74f, 0f, 87.86f), 2.6332f, IsHostile: false, Swings(1.7f)),
        new(13564, new(16.07f, 0f, 76.50f), -0.5084f, IsHostile: true, Swings(2.6f)),
        new(13568, new(-4.38f, 0f, 105.88f), -2.6804f, IsHostile: false, Swings(3.3f)),
        new(13564, new(-12.84f, 0f, 88.86f), 0.4612f, IsHostile: true, Swings(2.1f)),
    ]);

    // While he and Nidhogg fight the party, Haurchefant and Ysayle among them. Her swings fall between her Blizzards, two to
    // every three.
    public static readonly Battle WhileHraesvelgrFights = new(HraesvelgrLies: false,
    [
        new(13563, new(20.40f, 0f, 52.58f), -2.5895f, IsHostile: true, Swings(2.9f)),
        new(13565, new(17.20f, 0f, 47.39f), 0.5520f, IsHostile: false, Swings(3.4f)),
        new(13564, new(4.02f, 0f, 50.28f), -1.6369f, IsHostile: true, Swings(3.9f)),
        new(DsrActors.Haurchefant.BNpcBaseId, new(-3.47f, 0f, 49.78f), 1.5046f, IsHostile: false, Swings(4.5f)) { NameId = DsrActors.Haurchefant.NameId },
        new(13563, new(-12.05f, 0f, 51.37f), 1.9498f, IsHostile: true, Swings(2.7f)),
        new(DsrActors.Ysayle.BNpcBaseId, new(-6.38f, 0f, 49.11f), -1.1919f, IsHostile: false,
            new Blow(Blizzard, 5.03f, 3.08f), new Blow(CastersAttack, 3.9f, 9.24f), new Blow(CastersAttack, 7.9f, 9.24f)) { NameId = DsrActors.Ysayle.NameId },
        new(13564, new(14.75f, 0f, 78.86f), -0.5084f, IsHostile: true, Swings(2.6f)),
        new(13567, new(11.12f, 0f, 85.40f), 2.6332f, IsHostile: false, Swings(3.7f)),
        new(13564, new(-10.25f, 0f, 94.12f), 0.4612f, IsHostile: true, Swings(4.2f)),
        new(13566, new(-6.93f, 0f, 100.74f), -2.6804f, IsHostile: false, Swings(3.1f)),
        new(13563, new(14.27f, 0f, 38.27f), -1.9648f, IsHostile: true),
    ]);

    private readonly List<SimEnemy?> spawned = [];

    // `alreadyThere`: for a run that starts after they have come, with Hraesvelgr lying there from its first frame.
    public void Arrive(bool alreadyThere = false)
    {
        if (battle.HraesvelgrLies) world.Map.AddEffect(alreadyThere ? HraesvelgrIsThere : HraesvelgrAppears, Hraesvelgr);
        foreach (var fighter in battle.Fighters)
            spawned.Add(world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: fighter.BNpcBaseId,
                NameId: fighter.NameId,
                Level: 1,
                EnemyList: EnemyListMode.Never,
                Placement: new Placement(fighter.At, fighter.Facing),
                IsHostile: fighter.IsHostile,
                Appearance: Natives.Data.BNpcBase(fighter.BNpcBaseId)?.Looks)));
    }

    // Their swings between two times on the phase's clock, on the one beat however many times it is asked.
    public void Swing(float from, float until)
    {
        for (var i = 0; i < battle.Fighters.Count; i++)
        {
            var (swinger, other) = (i, i ^ 1);
            foreach (var blow in battle.Fighters[i].Blows)
            {
                var beats = MathF.Max(0f, MathF.Ceiling((from - beatsFrom - blow.FirstAt) / blow.Every));
                for (var at = beatsFrom + blow.FirstAt + beats * blow.Every; at < until; at += blow.Every)
                    clock.Add(at, () =>
                    {
                        if (spawned.Count == battle.Fighters.Count) spawned[swinger]?.Cast(blow.ActionId, spawned[other]);
                    });
            }
        }
    }
}
