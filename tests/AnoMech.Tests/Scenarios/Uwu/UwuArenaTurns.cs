using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;

namespace AnoMech.Tests;

// The weathers and tracks a UWU phase's run sends, in order, from the fake game's timeline: the phase's own as the run
// opens, then each turn the scenario plays.
internal static class UwuArenaTurns
{
    public static List<(string Kind, string Id, float T)> Of(Type scenario, float stopAt)
    {
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = ScenarioRun.Execute(scenario, 0, 1, new ScenarioRunOptions
        {
            StopAt = stopAt,
            Configure = config => config.SuppressBgm = false,
            Probe = p => rows = p.Fake.Timeline.Rows,
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Failure, Is.Null, run.ToString);
        return rows.Where(row => row["kind"] is "weather" or "bgm")
            .Select(row => (row["kind"], row["id"], float.Parse(row["t"], CultureInfo.InvariantCulture)))
            .ToList();
    }

    // The phase opens on `opensOn` and turns, both together, to `turnsTo` at `at`, and nothing else turns by `stopAt`.
    public static void AssertTurn(Type scenario, (byte Weather, ushort Track) opensOn, (byte Weather, ushort Track) turnsTo,
        float at, float stopAt)
    {
        var turns = Of(scenario, stopAt);
        var opening = turns.Where(turn => turn.T <= 0.5f).ToList();
        var later = turns.Where(turn => turn.T > 0.5f).ToList();
        Assert.That(opening.Select(turn => (turn.Kind, turn.Id)), Is.EquivalentTo(new[]
        {
            ("weather", $"{opensOn.Weather}"), ("bgm", $"{opensOn.Track}"),
        }));
        Assert.That(later.Select(turn => (turn.Kind, turn.Id)), Is.EqualTo(new[]
        {
            ("weather", $"{turnsTo.Weather}"), ("bgm", $"{turnsTo.Track}"),
        }));
        Assert.That(later.Select(turn => turn.T), Is.All.EqualTo(at).Within(0.05f));
    }
}
