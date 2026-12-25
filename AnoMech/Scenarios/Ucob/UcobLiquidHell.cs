using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob;

// Twintania's Liquid Hell: each drop hits its target, and a puddle shows where it stood a second later. Two seconds on
// it burns: anyone in it, or walking in until it goes, takes Burns, which kills at its next tick wherever they go: up to
// 3 s in, here always 1.7.
// UNVERIFIED: that a puddle burns to the end, and the EObjs' Arg2.
public sealed class UcobLiquidHell
{
    public const float PuddleAfter = 1.0f;
    public const float PuddleLasts = 15f;
    // After the drop itself.
    public const float BurnsFrom = 3.1f;
    private const float BurnsKillsAfter = 1.7f;
    private const float BurnsDuration = 15f;

    private readonly UcobPuddles puddles = new(new UcobPuddles.Kind(EObjId.LiquidHell, Geometry.LiquidHellPuddleRadius, PuddleLasts,
        StatusId.Burns, BurnsDuration, BurnsKillsAfter, 0x10, "stood in a Liquid Hell puddle",
        BurnsAfter: BurnsFrom - PuddleAfter, NoWayOut: true));

    public IEnumerable<Vector3> Puddles => puddles.Puddles;

    public void Drop(SimWorld world, SimEnemy twintania, SimCharacter target)
    {
        twintania.Cast(Actions.LiquidHell, target);
        var at = target.Position with { Y = 0f };
        world.Events.Add(PuddleAfter, () => puddles.Show(world, at));
    }

    public void Tick(SimWorld world) => puddles.Tick(world);
}
