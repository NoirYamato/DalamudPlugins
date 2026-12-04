using System;
using System.Collections.Generic;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

// The phase from Perfect Alexander turning targetable to his fall, which the timeline brings: no health is played. It
// plays in parts (TeaP4PerfectAlexanderParts), each on its own clock from its start: a player's run plays them all, and a
// headless run can start at a later one. A mistake kills by the fight's own rule, with the reason.
//
// His auto-attacks are not played.
//
// What a later start finds in place, the party's spots among it, the strat's own Run puts there through the piece. One
// strat instance plays every run, ticked with the scenario.
public sealed class TeaP4PerfectAlexanderScenario : IScenario
{
    public string Name => "Perfect Alexander";
    public IPhase Phase => TeaZone.P4;
    public float BgmSecondsAtStart => MathF.Max(0f,
        TeaP4PerfectAlexanderParts.FightClock(TeaP4PerfectAlexanderParts.From(settingsWindow.Overrides).First) - TeaP4PerfectAlexanderParts.FightClock(FinalWord));

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TeaP4PerfectAlexanderSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new TeaP4PerfectAlexanderLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private TeaP4PerfectAlexanderState state = null!;
    private TeaP4PerfectAlexander fight = null!;
    private TeaPresses? presses;
    private IScenarioAi<TeaP4PerfectAlexanderState>? ai;

    internal TeaP4PerfectAlexanderState? State => state;
    internal TeaP4PerfectAlexander? Fight => fight;
    internal TeaPresses? Presses => presses;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        presses?.Dispose();
        presses = new TeaPresses(world);
        fight = new TeaP4PerfectAlexander(world, presses);
        state = new TeaP4PerfectAlexanderState(world.Rng, world.Party, settingsWindow.Overrides) { Fight = fight };
        var parts = state.Parts;
        DiagnosticLog.Info($"[TeaP4PerfectAlexander] Parts {parts.First} to {parts.Last}.");

        // Before the strat's Run, which reads where he stands.
        fight.Spawn(targetable: parts.First != FinalWord);
        world.Events.Add(0f, fight.EnigmaCodex);
        ai = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<TeaP4PerfectAlexanderState>)AiStrats[idx] : null;
        ai?.Run(state, world);

        if (parts.First != FinalWord) world.Events.Add(P4Duration.TakeTargetsAt, () => fight.TakeTarget(TargetAtAStartOf(parts.First)));
        if (parts.Plays(FinalWord)) TheFinalWordIntoOpticalSight(parts.Start(FinalWord));
        if (parts.Plays(Alpha)) FateCalibrationAlphaIntoTheFirstBusters(parts.Start(Alpha));
        if (parts.Plays(Beta)) FateCalibrationBetaIntoTheReturn(parts.Start(Beta));
        if (parts.Plays(Judgment)) TheBustersAndBothJudgments(parts.Start(Judgment));
        if (parts.Plays(Prison)) TemporalPrisonIntoTheKill(parts.Start(Prison));
    }

    public void Tick(float delta, float elapsed)
    {
        fight?.Tick();
        ai?.Tick(state, world, delta);
    }

    // Whom he holds as a part begins: no enmity is played, so the seat the last Provoke before it gave him.
    private static PartyRole TargetAtAStartOf(TeaP4PerfectAlexanderPart part) => part switch
    {
        Alpha => PartyRole.MainTank,
        _ => PartyRole.OffTank,
    };

    private void TheFinalWordIntoOpticalSight(float start)
    {
    }

    private void FateCalibrationAlphaIntoTheFirstBusters(float start)
    {
    }

    private void FateCalibrationBetaIntoTheReturn(float start)
    {
    }

    private void TheBustersAndBothJudgments(float start)
    {
    }

    private void TemporalPrisonIntoTheKill(float start)
    {
    }
}
