using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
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
// A run cut short leaves nothing of its own to the next: no Final Word or Ordained status, no march, no marker, no
// stack marked, and nobody locked or still pushed.
public class TeaP4PerfectAlexanderSecondRunTests
{
    [Test]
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

    // The first run cut short at 28.0, marching under its Ordained statuses, or at 42.0, the stack marked; under godmode,
    // since nobody moves on its own here and the march and the second order would kill.
    [TestCase(28f, TeaP4OpticalSightKind.Spread)]
    [TestCase(42f, TeaP4OpticalSightKind.Stack)]
    public void ARunCutShortLeavesTheNextNothingOfItsOwn(float cutAt, TeaP4OpticalSightKind firstSight)
    {
        using var stay = new Stay((FinalWord, FinalWord), OffTank, godMode: true, pin: overrides =>
        {
            overrides.FirstOrder = TeaP4Order.Stillness;
            overrides.FirstOpticalSight = firstSight;
        });

        var first = stay.Play(until: cutAt);
        var second = stay.Play(until: 1f);

        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheEnd.Left, Is.Not.EqualTo(Left.Nothing), "the first run had something of its own when cut");
            if (cutAt < 31.85f)
                Assert.That((first.AtTheEnd.Left.Locked, first.AtTheEnd.Left.Pushed), Is.EqualTo((true, true)), "the first run was cut mid-push");
            Assert.That(second.AtTheStart.Left, Is.EqualTo(Left.Nothing), "the second run starts with nothing of the first's");
        });
    }

    // The first run of Fate Calibration alpha cut short at 30.0, its projections tethered, its clones up and its Plaints
    // dealt, or at 69.0, the main tank vulnerable from Punishment; under godmode, since nobody moves here.
    [TestCase(30f)]
    [TestCase(69f)]
    public void AnAlphaRunCutShortLeavesTheNextNothingOfItsOwn(float cutAt)
    {
        using var stay = new Stay((Alpha, Alpha), OffTank, godMode: true);

        var first = stay.Play(until: cutAt);
        var second = stay.Play(until: 1f);

        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheEnd.Alpha with { Target = null }, Is.Not.EqualTo(AlphaLeft.Nothing), "the first run had something of its own when cut");
            if (cutAt > 66.3f) Assert.That(first.AtTheEnd.Alpha.Vulnerable, Is.Positive, "the first run was cut with Punishment's vulnerability on");
            Assert.That(second.AtTheStart.Alpha, Is.EqualTo(AlphaLeft.Nothing with { Target = MainTank }),
                "the second run starts with nothing of the first's, his target the main tank");
            Assert.That(second.AtTheStart.Alexanders, Is.EqualTo(1), "and no clone");
        });
    }

    // The first run of Fate Calibration beta cut short at 25.0, its projections tethered, coloured and tethered to each
    // other, at 53.0, marching under its Ordained statuses with the pairs' futures on and their tethers up, or at 61.0,
    // its clones on their landings and the stacks or spreads to come; under godmode, since nobody moves here. The next
    // run's clones are its own, hidden on alpha's bearings, its Radiant jumper among them.
    [TestCase(25f)]
    [TestCase(53f)]
    [TestCase(61f)]
    public void ABetaRunCutShortLeavesTheNextNothingOfItsOwn(float cutAt)
    {
        using var stay = new Stay((Beta, Beta), OffTank, godMode: true);

        var first = stay.Play(until: cutAt);
        var firstRunsClones = P4Geometry.AlphaCloneBearings.Select(bearing => stay.Scenario.Fight!.Clones.On(bearing)).OfType<SimEnemy>().ToList();
        var firstRunsState = stay.Scenario.State!;
        var second = stay.Play(until: 1f);
        var secondRunsClones = P4Geometry.AlphaCloneBearings.Select(bearing => stay.Scenario.Fight!.Clones.On(bearing)).OfType<SimEnemy>().ToList();

        Assert.Multiple(() =>
        {
            Assert.That(first.AtTheEnd.Beta, Is.Not.EqualTo(BetaLeft.Nothing), "the first run had something of its own when cut");
            if (cutAt is > 51.19f and < 55.19f)
                Assert.That((first.AtTheEnd.Left.Locked, first.AtTheEnd.Left.Pushed), Is.EqualTo((true, true)), "the first run was cut mid-push");
            if (cutAt > 58.29f) Assert.That(first.AtTheEnd.Beta.OffAlphasBearings, Is.Positive, "the first run's jumpers had landed");
            Assert.That(second.AtTheStart.Beta, Is.EqualTo(BetaLeft.Nothing), "the second run starts with nothing of the first's");
            Assert.That(second.AtTheStart.Left, Is.EqualTo(Left.Nothing), "no Final Word or Ordained status, march, marker, lock or push");
            Assert.That(second.AtTheStart.Alexanders, Is.EqualTo(1 + P4Geometry.AlphaCloneBearings.Length), "him and its own four clones");
            Assert.That(firstRunsClones.Where(clone => clone.IsActive), Is.Empty, "the first run's clones gone");
            Assert.That(secondRunsClones, Has.Count.EqualTo(P4Geometry.AlphaCloneBearings.Length), "a clone on each bearing");
            Assert.That(secondRunsClones.Intersect(firstRunsClones), Is.Empty, "the second run's own clones");
            Assert.That(stay.Scenario.State, Is.Not.SameAs(firstRunsState));
        });
    }

    // The first run of beta cut at 57.6, its Plaints judged at 57.30 and their deaths not yet shown (58.00), or at 58.6,
    // the J Jumps landed at 58.29 and their deaths not yet shown (59.47); nobody moves, so a run left to play on reports
    // deaths after either cut. The next run, its human off tank put on its uptime spot as it starts in both, reports up to
    // 61.0 exactly the deaths that a run after one cut at 1.0, with nothing pending, reports: none of the first run's.
    [TestCase(57.6f)]
    [TestCase(58.6f)]
    public void ABetaRunCutBeforeItsDelayedDeathsShowLeavesTheNextNoneOfThem(float cutAt)
    {
        const float Until = 61f;
        var theOffTanksUptimeSpot = new Vector2(8.2f, -1.2f);
        IReadOnlyList<(float At, string Kill)> due, afterTheCut, afterACleanCut;
        using (var whole = new Stay((Beta, Beta), OffTank, godMode: true))
            due = whole.Play(until: Until).Kills.Where(kill => kill.At > cutAt).ToList();
        using (var cut = new Stay((Beta, Beta), OffTank, godMode: true))
        {
            cut.Play(until: cutAt);
            afterTheCut = cut.Play(until: Until, playerAt: theOffTanksUptimeSpot).Kills;
        }
        using (var clean = new Stay((Beta, Beta), OffTank, godMode: true))
        {
            clean.Play(until: 1f);
            afterACleanCut = clean.Play(until: Until, playerAt: theOffTanksUptimeSpot).Kills;
        }

        Assert.Multiple(() =>
        {
            Assert.That(due, Is.Not.Empty, "the first run, left to play on, reports deaths after the cut");
            Assert.That(afterTheCut, Is.EqualTo(afterACleanCut), "the next run reports only its own deaths");
        });
    }

    private sealed record Seen(int Alexanders, bool Targetable, int Provokes, Left Left, AlphaLeft Alpha, BetaLeft Beta);

    // What a run left: its seats' Final Word and Ordained statuses, whether it marches, the markers sent since it
    // started, whether its stack marked anyone, and whether any seat is locked or still pushed.
    private sealed record Left(int Statuses, bool Marching, int Markers, bool StackMarked, bool Locked, bool Pushed)
    {
        public static readonly Left Nothing = new(0, false, 0, false, false, false);
    }

    // What a run of alpha left: projections, extra clones of him, tethers to the projections, Plaints recorded, seats
    // carrying Physical Vulnerability Up, and whom he targets.
    private sealed record AlphaLeft(int Projections, int Clones, int Tethers, int Plaints, int Vulnerable, PartyRole? Target)
    {
        public static readonly AlphaLeft Nothing = new(0, 0, 0, 0, 0, null);
    }

    // What a run of beta left: projections, tethers of any kind, projections coloured, seats carrying a pair's future,
    // Plaints recorded, and its clones off alpha's bearings.
    private sealed record BetaLeft(int Projections, int Tethers, int Coloured, int Futures, int Plaints, int OffAlphasBearings)
    {
        public static readonly BetaLeft Nothing = new(0, 0, 0, 0, 0, 0);
    }

    private static readonly ushort[] FinalWordStatuses =
    [
        P4StatusId.ContactProhibition, P4StatusId.ContactRegulation, P4StatusId.EscapeProhibition, P4StatusId.EscapeDetection,
        P4StatusId.ContactProhibitionOrdained, P4StatusId.ContactRegulationOrdained, P4StatusId.EscapeProhibitionOrdained,
        P4StatusId.EscapeDetectionOrdained,
    ];

    // One fake game and one zone-in, as ScenarioRun sets a run up, with the player a human from the first frame.
    private sealed class Stay : IDisposable
    {
        private const float ReadTheStartAt = 0.55f;
        private const string KillLine = "[Game] Kill: ";

        private readonly (TeaP4PerfectAlexanderPart First, TeaP4PerfectAlexanderPart Last) parts;
        private readonly PartyRole seat;
        private readonly bool godMode;
        private readonly FakeGame fake;
        private readonly TraceLog log;
        private readonly ChatLog chat;
        private readonly Game game;
        private int runs;
        private int markersBefore;
        private bool provoked;

        public TeaP4PerfectAlexanderScenario Scenario { get; }

        public IReadOnlyList<object> Strats => Scenario.AiStrats.Cast<object>().ToList();

        public Stay((TeaP4PerfectAlexanderPart First, TeaP4PerfectAlexanderPart Last) parts, PartyRole seat, bool godMode = false,
            Action<TeaP4PerfectAlexanderStateOverrides>? pin = null)
        {
            this.parts = parts;
            this.seat = seat;
            this.godMode = godMode;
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
            Scenario = game.Catalog.Scenarios.OfType<TeaP4PerfectAlexanderScenario>().SingleOrDefault() ?? new TeaP4PerfectAlexanderScenario();
            var overrides = (TeaP4PerfectAlexanderStateOverrides)Scenario.SettingsOverrides;
            overrides.Parts = parts;
            pin?.Invoke(overrides);
            game.ZoneIn(Scenario.Phase.Zone, SessionMode.Local);
        }

        // Starts the scenario, over the run before it if that is still going, and plays it until `until`, the human put
        // on `playerAt` as it starts; with what it saw, the deaths reported as it played, each at its time on the run's
        // clock.
        public (Seen AtTheStart, Seen AtTheEnd, IReadOnlyList<object> Strats, IReadOnlyList<(float At, string Kill)> Kills) Play(float until, Vector2? playerAt = null)
        {
            var linesBefore = log.Lines.Count;
            markersBefore = Markers();
            game.StartScenario(new RunScenarioParams(Scenario, new LocalPartyProvider { RoleOverride = seat }, TeaP4PerfectAlexanderStage.NoStrat, 0, ++runs));
            fake.Frame(ScenarioRun.FrameSeconds, game.Tick);
            Assert.That(game.Status, Is.EqualTo(SessionStatus.Running), $"run {runs} started");
            if (playerAt is { } spot) fake.BattleCharas.Player.Position = game.World.Coordinates.ToGlobal(new Vector3(spot.X, 0f, spot.Y));

            Seen atTheStart = null!;
            provoked = false;
            var probe = new ScenarioProbe(game, fake, log, chat, () => []);
            while (probe.Time < until)
            {
                Assert.That(game.Status, Is.EqualTo(SessionStatus.Running).Or.EqualTo(godMode ? SessionStatus.RunningWithMistake : SessionStatus.Running), $"run {runs} at {probe.Time:F2}: {string.Join("; ", log.Warnings)}");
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
            var kills = log.Lines.Skip(linesBefore).Where(line => line.Contains(KillLine, StringComparison.Ordinal))
                .Select(line => (float.Parse(line[2..9], System.Globalization.CultureInfo.InvariantCulture), line[(line.IndexOf(KillLine, StringComparison.Ordinal) + KillLine.Length)..]))
                .ToList();
            return (atTheStart, See(), Strats, kills);
        }

        private Seen See()
        {
            var alexanders = game.World.Children.OfType<SimEnemy>().Where(enemy => enemy.IsActive && enemy.BNpcBaseId == P4ActorId.PerfectAlexanderBase).ToList();
            var fight = Scenario.Fight!;
            var left = new Left(
                game.World.Party.ActiveMembers().Sum(member => FinalWordStatuses.Count(member.HasStatus)),
                fight.March.Marching,
                Markers() - markersBefore,
                fight.OpticalSight.StackMarked is not null,
                game.World.Party.ActiveMembers().Any(member => member.MovementLocked),
                game.World.Party.ActiveMembers().Any(member => member.ConfusedChaseHeld));
            var alpha = new AlphaLeft(
                game.World.Children.OfType<SimEnemy>().Count(enemy => enemy.IsActive && enemy.BNpcBaseId == P4ActorId.Projection),
                alexanders.Count - 1,
                game.World.Children.OfType<SimTether>().Count(tether => tether.IsActive && tether.TetherId == P4TetherId.Projection),
                fight.Plaints.Recorded.Count,
                game.World.Party.ActiveMembers().Count(member => member.HasStatus(TeaPlaintIds.PhysicalVulnerabilityUp)),
                PerRole.All.Cast<PartyRole?>().FirstOrDefault(role => fight.Alexander.Target is { } target && game.World.Party.Get(role!.Value) == target));
            var projections = game.World.Children.OfType<SimEnemy>().Where(enemy => enemy.IsActive && enemy.BNpcBaseId == P4ActorId.Projection).ToList();
            var beta = new BetaLeft(
                projections.Count,
                game.World.Children.OfType<SimTether>().Count(tether => tether.IsActive),
                projections.Count(projection => projection.HasStatus(P4StatusId.ProjectionColour)),
                game.World.Party.ActiveMembers().Count(member => member.HasStatus(TeaPlaintIds.HouseArrest) || member.HasStatus(TeaPlaintIds.RestrainingOrder)),
                fight.Plaints.Recorded.Count,
                P4Geometry.AlphaCloneBearings.Count(bearing => fight.Clones.On(bearing) is { IsActive: true } clone
                    && Vector2.Distance(TeaP4PerfectAlexanderStage.Flat(clone.Position), TeaP4PerfectAlexanderStage.Flat(TeaConstants.Geometry.OnCompass(bearing, P4Geometry.CloneRadius))) > 0.1f));
            return new Seen(alexanders.Count, fight.Alexander.Enemy?.Targetable ?? false, Scenario.Presses!.Provokes.Count(provoke => provoke.ByHuman), left, alpha, beta);
        }

        private int Markers() => fake.Timeline.Rows.Count(row => row["kind"] is "ac" or "ac_self" && row["id"] == "0x22");

        public void Dispose() => game.Dispose();
    }
}
