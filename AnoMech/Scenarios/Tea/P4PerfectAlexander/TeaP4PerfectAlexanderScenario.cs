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
        fight.March.DealTheFinalWord(start + 16.9f, state.FinalWord);
        fight.OrdainedMotionOrStillness(start + 19.29f, state.FirstOrder);
        fight.Ordained.Resolve(start + 23.27f, state.FirstOrder);
        fight.March.Ordain(start + 26.85f, state.FinalWord);
        fight.OrdainedMotionOrStillness(start + 30.46f, state.SecondOrder);
        fight.Ordained.Resolve(start + 34.42f, state.SecondOrder);
        fight.OpticalSight.Mark(start + 41.6f, state.FirstOpticalSight, state.StackOrder);
        fight.OpticalSightBar(start + 41.6f, state.FirstOpticalSight);
        fight.OpticalSight.Reprobation(start + 46.7f, state.FirstOpticalSight);
        fight.OpticalSight.Mark(start + 47.77f, state.SecondOpticalSight, state.StackOrder);
        fight.OpticalSightBar(start + 47.77f, state.SecondOpticalSight);
        fight.OpticalSight.Reprobation(start + 52.87f, state.SecondOpticalSight);
        fight.AheadOfAFateProjection(start + 58.02f);
        if (!state.Parts.Plays(Alpha)) fight.EndsHere(start + 58.84f);
    }

    private void FateCalibrationAlphaIntoTheFirstBusters(float start)
    {
        fight.FateProjectionAlpha(start + 2.0f);
        fight.SetsTheFloor(start + 8.08f, P4MapEffect.Calibrating);
        fight.Projections.Project(start + 8.12f, start + 8.12f, state.AlphaOrder);
        fight.DealTheAlphaPlaints(start + 8.12f, state.AlphaOrder, obloquyAt: start + 42.28f, solidarityAt: start + 42.82f,
            severityAt: start + 43.36f);
        fight.TakesModelState(start + 8.12f, P4ModelState.Calibrating);
        fight.Clones.Spawn(start + 8.17f, P4Geometry.AlphaCloneBearings);
        fight.FateCalibrationAlpha(start + 10.14f);
        fight.Clones.TellTheFirstOrder(start + 15.23f);
        fight.Projections.ShowTheFirstOrder(start + 16.31f, state.AlphaFirst);
        fight.Projections.ShowTheDefamation(start + 22.26f);
        fight.Projections.ShowTheSharedSentence(start + 22.80f);
        fight.Projections.ShowTheAggravatedAssaults(start + 23.34f);
        fight.Clones.TheSafeOneTells(start + 23.34f, state.SafeClone);
        fight.Projections.ShowTheSecondOrder(start + 25.12f, state.AlphaSecond);
        fight.Clones.ShowTheirCrosses(start + 25.35f, start + 25.89f, start + 26.42f, state.SafeClone);
        fight.Clones.WarpOut(start + 30.45f);
        fight.Clones.WarpIn(start + 32.24f);
        fight.SetsTheFloor(start + 33.22f, P4MapEffect.AfterACalibration);
        fight.TakesModelState(start + 33.27f, P4ModelState.Standing);
        fight.Projections.TheSharedSentenceLeaves(start + 33.37f);
        fight.Projections.TheAssaultsLeave(start + 33.76f);
        fight.WarpsOut(start + 35.19f);
        fight.Projections.TheRestLeave(start + 35.43f);
        fight.OrdainedAlpha(start + 39.25f, state.AlphaFirst, P4Geometry.FirstOrdersClone);
        fight.ThePlaints(start + 42.28f);
        fight.ThePlaints(start + 42.82f);
        fight.ThePlaints(start + 43.36f);
        fight.OrdainedAlpha(start + 43.36f, state.AlphaSecond, state.SafeClone);
        fight.Clones.FireTheirCrosses(start + 43.36f, start + 43.90f, start + 44.43f, state.SafeClone);
        fight.Clones.WarpOut(start + 48.46f);
        fight.WarpsIn(start + 49.35f);
        fight.Busters.CapitalPunishment(start + 54.63f);
        fight.Busters.Punishment(start + 61.83f);
        fight.AheadOfAFateProjection(start + 74.14f);
        if (!state.Parts.Plays(Beta)) fight.EndsHere(start + 74.96f);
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
