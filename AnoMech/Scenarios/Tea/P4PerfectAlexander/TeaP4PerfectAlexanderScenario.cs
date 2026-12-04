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
        fight.Clones.CrossOmens = state.CrossOmens;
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
        fight.TurnsTargetable(start + 2.0f);
        fight.TheFinalWord(start + 12.1f);
        // UNVERIFIED: 0.8 s after the bar ends, one source's; none closer.
        fight.March.DealTheFinalWord(start + 16.9f, state.FinalWord);
        fight.OrdainedMotionOrStillness(start + 19.1f, state.FirstOrder);
        fight.Ordained.Resolve(start + 23.1f, state.FirstOrder);
        // UNVERIFIED: the Ordained statuses 3.5 s after the first order resolves, one source's.
        fight.March.Ordain(start + 26.6f, state.FinalWord);
        fight.OrdainedMotionOrStillness(start + 29.3f, state.SecondOrder);
        fight.Ordained.Resolve(start + 33.3f, state.SecondOrder);
        // UNVERIFIED: each Optical Sight's markers 5.1 s before its Reprobation, one source's; and whether the first bar
        // starts with its markers or 0.1 s after them, as the second does.
        fight.OpticalSight.Mark(start + 40.5f, state.FirstOpticalSight, state.StackOrder);
        fight.OpticalSightBar(start + 40.5f, state.FirstOpticalSight);
        fight.OpticalSight.Reprobation(start + 45.6f, state.FirstOpticalSight);
        fight.OpticalSight.Mark(start + 46.6f, state.SecondOpticalSight, state.StackOrder);
        fight.OpticalSightBar(start + 46.7f, state.SecondOpticalSight);
        fight.OpticalSight.Reprobation(start + 51.7f, state.SecondOpticalSight);
        if (!state.Parts.Plays(Alpha)) fight.EndsHere(start + 57.6f);
    }

    private void FateCalibrationAlphaIntoTheFirstBusters(float start)
    {
        fight.FateProjectionAlpha(start + 2.0f);
        // UNVERIFIED: the projections show 1.2 s after their tethers, one source's "about 1.2 s".
        fight.Projections.Project(start + 8.2f, start + 9.4f, state.AlphaOrder);
        fight.DealTheAlphaPlaints(start + 8.2f, state.AlphaOrder, judgedAt: start + 42.2f);
        fight.FateCalibrationAlpha(start + 10.2f);
        fight.Clones.Spawn(start + 10.2f, P4Geometry.AlphaCloneBearings);
        fight.Clones.TellTheFirstOrder(start + 15.3f);
        fight.Projections.ShowTheFirstOrder(start + 16.2f, state.AlphaFirst);
        fight.Projections.ShowTheDefamation(start + 22.1f);
        fight.Projections.ShowTheSharedSentence(start + 22.8f);
        fight.Projections.ShowTheAggravatedAssaults(start + 23.3f);
        fight.Clones.TheSafeOneTells(start + 23.3f, state.SafeClone);
        fight.Projections.ShowTheSecondOrder(start + 25.1f, state.AlphaSecond, state.SafeClone);
        fight.Clones.ShowTheirCrosses(start + 25.3f, start + 25.9f, start + 26.4f, state.SafeClone);
        fight.WarpsOut(start + 35.0f);
        fight.OrdainedAlpha(start + 39.2f, state.AlphaFirst);
        fight.ThePlaints(start + 42.2f);
        fight.OrdainedAlpha(start + 43.2f, state.AlphaSecond);
        fight.Clones.FireTheirCrosses(start + 43.2f, start + 43.7f, start + 44.3f, state.SafeClone);
        // UNVERIFIED: the sources say only that the projections and the clones leave after the last cross.
        fight.Projections.Leave(start + 45.3f);
        fight.Clones.Leave(start + 45.3f);
        fight.WarpsIn(start + 48.2f);
        fight.Busters.CapitalPunishment(start + 54.4f);
        fight.Busters.Punishment(start + 61.6f);
        if (!state.Parts.Plays(Beta)) fight.EndsHere(start + 74.7f);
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
