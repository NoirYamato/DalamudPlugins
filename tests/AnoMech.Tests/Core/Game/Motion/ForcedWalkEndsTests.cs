using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The client walks its own player on a forced march and on Confused's chase, and walks on to its last order's end unless
// it is told to stop: whatever ends the march or the chase has to end that walk. Each march here sets off at 1s, 20 y to
// the north, which takes the client over three seconds.
public class ForcedWalkEndsTests
{
    private const float SetsOffAt = 1f;
    private const float Distance = 20f;
    private const float Seconds = 4f;

    private static void Marches(SimWorld world)
    {
        ForcedMarch? march = null;
        world.Events.Add(0.1f, () => march = ForcedMarch.Ready(world, world.Party.Player!));
        world.Events.Add(SetsOffAt, () => march!.SetOff(MathF.PI, Distance, Seconds));
        world.Events.Add(30f, () => { });
    }

    private static void MarchesToTheirDeath(SimWorld world)
    {
        Marches(world);
        world.Events.Add(2f, () => world.Party.Player!.Die(SimCharacterDeathExtensions.Environment, "a test death"));
    }

    // The one left to chase is put 20 y off, in the same place for every frame.
    private static void ChasesToTheirDeath(SimWorld world)
    {
        world.Events.Add(SetsOffAt, () =>
        {
            foreach (var member in world.Party.AllMembers().Where(member => member is not SimPlayer))
                member.SetPosition(world.Party.Player!.Position + new Vector3(0f, 0f, -Distance));
            world.Party.Player!.ActorControl.SetConfused(true);
        });
        world.Events.Add(2f, () => world.Party.Player!.Die(SimCharacterDeathExtensions.Environment, "a test death"));
        world.Events.Add(30f, () => { });
    }

    private static Vector3 Spot(PracticeRun run) => run.Fake.BattleCharas.Player.Position;

    private static float WalkedIn(PracticeRun run, float seconds)
    {
        var from = Spot(run);
        run.For(seconds);
        return Vector3.Distance(Spot(run), from);
    }

    [Test]
    public void AMarchWalksThePlayer()
    {
        using var run = new PracticeRun(Marches);
        run.StartInZone(run.Params(RegenHealer));
        run.Until(() => run.Game.World.Events.Elapsed > SetsOffAt);

        Assert.That(WalkedIn(run, 1f), Is.EqualTo(6f).Within(0.3f));
    }

    [Test]
    public void ADeathEndsTheMarch() => ADeathEndsTheWalk(MarchesToTheirDeath);

    [Test]
    public void ADeathEndsAConfusedChase() => ADeathEndsTheWalk(ChasesToTheirDeath);

    private static void ADeathEndsTheWalk(Action<SimWorld> timeline)
    {
        using var run = new PracticeRun(timeline);
        run.StartInZone(run.Params(RegenHealer));
        run.Until(() => run.Game.World.Events.Elapsed > SetsOffAt);
        Assert.That(WalkedIn(run, 0.5f), Is.EqualTo(3f).Within(0.3f), "walking until then");
        run.Until(() => run.Game.World.Party.Player is { } player && !player.IsAlive());
        run.For(0.1f);

        Assert.That(WalkedIn(run, 2f), Is.Zero);
    }

    // The second leaves from the freeze that follows a death.
    [TestCase(0.5f)]
    [TestCase(8f)]
    public void ALeaveAfterADeathOnTheMarchLeavesNoWalk(float after)
    {
        using var run = new PracticeRun(MarchesToTheirDeath);
        run.StartInZone(run.Params(RegenHealer));
        run.Until(() => run.Game.World.Party.Player is { } player && !player.IsAlive());
        run.For(after);
        run.Game.LeaveNow();
        run.For(0.1f);

        Assert.That(WalkedIn(run, 3f), Is.Zero);
    }

    [Test]
    public void ALeaveOnTheMarchLeavesNoWalk()
    {
        using var run = new PracticeRun(Marches);
        run.StartInZone(run.Params(RegenHealer));
        run.Until(() => run.Game.World.Events.Elapsed > SetsOffAt + 0.5f);
        run.Game.LeaveNow();
        run.For(0.1f);

        Assert.That(WalkedIn(run, 3f), Is.Zero);
    }

    [Test]
    public void TheNextRunStartsWithNoWalkOfTheOneBefore()
    {
        var runs = 0;
        using var run = new PracticeRun(world =>
        {
            if (++runs == 1) MarchesToTheirDeath(world);
            else world.Events.Add(30f, () => { });
        });
        run.StartInZone(run.Params(RegenHealer));
        run.Until(() => run.Game.Paused);
        run.StartInZone(run.Params(RegenHealer));
        run.Until(() => run.Started.Count == 2);
        run.For(0.5f);

        Assert.That(WalkedIn(run, 3f), Is.Zero);
    }
}
