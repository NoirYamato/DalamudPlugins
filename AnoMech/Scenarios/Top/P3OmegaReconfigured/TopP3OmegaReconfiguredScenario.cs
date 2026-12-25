using System.Collections.Generic;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top.P3HelloWorld;
using AnoMech.Scenarios.Top.P3Intermission;
using AnoMech.Scenarios.Top.P3Monitors;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top.P3OmegaReconfigured;

// The whole phase: the intermission, Hello World and the Monitors, each played by its own scenario on its own clock and
// rolled from a fork of its own, so a later start rolls as a whole run does. In a whole run Hello World takes on the
// intermission's Omega and the Monitors Hello World's, whose Critical Error they open with; a later start spawns its own,
// as the part's own scenario does.
public sealed class TopP3OmegaReconfiguredScenario : IScenario, IStartsFromAPart
{
    public string Name => "Omega Reconfigured";
    public IPhase Phase => TopZone.P3;

    // P2's track plays on over the intermission's first seconds.
    private static readonly PhaseMusic Music = new(TopP3Constants.Bgm, 12.25f, PhaseMusic.ClientsDelay);
    private const float P2sTrackAtTheStart = 137.2f;

    public float BgmSecondsAtStart => Music.SecondsIn(StartsAt);

    public void RunInstanceEvents(SimWorld instanceWorld) => Music.Play(instanceWorld, StartsAt, BgmId.TopP2, P2sTrackAtTheStart);

    private float StartsAt => TopP3OmegaReconfiguredParts.FightClock(TopP3OmegaReconfiguredParts.From(settingsWindow.Overrides).First);

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly TopP3OmegaReconfiguredSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP3OmegaReconfiguredLpduAi()];

    private TopP3IntermissionScenario? intermission;
    private TopP3HelloWorldScenario? helloWorld;
    private TopP3MonitorsScenario? monitors;

    public void Run(SimWorld world, int? selectedAi)
    {
        var overrides = settingsWindow.Overrides;
        var parts = TopP3OmegaReconfiguredParts.From(overrides);
        // Each part's own strat is its scenario's only one.
        int? strat = selectedAi is null ? null : 0;
        intermission = null;
        helloWorld = null;
        monitors = null;

        void PlayMonitors(SimEnemy? omegaFromHelloWorld)
        {
            helloWorld?.StopSwinging();
            monitors = new TopP3MonitorsScenario();
            monitors.Play(world, strat, overrides.Monitors, world.Rng.Fork("top-p3-monitors"), omegaFromHelloWorld);
        }

        void PlayHelloWorld(SimEnemy? omegaFromTheIntermission)
        {
            intermission?.HelpersLeave();
            helloWorld = new TopP3HelloWorldScenario();
            helloWorld.Play(world, strat, overrides.HelloWorld, world.Rng.Fork("top-p3-hello-world"), omegaFromTheIntermission);
            var hello = helloWorld;
            if (parts.Plays(TopP3OmegaReconfiguredPart.Monitors))
                world.Events.Add(parts.Start(TopP3OmegaReconfiguredPart.Monitors) - parts.Start(TopP3OmegaReconfiguredPart.HelloWorld),
                    () => PlayMonitors(hello.Omega));
        }

        switch (parts.First)
        {
            case TopP3OmegaReconfiguredPart.Intermission:
                intermission = new TopP3IntermissionScenario();
                intermission.Play(world, strat, overrides.Intermission, world.Rng.Fork("top-p3-intermission"));
                var before = intermission;
                world.Events.Add(0f, () => TopFightSoFar.After(world, TopFightSoFar.Omega)
                    .Show([before.Omega, .. before.P2sOmegas], spent: before.P2sOmegas));
                if (parts.Plays(TopP3OmegaReconfiguredPart.HelloWorld))
                    world.Events.Add(parts.Start(TopP3OmegaReconfiguredPart.HelloWorld), () => PlayHelloWorld(before.Omega));
                break;
            case TopP3OmegaReconfiguredPart.HelloWorld:
                PlayHelloWorld(null);
                break;
            default:
                PlayMonitors(null);
                break;
        }
    }

    public void Tick(float delta, float elapsed)
    {
        intermission?.Tick(delta, elapsed);
        helloWorld?.Tick(delta, elapsed);
        monitors?.Tick(delta, elapsed);
    }
}
