using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The plugin keeps one scenario instance for the session, so a second Start, a Retry, Auto-restart and Drill all play
// it again, on the same world; every other test plays a fresh instance once. Here one instance plays the Super Jump
// part twice in one stay, on the strat-free stage (TeaP2BjccStage), the player a human main tank that presses Provoke
// on Brute Justice at 0.3 in each run. Each run's start is read at 0.55, before the tanks leave the line-up. The first
// run is left at 21.0: Brute Justice landed and held, the ray not yet begun.
public class TeaP2BjccSecondRunTests
{
    [Test]
    public void ASecondRunStartsCleanAndTheFirstRunsListenerHearsNothingOfIt()
    {
        using var stay = new Stay(new Stage { HumanUntil = 60f }, MainTank);

        var first = stay.Play(until: 21f);
        var (firstRunsPresses, firstRunsFight) = (stay.Scenario.Presses!, stay.Scenario.Fight!);
        var second = stay.Play(until: 1f);
        // Whatever the first run's listener still heard of the second run's press would settle now.
        firstRunsPresses.CatchUp();

        var bruteJustice = new Placement(Stage.BruteJusticeAtTheLineUp, 0f).Position2;
        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheStart, Is.EqualTo(new Seen(Bosses: 2, Helpers: 17, Held: false, Landed: false, Fallen: false, Provokes: 1)), "the first run's start");
            Assert.That(first.AtTheEnd, Is.EqualTo(new Seen(Bosses: 2, Helpers: 17, Held: true, Landed: true, Fallen: false, Provokes: 1)), "the first run at 21.0");
            Assert.That(second.AtTheStart, Is.EqualTo(new Seen(Bosses: 2, Helpers: 17, Held: false, Landed: false, Fallen: false, Provokes: 1)), "the second run's start");
            Assert.That(Vector2.Distance(second.BruteJusticeAtTheStart, bruteJustice), Is.LessThan(0.01f), "Brute Justice back where the line-up has him");
            Assert.That(firstRunsPresses.Provokes, Has.Count.EqualTo(1), "the first run's listener heard nothing of the second");
            Assert.That(stay.Scenario.Presses, Is.Not.SameAs(firstRunsPresses));
            Assert.That(stay.Scenario.Fight, Is.Not.SameAs(firstRunsFight));
        });
    }

    // The Chakrams part played twice, the first run left at 45.0, with the Nisi on all eight, the chakrams gone and the
    // blasts spent; each run's start is read at 0.55, before J Kick.
    [Test]
    public void ASecondRunOfTheChakramsPartStartsWithNothingOfTheFirstLeft()
    {
        using var stay = new Stay(new Stage { First = TeaP2BjccPart.Chakrams, Last = TeaP2BjccPart.Chakrams, HumanUntil = 60f }, MainTank);

        var first = stay.Play(until: 45f, Chakrams);
        var (firstRunsPresses, firstRunsFight) = (stay.Scenario.Presses!, stay.Scenario.Fight!);
        var second = stay.Play(until: 1f, Chakrams);
        firstRunsPresses.CatchUp();

        var nothing = new ChakramsSeen(Unseen: true, NisiHolders: 0, Carriers: 0, Chakrams: 0, Tornadoes: 0, Obstacles: 0);
        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheStart, Is.EqualTo(nothing), "the first run's start");
            Assert.That(first.AtTheEnd, Is.EqualTo(nothing with { Unseen = false, NisiHolders = 8, Carriers = 2 }), "the first run at 45.0");
            Assert.That(second.AtTheStart, Is.EqualTo(nothing), "the second run's start");
            Assert.That(firstRunsPresses.Provokes, Has.Count.EqualTo(1), "the first run's listener heard nothing of the second");
            Assert.That(stay.Scenario.Presses, Is.Not.SameAs(firstRunsPresses));
            Assert.That(stay.Scenario.Fight, Is.Not.SameAs(firstRunsFight));
        });
    }

    // Both bosses unseen and off the enemy list; how many carry a Nisi and a compressed debuff, and how many chakrams,
    // tornadoes and obstacles stand.
    private sealed record ChakramsSeen(bool Unseen, int NisiHolders, int Carriers, int Chakrams, int Tornadoes, int Obstacles);

    private static ChakramsSeen Chakrams(TeaP2BjccScenario scenario, Game game)
    {
        var fight = scenario.Fight!;
        return new ChakramsSeen(
            new[] { fight.BruteJustice.Enemy!, fight.CruiseChaser.Enemy! }.All(boss => !boss.Targetable && !boss.InEnemyList),
            Enum.GetValues<TeaP2NisiColour>().Sum(colour => fight.Nisi.Holders(colour).Count),
            Enum.GetValues<TeaP2Element>().Count(element => fight.Compressed.Carrier(element) is not null),
            game.World.Children.OfType<SimEnemy>().Count(enemy => enemy.IsActive && enemy.BNpcBaseId == P2BNpcBaseId.SteamChakram),
            fight.Tornadoes.Count,
            game.World.Obstacles.All.Count);
    }

    // The bosses and helpers standing in the world, Brute Justice held, landed and fallen, and the human's Provokes the
    // run's listener has reported.
    private sealed record Seen(int Bosses, int Helpers, bool Held, bool Landed, bool Fallen, int Provokes);

    // One fake game and one zone-in, as ScenarioRun sets a run up, with the player a human from the first frame.
    private sealed class Stay : IDisposable
    {
        private const float ProvokeAt = 0.3f;
        private const float ReadTheStartAt = 0.55f;

        private readonly Stage stage;
        private readonly PartyRole seat;
        private readonly FakeGame fake;
        private readonly TraceLog log;
        private readonly ChatLog chat;
        private readonly Game game;
        private int runs;

        public TeaP2BjccScenario Scenario { get; }

        public Stay(Stage stage, PartyRole seat)
        {
            this.stage = stage;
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
            Scenario = game.Catalog.Scenarios.OfType<TeaP2BjccScenario>().SingleOrDefault() ?? new TeaP2BjccScenario();
            stage.Pin((TeaP2BjccStateOverrides)Scenario.SettingsOverrides);
            game.ZoneIn(Scenario.Phase.Zone, SessionMode.Local);
        }

        // Starts the scenario, over the run before it if that is still going, and plays it until `until`.
        public (Seen AtTheStart, Vector2 BruteJusticeAtTheStart, Seen AtTheEnd) Play(float until)
        {
            Vector2? bruteJustice = null;
            var (atTheStart, atTheEnd) = Play(until, (_, _) =>
            {
                var at = Scenario.Fight!.BruteJustice.Position();
                bruteJustice ??= new Vector2(at.X, at.Z);
                return See();
            });
            return (atTheStart, bruteJustice ?? Vector2.Zero, atTheEnd);
        }

        // The same, read by `read` at the start and at `until`.
        public (T AtTheStart, T AtTheEnd) Play<T>(float until, Func<TeaP2BjccScenario, Game, T> read)
        {
            game.StartScenario(new RunScenarioParams(Scenario, new LocalPartyProvider { RoleOverride = seat }, Stage.NoStrat, 0, ++runs));
            fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
            Assert.That(game.Status, Is.EqualTo(SessionStatus.Running), $"run {runs} started");

            T atTheStart = default!;
            var probe = new ScenarioProbe(game, fake, log, chat, () => []);
            while (probe.Time < until)
            {
                Assert.That(game.Status, Is.EqualTo(SessionStatus.Running), $"run {runs} at {probe.Time:F2}: {string.Join("; ", log.Warnings)}");
                fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
                stage.Follow(probe);
                if (probe.Crossed(ProvokeAt))
                    fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.Provoke,
                        (ulong)Scenario.Fight!.BruteJustice.Enemy!.GameObjectId));
                if (probe.Crossed(ReadTheStartAt)) atTheStart = read(Scenario, game);
                probe.EndFrame();
            }
            return (atTheStart, read(Scenario, game));
        }

        private Seen See()
        {
            var fight = Scenario.Fight!;
            var enemies = game.World.Children.OfType<SimEnemy>().Where(enemy => enemy.IsActive).ToList();
            return new Seen(
                enemies.Count(enemy => enemy.BNpcBaseId is P2BNpcBaseId.BruteJustice or P2BNpcBaseId.CruiseChaser),
                enemies.Count(enemy => enemy.BNpcBaseId == P2BNpcBaseId.Helper),
                fight.BruteJustice.KeepsItsFacing, fight.BruteJusticeLandedOn is not null, fight.Fallen,
                Scenario.Presses!.Provokes.Count(provoke => provoke.ByHuman));
        }

        public void Dispose() => game.Dispose();
    }
}
