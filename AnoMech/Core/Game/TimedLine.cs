using System.Collections.Generic;

namespace AnoMech.Core.Game;

// A value that goes in straight lines from one moment's to the next.
public static class TimedLine
{
    // Level before the first point and after the last.
    public static float ValueAt(this IReadOnlyList<(float At, float Value)> points, float time)
    {
        if (time <= points[0].At) return points[0].Value;
        for (var i = 1; i < points.Count; i++)
        {
            if (time >= points[i].At) continue;
            var (from, to) = (points[i - 1], points[i]);
            return from.Value + (to.Value - from.Value) * (time - from.At) / (to.At - from.At);
        }
        return points[^1].Value;
    }
}
