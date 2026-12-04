using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Tests;

// The plugin keeps one scenario instance for the session, so a second Start, a Retry, Auto-restart and Drill all play
// it again, on the same world; every other test plays a fresh instance once. Here one instance plays a part twice in one
// stay, with no strat, the player a human off tank that presses Provoke on Perfect Alexander once he can be targeted.
// No part is built yet, so no run can play: the Final Word part switches the cases on.
public class TeaP4PerfectAlexanderSecondRunTests
{
    [Test]
    [Ignore("No part is built yet")]
    public void ASecondRunStartsCleanAndTheFirstRunsListenerHearsNothingOfIt()
    {
        using var stay = new Stay((FinalWord, FinalWord), OffTank);

        var first = stay.Play(until: 10f);
        var (firstRunsPresses, firstRunsFight, firstRunsState) = (stay.Scenario.Presses!, stay.Scenario.Fight!, stay.Scenario.State!);
        var second = stay.Play(until: 1f);
        // Whatever the first run's listener still heard of the second run's press would settle now.
        firstRunsPresses.CatchUp();

        Assert.Multiple(() =>
        {
            Assert.That(second.AtTheStart, Is.EqualTo(first.AtTheStart), "the second run starts as the first did");
            Assert.That(firstRunsPresses.Provokes.Count(provoke => provoke.ByHuman), Is.EqualTo(first.AtTheEnd.Provokes),
                "the first run's listener heard nothing of the second");
            Assert.That(stay.Scenario.Presses, Is.Not.SameAs(firstRunsPresses));
            Assert.That(stay.Scenario.Fight, Is.Not.SameAs(firstRunsFight));
            Assert.That(stay.Scenario.State, Is.Not.SameAs(firstRunsState));
            Assert.That(stay.Strats, Is.EqualTo(first.Strats), "one strat instance plays every run");
        });
    }

    private sealed record Seen(int Alexanders, bool Targetable, int Provokes);

    // One fake game and one zone-in, as ScenarioRun sets a run up, with the player a human from the first frame.
    private sealed class Stay : IDisposable
    {
        private const float ReadTheStartAt = 0.55f;

        private readonly (TeaP4PerfectAlexanderPart First, TeaP4PerfectAlexanderPart Last) parts;
        private readonly PartyRole seat;
        private readonly FakeGame fake;
        private readonly TraceLog log;
        private readonly ChatLog chat;
        private readonly Game game;
        private int runs;
        private bool provoked;

        public TeaP4PerfectAlexanderScenario Scenario { get; }

        public IReadOnlyList<object> Strats => Scenario.AiStrats.Cast<object>().ToList();

        public Stay((TeaP4PerfectAlexanderPart First, TeaP4PerfectAlexanderPart Last) parts, PartyRole seat)
        {
            this.parts = parts;
            this.seat = seat;
            fake = FakeGame.Install();
            fake.BattleCharas.Player.ClassJob = PartyPresets.Standard[(int)seat].ClassJob;
            Game? starting = null;
            log = TraceLog.Create(() => starting?.World.Events.Elapsed ?? 0f);
            fake.Timeline.Clock = () => starting?.World.Events.Elapsed ?? 0f;
            fake.Timeline.Source = () => log.LastFired;
            DalamudServices.Install(nameof(Plugin.Log), log);
            DalamudServices.Install(nameof(Plugin.Config), new Configuration());
            chat = ChatLog.Create();
            DalamudServices.Install(nameof(Plugin.ChatGui), chat);
            game = starting = new Game();
            DalamudServices.Install(nameof(Plugin.Game), game);
            Scenario = game.Catalog.Scenarios.OfType<TeaP4PerfectAlexanderScenario>().SingleOrDefault() ?? new TeaP4PerfectAlexanderScenario();
            ((TeaP4PerfectAlexanderStateOverrides)Scenario.SettingsOverrides).Parts = parts;
            game.ZoneIn(Scenario.Phase.Zone, SessionMode.Local);
        }

        // Starts the scenario, over the run before it if that is still going, and plays it until `until`.
        public (Seen AtTheStart, Seen AtTheEnd, IReadOnlyList<object> Strats) Play(float until)
        {
            game.StartScenario(new RunScenarioParams(Scenario, new LocalPartyProvider { RoleOverride = seat }, TeaP4PerfectAlexanderStage.NoStrat, 0, ++runs));
            fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
            Assert.That(game.Status, Is.EqualTo(SessionStatus.Running), $"run {runs} started");

            Seen atTheStart = null!;
            provoked = false;
            var probe = new ScenarioProbe(game, fake, log, chat, () => []);
            while (probe.Time < until)
            {
                Assert.That(game.Status, Is.EqualTo(SessionStatus.Running), $"run {runs} at {probe.Time:F2}: {string.Join("; ", log.Warnings)}");
                fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
                if (!provoked && Scenario.Fight!.Alexander.Enemy is { Targetable: true } alexander)
                {
                    fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.Provoke,
                        (ulong)alexander.GameObjectId));
                    provoked = true;
                }
                if (probe.Crossed(ReadTheStartAt)) atTheStart = See();
                probe.EndFrame();
            }
            return (atTheStart, See(), Strats);
        }

        private Seen See()
        {
            var alexanders = game.World.Children.OfType<SimEnemy>().Where(enemy => enemy.IsActive && enemy.BNpcBaseId == P4ActorId.PerfectAlexanderBase).ToList();
            return new Seen(alexanders.Count, Scenario.Fight!.Alexander.Enemy?.Targetable ?? false, Scenario.Presses!.Provokes.Count(provoke => provoke.ByHuman));
        }

        public void Dispose() => game.Dispose();
    }
}
