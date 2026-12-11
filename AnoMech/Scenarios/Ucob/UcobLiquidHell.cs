using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob;

// Twintania's Liquid Hell: each drop hits its target, and a burning puddle shows where it stood a second later. Anyone
// standing in a puddle takes Burns and dies of it if still in it a second later; a puddle is gone 15 s after it shows.
// UNVERIFIED: that a puddle burns for as long as it shows, that Burns kills after a second, and the EObjs' Arg2.
public sealed class UcobLiquidHell
{
    public const float PuddleAfter = 1.0f;
    public const float PuddleLasts = 15f;
    private const float BurnsKillsAfter = 1.0f;
    private const float BurnsDuration = 15f;

    private readonly UcobPuddles puddles = new(new UcobPuddles.Kind(EObjId.LiquidHell, Geometry.LiquidHellPuddleRadius, PuddleLasts,
        StatusId.Burns, BurnsDuration, BurnsKillsAfter, 0x10, "stood in a Liquid Hell puddle"));

    public IEnumerable<Vector3> Puddles => puddles.Puddles;

    public void Drop(SimWorld world, SimEnemy twintania, SimCharacter target)
    {
        twintania.Cast(Actions.LiquidHell, target);
        var at = target.Position with { Y = 0f };
        world.Events.Add(PuddleAfter, () => puddles.Show(world, at));
    }

    public bool InAPuddle(Vector3 position) => puddles.InAPuddle(position);

    public void Tick(SimWorld world) => puddles.Tick(world);
}
