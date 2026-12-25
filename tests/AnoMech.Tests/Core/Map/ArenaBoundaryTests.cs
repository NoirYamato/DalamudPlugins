using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Tests;

public class ArenaBoundaryTests
{
    // With god mode on nobody goes down at the edge, so whoever stands past it would be told on every frame.
    [Test]
    public void WhoeverGodModeKeepsUpPastTheEdgeIsToldOnceEachTimeTheyLeave()
    {
        var run = TimelineRun.Execute(world =>
        {
            void Put(float at, float x) => world.Events.Add(at, () => world.Party.Player!.TeleportTo(new Placement(new Vector3(x, 0f, 0f), 0f)));
            Put(1f, 30f);
            Put(2f, 31f);
            Put(3f, 0f);
            Put(4f, 30f);
            world.Events.Add(5f, () => { });
        }, new TimelineRunOptions { GodMode = true });
        Assert.That(run.Chat.Count(line => line.Contains("Walked out of arena")), Is.EqualTo(2), () => string.Join(Environment.NewLine, run.Chat.Take(5)));
    }

    [Test]
    public void WithoutGodModeItKills()
    {
        var run = TimelineRun.Execute(world =>
        {
            world.Events.Add(1f, () => world.Party.Player!.TeleportTo(new Placement(new Vector3(30f, 0f, 0f), 0f)));
            world.Events.Add(5f, () => { });
        });
        Assert.That(run.Deaths.Select(d => d.Cause), Is.EqualTo(new[] { "Walked out of arena" }));
    }

    [Test]
    public void GodModeGoingOffKillsWhoeverStillStandsPastTheEdge()
    {
        var run = TimelineRun.Execute(world =>
        {
            world.Events.Add(1f, () => world.Party.Player!.TeleportTo(new Placement(new Vector3(30f, 0f, 0f), 0f)));
            world.Events.Add(5f, () => { });
        }, new TimelineRunOptions { GodMode = true, EachFrame = game => game.GodMode = game.World.Events.Elapsed < 3f });
        Assert.That(run.Deaths.Select(d => d.Time), Is.EqualTo(new[] { 3f }).Within(TimelineRun.FrameLate));
    }

    // Whoever stands out there as the run ends is still past the next run's edge.
    [Test]
    public void ALiftedEdgeKillsNobodyAndTheNextRunStartsEveryoneInside()
    {
        using var run = new PracticeRun(world =>
        {
            world.Events.Add(1f, () =>
            {
                world.LiftArenaBoundary();
                foreach (var member in world.Party.ActiveMembers()) member.TeleportTo(new Placement(new Vector3(22f, 0f, 0f), 0f));
            });
            world.Events.Add(3f, () => { });
        });
        run.StartInZone(run.Params());
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);
        Assert.That(run.Game.World.Party.ActiveMembers().Select(m => m.Position.X), Is.All.EqualTo(22f).Within(0.1f));

        run.Game.StartScenario(run.Params());
        run.For(0.5f);
        Assert.Multiple(() =>
        {
            Assert.That(run.Started, Has.Count.EqualTo(2));
            Assert.That(run.Game.World.Party.ActiveMembers().Count(m => m.IsAlive()), Is.EqualTo(8));
            Assert.That(run.Game.World.Party.ActiveMembers().Select(m => m.Position.X), Is.All.LessThan(20f));
        });
    }
}
