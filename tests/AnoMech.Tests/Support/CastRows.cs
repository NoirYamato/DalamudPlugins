using System.Globalization;

namespace AnoMech.Tests;

internal static class CastRows
{
    // How far from its caster's facing each bar of `actions` went out, -pi to pi, with half a turn always as pi.
    public static List<float> TurnedFromTheFacing(this IEnumerable<Dictionary<string, string>> rows, params uint[] actions)
        => [.. rows.Where(row => row["kind"] == "cast" && actions.Any(action => row["id"] == $"{action}"))
            .Select(row => float.Parse(row["detail"].Split("rel_rot=")[1].Split(' ')[0], CultureInfo.InvariantCulture))
            .Select(turned => turned < 0.01f - MathF.PI ? turned + MathF.Tau : turned)];
}
