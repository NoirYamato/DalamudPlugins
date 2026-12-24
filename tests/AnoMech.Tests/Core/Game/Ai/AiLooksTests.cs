using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Ass;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class AiLooksTests
{
    private static void Play(Action<SimWorld> timeline)
    {
        var run = TimelineRun.Execute(timeline, new TimelineRunOptions { Phase = AssZone.Silkie, HumanPlayer = true, PlayerRole = MainTank });
        Assert.That(run.Passed, run.ToString);
    }

    private static Vector2? Going(SimWorld world, PartyRole role) => world.Party.Get(role)!.MoveDestination?.Flat();

    // The human's own seat is never sent.
    [Test]
    public void EveryBotIsSentToItsSpotAtOnce() => Play(world => world.Events.Add(0.5f, () =>
    {
        new AiLooks(world).Send(AiMove.Light(tank: new(1f, 1f), healer: new(2f, 2f), melee: new(3f, 3f), ranged: null));

        Assert.That((Going(world, MainTank), Going(world, RegenHealer), Going(world, MeleeDpsA), Going(world, PhysRangedDps)),
            Is.EqualTo(((Vector2?)null, (Vector2?)new Vector2(2f, 2f), (Vector2?)new Vector2(3f, 3f), (Vector2?)null)));
    }));

    [Test]
    public void ABotAtItsSpotOrNearlyIsLeftThere() => Play(world => world.Events.Add(0.5f, () =>
    {
        TimelineRun.Place(world, RegenHealer, 5f, 5f);
        var looks = new AiLooks(world);
        looks.Send(AiMove.Light(tank: null, healer: new(5.5f, 5f), melee: null, ranged: null));
        Assert.That(Going(world, RegenHealer), Is.Null);
        looks.Send(AiMove.Light(tank: null, healer: new(5.7f, 5f), melee: null, ranged: null));
        Assert.That(Going(world, RegenHealer), Is.EqualTo(new Vector2(5.7f, 5f)));
    }));

    [Test]
    public void AStratWithLittleRoomToSpareSendsItOnASmallerStep() => Play(world => world.Events.Add(0.5f, () =>
    {
        TimelineRun.Place(world, RegenHealer, 5f, 5f);
        new AiLooks(world).Send(AiMove.Light(tank: null, healer: new(5.3f, 5f), melee: null, ranged: null), worthMaking: 0.2f);
        Assert.That(Going(world, RegenHealer), Is.EqualTo(new Vector2(5.3f, 5f)));
    }));

    // A walk already on its way there goes on, and one to another spot is turned to the new.
    [Test]
    public void ANewLookTurnsAWalk() => Play(world =>
    {
        var looks = new AiLooks(world);
        world.Events.Add(0.5f, () =>
        {
            TimelineRun.Place(world, RegenHealer, 0f, 0f);
            looks.Send(AiMove.Light(tank: null, healer: new(12f, 0f), melee: null, ranged: null));
        });
        world.Events.Add(1.0f, () =>
        {
            looks.Send(AiMove.Light(tank: null, healer: new(0f, 12f), melee: null, ranged: null));
            Assert.That(Going(world, RegenHealer), Is.EqualTo(new Vector2(0f, 12f)));
        });
        world.Events.Add(4.5f, () => Assert.That(Vector2.Distance(world.Party.Get(RegenHealer)!.Position.Flat(), new Vector2(0f, 12f)), Is.LessThan(0.1f)));
    });
}
