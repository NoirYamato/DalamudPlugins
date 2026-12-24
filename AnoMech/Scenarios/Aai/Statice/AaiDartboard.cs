using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

public enum AaiColour { Yellow, Blue, Red }

// Twelve slices of thirty degrees from the north on, each split in two rings whose colours are a step apart.
public static class AaiDartboard
{
    public static AaiColour ColourAt(Vector2 spot)
    {
        var slice = (int)(Geometry.Bearing(spot) / 30f) % 12;
        return Outer(spot.Length() >= Geometry.BoardSplitsAt ? slice : slice + 1);
    }

    // The colour of the outer ring's `slice`, which is the inner ring's one slice back.
    public static AaiColour Outer(int slice) => (AaiColour)((slice % 3 + 3) % 3);

    // The colours darts must not share: one two of them are on, and the forbidden one if any is on it.
    public static IReadOnlyList<AaiColour> Faults(IEnumerable<Vector2> darts, AaiColour? forbidden) => darts.Select(ColourAt).GroupBy(colour => colour)
        .Where(on => on.Count() > 1 || on.Key == forbidden).Select(on => on.Key).ToList();
}
