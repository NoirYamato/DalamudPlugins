using System;
using System.Collections.Generic;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

// The phase from Temporal Stasis, cast as Brute Justice and Cruise Chaser have fallen, to Alexander Prime's fall, which
// the timeline brings: no health is played. It plays in parts (TeaP3AlexanderPrimeParts), each on its own clock from its
// start: a player's run plays every built part, and a headless run can start at a later one. Temporal Stasis with the
// first Chastening Heat, and Inception with the second, are built, so a run ends as the second Heat's last spear has gone
// out, 92.42 s into Inception, where Wormhole Formation will be cast. A mistake kills by the fight's own rule, with the
// reason.
//
// What a later start finds in place, the party's spots among it, the strat's own Run puts there through the piece. One
// strat instance plays every run, ticked with the scenario.
public sealed class TeaP3AlexanderPrimeScenario : IScenario
{
    // The phase's own track starts at the thaw: a later start plays it from where the fight's clock stands then.
    private const float TheThawOnTheFightsClock = 8.0f + P3Duration.FrozenFor;

    public string Name => "Alexander Prime";
    public IPhase Phase => TeaZone.P3;
    public float BgmSecondsAtStart
        => MathF.Max(0f, TeaP3AlexanderPrimeParts.FightClock(TeaP3AlexanderPrimeParts.From(settingsWindow.Overrides).First) - TheThawOnTheFightsClock);

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TeaP3AlexanderPrimeSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new TeaP3AlexanderPrimeLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private SimWorld world = null!;
    private TeaP3AlexanderPrimeState state = null!;
    private TeaP3AlexanderPrime fight = null!;
    private TeaPresses? presses;
    private IScenarioAi<TeaP3AlexanderPrimeState>? ai;

    internal TeaP3AlexanderPrimeState? State => state;
    internal TeaP3AlexanderPrime? Fight => fight;
    internal TeaPresses? Presses => presses;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        presses?.Dispose();
        presses = new TeaPresses(world);
        fight = new TeaP3AlexanderPrime(world, presses);
        state = new TeaP3AlexanderPrimeState(world.Rng, world.Party, settingsWindow.Overrides) { Fight = fight };
        fight.HeStandsNorthForInception = state.HeStandsNorthForInception;
        var parts = state.Parts;
        DiagnosticLog.Info($"[TeaP3AlexanderPrime] Parts {parts.First} to {parts.Last}.");

        // Before the strat's Run, which reads where he stands.
        fight.Spawn(fromTheStasis: parts.First == Stasis, theRobotsToCome: parts.First <= Inception);
        ai = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<TeaP3AlexanderPrimeState>)AiStrats[idx] : null;
        ai?.Run(state, world);

        if (parts.First != Stasis) world.Events.Add(P3Duration.TakeTargetsAt, () => fight.TakeTarget(PartyRole.MainTank));
        if (parts.Plays(Stasis)) TemporalStasisIntoTheFirstHeat(parts.Start(Stasis));
        if (parts.Plays(Inception)) InceptionIntoTheSecondHeat(parts.Start(Inception));
    }

    public void Tick(float delta, float elapsed)
    {
        fight?.Tick();
        ai?.Tick(state, world, delta);
    }

    private void TemporalStasisIntoTheFirstHeat(float start)
    {
        fight.BeforeTheStasis(start);
        // UNVERIFIED: the futures come out before his bar, and the robots show 2 s into it.
        fight.Stasis.Deal(start + 1.7f, state.StasisDebuffs, judgedAt: start + 13.1f);
        fight.TemporalStasis(start + 2.0f);
        fight.TheRobotsShow(start + 4.0f, state.BruteJusticeWest);
        fight.Stasis.Freeze(start + 10.0f, P3Duration.FrozenFor);
        fight.Stasis.Judge(start + 13.1f);
        fight.Stasis.AlphaSword(start + 15.1f);
        fight.Stasis.Flarethrower(start + 15.2f);
        fight.Stasis.AlphaSword(start + 16.1f);
        fight.Stasis.AlphaSword(start + 17.2f);
        fight.Stasis.Flarethrower(start + 17.4f);
        // UNVERIFIED: when the robots leave and he warps out, between the last cone and the thaw.
        fight.TheRobotsLeave(start + 19.0f);
        fight.WarpsOut(start + 19.0f);
        fight.AutoAttacks.WaitForHisFirstAction();
        fight.WarpsIn(start + 21.25f, PartyRole.MainTank);
        fight.Busters.ChasteningHeat(start + 26.46f);
        fight.Busters.DivineSpear(start + 34.62f);
        fight.Busters.DivineSpear(start + 36.71f);
        fight.Busters.DivineSpear(start + 38.81f);
        if (state.Parts.Plays(Inception)) return;
        fight.InceptionFormation(start + 44.03f);
        fight.EndsHere(start + 49.0f);
    }

    private void InceptionIntoTheSecondHeat(float start)
    {
        fight.InceptionFormation(start + 2.0f);
        fight.WarpsOut(start + 8.98f);
        fight.InceptionLayout(start + 11.22f);
        fight.ShanoaShows(start + 11.39f);
        fight.CruiseChasersInception(start + 12.46f);
        fight.Plasmaspheres.Show(start + 13.41f, state.OrbHolders);
        fight.Plasmaspheres.Tether(start + 13.67f);
        fight.JudgmentCrystal(start + 17.46f);
        fight.Plasmaspheres.Home(start + 19.27f);
        fight.Plasmaspheres.Untether(start + 20.11f);
        fight.TrueHeart.Mark(start + 21.18f, state.CrystalHolders);
        fight.Plasmaspheres.Shrink(start + 21.18f, 0);
        fight.Plasmaspheres.Shrink(start + 23.17f, 1);
        fight.Plasmaspheres.Shrink(start + 25.17f, 2);
        fight.TrueHeart.Drop(start + 26.23f);
        fight.UndyingAffection(start + 26.23f);
        fight.TrueHeart.Show(start + 26.88f);
        fight.TrueHeart.Lay(start + 27.08f);
        fight.Plasmaspheres.Shrink(start + 27.17f, 3);
        fight.TrueHeart.SetOffThoseTouching(start + 27.94f);
        fight.TrueHeart.Walk(start + 31.77f);
        fight.TrueHeart.SetOffThoseByHim(start + 32.22f);
        fight.Plasmaspheres.BurstTheRest(start + 32.32f);
        fight.Inception.Flarethrower(start + 37.59f);
        fight.Inception.Flarethrower(start + 39.61f);
        fight.Inception.Flarethrower(start + 41.63f);
        fight.Inception.Deal(start + 44.06f, state.RestrainingOrderTank, state.RestrainingOrderDps, state.SharedSentence, state.AggravatedAssaults,
            judgedAt: start + 57.15f);
        fight.InceptionsBar(start + 44.13f);
        fight.CruiseChaserLeaves(start + 45.08f);
        var sacrament = P3Geometry.SacramentSpot(state.SacramentSpot);
        fight.TrueHeart.Fly(start + 49.77f, sacrament);
        fight.TrueHeart.SetOffThoseByHim(start + 49.87f, sacrament);
        fight.TakesHisSacramentSpot(start + 53.17f, sacrament);
        fight.TrueHeart.Gift(start + 53.17f);
        fight.CruiseChaserShowsInTheMiddle(start + 55.17f);
        fight.ShowsOnHisSacramentSpot(start + 56.33f);
        fight.Inception.TheFuturesComeOff(start + 57.04f);
        fight.Inception.Judge(start + 57.15f);
        fight.Inception.Sacrament(start + 57.45f);
        fight.LeavesHisSacramentSpot(start + 59.59f);
        fight.Inception.SuperJump(start + 62.50f);
        fight.Inception.AlphaSword(start + 63.46f);
        fight.Inception.AlphaSword(start + 64.53f);
        fight.Inception.AlphaSword(start + 65.60f);
        fight.CruiseChaserLeaves(start + 66.69f);
        fight.ShowsAgainInTheMiddle(start + 68.67f);
        fight.BruteJusticeGoes(start + 68.75f);
        fight.Busters.ChasteningHeat(start + 73.89f);
        fight.Busters.DivineSpear(start + 84.05f);
        fight.Busters.DivineSpear(start + 86.15f);
        fight.Busters.DivineSpear(start + 88.25f);
        if (!state.Parts.Plays(Wormhole)) fight.EndsHere(start + 92.42f);
    }
}
