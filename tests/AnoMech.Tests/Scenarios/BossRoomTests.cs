using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai;
using AnoMech.Scenarios.Ass;
using AnoMech.Scenarios.Tfv;

namespace AnoMech.Tests;

// What every boss room of a four-player duty sets up, on the real sim and a fake client.
public class BossRoomTests
{
    private static readonly BossRoom[] Rooms = [AssZone.ZelessGah, AaiZone.Lala, TfvZone.Instance];

    private static IEnumerable<TestCaseData> EachRoom() => Rooms.Select(room => new TestCaseData(room).SetArgDisplayNames(room.PlaceName()));

    private static TimelineRunResult Play(BossRoom room, Action<SimWorld>? timeline = null)
        => TimelineRun.Execute(world =>
        {
            world.Events.Add(1f, () => { });
            timeline?.Invoke(world);
        }, new TimelineRunOptions { Phase = new Phase(room, "", 2, 0) });

    [TestCaseSource(nameof(EachRoom))]
    public void OpensWithItsSlotsAtRestItsMapAndNoWall(BossRoom room)
    {
        var run = Play(room);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Rows.Where(row => row["kind"] == "map_effect_snapshot").Select(row => row["detail"]),
                Is.Not.Empty.And.All.EqualTo($"states={string.Join(",", Enumerable.Repeat(4, room.MapEffectSlots))}"));
            Assert.That(run.Rows.Where(row => row["kind"] == "eobj_spawn"), Is.Empty, "the spawn wall");
            Assert.That(run.Spawned(9020), Has.Count.EqualTo(room.Helpers));
            Assert.That(run.Rows.Count(row => row["kind"] == "spawn_doppel"), Is.EqualTo(3), "the bots");
        });
    }

    // Everyone stands on the room's own floor, not at the height most arenas have.
    [TestCaseSource(nameof(EachRoom))]
    public void PutsWhoeverSpawnsOnItsFloor(BossRoom room)
    {
        var run = Play(room);

        var heights = run.Rows.Where(row => row["kind"] is "spawn" or "spawn_doppel").Select(row => float.Parse(row["y"], CultureInfo.InvariantCulture));
        Assert.That(heights, Is.Not.Empty.And.All.EqualTo(room.Origin.Y).Within(0.01f));
    }

    [TestCaseSource(nameof(EachRoom))]
    public void ItsSpawnAndMarkersLieInside(BossRoom room)
    {
        Assert.That(room.Arena.IsOutside(room.DutyInitData.PlayerSpawn - room.Origin), Is.False);
        Assert.That(room.WaymarkPresets, Is.Not.Empty);
        Assert.That(room.WaymarkPresets.SelectMany(preset => preset.Markers).Where(mark => room.Arena.IsOutside(mark.Offset)), Is.Empty);
        Assert.That(room.Seats, Is.SameAs(PartySeats.Light));
    }

    // Past the near pair of sides of a rectangle, where a square of the longer half would still hold him.
    [TestCaseSource(nameof(EachRoom))]
    public void PastItsEdgeKills(BossRoom room)
    {
        var past = new[] { new Vector2(20.5f, 0f), new Vector2(0f, 20.5f) }.Select(at => (at, near: Edge(room, at))).MinBy(side => side.near).at;
        var out1 = Vector2.Normalize(past) * (Edge(room, past) + 0.5f);
        var run = Play(room, world => world.Events.Add(0.5f, () => TimelineRun.Place(world, PartyRole.MeleeDpsA, out1.X, out1.Y)));

        Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { PartyRole.MeleeDpsA }), run.ToString);
    }

    // Its fight says what such an edge does.
    [Test]
    public void AFloorWhoseEdgeDoesntKillLeavesHimAlive()
    {
        var run = Play(AssZone.SilkiesRoom, world => world.Events.Add(0.5f, () => TimelineRun.Place(world, PartyRole.MeleeDpsA, 0f, 22f)));

        Assert.That(run.Passed, run.ToString);
    }

    private static float Edge(BossRoom room, Vector2 toward)
    {
        var step = Vector2.Normalize(toward) * 0.1f;
        var at = Vector2.Zero;
        while (!room.Arena.IsOutside(new Vector3(at.X, 0f, at.Y))) at += step;
        return at.Length();
    }
}
