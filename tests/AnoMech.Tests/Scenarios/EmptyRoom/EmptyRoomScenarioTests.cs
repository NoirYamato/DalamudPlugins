using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.EmptyRoom;

namespace AnoMech.Tests;

public class EmptyRoomScenarioTests
{
    private static readonly Type[] Rooms = [typeof(ZelessGahRoomScenario), typeof(LalaRoomScenario), typeof(FinalVerseRoomScenario)];

    // The strat clears with the player in each of the eight-player seats, folded into the four.
    [Test]
    public void EverySeatStandsClear([ValueSource(nameof(Rooms))] Type room, [Values] PartyRole seat)
    {
        var run = ScenarioRun.Execute(room, 0, 1, new ScenarioRunOptions { PlayerRole = seat });

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.PlayerRole, Is.EqualTo(PartySeats.Light.Fold(seat)));
    }

    // Each cast with a place of its own goes out on the room's floor.
    [Test]
    public void ItsCastsAndObjectsLieOnTheRoomsFloor([ValueSource(nameof(Rooms))] Type room)
    {
        var path = Path.GetTempFileName();
        try
        {
            var run = ScenarioRun.Execute(room, 0, 1, new ScenarioRunOptions { TimelinePath = path });
            Assert.That(run.Passed, run.ToString);
            var floor = ((IScenario)Activator.CreateInstance(room)!).Phase.Zone.Origin;
            var rows = File.ReadAllLines(path);
            var columns = rows[0].Split(',').ToList();
            var placed = rows.Skip(1).Select(row => row.Split(','))
                .Where(row => row[columns.IndexOf("kind")] is "cast" or "ability" or "eobj_spawn" or "spawn" && row[columns.IndexOf("y")].Length > 0)
                .Select(row => (Row: string.Join(",", row.Take(10)), Y: float.Parse(row[columns.IndexOf("y")], CultureInfo.InvariantCulture)))
                .ToList();
            Assert.That(placed, Is.Not.Empty);
            Assert.That(placed.Where(each => MathF.Abs(each.Y - floor.Y) > 0.05f), Is.Empty);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
