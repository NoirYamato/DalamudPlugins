using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Tests;

// The bots' rotation in every fight: it is only for show, so a run with it goes as the run without it.
public class BotAttacksCatalogTests
{
    private const string CancelCast = "0xF";
    private const string Carry = "0xF1";

    // The client walks a confused player at the model they chase, and a model that has turned stops a hair from where it did.
    // Close to the one they chase, that hair turns them by more than its own width.
    private const float AHair = 0.001f;
    private const float AHairsTurn = 0.01f;

    private readonly record struct Stance(float Time, string Who, Vector3 Position, float Rotation, bool Casts, bool Dead)
    {
        public bool IsAs(Stance other)
            => (Time, Who, Casts, Dead) == (other.Time, other.Who, other.Casts, other.Dead) && Vector3.Distance(Position, other.Position) < AHair
               && MathF.Abs(MathF.IEEERemainder(Rotation - other.Rotation, MathF.Tau)) < AHairsTurn;
    }

    private sealed record Watched(ScenarioRun Run, List<Stance> Frames, IReadOnlyList<Dictionary<string, string>> Rows);

    [TestCaseSource(typeof(ScenarioCatalogTests), nameof(ScenarioCatalogTests.ScenarioStrats))]
    public void ARunGoesTheSameWithTheRotationAsWithoutIt(Type scenarioType, int strat)
    {
        var seed = Random.Shared.Next();
        var without = Watch(scenarioType, strat, seed, rotations: false);
        var with = Watch(scenarioType, strat, seed, rotations: true);

        Assert.Multiple(() =>
        {
            Assert.That(with.Run.Passed, with.Run.ToString);
            Assert.That(with.Run.Warnings, Is.EqualTo(without.Run.Warnings));
            Assert.That(FirstDifference(without.Frames, with.Frames, (one, other) => one.IsAs(other)), Is.Null, $"seed {seed}: somebody stands, faces, casts or lives otherwise");
            Assert.That(FirstDifference(Told(without), Told(with), (one, other) => one == other), Is.Null, $"seed {seed}: something else reached the client");
            Assert.That(FirstMissing(Used(without), Used(with)), Is.Null, $"seed {seed}: a bot didn't use what its strat has it use");
            Assert.That(Used(with), Has.Count.GreaterThan(Used(without).Count));
        });
    }

    private static Watched Watch(Type scenarioType, int strat, int seed, bool rotations)
    {
        var frames = new List<Stance>();
        IReadOnlyList<Dictionary<string, string>> rows = [];
        var run = ScenarioRun.Execute(scenarioType, strat, seed, new ScenarioRunOptions
        {
            Configure = config => config.BotRotations = rotations,
            Probe = probe =>
            {
                foreach (var character in probe.World.Party.AllMembers().OfType<SimCharacter>().Concat(probe.World.Children.OfType<SimEnemy>()))
                    frames.Add(new Stance(probe.Time, character.Proxy?.Name ?? "", character.Position, character.Rotation, character.Casting.IsCasting, character.Dead));
                rows = probe.Fake.Timeline.Rows;
            },
        });
        return new Watched(run, frames, rows);
    }

    // Every row but the bots' own actions and turns. A carry's last parameters hold the way its passenger faces and a count of all carries so far.
    private static List<string> Told(Watched watched)
        => watched.Rows.Where(row => !(OfABot(row) && (IsAction(row) || row["kind"] is "move" or "set_pos"))).Select(Text).ToList();

    private static List<string> Used(Watched watched) => watched.Rows
        .Where(row => OfABot(row) && row["kind"] is "cast" or "ability" && OfABot(row))
        .Select(row => $"{row["t"]} {row["actor_name"]}: {row["kind"]} {row["name"]} at {row["target"]}, hits {row.GetValueOrDefault("targets", "")}, {row["source"]}").ToList();

    private static bool IsAction(Dictionary<string, string> row) => row["kind"] is "cast" or "ability" || row["kind"] == "ac" && row["id"] == CancelCast;

    private static readonly HashSet<string> Names = PartyPresets.Standard.Select(preset => preset.Name).ToHashSet();
    private static bool OfABot(Dictionary<string, string> row) => Names.Contains(row["actor_name"]);

    private static string Text(Dictionary<string, string> row)
        => string.Join("|", row.Where(cell => !(cell.Key == "p" && row["id"] == Carry)).Select(cell => $"{cell.Key}={cell.Value}"));

    private static string? FirstDifference<T>(List<T> one, List<T> other, Func<T, T, bool> same)
    {
        for (var i = 0; i < Math.Max(one.Count, other.Count); i++)
            if (i >= one.Count || i >= other.Count || !same(one[i], other[i]))
                return $"#{i}: {(i < one.Count ? one[i] : "none")} became {(i < other.Count ? other[i] : "none")}";
        return null;
    }

    // In the same order, with whatever else in between.
    private static string? FirstMissing(List<string> wanted, List<string> among)
    {
        var from = 0;
        foreach (var row in wanted)
        {
            var at = among.IndexOf(row, from);
            if (at < 0) return row;
            from = at + 1;
        }
        return null;
    }
}
