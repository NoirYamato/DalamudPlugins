using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top.P2PartySynergy;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP2Constants;

namespace AnoMech.Scenarios.Top.P2OmegaMF;

// The whole phase on the phase's clock, from 4 s before Firewall's cast: Firewall and the Solar Rays, Party Synergy,
// played by upstream's scenario on the two Omegas and rolled from a fork of its own, and Limitless Synergy into Cosmo
// Memory. The phase's end is the party's doing; Laser Shower's enrage isn't played, only its bar.
public sealed partial class TopP2OmegaMFScenario : IScenario, IStartsFromAPart
{
    public string Name => "Omega-M and Omega-F";
    public IPhase Phase => TopZone.P2;

    // UNVERIFIED: that the phase's track starts with the Omegas' arrival.
    public float BgmSecondsAtStart => TopP2OmegaMFParts.FightClock(TopP2OmegaMFParts.From(settingsWindow.Overrides).First);

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly TopP2OmegaMFSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP2OmegaMFLpduAi()];

    // Who carries Packet Filter F and M on a later start: the west half's seats and the east half's. A run through
    // Firewall gives them by where everyone stands.
    private static readonly PartyRole[] FilteredByF =
        [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    private const float LookAgainIn = 0.02f;

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private float endsAt;
    private SimEnemy? omegaM;
    private SimEnemy? omegaF;
    private FightSoFar? soFar;
    private TopP2OmegaMFState? lastState;

    internal TopP2OmegaMFState? LastState => lastState;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        var overrides = settingsWindow.Overrides;
        var parts = TopP2OmegaMFParts.From(overrides);
        var state = new TopP2OmegaMFState(parts, world.Rng.Fork("top-p2-limitless-synergy"), world.Party, overrides);
        lastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        endsAt = TopP2OmegaMFParts.EndsAt(parts.Last);
        // Party Synergy's own strat is its scenario's first.
        int? strat = selectedAi is null ? null : 0;

        (omegaM, omegaF) = SpawnTheOmegas(parts.First);
        state.OmegaM = omegaM;
        state.OmegaF = omegaF;
        world.BotAttacks.Spares = ItsPacketFilterShieldsIt;
        soFar = parts.First == TopP2OmegaMFPart.Firewall ? TopFightSoFar.After(world, TopFightSoFar.Omega) : null;
        soFar?.Show([omegaM, omegaF]);
        if (selectedAi is { } index) ((IScenarioAi<TopP2OmegaMFState>)AiStrats[index]).Run(state, world);

        switch (parts.First)
        {
            case TopP2OmegaMFPart.Firewall:
                TheOmegasArriveIntoTheSolarRays();
                break;
            case TopP2OmegaMFPart.PartySynergy:
                OnceThere(omegaM, them => them.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false));
                OnceThere(omegaF, them => them.SetTarget(world.Party.Get(PartyRole.OffTank), follow: false));
                world.Events.Add(0f, FilterTheParty);
                break;
            default:
                OnceThere(omegaM, them => them.SetTarget(world.Party.Get(PartyRole.OffTank), follow: false));
                OnceThere(omegaF, them => them.SetTarget(world.Party.Get(PartyRole.MainTank), follow: true));
                world.Events.Add(0f, FilterTheParty);
                break;
        }

        At(19.79f, () => SwingAtTheTarget(omegaM, P2ActionId.SwingInMForm));
        At(19.79f, () => SwingAtTheTarget(omegaF, P2ActionId.SwingInFForm));
        At(22.82f, () => SwingAtTheTarget(omegaM, P2ActionId.SwingInMForm));
        At(22.82f, () => SwingAtTheTarget(omegaF, P2ActionId.SwingInFForm));
        At(25.85f, () => SwingAtTheTarget(omegaM, P2ActionId.SwingInMForm));
        At(25.85f, () => SwingAtTheTarget(omegaF, P2ActionId.SwingInFForm));

        At(TopP2OmegaMFParts.PartySynergyStarts, () =>
        {
            foreach (var omega in new[] { omegaM, omegaF })
            {
                if (omega is null) continue;
                omega.Follow(null);
                omega.SetTarget(null, follow: false);
                omega.KeepFacing(null);
                omega.SetRotation(MathF.PI);
            }
            new TopP2PartySynergyScenario().Play(world, strat, overrides.PartySynergy,
                world.Rng.Fork("top-p2-party-synergy"), omegaM, omegaF);
        });

        LimitlessSynergyIntoCosmoMemory(state);
    }

    // Both arrive unseen side by side facing south and show together, and turn to their tanks only as Solar Ray nears.
    // Firewall gives the four nearest Omega-M Packet Filter F and the other four M, and each Solar Ray is a tank buster on
    // its Omega's target.
    private void TheOmegasArriveIntoTheSolarRays()
    {
        At(0.61f, () => OnceThere(omegaM, them =>
            world.Map.BattleTalk(BNpcNameId.OmegaM, P2BattleTalkId.OmegaAndTheAlpha, 6000, them.EntityId)));
        At(1.73f, () => Warps.Play(world, omegaM, ActionTimelineId.WarpEnd));
        At(1.73f, () => Warps.Play(world, omegaF, ActionTimelineId.WarpEnd));
        At(2.80f, () =>
        {
            omegaM?.SetTargetable(true);
            omegaF?.SetTargetable(true);
        });
        At(4.00f, () => omegaM?.Cast(ActionId.Firewall, animationLock: 0.2f));
        At(4.00f, () => omegaF?.Cast(ActionId.Firewall_7B41, animationLock: 0.2f));
        At(6.59f, () => omegaF?.AddStatus(StatusId.OmegaF, statusParam: OmegaFFormParam));
        At(6.59f, () => omegaM?.AddStatus(StatusId.OmegaM_D7E, statusParam: OmegaMFormParam));
        At(6.99f, () =>
        {
            var nearestOmegaM = FirewallHits();
            At(7.75f, () => FilterTheParty(nearestOmegaM));
        });
        At(9.13f, () =>
        {
            omegaM?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false);
            omegaF?.SetTarget(world.Party.Get(PartyRole.OffTank), follow: false);
        });
        At(10.16f, () => SolarRay(omegaM, TopP2Actions.SolarRayOfM));
        At(10.16f, () => SolarRay(omegaF, TopP2Actions.SolarRayOfF));
    }

    private void SolarRay(SimEnemy? omega, EnemyAction ray)
    {
        if (omega?.Target is not { } target) return;
        target.AttachLockonVfx(LockonId.X_157);
        omega.Cast(ray, target);
    }

    private IReadOnlyList<PartyRole> FirewallHits()
    {
        float Lean(SimCharacter member) => Vector3.Distance(member.Position, omegaM?.Position ?? Vector3.Zero)
            - Vector3.Distance(member.Position, omegaF?.Position ?? Vector3.Zero);
        return PerRole.All.Where(role => world.Party.Get(role)?.IsAlive() == true)
            .OrderBy(role => Lean(world.Party.Get(role)!)).Take(4).ToList();
    }

    // Each shields whoever is in its form, and the two trade forms in Party Synergy.
    private static bool ItsPacketFilterShieldsIt(SimCharacter member, SimEnemy omega)
        => omega.HasStatus(StatusId.OmegaM_D7E) && member.HasStatus(P2StatusId.PacketFilterM)
           || omega.HasStatus(StatusId.OmegaF) && member.HasStatus(P2StatusId.PacketFilterF);

    // Packet Filters only show: the Omegas' damage isn't played.
    private void FilterTheParty() => FilterTheParty(FilteredByF);

    private void FilterTheParty(IReadOnlyList<PartyRole> byF)
    {
        foreach (var role in PerRole.All)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                member.AddStatus(byF.Contains(role) ? P2StatusId.PacketFilterF : P2StatusId.PacketFilterM);
    }

    private void TakeThePacketFiltersOff()
    {
        foreach (var role in PerRole.All)
        {
            world.Party.Get(role)?.RemoveStatus(P2StatusId.PacketFilterF);
            world.Party.Get(role)?.RemoveStatus(P2StatusId.PacketFilterM);
        }
    }

    private static void SwingAtTheTarget(SimEnemy? omega, uint actionId)
    {
        if (omega?.Target is { } target) omega.Cast(actionId, target, animationLock: 0.1f);
    }

    // As each part begins: the two side by side in their own forms before Party Synergy; after it Omega-M's base in
    // Omega-F's form in the middle and Omega-F's base in Omega-M's beside it.
    private (SimEnemy? M, SimEnemy? F) SpawnTheOmegas(TopP2OmegaMFPart first)
    {
        var seen = first != TopP2OmegaMFPart.Firewall;
        if (first == TopP2OmegaMFPart.LimitlessSynergy)
            return (
                Omega(BNpcBaseId.OmegaM, BNpcLayoutId.OmegaM, Vector3.Zero, new SpawnStatus(StatusId.OmegaF, OmegaFFormParam), seen, P2ModelState.Rest),
                Omega(BNpcBaseId.OmegaF, BNpcLayoutId.OmegaF, new Vector3(-0.6f, 0f, 0.5f), new SpawnStatus(StatusId.OmegaM_D7E, OmegaMFormParam), seen, P2ModelState.Rest));
        return (
            Omega(BNpcBaseId.OmegaM, BNpcLayoutId.OmegaM, new Vector3(-P2Geometry.BossesApart, 0f, 0f),
                seen ? new SpawnStatus(StatusId.OmegaM_D7E, OmegaMFormParam) : null, seen, 0),
            Omega(BNpcBaseId.OmegaF, BNpcLayoutId.OmegaF, new Vector3(P2Geometry.BossesApart, 0f, 0f),
                seen ? new SpawnStatus(StatusId.OmegaF, OmegaFFormParam) : null, seen, 0));
    }

    private SimEnemy? Omega(uint baseId, uint layoutId, Vector3 at, SpawnStatus? status, bool seen, byte modelState)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId, NameId: BNpcNameId.OmegaM_1DD3, Level: 90, Targetable: seen,
            EnemyList: EnemyListMode.Always, Visibility: seen ? SpawnVisibility.Visible : SpawnVisibility.HiddenUntilShown,
            LayoutId: layoutId, InitialModeAttributeFlags: OmegaAttack.SpawnAttributeFlags,
            Placement: new Placement(at, seen ? MathF.PI : 0f), Statuses: status is { } s ? [s] : null, ModelState: modelState));

    // A step of the timeline, played if the run has started by then and not yet stopped.
    private void At(float time, Action action, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (time < endsAt) clock.Add(time, action, file, line);
    }

    // The client drops an actor control sent before it has the actor.
    private void OnceThere(SimEnemy? enemy, Action<SimEnemy> act)
    {
        if (enemy is null || enemy.PacketSpawnFailed || !enemy.IsActive) return;
        if (enemy.PacketSpawnPending) world.Events.Add(LookAgainIn, () => OnceThere(enemy, act));
        else act(enemy);
    }

    public void Tick(float delta, float elapsed)
    {
        foreach (var omega in new[] { omegaM, omegaF })
        {
            if (omega is { Targetable: true, Target: { } target }) omega.KeepFacing(target);
            else omega?.KeepFacing(null);
        }
        soFar?.Tick();
    }

    public void OnActionResolved(ActionResolved resolved) { }
    public void OnStatusAdded(StatusAdded added) { }
    public void OnStatusLost(StatusLost lost) { }
    public void OnTetherEnded(TetherEnded ended) { }
}
