using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP1Constants;

namespace AnoMech.Tests;

// One Liquid Rage on its own, raised from an event at 1.0 on (0, 8), everyone far north unless a test puts them
// elsewhere. The waters are the tests' own, so every radius and delay here is the record's.
public class TeaLiquidRageTests
{
    private static readonly Vector3 Centre = new(0f, 0f, 8f);

    // It leaves at 3.0, and is told to again at 3.5.
    [Test]
    public void ItsTornadoItsWaterAndTheBotsWayRoundStandFromItsAppearingUntilItLeaves()
    {
        var water = new TeaLiquidRageWater(Radius: 6.5f, HurtsAfter: 1f);
        var obstacles = new List<(int Count, float Radius, Vector2 Centre)>();
        var run = Raised(water, (world, rage) =>
        {
            foreach (var at in new[] { 0.9f, 1.5f, 3.1f })
                world.Events.Add(at, () => obstacles.Add(world.Obstacles.All is [CircleObstacle circle]
                    ? (1, circle.Radius, circle.Center)
                    : (world.Obstacles.All.Count, 0f, default(Vector2))));
            world.Events.Add(3f, () => rage()!.Leave());
            world.Events.Add(3.5f, () => rage()!.Leave());
            world.Events.Add(5f, () => { });
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(obstacles, Is.EqualTo(new (int, float, Vector2)[] { (0, 0f, default), (1, water.Radius + 0.2f, new Vector2(Centre.X, Centre.Z)), (0, 0f, default) }),
            "bots walk round the water 0.2 y wider than it while it stands");
        var tornado = run.Spawned(P1BNpcBaseId.LiquidRage).Single();
        var puddle = run.Rows.Single(row => row["kind"] == "eobj_spawn" && row["id"] == P1EObjId.LiquidRagePuddle.ToString());
        var spawned = run.Rows.Single(row => row["kind"] == "spawn" && row["actor"] == tornado);
        Assert.Multiple(() =>
        {
            foreach (var row in new[] { spawned, puddle })
            {
                Assert.That(Float(row["t"]), Is.EqualTo(1f).Within(TimelineRun.FrameLate), $"{row["kind"]} as it appears");
                Assert.That((Float(row["x"]), Float(row["z"])), Is.EqualTo((100f + Centre.X, 100f + Centre.Z)), $"{row["kind"]} on its spot");
            }
            foreach (var actor in new[] { tornado, puddle["actor"] })
            {
                Assert.That(At(run, "ac", actor, "0x25F"), Is.EqualTo(new[] { 3f }).Within(TimelineRun.FrameLate), $"{actor} fades as it leaves");
                Assert.That(At(run, "despawn", actor), Is.EqualTo(new[] { 4.3f }).Within(TimelineRun.FrameLate), $"{actor} is gone once faded");
            }
        });
    }

    // Raised at 1.0 and left at 6.0, asked just inside the water's edge and just outside it.
    [TestCase(5f, 1f)]
    [TestCase(9f, 2.5f)]
    public void ItsWaterHoldsWhoeverStandsInItFromHurtsAfterOnUntilItLeaves(float radius, float hurtsAfter)
    {
        var held = new List<(float At, bool Inside, bool Outside)>();
        var run = Raised(new TeaLiquidRageWater(radius, hurtsAfter), (world, rage) =>
        {
            foreach (var at in new[] { 1.1f, 0.9f + hurtsAfter, 1.1f + hurtsAfter, 5.9f, 6.1f })
                world.Events.Add(at, () => held.Add((at, rage()!.Wets(Centre + new Vector3(radius - 0.1f, 0f, 0f)), rage()!.Wets(Centre + new Vector3(0f, 0f, radius + 0.1f)))));
            world.Events.Add(6f, () => rage()!.Leave());
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(held, Is.EqualTo(new[]
        {
            (1.1f, false, false), (0.9f + hurtsAfter, false, false), (1.1f + hurtsAfter, true, false), (5.9f, true, false), (6.1f, false, false),
        }));
    }

    // -- With no water --
    // Raised with bots kept 7.6 y out, and it leaves at 3.0.
    [Test]
    public void WithNoWaterItHoldsNobodyAndKeepsTheBotsOutOfTheCircleGivenUntilItLeaves()
    {
        const float keepOutOf = 7.6f;
        bool? held = null;
        var obstacles = new List<(int Count, float Radius, Vector2 Centre)>();
        var run = Raised(world => new TeaLiquidRage(world, Centre, keepOutOf), (world, rage) =>
        {
            world.Events.Add(2.9f, () => held = rage()!.Wets(Centre));
            foreach (var at in new[] { 0.9f, 1.5f, 3.1f })
                world.Events.Add(at, () => obstacles.Add(world.Obstacles.All is [CircleObstacle circle]
                    ? (1, circle.Radius, circle.Center)
                    : (world.Obstacles.All.Count, 0f, default(Vector2))));
            world.Events.Add(3f, () => rage()!.Leave());
            world.Events.Add(5f, () => { });
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(obstacles, Is.EqualTo(new (int, float, Vector2)[] { (0, 0f, default), (1, keepOutOf + 0.2f, new Vector2(Centre.X, Centre.Z)), (0, 0f, default) }),
            "bots walk round the circle 0.2 y wider than it while it stands, as round a water");
        Assert.That(held, Is.False, "nobody on its centre");
        Assert.That(run.Rows.Where(row => row["kind"] == "eobj_spawn" && row["id"] == P1EObjId.LiquidRagePuddle.ToString()), Is.Empty, "no water object");
        var tornado = run.Spawned(P1BNpcBaseId.LiquidRage).Single();
        var spawned = run.Rows.Single(row => row["kind"] == "spawn" && row["actor"] == tornado);
        Assert.Multiple(() =>
        {
            Assert.That(Float(spawned["t"]), Is.EqualTo(1f).Within(TimelineRun.FrameLate), "the tornado as it appears");
            Assert.That((Float(spawned["x"]), Float(spawned["z"])), Is.EqualTo((100f + Centre.X, 100f + Centre.Z)), "on its spot");
            Assert.That(At(run, "ac", tornado, "0x25F"), Is.EqualTo(new[] { 3f }).Within(TimelineRun.FrameLate), "it fades as it leaves");
            Assert.That(At(run, "despawn", tornado), Is.EqualTo(new[] { 4.3f }).Within(TimelineRun.FrameLate), "and is gone once faded");
        });
    }

    private static TimelineRunResult Raised(TeaLiquidRageWater water, Action<SimWorld, Func<TeaLiquidRage?>> schedule)
        => Raised(world => new TeaLiquidRage(world, Centre, water), schedule);

    private static TimelineRunResult Raised(Func<SimWorld, TeaLiquidRage> raise, Action<SimWorld, Func<TeaLiquidRage?>> schedule)
    {
        TeaLiquidRage? rage = null;
        return TimelineRun.Execute(world =>
        {
            world.Events.Add(0.1f, () => TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => new Vector2(0f, -18f))));
            world.Events.Add(1f, () => rage = raise(world));
            schedule(world, () => rage);
        }, new TimelineRunOptions { Phase = TeaZone.P1 });
    }

    // When each row of `kind` was sent for `actor`, of `id` if given.
    private static IReadOnlyList<float> At(TimelineRunResult run, string kind, string actor, string? id = null)
        => run.Rows.Where(row => row["kind"] == kind && row["actor"] == actor && (id is null || row["id"] == id)).Select(row => Float(row["t"])).ToList();

    private static float Float(string value) => float.Parse(value, CultureInfo.InvariantCulture);
}
