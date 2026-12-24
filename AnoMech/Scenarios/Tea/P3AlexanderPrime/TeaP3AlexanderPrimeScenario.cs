using System;
using System.Collections.Generic;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.TeaP3Constants;

namespace AnoMech.Scenarios.Tea.P3AlexanderPrime;

// The phase from Temporal Stasis, cast as Brute Justice and Cruise Chaser have fallen, to Divine Judgment's last blow
// after Alexander Prime's fall, which the timeline brings: no health is played. It plays in parts
// (TeaP3AlexanderPrimeParts), each on its own clock from its start: a player's run plays them all, and a headless run can
// start at a later one or end at an earlier one. Temporal Stasis with the first Chastening Heat, Inception with the
// second, Wormhole through the Enumerations, and Mega Holy through Summon Alexander's robots to Divine Judgment's last
// blow. A mistake kills by the fight's own rule, with the reason; Wormhole's are upstream's Wormhole's. Divine Judgment's
// own enrage is not played: he always falls before it.
//
// What a later start finds in place, the party's spots among it, the strat's own Run puts there through the piece. One
// strat instance plays every run, ticked with the scenario.
public sealed class TeaP3AlexanderPrimeScenario : IScenario, IStartsFromAPart
{
    // The phase's own track starts at the thaw: a later start plays it from where the fight's clock stands then.
    private const float TheThawOnTheFightsClock = 9.09f + P3Duration.FrozenFor;

    public string Name => "Alexander Prime";
    public IPhase Phase => TeaZone.P3;
    public float BgmSecondsAtStart
        => MathF.Max(0f, TeaP3AlexanderPrimeParts.FightClock(TeaP3AlexanderPrimeParts.From(settingsWindow.Overrides).First) - TheThawOnTheFightsClock);

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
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
        fight.Spawn(fromTheStasis: parts.First == Stasis);
        if (parts.First == Stasis)
        {
            SimEnemy?[] robots = [fight.BruteJustice.Enemy, fight.CruiseChaser.Enemy];
            new FightSoFar(world, TeaP1Constants.P1BNpcBaseId.LivingLiquid).Show([fight.Alexander.Enemy, .. robots], spent: robots);
        }
        fight.Wormhole.Deal(state.LimitCutNumbers, state.DeadNumbersHitsGoTo, state.WormholesMirrored);
        ai = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<TeaP3AlexanderPrimeState>)AiStrats[idx] : null;
        ai?.Run(state, world);

        if (parts.First != Stasis) world.Events.Add(P3Duration.TakeTargetsAt, () => fight.TakeTarget(TargetAtAStartOf(parts.First)));
        if (parts.First >= Wormhole) world.Events.Add(0f, fight.EnigmaCodex);
        if (parts.Plays(Stasis)) TemporalStasisIntoTheFirstHeat(parts.Start(Stasis));
        if (parts.Plays(Inception)) InceptionIntoTheSecondHeat(parts.Start(Inception));
        if (parts.Plays(Wormhole)) WormholeIntoTheEnumerations(parts.Start(Wormhole));
        if (parts.Plays(Judgment)) MegaHolyIntoDivineJudgment(parts.Start(Judgment));
    }

    public void OnActionResolved(ActionResolved resolved) => fight?.Wormhole.Heard(resolved);

    // As the last Provoke before the part left him: the second Chastening Heat is the off tank's.
    private static PartyRole TargetAtAStartOf(TeaP3AlexanderPrimePart part) => part >= Wormhole ? PartyRole.OffTank : PartyRole.MainTank;

    public void Tick(float delta, float elapsed)
    {
        fight?.Tick();
        ai?.Tick(state, world, delta);
    }

    private void TemporalStasisIntoTheFirstHeat(float start)
    {
        fight.BeforeTheStasis(start);
        fight.HeAnnouncesHimself(start + 0.1f);
        // UNVERIFIED: the futures come out before his bar, and the robots show 2 s into it.
        fight.Stasis.Deal(start + 1.7f, state.StasisDebuffs, judgedAt: start + 13.1f);
        fight.TemporalStasis(start + 2.0f);
        fight.TheRobotsShow(start + 4.0f, state.BruteJusticeWest);
        fight.Stasis.TheWeatherAndTheTrackTurn(start + 10.0f);
        fight.Stasis.Freeze(start + 11.09f, P3Duration.FrozenFor);
        fight.Stasis.Judge(start + 13.1f);
        fight.Stasis.AlphaSword(start + 15.1f);
        fight.Stasis.Flarethrower(start + 15.2f);
        fight.Stasis.AlphaSword(start + 16.1f);
        fight.Stasis.AlphaSword(start + 17.2f);
        fight.Stasis.Flarethrower(start + 17.4f);
        // UNVERIFIED: when the robots leave and he warps out, between the last cone and the thaw.
        fight.TheRobotsLeave(start + 19.0f);
        fight.WarpsOut(start + 19.0f);
        fight.WarpsIn(start + 21.25f, P3Duration.NoAutoAttackUntilHisFirstAction, PartyRole.MainTank);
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
        fight.ShanoaMeows(start + 31.95f, P3Yell.Meow);
        fight.TrueHeart.SetOffThoseByHim(start + 32.22f);
        fight.Plasmaspheres.BurstTheRest(start + 32.32f);
        fight.ShanoaMeows(start + 32.90f, P3Yell.MeowPurr);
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

    private void WormholeIntoTheEnumerations(float start)
    {
        var wormhole = fight.Wormhole;
        fight.WormholeFormation(start + 1.00f);
        fight.LeavesForWormhole(start + 8.07f);
        fight.WormholeLayout(start + 10.27f, state.BruteJusticeNorthWest);
        fight.TheRobotsTakeTheMainTank(start + 10.85f);
        fight.CruiseChasersLimitCut(start + 11.46f);
        fight.LinkUp(start + 13.47f);
        fight.CruiseChaserReadiesHisNumbers(start + 14.17f);
        fight.VoidOfRepentance(start + 16.47f);
        fight.CruiseChaserWarpsAwayForHisNumbers(start + 16.63f);
        wormhole.MarkTheNumbers(start + 17.25f);
        wormhole.ChakramsCome(start + 17.54f, state.BruteJusticeNorthWest, state.ChakramAims);
        wormhole.ChakramsPopIn(start + 18.26f);
        wormhole.EyeOfTheChakram(start + 19.39f);
        wormhole.WormholesLie(start + 20.33f, size: 0);
        wormhole.ChakramsTakeTheMainTank(start + 20.38f);
        wormhole.WormholesBeat(start + 21.30f, size: 0, beat: 1, mask: 0x2);
        fight.BruteJusticesSuperJump(start + 22.60f);
        wormhole.CruiseChaserWarpsBehind(start + 25.62f, number: 1);
        wormhole.SuperJumpOnTheFarthest(start + 26.70f);
        wormhole.CruiseChaserHits(start + 26.70f, number: 1);
        wormhole.ChakramsGo(start + 27.55f);
        wormhole.Sacrament(start + 27.61f);
        wormhole.CruiseChaserHits(start + 28.17f, number: 2);
        wormhole.AimTheRay(start + 28.79f);
        fight.BruteJusticesApocalypticRay(start + 29.11f);
        wormhole.RayHits(start + 29.74f);
        wormhole.CruiseChaserWarpsBehind(start + 29.85f, number: 3);
        wormhole.RayHits(start + 30.80f);
        wormhole.CruiseChaserHits(start + 30.93f, number: 3);
        wormhole.WormholesBeat(start + 31.18f, size: 0, beat: 4, mask: 0x8);
        wormhole.Repentance(start + 31.30f, TeaActions.Repentance1);
        wormhole.WormholesLie(start + 31.55f, size: 1);
        wormhole.RayHits(start + 31.87f);
        wormhole.WormholesBeat(start + 32.20f, size: 1, beat: 1, mask: 0x2);
        wormhole.CruiseChaserHits(start + 32.40f, number: 4);
        wormhole.WormholesGo(start + 32.40f, size: 0);
        wormhole.RayHits(start + 32.94f);
        wormhole.RayHits(start + 34.01f);
        wormhole.CruiseChaserWarpsBehind(start + 34.10f, number: 5);
        wormhole.CruiseChaserHits(start + 35.18f, number: 5);
        wormhole.WormholesBeat(start + 35.40f, size: 1, beat: 4, mask: 0x8);
        wormhole.Repentance(start + 35.54f, TeaActions.Repentance2);
        wormhole.WormholesLie(start + 35.70f, size: 2);
        wormhole.WormholesBeat(start + 36.40f, size: 2, beat: 1, mask: 0x2);
        wormhole.CruiseChaserHits(start + 36.65f, number: 6);
        wormhole.WormholesGo(start + 36.70f, size: 1);
        wormhole.CruiseChaserWarpsBehind(start + 38.33f, number: 7);
        fight.MissileCommand(start + 39.26f);
        wormhole.CruiseChaserHits(start + 39.41f, number: 7);
        wormhole.WormholesBeat(start + 39.64f, size: 2, beat: 4, mask: 0x8);
        wormhole.Repentance(start + 39.77f, TeaActions.Repentance3);
        wormhole.IncineratingHeat(start + 40.78f, state.IncineratingHeatOrder);
        wormhole.CruiseChaserHits(start + 40.88f, number: 8);
        wormhole.WormholesGo(start + 40.90f, size: 2);
        wormhole.TheNumbersEnd(start + 42.58f);
        fight.CruiseChaserLeavesTheList(start + 42.58f);
        wormhole.MarkTheEnumerations(start + 45.31f, state.Enumerations);
        fight.BruteJusticeLeavesAfterWormhole(start + 45.44f);
        fight.BruteJusticeDropsHisTarget(start + 46.77f);
        fight.StartsAWarp(start + 47.95f);
        fight.WarpsIn(start + 49.99f, P3Duration.FirstAutoAttackAfterWormhole);
        wormhole.Enumerations(start + 50.44f, state.Enumerations);
        if (!state.Parts.Plays(Judgment)) fight.EndsHere(start + 52.72f);
    }

    private void MegaHolyIntoDivineJudgment(float start)
    {
        var judgment = fight.DivineJudgment;
        judgment.TheGaugeStandsFull(start + 0f);
        judgment.MegaHoly(start + 2.00f);
        judgment.MegaHoly(start + 9.14f);
        judgment.TimeOfJudgment(start + 19.56f);
        judgment.SummonAlexander(start + 19.65f);
        fight.StartsAWarp(start + 26.64f);
        judgment.TheAddPhaseLayout(start + 28.84f);
        judgment.JStorm(start + 28.96f);
        judgment.HeAndCruiseChaserTurnTargetable(start + 30.00f);
        judgment.DivineJudgmentsBar(start + 30.09f);
        judgment.BruteJusticeTurnsTargetable(start + 31.00f);
        judgment.JWave(start + 34.09f);
        judgment.JWave(start + 37.12f);
        judgment.JWave(start + 40.15f);
        // The party's doing, cut short: Cruise Chaser and he each fall as his enrage's bar is half done (Eternal Darkness,
        // Divine Judgment), Brute Justice soon after Cruise Chaser.
        judgment.CruiseChaserFalls(start + 42.59f);
        judgment.JWave(start + 43.18f);
        judgment.JWave(start + 46.21f);
        judgment.BruteJusticeFalls(start + 48.49f);
        judgment.HeFalls(start + 67.59f);
        judgment.Success(start + 67.72f);
        judgment.CountdownBegins(start + 68.47f);
        judgment.HeVanishes(start + 69.72f);
        judgment.Counts(start + 73.42f, P3BattleTalkId.FiveSeconds);
        judgment.Counts(start + 74.40f, P3BattleTalkId.FourSeconds);
        judgment.Counts(start + 75.40f, P3BattleTalkId.ThreeSeconds);
        judgment.Counts(start + 76.40f, P3BattleTalkId.TwoSeconds);
        judgment.Counts(start + 77.40f, P3BattleTalkId.OneSecond);
        judgment.LastBlow(start + 83.18f);
    }
}
