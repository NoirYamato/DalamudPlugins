using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Map;

namespace AnoMech.Core.Game.Ai;

// The floor round one point with how far each spot of it lies from the areas about to go off, for a strat whose safe spots
// follow from what stands there.
public sealed class ClearFloor
{
    private const float OffTheEdge = 0.7f;
    private const float NearlyTheBest = 0.9f;
    // With every spot inside an area the best is below nothing, so it is a distance under it instead of a share of it.
    private const float ShortOfTheBest = 0.1f;

    private readonly IReadOnlyList<AoeQuery> areas;
    private readonly IArenaShape arena;
    private readonly float margin;
    private readonly List<Vector2> spots = [];
    private readonly Dictionary<Vector2, float> measured = [];

    // `margin` is what a spot should have to spare; with none that has it, the best of them do.
    public ClearFloor(IReadOnlyList<AoeQuery> areas, IArenaShape arena, Vector2 around, float reach, float step, float margin)
    {
        this.areas = areas;
        this.arena = arena;
        this.margin = margin;
        for (var x = -reach; x <= reach; x += step)
            for (var z = -reach; z <= reach; z += step)
                if (around + new Vector2(x, z) is var spot && OnTheFloor(spot)) spots.Add(spot);
    }

    // `wish` itself when it is clear. Measured from the wish out, since a strat may look every half a second.
    public Vector2 Nearest(Vector2 wish)
    {
        var stands = OnTheFloor(wish);
        if (stands && Clear(wish) >= margin || spots.Count == 0) return wish;
        var nearest = spots.OrderBy(spot => Vector2.DistanceSquared(spot, wish)).ToList();
        foreach (var spot in nearest)
            if (Clear(spot) >= margin) return spot;
        var best = nearest.Max(Clear);
        var enough = best > 0f ? best * NearlyTheBest : best - ShortOfTheBest;
        return stands && Clear(wish) >= enough ? wish : nearest.First(spot => Clear(spot) >= enough);
    }

    private bool OnTheFloor(Vector2 spot) => !arena.IsOutside((spot + new Vector2(MathF.Sign(spot.X), MathF.Sign(spot.Y)) * OffTheEdge).OnTheFloor());

    private float Clear(Vector2 spot) => measured.TryGetValue(spot, out var clear) ? clear : measured[spot] = Measure(spot);

    private float Measure(Vector2 spot) => areas.Select(area => area.SignedDistance(spot.OnTheFloor()) ?? float.PositiveInfinity).DefaultIfEmpty(float.PositiveInfinity).Min();
}
