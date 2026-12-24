using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P3Monitors;

public sealed class TopP3MonitorsScenario : IScenario
{
    public string Name => "Monitors";
    public IPhase Phase => TopZone.P3;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly TopP3MonitorsSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP3MonitorsLpduAi()];

    private const int TargetsPerMonitor = 2;

    // Omega's own monitor can take the whole party.
    private static readonly int Helpers = PerRole.All.Length + TopP3MonitorsState.PlayerMonitors * TargetsPerMonitor;

    private static readonly Placement OmegaSpot = new(Vector3.Zero, MathF.PI);

    private SimWorld world = null!;
    private SimParty party = null!;
    private TopP3MonitorsState state = null!;
    private SimEnemy? omega;
    private BossAutoAttacks autos = null!;
    private List<SimEnemy?> monitorHelpers = [];

    private Rng rng = null!;

    public void Run(SimWorld worldParam, int? selectedAi) => Play(worldParam, selectedAi, settingsWindow.Overrides, worldParam.Rng);

    // Omega Reconfigured plays it on from Hello World's Critical Error, on the Omega Hello World leaves standing,
    // whose cast is that Critical Error; every time here counts from the moment it is played.
    internal void Play(SimWorld worldParam, int? selectedAi, TopP3MonitorsStateOverrides overrides, Rng rngParam,
                       SimEnemy? omegaFromHelloWorld = null)
    {
        world = worldParam;
        party = worldParam.Party;
        rng = rngParam;
        state = new TopP3MonitorsState(rng, party, overrides) { ComesOnFromHelloWorld = omegaFromHelloWorld is not null };
        omega = omegaFromHelloWorld;
        autos = new BossAutoAttacks(world, () => omega, TopP3Actions.AutoAttack, TopP3Constants.P3AutoAttack.FirstInMonitors,
            TopP3Constants.P3AutoAttack.Every);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP3MonitorsState>)AiStrats[idx]).Run(state, world);

        if (!state.ComesOnFromHelloWorld)
            world.Events.Add(0f, SpawnOmega);
        world.Events.Add(0f, SpawnHelpers);
        if (!state.ComesOnFromHelloWorld)
            world.Events.Add(0.1f, () => omega?.Cast(TopP3Actions.CriticalError));
        world.Events.Add(TopP3Constants.P3AutoAttack.NoneInMonitorsFrom, () => autos.HoldUntil(float.PositiveInfinity));
        // Hello World leaves him facing south; his teleport (31558) turns him, and the halves his arms take with him.
        if (state.ComesOnFromHelloWorld)
            world.Events.Add(18.1f, () => omega?.TeleportTo(OmegaSpot));
        world.Events.Add(19.4f, StartMonitors);
        world.Events.Add(29.5f, FireMonitors);
    }

    public void Tick(float delta, float elapsed)
    {
        HeTakesTheMainTank();
        autos.Tick();
    }

    // His target is the main tank, given once the client has him so that it shows.
    private void HeTakesTheMainTank()
    {
        if (omega is not { PacketSpawnPending: false, Target: null } him || !him.IsAlive()) return;
        if (party.Get(PartyRole.MainTank) is { } tank) him.SetTarget(tank, follow: false);
    }

    private void SpawnOmega()
    {
        omega = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: TopP3Constants.OmegaP3,
            NameId: BNpcNameId.OmegaFinal,
            Level: 90,
            Targetable: true,
            Placement: OmegaSpot));
    }

    // Casts on a helper spawned the same frame play no animation, so every helper exists well
    // before the hits and is moved onto its target when they fire.
    private void SpawnHelpers()
        => monitorHelpers = Enumerable.Range(0, Helpers)
                                      .Select(_ => world.SpawnEnemy(new EnemySpawnConfig(
                                          BNpcBaseId: TopP3Constants.OmegaHelper,
                                          Visibility: SpawnVisibility.InvisibleHelper,
                                          EnemyList: EnemyListMode.Never,
                                          Placement: new Placement(Vector3.Zero, 0f))))
                                      .ToList();

    private void StartMonitors()
    {
        omega?.Cast(state.OmegaCastId, animationLock: 3.1f);
        // UNVERIFIED: the Loading statuses land with the cast's start.
        foreach (var role in state.Monitors.List)
            party.Get(role)?.AddStatus(state.SideOf(role).StatusId());
    }

    // Every target is picked before the first circle lands, so a death can't change the later picks.
    private void FireMonitors()
    {
        var targets = EveryoneOnOmegasSide().ToList();
        foreach (var role in state.Monitors.List)
        {
            if (party.Get(role) is not { } owner || !owner.IsAlive()) continue;
            var side = state.SideOf(role);
            targets.AddRange(MonitorTargets(owner.Placement(), side, owner));
            owner.RemoveStatus(side.StatusId());
        }

        foreach (var (target, helper) in targets.Zip(monitorHelpers))
        {
            if (helper is null) continue;
            helper.SetPosition(target.Position);
            helper.Cast(Actions.OversampledWaveCannon, target);
        }
    }

    // Omega's own monitor takes every player on its half of the arena, however many stand there; UNVERIFIED that
    // it takes nobody when none do.
    private IEnumerable<SimCharacter> EveryoneOnOmegasSide()
        => party.ActiveMembers().Where(m => state.OmegaMonitor == OmegaMonitor.West
                                                ? m.Position.X < OmegaSpot.Position.X
                                                : m.Position.X > OmegaSpot.Position.X);

    // A player's monitor takes two at random on its side, and fills up from the other side when fewer stand there.
    private IReadOnlyList<SimCharacter> MonitorTargets(Placement source, MonitorSide side, SimCharacter owner)
        => party.Find.OnSideN(rng, source, side.Mul(), TargetsPerMonitor, exclude: owner);
}
