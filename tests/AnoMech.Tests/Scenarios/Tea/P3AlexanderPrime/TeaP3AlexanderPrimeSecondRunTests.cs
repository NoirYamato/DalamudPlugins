using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Tests;

// The plugin keeps one scenario instance for the session, so a second Start, a Retry, Auto-restart and Drill all play
// it again, on the same world; every other test plays a fresh instance once. Here one instance plays a part twice in one
// stay, with no strat, the player a human off tank that presses Provoke on Alexander Prime once he can be targeted, and in
// Judgment its limit break 3 at 114. A run cut short leaves nothing of its own to the next: no future, no Temporal
// Displacement, no lock, no orb, crystal or heart, no Plaint, no vulnerability, no wormhole, no tether, no limit break's
// cover or spent gauge and no actor of its own.
public class TeaP3AlexanderPrimeSecondRunTests
{
    [Test]
    public void ASecondRunStartsCleanAndTheFirstRunsListenerHearsNothingOfIt()
    {
        using var stay = new Stay((Stasis, Stasis), OffTank, godMode: true);

        var first = stay.Play(until: 24f);
        var (firstRunsPresses, firstRunsFight, firstRunsState) = (stay.Scenario.Presses!, stay.Scenario.Fight!, stay.Scenario.State!);
        var second = stay.Play(until: 1f);
        firstRunsPresses.CatchUp();

        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheEnd.Provokes, Is.EqualTo(1), "the first run heard its Provoke");
            Assert.That(second.AtTheStart, Is.EqualTo(first.AtTheStart), "the second run starts as the first did");
            Assert.That(firstRunsPresses.Provokes.Count(provoke => provoke.ByHuman), Is.EqualTo(first.AtTheEnd.Provokes),
                "the first run's listener heard nothing of the second");
            Assert.That(stay.Scenario.Presses, Is.Not.SameAs(firstRunsPresses));
            Assert.That(stay.Scenario.Fight, Is.Not.SameAs(firstRunsFight));
            Assert.That(stay.Scenario.State, Is.Not.SameAs(firstRunsState));
            Assert.That(stay.Strats, Is.EqualTo(first.Strats), "one strat instance plays every run");
        });
    }

    // Temporal Stasis cut at 8.0, its futures and their tethers on and the robots up, or at 14.0, time standing still;
    // Inception cut at 24.0, its orbs making for their players and its crystals marked, or at 50.0, its Plaints dealt and
    // the gold heart flying; Wormhole cut at 22.0, the numbers marked, the chakrams up and the first wormholes lying, or at
    // 33.0, the numbers' vulnerabilities on and the second wormholes lying; Judgment cut at 40.0, the robots up and tethered
// to him under Divine Judgment's bar, or at 116.0, him gone, the countdown going, the gauge spent and the player's limit
// break 3 covering the party. Under godmode, since nobody moves here.
    [TestCase(Stasis, 8f)]
    [TestCase(Stasis, 14f)]
    [TestCase(Inception, 24f)]
    [TestCase(Inception, 50f)]
    [TestCase(Wormhole, 22f)]
    [TestCase(Wormhole, 33f)]
    [TestCase(Judgment, 40f)]
    [TestCase(Judgment, 116f)]
    public void ARunCutShortLeavesTheNextNothingOfItsOwn(TeaP3AlexanderPrimePart part, float cutAt)
    {
        (Seen AtTheStart, Seen AtTheEnd, IReadOnlyList<object> Strats) first, second, clean;
        using (var fresh = new Stay((part, part), OffTank, godMode: true))
            clean = fresh.Play(until: 1f);
        using (var stay = new Stay((part, part), OffTank, godMode: true))
        {
            first = stay.Play(until: cutAt);
            second = stay.Play(until: 1f);
        }

        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheEnd with { Provokes = 0, Targetable = false }, Is.Not.EqualTo(clean.AtTheStart with { Provokes = 0, Targetable = false }),
                "the first run had something of its own when cut");
            Assert.That(second.AtTheStart, Is.EqualTo(clean.AtTheStart), "the second run starts as a fresh stay's first does");
        });
    }

    private sealed record Seen(int Actors, bool Targetable, int Provokes, int Statuses, int Tethers, bool Locked, int Plaints, int Orbs, bool Heart,
        int Wormholes, int LimitBreakBars);

    private static readonly ushort[] P3Statuses =
    [
        TeaPlaintIds.HouseArrest, TeaPlaintIds.RestrainingOrder, TeaPlaintIds.AggravatedAssault, TeaPlaintIds.SharedSentence,
        P3StatusId.TemporalDisplacement, P3StatusId.FireResistanceDownII, P3StatusId.MagicVulnerabilityUp, P3StatusId.PhysicalVulnerabilityUp,
        .. P3PlayerActionId.TankLimitBreak3.Values,
    ];

    // One fake game and one zone-in, as ScenarioRun sets a run up, with the player a human from the first frame.
    private sealed class Stay : IDisposable
    {
        private const float ReadTheStartAt = 0.55f;
        private const float PressItsLimitBreak3At = 114f;

        private readonly PartyRole seat;
        private readonly bool godMode;
        private readonly bool judgment;
        private readonly FakeGame fake;
        private readonly TraceLog log;
        private readonly ChatLog chat;
        private readonly Game game;
        private int runs;
        private bool provoked;

        public TeaP3AlexanderPrimeScenario Scenario { get; }

        public IReadOnlyList<object> Strats => Scenario.AiStrats.Cast<object>().ToList();

        public Stay((TeaP3AlexanderPrimePart First, TeaP3AlexanderPrimePart Last) parts, PartyRole seat, bool godMode)
        {
            this.seat = seat;
            this.godMode = godMode;
            judgment = parts == (Judgment, Judgment);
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
            game = starting = new Game { GodMode = godMode };
            DalamudServices.Install(nameof(Plugin.Game), game);
            Scenario = game.Catalog.Scenarios.OfType<TeaP3AlexanderPrimeScenario>().SingleOrDefault() ?? new TeaP3AlexanderPrimeScenario();
            new TeaP3AlexanderPrimeStage { First = parts.First, Last = parts.Last }.Pin((TeaP3AlexanderPrimeStateOverrides)Scenario.SettingsOverrides);
            game.ZoneIn(Scenario.Phase.Zone, SessionMode.Local);
        }

        // Starts the scenario, over the run before it if that is still going, and plays it until `until`; with what it saw
        // as it started and as it ended.
        public (Seen AtTheStart, Seen AtTheEnd, IReadOnlyList<object> Strats) Play(float until)
        {
            game.StartScenario(new RunScenarioParams(Scenario, new LocalPartyProvider { RoleOverride = seat }, TeaP3AlexanderPrimeStage.NoStrat, 0, ++runs));
            fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
            Assert.That(game.Status, Is.EqualTo(SessionStatus.Running), $"run {runs} started");

            Seen atTheStart = null!;
            provoked = false;
            var probe = new ScenarioProbe(game, fake, log, chat, () => []);
            while (probe.Time < until)
            {
                Assert.That(game.Status, Is.EqualTo(SessionStatus.Running).Or.EqualTo(godMode ? SessionStatus.RunningWithMistake : SessionStatus.Running),
                    $"run {runs} at {probe.Time:F2}: {string.Join("; ", log.Warnings)}");
                fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
                if (!provoked && Scenario.Fight!.Alexander.Enemy is { Targetable: true } alexander)
                {
                    fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.Provoke,
                        (ulong)alexander.GameObjectId));
                    provoked = true;
                }
                if (judgment && probe.Crossed(PressItsLimitBreak3At))
                    fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action,
                        Core.UserActions.LimitBreakHandler.ActionId(PartyPresets.Standard[(int)seat].ClassJob, 3), 0));
                if (probe.Crossed(ReadTheStartAt)) atTheStart = See();
                probe.EndFrame();
            }
            return (atTheStart, See(), Strats);
        }

        private Seen See()
        {
            var fight = Scenario.Fight!;
            var members = game.World.Party.ActiveMembers().ToList();
            return new Seen(
                game.World.Children.OfType<SimEnemy>().Count(enemy => enemy.IsActive && enemy.BNpcBaseId != TeaReplayData.DutyInitData.HelperPool.BNpcBaseId),
                fight.Alexander.Enemy?.Targetable ?? false,
                Scenario.Presses!.Provokes.Count(provoke => provoke.ByHuman),
                members.Sum(member => P3Statuses.Count(member.HasStatus)),
                game.World.Children.OfType<SimTether>().Count(tether => tether.IsActive),
                members.Any(member => member.MovementLocked),
                fight.Plaints.Recorded.Count,
                fight.Plasmaspheres.StillUp.Count,
                fight.TrueHeart.Heart is { IsActive: true },
                fight.Wormhole.Wormholes.Count(),
                game.World.Party.LimitBreak.FilledBars);
        }

        public void Dispose() => game.Dispose();
    }
}
