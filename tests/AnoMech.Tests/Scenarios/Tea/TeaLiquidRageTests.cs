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
// elsewhere, its water looked at every frame as an owner looks at it. The waters are the tests' own, so every radius
// and delay here is the record's.
public class TeaLiquidRageTests
{
    private const string Reason = "Stood in the test's water";
    private const string Died = " died: ";
    private static readonly Vector3 Centre = new(0f, 0f, 8f);

    // It leaves at 3.0, and is told to again at 3.5, as M1 steps onto its centre; its water is still looked at every
    // frame.
    [Test]
    public void ItsTornadoItsWaterAndTheBotsWayRoundStandFromItsAppearingUntilItLeaves()
    {
        var water = new TeaLiquidRageWater(Radius: 6.5f, KillsAfter: 1f, Reason);
        var obstacles = new List<(int Count, float Radius, Vector2 Centre)>();
        var run = Raised(water, (world, rage) =>
        {
            foreach (var at in new[] { 0.9f, 1.5f, 3.1f })
                world.Events.Add(at, () => obstacles.Add(world.Obstacles.All is [CircleObstacle circle]
                    ? (1, circle.Radius, circle.Center)
                    : (world.Obstacles.All.Count, 0f, default(Vector2))));
            world.Events.Add(3f, () => rage()!.Leave());
            world.Events.Add(3.5f, () =>
            {
                rage()!.Leave();
                TimelineRun.Place(world, MeleeDpsA, Centre.X, Centre.Z);
            });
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

    // Raised at 1.0. M1 stands in the water from before it appears and H1 just outside it, and R1 steps in a second after
    // M1 has died.
    [TestCase(5f, 1f)]
    [TestCase(9f, 2f)]
    public void ItsWaterKillsWhoeverEntersItFromKillsAfterOnAndNobodyBefore(float radius, float killsAfter)
    {
        var run = Raised(new TeaLiquidRageWater(radius, killsAfter, Reason), (world, _) =>
        {
            world.Events.Add(0.5f, () =>
            {
                TimelineRun.Place(world, MeleeDpsA, Centre.X + radius - 0.3f, Centre.Z);
                TimelineRun.Place(world, RegenHealer, Centre.X - radius - 0.3f, Centre.Z);
            });
            world.Events.Add(2f + killsAfter, () => TimelineRun.Place(world, PhysRangedDps, Centre.X, Centre.Z - radius + 0.3f));
            world.Events.Add(3f + killsAfter, () => { });
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)),
            Is.EqualTo(new (PartyRole, uint?)[] { (MeleeDpsA, SimCharacterDeathExtensions.Environment), (PhysRangedDps, SimCharacterDeathExtensions.Environment) }),
            run.ToString);
        Assert.That(run.Deaths.Select(death => death.Cause), Has.All.Contains(Reason));
        Assert.That(run.Deaths.Select(death => death.Time), Is.EqualTo(new[] { 1f + killsAfter, 2f + killsAfter }).Within(TimelineRun.FrameLate),
            "whoever it holds as it starts to kill enters it then");
    }

    // M1 stands in the water from before it appears until 5.0, steps out, and back in at 6.0.
    [Test]
    public void GodmodeHearsOfEachEntryOnceHoweverLongItIsStoodIn()
    {
        var run = Raised(new TeaLiquidRageWater(7.6f, 1f, Reason), (world, _) =>
        {
            world.Events.Add(0.5f, () => TimelineRun.Place(world, MeleeDpsA, Centre.X, Centre.Z));
            world.Events.Add(5f, () => TimelineRun.Place(world, MeleeDpsA, Centre.X, Centre.Z + 9f));
            world.Events.Add(6f, () => TimelineRun.Place(world, MeleeDpsA, Centre.X, Centre.Z));
            world.Events.Add(8f, () => { });
        }, godMode: true);

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(run.Chat.Where(line => line.Contains(Died)).ToList(), Has.Count.EqualTo(2).And.All.EndsWith(Died + Reason),
            () => string.Join(Environment.NewLine, run.Chat));
    }

    // -- With no water --
    // Raised with bots kept 7.6 y out. M1 stands on its centre from before it appears, as its owner looks at its water
    // every frame all the same, and it leaves at 3.0.
    [Test]
    public void WithNoWaterItKillsNobodyAndKeepsTheBotsOutOfTheCircleGivenUntilItLeaves()
    {
        const float keepOutOf = 7.6f;
        var obstacles = new List<(int Count, float Radius, Vector2 Centre)>();
        var run = Raised(world => new TeaLiquidRage(world, Centre, keepOutOf), (world, rage) =>
        {
            world.Events.Add(0.5f, () => TimelineRun.Place(world, MeleeDpsA, Centre.X, Centre.Z));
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

    private static TimelineRunResult Raised(TeaLiquidRageWater water, Action<SimWorld, Func<TeaLiquidRage?>> schedule, bool godMode = false)
        => Raised(world => new TeaLiquidRage(world, Centre, water), schedule, godMode);

    private static TimelineRunResult Raised(Func<SimWorld, TeaLiquidRage> raise, Action<SimWorld, Func<TeaLiquidRage?>> schedule, bool godMode = false)
    {
        TeaLiquidRage? rage = null;
        return TimelineRun.Execute(world =>
        {
            world.Events.Add(0.1f, () => TimelineRun.Place(world, PerRole.All.ToDictionary(role => role, _ => new Vector2(0f, -18f))));
            world.Events.Add(1f, () => rage = raise(world));
            schedule(world, () => rage);
        }, new TimelineRunOptions { Phase = TeaZone.P1, GodMode = godMode, Tick = () => rage?.KillWhoeverEntersItsWater() });
    }

    // When each row of `kind` was sent for `actor`, of `id` if given.
    private static IReadOnlyList<float> At(TimelineRunResult run, string kind, string actor, string? id = null)
        => run.Rows.Where(row => row["kind"] == kind && row["actor"] == actor && (id is null || row["id"] == id)).Select(row => Float(row["t"])).ToList();

    private static float Float(string value) => float.Parse(value, CultureInfo.InvariantCulture);
}
