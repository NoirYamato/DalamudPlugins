using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AnoMech.Core.Game.Ai;

// Where each seat stands as a run starts mid-phase (Start from): the spot its last beat before the start gave it. A
// beat names spots for some seats or all, so the walk goes back beat by beat until every seat has one.
public static class LastSpots
{
    public static Vector2?[] Before(float time, IEnumerable<(float At, Func<Vector2?[]> Spots)> beats)
    {
        var spots = new Vector2?[8];
        foreach (var (_, beatSpots) in beats.Where(beat => beat.At < time).OrderByDescending(beat => beat.At))
        {
            if (spots.All(spot => spot is not null)) break;
            var those = beatSpots();
            for (var slot = 0; slot < spots.Length && slot < those.Length; slot++) spots[slot] ??= those[slot];
        }
        return spots;
    }
}
