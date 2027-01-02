using AnoMech.Core.Game;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai;
using AnoMech.Scenarios.Amr;
using AnoMech.Scenarios.Amt;
using AnoMech.Scenarios.Ass;
using AnoMech.Scenarios.Tfv;

namespace AnoMech.Tests;

// The whirl that leads on to the next boss never plays on a floor that is being fought on, whenever the client gets to it.
public class RoomPortalTests
{
    private static readonly IPhase Room = AmtZone.Swordmaster;
    private static readonly uint Portal = AmtZone.SwordmastersRoom.Portal!.Value;

    private static PracticeRun InTheInn(IPhase? room = null) => new(world => world.Events.Add(20f, () => { }), phase: room ?? Room);

    private static void Enter(PracticeRun run) => run.Game.EnterAndStart(run.Params(), SessionMode.Local);

    private static void UntilItPlays(PracticeRun run) => run.Until(() => run.Started.Count > 0);

    [Test]
    public void ItIsShutBeforeTheRunStartsAndStaysShut()
    {
        using var run = InTheInn();
        run.Fake.Layout.Objects[Portal] = true;
        Enter(run);
        UntilItPlays(run);

        Assert.That(run.Fake.Layout.Objects[Portal], Is.False);
        run.For(5f);
        Assert.That(run.Fake.Layout.Objects[Portal], Is.False);
    }

    [Test]
    public void OneThatLoadsLateOrComesBackIsShutAtOnce()
    {
        using var run = InTheInn();
        Enter(run);
        UntilItPlays(run);
        for (var times = 0; times < 3; times++)
        {
            run.Fake.Layout.Objects[Portal] = true;
            run.For(2f * ScenarioRun.FrameSeconds);
            Assert.That(run.Fake.Layout.Objects[Portal], Is.False);
        }
    }

    [Test]
    public void ItStaysShutBetweenRunsAndInTheNextStay()
    {
        using var run = InTheInn();
        run.Fake.Layout.Objects[Portal] = true;
        Enter(run);
        UntilItPlays(run);
        run.Game.Reset();
        run.Fake.Layout.Objects[Portal] = true;
        run.For(1f);
        Assert.That(run.Fake.Layout.Objects[Portal], Is.False, "stopped, still in the room");

        run.Game.Leave();
        run.For(1f);
        run.Fake.Layout.Objects[Portal] = true;
        run.For(1f);
        Assert.That(run.Fake.Layout.Objects[Portal], Is.True, "back in the inn, which is no business of ours");

        Enter(run);
        run.Until(() => run.Started.Count > 1);
        Assert.That(run.Fake.Layout.Objects[Portal], Is.False, "the next stay");
    }

    [Test]
    public void OnlyTheRoomsOwnIsTouched()
    {
        using var run = InTheInn();
        run.Fake.Layout.Objects[Portal + 1] = true;
        Enter(run);
        UntilItPlays(run);

        Assert.That(run.Fake.Layout.Objects, Is.EqualTo(new Dictionary<uint, bool> { [Portal + 1] = true }));
    }

    [Test]
    public void EveryRoomWithANextOneHasItsOwn()
    {
        BossRoom[] withANextOne =
        [
            AssZone.SilkiesRoom, AssZone.GladiatorsRoom, AmrZone.ShishiosRoom, AmrZone.GoraisRoom,
            AaiZone.KetudukesRoom, AaiZone.LalasRoom, AmtZone.DaryasRoom, AmtZone.SwordmastersRoom,
        ];
        BossRoom[] last = [AssZone.ZelessGahsRoom, AmrZone.MokosRoom, AaiZone.StaticesRoom, AmtZone.ParisRoom, TfvZone.Instance];

        Assert.That(withANextOne.Select(room => room.Portal), Is.Unique.And.All.Not.Null);
        Assert.That(last.Select(room => room.Portal), Is.All.Null);
    }
}
