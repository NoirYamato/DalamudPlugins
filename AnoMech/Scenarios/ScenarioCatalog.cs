using System.Collections.Generic;
using System.Linq;
using AnoMech.Scenarios.Aai.Ketuduke;
using AnoMech.Scenarios.Aai.Lala;
using AnoMech.Scenarios.Aai.Statice;
using AnoMech.Scenarios.Amr.Gorai;
using AnoMech.Scenarios.Amr.Moko;
using AnoMech.Scenarios.Amr.Shishio;
using AnoMech.Scenarios.Amt.Darya;
using AnoMech.Scenarios.Amt.Pari;
using AnoMech.Scenarios.Amt.Swordmaster;
using AnoMech.Scenarios.Ass.Gladiator;
using AnoMech.Scenarios.Ass.Silkie;
using AnoMech.Scenarios.Ass.ZelessGah;
using AnoMech.Scenarios.Dsr.IntermissionRewind;
using AnoMech.Scenarios.Dsr.P1TheVault;
using AnoMech.Scenarios.Dsr.P2KingThordan;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using AnoMech.Scenarios.Dsr.P4Eyes;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;
using AnoMech.Scenarios.Dsr.P7DragonKing;
using AnoMech.Scenarios.EmptyRoom;
using AnoMech.Scenarios.Fru.P1Fatebreaker;
using AnoMech.Scenarios.Fru.P2Usurper;
using AnoMech.Scenarios.Fru.P3Oracle;
using AnoMech.Scenarios.Fru.P4UsurperOracle;
using AnoMech.Scenarios.Fru.P5Pandora;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.P2Bjcc;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Top.P1Omega;
using AnoMech.Scenarios.Top.P2OmegaMF;
using AnoMech.Scenarios.Top.P3OmegaReconfigured;
using AnoMech.Scenarios.Top.P4BlueScreen;
using AnoMech.Scenarios.Top.P5RunDynamis;
using AnoMech.Scenarios.Top.P6Gauntlet;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using AnoMech.Scenarios.Ucob.P1Twintania;
using AnoMech.Scenarios.Ucob.P2Nael;
using AnoMech.Scenarios.Ucob.P3BahamutPrime;
using AnoMech.Scenarios.Ucob.P4TwintaniaNael;
using AnoMech.Scenarios.Ucob.P5GoldenBahamut;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P1Kefka;
using AnoMech.Scenarios.Umad.P2ForsakenKefka;
using AnoMech.Scenarios.Umad.P3ExdeathChaos;
using AnoMech.Scenarios.Umad.P4KefkaSaysPhase;
using AnoMech.Scenarios.Umad.P5UltimaKefka;
using AnoMech.Scenarios.Uwu.P1Garuda;
using AnoMech.Scenarios.Uwu.P2Ifrit;
using AnoMech.Scenarios.Uwu.P3Titan;
using AnoMech.Scenarios.Uwu.P4Ultima;

namespace AnoMech.Scenarios;

// One heading of the menu: a duty, with a zone for each of its boss rooms.
public sealed record Duty(string Name, ZoneKind Kind, IReadOnlyList<IZone> Rooms);

// Every runnable scenario, in menu order, plus the zone -> phase -> scenario tree derived from it in
// first-appearance order. Fresh instances per Create: a scenario holds its run state.
public sealed class ScenarioCatalog
{
    public IReadOnlyList<IScenario> Scenarios { get; }
    public IReadOnlyList<IZone> Zones { get; }
    // In first-appearance order within each kind, the kinds in ZoneKind's.
    public IReadOnlyList<Duty> Duties { get; }
    private readonly Dictionary<IZone, IReadOnlyList<IPhase>> phasesByZone;
    private readonly Dictionary<IPhase, IReadOnlyList<IScenario>> scenariosByPhase;

    internal ScenarioCatalog(IReadOnlyList<IScenario> scenarios)
    {
        Scenarios = scenarios;
        var zones = new List<IZone>();
        var phases = new Dictionary<IZone, List<IPhase>>();
        var byPhase = new Dictionary<IPhase, List<IScenario>>();
        foreach (var scenario in scenarios)
        {
            var phase = scenario.Phase;
            var zone = phase.Zone;
            if (!phases.TryGetValue(zone, out var zonePhases))
            {
                zonePhases = [];
                phases[zone] = zonePhases;
                zones.Add(zone);
            }
            if (!zonePhases.Contains(phase)) zonePhases.Add(phase);
            if (!byPhase.TryGetValue(phase, out var phaseScenarios))
            {
                phaseScenarios = [];
                byPhase[phase] = phaseScenarios;
            }
            phaseScenarios.Add(scenario);
        }
        Zones = zones;
        Duties = zones.GroupBy(zone => zone.Name)
                      .Select(rooms => new Duty(rooms.Key, rooms.First().Kind, rooms.ToList()))
                      .OrderBy(duty => duty.Kind)
                      .ToList();
        phasesByZone = phases.ToDictionary(kv => kv.Key, IReadOnlyList<IPhase> (kv) => kv.Value);
        scenariosByPhase = byPhase.ToDictionary(kv => kv.Key, IReadOnlyList<IScenario> (kv) => kv.Value);
    }

    public Duty DutyOf(IScenario scenario) => Duties.First(duty => duty.Rooms.Contains(scenario.Phase.Zone));
    public IReadOnlyList<IScenario> ScenariosOf(Duty duty) => duty.Rooms.SelectMany(PhasesOf).SelectMany(ScenariosOf).ToList();
    public IReadOnlyList<IPhase> PhasesOf(IZone zone) => phasesByZone[zone];
    public IReadOnlyList<IScenario> ScenariosOf(IPhase phase) => scenariosByPhase[phase];

    public static ScenarioCatalog Create() => new(
    [
        new UmadP1KefkaScenario(),
        new UmadP2ForsakenKefkaScenario(),
        new UmadP3ExdeathChaosScenario(),
        new UmadP4KefkaSaysPhaseScenario(),
        new UmadP5UltimaKefkaScenario(),
        new FruP1FatebreakerScenario(),
        new FruP2UsurperScenario(),
        new FruP3OracleScenario(),
        new FruP4UsurperOracleScenario(),
        new FruP5PandoraScenario(),
        new TopP1OmegaScenario(),
        new TopP2OmegaMFScenario(),
        new TopP3OmegaReconfiguredScenario(),
        new TopP4BlueScreenScenario(),
        new TopP5RunDynamisScenario(),
        new TopP6GauntletScenario(),
        new DsrP1TheVaultScenario(),
        new DsrP2KingThordanScenario(),
        new DsrP3NidhoggScenario(),
        new DsrP4EyesScenario(),
        new DsrRewindScenario(),
        new DsrP5KingThordanScenario(),
        new DsrP6NidhoggHraesvelgrScenario(),
        new DsrP7DragonKingScenario(),
        new TeaP1LivingLiquidScenario(),
        new TeaP2BjccScenario(),
        new TeaP3AlexanderPrimeScenario(),
        new TeaP4PerfectAlexanderScenario(),
        new UwuP1GarudaScenario(),
        new UwuP2IfritScenario(),
        new UwuP3TitanScenario(),
        new UwuP4UltimaScenario(),
        new UcobP1TwintaniaScenario(),
        new UcobP2NaelScenario(),
        new UcobP3BahamutPrimeScenario(),
        new UcobP4TwintaniaNaelScenario(),
        new UcobP5GoldenBahamutScenario(),
        new AssSilkieScenario(),
        new AssGladiatorScenario(),
        new AssZelessGahScenario(),
        new AmrShishioScenario(),
        new AmrGoraiScenario(),
        new AmrMokoScenario(),
        new AaiKetudukeScenario(),
        new AaiLalaScenario(),
        new AaiStaticeScenario(),
        new AmtDaryaScenario(),
        new AmtSwordmasterScenario(),
        new AmtPariScenario(),
        new FinalVerseRoomScenario(),
    ]);
}
