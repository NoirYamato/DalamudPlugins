using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top;

namespace AnoMech.Tests;

// Runs one after another on one fake game with PracticeLoop watching, for what spans runs: the streak, Auto-restart,
// Retry, Drill and the seat rotation. Every run plays `timeline` on a stand-in scenario; Started holds each run's seed,
// the seat it gave the player and the strat and waymarks it was started with, in start order. The stand-in plays TOP P6
// unless a test gives it another phase.
internal sealed class PracticeRun : IDisposable
{
    public FakeGame Fake { get; }
    public Game Game { get; }
    public PracticeLoop Practice { get; }
    public ChatLog Chat { get; }
    public TimelineScenario Scenario { get; }
    public List<(int Seed, PartyRole Seat, int? Strat, int Waymark)> Started { get; } = [];

    public PracticeRun(Action<SimWorld> timeline, object? overrides = null, JobId job = JobId.Warrior,
        Func<IReadOnlyList<string>>? conflicts = null, IPhase? phase = null, StartFromPick? startFrom = null)
    {
        Fake = FakeGame.Install();
        Fake.BattleCharas.Player.ClassJob = (byte)job;
        Game? game = null;
        DalamudServices.Install(nameof(Plugin.Log), TraceLog.Create(() => game?.World.Events.Elapsed ?? 0f));
        DalamudServices.Install(nameof(Plugin.Config), new Configuration { BotRotations = false });
        Chat = ChatLog.Create();
        DalamudServices.Install(nameof(Plugin.ChatGui), Chat);
        Game = game = new Game();
        DalamudServices.Install(nameof(Plugin.Game), Game);
        Practice = new PracticeLoop(Game);
        DalamudServices.Install(nameof(Plugin.Practice), Practice);
        Game.RunStarted += (p, _) => Started.Add((Game.World.Rng.Seed, Game.World.Party.PlayerRole, p.SelectedAi, p.SelectedWaymark));
        Scenario = startFrom is null
            ? new TimelineScenario(phase ?? TopZone.P6, timeline, overrides: overrides, conflicts: conflicts)
            : new TimelineScenarioInParts(phase ?? TopZone.P6, timeline, overrides, startFrom);
    }

    // A local run of the stand-in, every seat filled. No seat leaves the player's to their job, no seed draws a fresh one.
    public RunScenarioParams Params(PartyRole? seat = null, int? seed = null, int? strat = null, int waymark = 0)
        => new(Scenario, new LocalPartyProvider { RoleOverride = seat }, strat, waymark, seed);

    // A Start from inside the zone: the zone-in first, then the run on its own.
    public void StartInZone(RunScenarioParams p)
    {
        Game.ZoneIn(Scenario.Phase.Zone, SessionMode.Local);
        Game.StartScenario(p);
    }

    // Frames in Plugin.OnFrameworkUpdate's order until `done`.
    public void Until(Func<bool> done, float maxSeconds = 120f)
    {
        for (var elapsed = 0f; !done(); elapsed += ScenarioRun.FrameSeconds)
        {
            if (elapsed > maxSeconds) Assert.Fail($"still waiting after {maxSeconds} s; runs started: {Started.Count}");
            Frame();
        }
    }

    // `seconds` of frames, whatever happens in them.
    public void For(float seconds)
    {
        for (var elapsed = 0f; elapsed < seconds; elapsed += ScenarioRun.FrameSeconds) Frame();
    }

    private void Frame() => Fake.Frame(ScenarioRun.FrameSeconds, delta =>
    {
        Game.Tick(delta);
        Practice.Rolls.Tick(delta);
    });

    public void Dispose() => Game.Dispose();

    // Nothing happens but an event at 1s: the run finishes clean about a second later.
    public static void Clean(SimWorld world) => world.Events.Add(1f, () => { });

    // The player dies at 1s; the run freezes 5s later.
    public static void PlayerDies(SimWorld world)
        => world.Events.Add(1f, () => world.Party.Player?.Die(SimCharacterDeathExtensions.Environment, "a test death"));

    // A mechanic fails at 1s with nobody dead and no freeze: the run plays on and ends failed about a second later.
    public static void MechanicFails(SimWorld world) => world.Events.Add(1f, () => world.Fail("a test failure"));
}
