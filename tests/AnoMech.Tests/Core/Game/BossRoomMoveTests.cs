using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.UserActions;
using AnoMech.Multiplayer;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Aai;
using AnoMech.Scenarios.Ass;
using AnoMech.Scenarios.Top;
using Dalamud.Plugin.Services;

namespace AnoMech.Tests;

// A dungeon's boss rooms are a stay each: a start in the next one leaves the room it is in first.
public class BossRoomMoveTests
{
    private static readonly BossRoom Next = new()
    {
        Name = AssZone.ZelessGahsRoom.Name, Room = "The next room", TerritoryId = AssZone.ZelessGahsRoom.TerritoryId, Origin = new(-335f, 471f, -155f),
        Arena = new SquareArena(20f), Helpers = 15, MapEffectSlots = 5, WaymarkPresets = AssZone.ZelessGahsRoom.WaymarkPresets,
    };

    private static readonly IPhase First = new Phase(AssZone.ZelessGahsRoom, "", 2, 0);

    [TearDown]
    public void Restore() => DalamudServices.Install(nameof(Plugin.ClientState), null!);

    private static TimelineScenario In(IZone zone) => new(new Phase(zone, "", 2, 0), PracticeRun.Clean);

    [Test]
    public void OnlyAnotherRoomOfTheSameDungeonIsAMove()
    {
        using var run = new PracticeRun(PracticeRun.Clean, phase: First);
        var runs = new RunController(run.Game, new MultiplayerManager());
        Assert.That(runs.LeavesARoomFor(In(Next)), Is.False, "from the inn");

        run.Game.ZoneIn(AssZone.ZelessGahsRoom, SessionMode.Local);
        run.Until(() => run.Game.Zone is not null);

        Assert.Multiple(() =>
        {
            Assert.That(runs.LeavesARoomFor(In(Next)), Is.True, "the dungeon's next room");
            Assert.That(runs.LeavesARoomFor(In(AssZone.ZelessGahsRoom)), Is.False, "the same room");
            Assert.That(runs.LeavesARoomFor(In(AaiZone.LalasRoom)), Is.False, "another dungeon's room");
            Assert.That(runs.LeavesARoomFor(In(TopZone.Instance)), Is.False, "another duty");
        });
    }

    // What Start does past its gates: out of the room, then into the next and playing there, the party seated anew.
    [Test]
    public void LeavingARoomGoesOnToTheNext()
    {
        using var run = new PracticeRun(PracticeRun.Clean, phase: First);
        run.StartInZone(run.Params());
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);

        var next = In(Next);
        run.Game.Leave(() => run.Game.EnterAndStart(new RunScenarioParams(next, new LocalPartyProvider(), null, 0, null), SessionMode.Local));
        run.Until(() => run.Game.ActiveScenario == next);

        Assert.That(run.Game.Zone, Is.SameAs(Next));
        Assert.That(run.Game.World.ScenarioOrigin, Is.EqualTo(Next.Origin));
        Assert.That(run.Started, Has.Count.EqualTo(2));
    }

    // A light party's run leaves nothing behind for the next eight-player one.
    [Test]
    public void AnEightPlayerFightAfterALightOneSeatsAllEight()
    {
        using var run = new PracticeRun(PracticeRun.Clean, job: JobId.Paladin, phase: First);
        run.StartInZone(run.Params());
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);
        Assert.That(PerRole.All.Where(role => run.Game.World.Party.Get(role) is not null), Is.EqualTo(PartySeats.Light.Roles));
        Assert.That(run.Started[0].Seat, Is.EqualTo(PartyRole.MainTank), "the off tank's job, in the only tank seat");

        var top = In(TopZone.Instance);
        run.Game.Leave(() => run.Game.EnterAndStart(new RunScenarioParams(top, new LocalPartyProvider(), null, 0, null), SessionMode.Local));
        run.Until(() => run.Game.ActiveScenario == top);

        Assert.That(PerRole.All.Where(role => run.Game.World.Party.Get(role) is not null), Is.EqualTo(PerRole.All));
        Assert.That(run.Game.World.Party.Seats, Is.SameAs(PartySeats.Full));
        Assert.That(run.Started[1].Seat, Is.EqualTo(PartyRole.OffTank));
    }

    // Retry of a roll played in the room before gets as far as Start's own gate, which can't pass headless, where another
    // duty's stay refuses it by both places' names.
    [Test]
    public void RetryFollowsTheRollToItsRoomButNotToAnotherDuty()
    {
        DalamudServices.Install(nameof(Plugin.ClientState), System.Reflection.DispatchProxy.Create<IClientState, DalamudServices.NullService>());
        using var run = new PracticeRun(PracticeRun.Clean, phase: First);
        var runs = new RunController(run.Game, new MultiplayerManager());
        run.StartInZone(run.Params(strat: 0));
        run.Until(() => run.Game.Status == SessionStatus.Succeeded);
        void MoveTo(IZone zone)
        {
            run.Game.Leave();
            run.Until(() => run.Game.Zone is null);
            run.Game.ZoneIn(zone, SessionMode.Local);
            run.Until(() => run.Game.Zone is not null);
        }

        MoveTo(Next);
        Assert.That(runs.RetryRefusal, Does.Contain("not logged in"));

        MoveTo(AaiZone.LalasRoom);
        Assert.That(runs.RetryRefusal, Is.EqualTo("Leave Another Aloalo Island, Lala first: the roll plays in Another Sil'dihn Subterrane, Zeless Gah."));
    }
}
