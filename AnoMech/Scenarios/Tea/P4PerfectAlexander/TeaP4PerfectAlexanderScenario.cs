using System;
using System.Collections.Generic;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;
using static AnoMech.Scenarios.Tea.TeaP4Constants;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

// The phase from Perfect Alexander turning targetable to the end of his enrage, Temporal Prison: no health is played, so
// he never falls. It plays in parts (TeaP4PerfectAlexanderParts), each on its own clock from its start: a player's run
// plays every built part, and a headless run can start at a later one.
// A mistake kills by the fight's own rule, with the reason.
//
// His auto-attacks are not played.
//
// What a later start finds in place, the party's spots among it, the strat's own Run puts there through the piece. One
// strat instance plays every run, ticked with the scenario.
public sealed class TeaP4PerfectAlexanderScenario : IScenario, IStartsFromAPart
{
    public string Name => "Perfect Alexander";
    public IPhase Phase => TeaZone.P4;
    public float BgmSecondsAtStart => MathF.Max(0f,
        TeaP4PerfectAlexanderParts.FightClock(TeaP4PerfectAlexanderParts.From(settingsWindow.Overrides).First) - TeaP4PerfectAlexanderParts.FightClock(FinalWord));

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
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
        if (parts.First == FinalWord)
            new FightSoFar(world, TeaP1Constants.P1BNpcBaseId.LivingLiquid) { Fallen = [TeaP3Constants.P3ActorId.AlexanderPrimeBase] }
                .Show([fight.Alexander.Enemy]);
        if (parts.First == Beta) fight.Clones.SpawnHidden(P4Geometry.AlphaCloneBearings);
        // Alpha's Calibration leaves slots 4 and 5 off the thaw's states.
        if (parts.First > Alpha) fight.SetsTheFloor(0f, P4MapEffect.AfterACalibration);
        // And the second Judgment leaves slot 6 turned through the prison.
        if (parts.First > Judgment) fight.SetsTheFloor(0f, [P4MapEffect.AheadOfTheSecondJudgment]);
        world.Events.Add(0f, fight.EnigmaCodex);
        ai = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<TeaP4PerfectAlexanderState>)AiStrats[idx] : null;
        ai?.Run(state, world);

        if (parts.First != FinalWord) world.Events.Add(P4Duration.TakeTargetsAt, () => fight.TakeTarget(TargetAtAStartOf(parts.First)));
        if (parts.Plays(FinalWord)) TheFinalWordIntoOpticalSight(parts.Start(FinalWord));
        if (parts.Plays(Alpha)) FateCalibrationAlphaIntoTheFirstBusters(parts.Start(Alpha));
        if (parts.Plays(Beta)) FateCalibrationBetaIntoTheReturn(parts.Start(Beta));
        if (parts.Plays(Judgment)) TheBustersAndBothJudgments(parts.Start(Judgment));
        if (parts.Plays(Prison)) TemporalPrisonIntoTheEnrage(parts.Start(Prison));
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
        // The fight speaks it 1.65 s before the run opens, so it comes as the run opens.
        fight.Says(start + 0.1f, P4BattleTalkId.IAmAlexanderTheAssembled);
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
        // The next Fate Projection comes about 2.58 or 2.82 s after this, most often the later, here 2.82 (UNVERIFIED what
        // picks one); the next part runs on its own clock from it.
        fight.AheadOfAFateProjection(start + 58.02f);
        if (!state.Parts.Plays(Alpha)) fight.EndsHere(start + 58.84f);
    }

    private void FateCalibrationAlphaIntoTheFirstBusters(float start)
    {
        fight.Says(start + 1.91f, P4BattleTalkId.FutureSimulation);
        fight.FateProjectionAlpha(start + 2.0f);
        fight.SetsTheFloor(start + 8.08f, P4MapEffect.Calibrating);
        fight.Projections.Project(start + 8.12f, start + 8.12f, state.AlphaOrder);
        fight.DealTheAlphaPlaints(start + 8.12f, state.AlphaOrder, obloquyAt: start + 42.28f, solidarityAt: start + 42.82f,
            severityAt: start + 43.36f);
        fight.TakesModelState(start + 8.12f, P4ModelState.Calibrating);
        fight.Clones.Spawn(start + 8.17f, P4Geometry.AlphaCloneBearings);
        fight.FateCalibrationAlpha(start + 10.14f);
        fight.Projections.Walk(start + 11.17f, P4Geometry.AlphaHuddles, state.AlphaHuddleDeal);
        fight.Clones.TellTheFirstOrder(start + 15.23f, state.SafeClone);
        fight.Projections.ShowTheFirstOrder(start + 16.31f, state.AlphaFirst);
        fight.Projections.Walk(start + state.AlphaToTheRingAt, P4Geometry.AlphaRing, state.AlphaRingDeal);
        fight.Projections.ShowTheDefamation(start + 22.26f);
        fight.Projections.ShowTheSharedSentence(start + 22.80f);
        fight.Projections.ShowTheAggravatedAssaults(start + 23.34f);
        fight.Projections.Walk(start + 23.34f, P4Geometry.AlphaHuddles, state.AlphaRehuddleDeal);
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
        fight.OrdainedAlpha(start + 39.25f, state.AlphaFirst, P4Geometry.FirstOrdersClone(state.SafeClone));
        fight.ThePlaints(start + 42.28f);
        fight.ThePlaints(start + 42.82f);
        fight.ThePlaints(start + 43.36f);
        fight.OrdainedAlpha(start + 43.36f, state.AlphaSecond, state.SafeClone);
        fight.Clones.FireTheirCrosses(start + 43.36f, start + 43.90f, start + 44.43f, state.SafeClone);
        fight.Clones.WarpOut(start + 48.46f);
        fight.WarpsIn(start + 49.35f, P4Duration.NoAutoAttackUntilPunishment);
        fight.Busters.CapitalPunishment(start + 54.63f);
        fight.Busters.Punishment(start + 61.83f);
        // The next Fate Projection comes about 2.58 or 2.82 s after this, most often the later, here 2.82 (UNVERIFIED what
        // picks one); the next part runs on its own clock from it.
        fight.AheadOfAFateProjection(start + 74.14f);
        if (!state.Parts.Plays(Beta)) fight.EndsHere(start + 74.96f);
    }

    private void FateCalibrationBetaIntoTheReturn(float start)
    {
        fight.FateProjectionBeta(start + 2.0f);
        fight.SetsTheFloor(start + 8.08f, P4MapEffect.Calibrating);
        fight.Projections.Project(start + 8.12f, start + 8.12f, state.BetaOrder);
        fight.TakesModelState(start + 8.12f, P4ModelState.Calibrating);
        fight.Clones.WarpIn(start + 8.17f);
        fight.FateCalibrationBeta(start + 10.13f);
        fight.Projections.Walk(start + 11.17f, P4Geometry.BetaHuddle, state.BetaHuddleDeal);
        fight.Projections.WalkToTheirFutures(start + 15.19f, state.BetaRoles, P4Geometry.BetaMirror(state.NorthClone));
        fight.Projections.TetherFutures(start + 20.16f, state.BetaRoles);
        fight.Projections.Colour(start + 20.16f, state.BetaRoles);
        fight.Projections.WalkTheFutures(start + 20.20f, state.BetaRoles, P4Geometry.BetaMirror(state.NorthClone));
        // UNVERIFIED: the dark long's projection shows its resolve 22.02 to 22.41 s into the part and leaves
        // 32.36 to 32.88 s in, where every other show keeps its time within 0.05 s and every other leaving within 0.22 s.
        fight.Projections.ShowDarkResolve(start + 22.40f, TeaP4BetaRole.DarkLong, state.BetaRoles);
        fight.Projections.ShowDarkResolve(start + 23.25f, TeaP4BetaRole.DarkShort, state.BetaRoles);
        fight.Projections.ShowLightResolve(start + 23.30f, state.BetaRoles);
        fight.Projections.ShowSharedSentence(start + 24.37f, state.BetaRoles);
        fight.Clones.ShowJJumps(start + 25.27f, state.NorthClone);
        fight.Clones.ShowOpticalSight(start + 30.77f, state.NorthClone, state.BetaOpticalSight);
        fight.Projections.TheBeaconsStepIn(start + 32.25f, state.BetaRoles);
        fight.Projections.ShowReprobation(start + 32.87f, state.BetaOpticalSight, state.BetaRoles);
        fight.Projections.Leave(start + 32.87f, state.BetaRoles, [TeaP4BetaRole.DarkLong]);
        fight.Projections.Leave(start + 33.69f, state.BetaRoles, [TeaP4BetaRole.LightLong, TeaP4BetaRole.LightShort, TeaP4BetaRole.DarkShort]);
        fight.Projections.Leave(start + 34.91f, state.BetaRoles, [TeaP4BetaRole.LightSharedSentence]);
        fight.Projections.Leave(start + 36.14f, state.BetaRoles, [TeaP4BetaRole.DarkNothing]);
        fight.Clones.ShowRadiantSacrament(start + 36.32f, state.RadiantJumper);
        fight.Clones.WarpOut(start + 41.33f);
        fight.Projections.Leave(start + 42.93f, state.BetaRoles, [TeaP4BetaRole.LightBeacon, TeaP4BetaRole.DarkBeacon]);
        fight.Clones.ReturnToTheirBearings(start + 45.13f);
        fight.Clones.WarpIn(start + 45.26f);
        fight.SetsTheFloor(start + 46.25f, P4MapEffect.AfterACalibration);
        fight.TakesModelState(start + 46.29f, P4ModelState.Standing);
        fight.WarpsOut(start + 48.22f);
        fight.March.Ordain(start + 50.19f, TeaP4PerfectAlexander.BetaMarch(state.BetaRoles));
        fight.BetaPlaints(start + 50.19f, offAt: start + 57.21f, judgedAt: start + 57.30f, state.BetaRoles);
        fight.ThePlaints(start + 57.30f);
        fight.Clones.JJumps(start + 58.29f, state.NorthClone);
        fight.Clones.OpticalSightVisual(start + 62.31f, state.NorthClone, state.BetaOpticalSight);
        fight.BetaReprobation(start + 64.41f, state.BetaOpticalSight, state.BetaRoles);
        fight.Clones.RadiantSacrament(start + 69.31f, state.RadiantJumper);
        fight.Clones.WarpOut(start + 73.32f);
        fight.WarpsIn(start + 74.31f, P4Duration.FirstAutoAttackAfterBetasWarpIn);
        if (!state.Parts.Plays(Judgment)) fight.EndsHere(start + 75.0f);
    }

    // Read on the user's one clear: each Irresistible Grace bar starts 14.19 s after its Almighty Judgment's.
    private void TheBustersAndBothJudgments(float start)
    {
        fight.Busters.CapitalPunishment(start + 4.69f);
        fight.Busters.Punishment(start + 11.89f);
        fight.Judgment.AlmightyJudgment(start + 24.06f, state.FirstWaves[0]);
        fight.Judgment.IrresistibleGrace(start + 24.06f + P4Duration.GraceAfterAJudgment, state.GraceOrder);
        fight.Busters.CapitalPunishment(start + 50.38f);
        fight.Busters.Punishment(start + 57.58f);
        fight.Judgment.TheFloorAheadOfTheSecondJudgment(start + 69.25f);
        fight.Judgment.AlmightyJudgment(start + 69.83f, state.FirstWaves[1]);
        fight.Judgment.IrresistibleGrace(start + 69.83f + P4Duration.GraceAfterAJudgment, state.GraceOrder);
        fight.AheadOfAFateProjection(start + 96.20f);
        if (!state.Parts.Plays(Prison)) fight.EndsHere(start + 96.79f);
    }

    // The enrage to its end: the run ends with everyone jailed, as long after the last jail as the fight takes to call the
    // wipe.
    private void TemporalPrisonIntoTheEnrage(float start)
    {
        fight.Says(start + 1.91f, P4BattleTalkId.TemporalPrison);
        fight.Prison.TemporalInterference(start + 2.0f);
        fight.Prison.JailsReady(start + 7.01f);
        fight.TakesModelState(start + 8.13f, P4ModelState.Calibrating);
        fight.Prison.TemporalPrison(start + 10.14f);
        fight.EndsHere(start + 65.5f);
    }
}
