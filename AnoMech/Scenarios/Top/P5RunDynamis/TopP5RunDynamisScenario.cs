using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top.P5Delta;
using AnoMech.Scenarios.Top.P5Omega;
using AnoMech.Scenarios.Top.P5Sigma;
using static AnoMech.Scenarios.Top.TopConstants;
using static AnoMech.Scenarios.Top.TopP5Constants;

namespace AnoMech.Scenarios.Top.P5RunDynamis;

// The whole phase on the phase's clock, from Omega-M's arrival: Delta, Sigma and Omega, each played by its own scenario
// on the run's one Omega and rolled from a fork of its own, so a later start rolls as a whole run does. Between them
// come what the three leave out, Omega's Solar Rays, its swings and its warps to the middle; each part carries on the
// Quickening Dynamis the part before left.
public sealed class TopP5RunDynamisScenario : IScenario, IStartsFromAPart
{
    public string Name => "Run: Dynamis";
    public IPhase Phase => TopZone.P5;

    // P4 ends in silence, and the phase's track comes in as Omega-M turns targetable.
    private static readonly PhaseMusic Music = new(BgmId.TopP5, OmegaTurnsTargetable, PhaseMusic.ClientsDelay);

    public float BgmSecondsAtStart => Music.SecondsIn(StartsAt);

    private float StartsAt => TopP5RunDynamisParts.FightClock(TopP5RunDynamisParts.From(settingsWindow.Overrides).First);

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly TopP5RunDynamisSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP5RunDynamisLpduAi()];

    // Each Solar Ray's cast on the phase's clock; its second hit goes out SecondRayAfter later, at whoever Omega then
    // targets.
    internal static readonly float[] SolarRays = [19.59f, 101.48f, 190.85f, 274.07f];
    internal const float SecondRayAfter = 8.14f;

    // Omega takes Omega-F's form in Sigma, and its last two rays with it.
    private static readonly (EnemyAction First, EnemyAction Second)[] RaysOfItsForm =
    [
        (TopP5Actions.SolarRayOfM, TopP5Actions.SolarRayAgainOfM), (TopP5Actions.SolarRayOfM, TopP5Actions.SolarRayAgainOfM),
        (TopP5Actions.SolarRayOfF, TopP5Actions.SolarRayAgainOfF), (TopP5Actions.SolarRayOfF, TopP5Actions.SolarRayAgainOfF),
    ];

    // Omega's swings after each pair of rays: Omega-M's after the first two, Omega-F's after the last two.
    private static readonly (float At, uint ActionId)[] Swings =
    [
        (30.77f, ActionId.Unknown7c01), (33.81f, ActionId.Unknown7c01),
        (112.66f, ActionId.Unknown7c01), (115.70f, ActionId.Unknown7c01),
        (202.02f, ActionId.Unknown7c02), (205.06f, ActionId.Unknown7c02),
        (285.25f, ActionId.Unknown7c02), (288.28f, ActionId.Unknown7c02),
    ];

    // Omega warps back to the middle right before each Run: ****mi* cast; Sigma's own timeline has its warp.
    private static readonly (float At, uint ActionId)[] WarpsToTheMiddle =
        [(34.93f, ActionId.Teleport7b42), (206.27f, ActionId.Teleport7b43)];

    // Omega-M shows, and turns targetable on the main tank, in a whole run.
    private const float OmegaShows = 15.38f;
    private const float OmegaTurnsTargetable = 16.46f;

    // Omega's Blind Faith, which ends the phase: the arena's deadly edge goes as it warps to the middle, and once its bar is
    // through a helper throws the party due south, against the wall.
    private const float TheEdgeGoes = 289.31f;
    private const float BlindFaithsWarp = 289.45f;
    private const float BlindFaithsLine = 290.59f;
    private const float BlindFaithsBar = 290.68f;
    private const float OmegaTurnsUntargetable = 300.64f;
    private const float BlindFaithsHitsBar = 300.73f;
    private const float TheMusicStops = 303.41f;

    private const float LookAgainIn = 0.02f;

    private SimWorld world = null!;
    private SimEnemy? omega;
    private FightSoFar? soFar;
    private IWorldEventListener? playing;
    private HeardInvulnerabilities? heard;
    private TopP5RunDynamisState? lastState;

    internal TopP5RunDynamisState? LastState => lastState;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        var overrides = settingsWindow.Overrides;
        var parts = TopP5RunDynamisParts.From(overrides);
        var state = new TopP5RunDynamisState(parts);
        lastState = state;
        var clock = new PhaseClock(world.Events, state.StartsAt);
        // Each part's own strat is its scenario's first.
        int? strat = selectedAi is null ? null : 0;
        (playing, soFar) = (null, null);
        heard?.Dispose();
        heard = new HeardInvulnerabilities(world);

        omega = SpawnOmega(parts.First);
        omega?.SetProvokable(true);
        state.Omega = omega;
        if (selectedAi is { } index) ((IScenarioAi<TopP5RunDynamisState>)AiStrats[index]).Run(state, world);

        switch (parts.First)
        {
            case TopP5RunDynamisPart.Delta:
                soFar = TopFightSoFar.After(world, TopFightSoFar.ThroughTheBlueScreen);
                world.Events.Add(0f, () => soFar.Show([omega]));
                clock.Add(OmegaShows, () => Warps.Play(world, omega, ActionTimelineId.WarpEnd));
                clock.Add(OmegaTurnsTargetable, () =>
                {
                    omega?.SetTargetable(true);
                    omega?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false);
                });
                break;
            case TopP5RunDynamisPart.Sigma:
                OnceThere(omega, them => them.SetTarget(world.Party.Get(PartyRole.OffTank), follow: false));
                break;
            default:
                OnceThere(omega, them => them.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false));
                break;
        }

        foreach (var (at, (first, second)) in SolarRays.Zip(RaysOfItsForm))
        {
            clock.Add(at, () => FirstHitOfTheRay(first));
            clock.Add(at + SecondRayAfter, () => omega?.Cast(second, omega.Target));
        }
        foreach (var (at, actionId) in Swings)
            clock.Add(at, () => omega?.Cast(actionId, omega.Target, animationLock: 0.1f));
        foreach (var (at, actionId) in WarpsToTheMiddle)
            clock.Add(at, () => omega?.Cast(actionId, Vector3.Zero, animationLock: 1.1f));
        BlindFaith(clock);

        if (parts.Plays(TopP5RunDynamisPart.Delta))
            clock.Add(TopP5RunDynamisParts.PieceStarts(TopP5RunDynamisPart.Delta), () =>
            {
                var delta = new TopP5DeltaScenario();
                playing = delta;
                delta.Play(world, strat, overrides.Delta, world.Rng.Fork("top-p5-delta"), omega);
            });
        if (parts.Plays(TopP5RunDynamisPart.Sigma))
            clock.Add(TopP5RunDynamisParts.PieceStarts(TopP5RunDynamisPart.Sigma), () =>
            {
                var sigmaOverrides = overrides.Sigma;
                if (parts.Plays(TopP5RunDynamisPart.Delta))
                    sigmaOverrides.DynamisPin ??= SeatsWith(stacks => stacks >= 1, count: 6);
                var sigma = new TopP5SigmaScenario();
                playing = sigma;
                sigma.Play(world, strat, sigmaOverrides, world.Rng.Fork("top-p5-sigma"), omega);
            });
        if (parts.Plays(TopP5RunDynamisPart.Omega))
            clock.Add(TopP5RunDynamisParts.PieceStarts(TopP5RunDynamisPart.Omega), () =>
            {
                var omegaOverrides = overrides.Omega;
                if (parts.Plays(TopP5RunDynamisPart.Sigma))
                    omegaOverrides.DoubleDynamisPin ??= SeatsWith(stacks => stacks == 2, count: 4);
                var omegaPart = new TopP5OmegaScenario();
                playing = omegaPart;
                omegaPart.Play(world, strat, omegaOverrides, world.Rng.Fork("top-p5-omega"), omega);
            });
    }

    // Omega fights nobody from the warp on: it faces the way it goes, then due south for the whole of the bar.
    private void BlindFaith(PhaseClock clock)
    {
        clock.Add(TheEdgeGoes, () =>
        {
            world.Map.AddEffect(P5MapEffect.EdgeGoes, P5MapEffect.Edge);
            world.LiftArenaBoundary();
            world.StopBotKnockbacksAt(P5Geometry.WallRadius);
        });
        clock.Add(BlindFaithsWarp, () =>
        {
            omega?.SetProvokable(false);
            omega?.SetTarget(null, follow: false);
            omega?.Face(Vector3.Zero);
            omega?.Cast(ActionId.Teleport7b43, Vector3.Zero, animationLock: 1.1f);
        });
        clock.Add(BlindFaithsLine, () => omega?.BattleTalk(P5BattleTalkId.EvaluationFailed, 6000));
        clock.Add(BlindFaithsBar, () =>
        {
            omega?.TurnTo(0f);
            omega?.Cast(TopP5Actions.BlindFaith);
        });
        clock.Add(OmegaTurnsUntargetable, () => omega?.SetTargetable(false));
        clock.Add(BlindFaithsHitsBar, () => omega?.CastFromHelper(TopP5Actions.BlindFaithHit, at: new Placement(Vector3.Zero, 0f)));
    }

    private void FirstHitOfTheRay(EnemyAction ray)
    {
        if (omega?.Target is not { } target) return;
        target.AttachLockonVfx(LockonId.X_157);
        omega.Cast(ray, target);
    }

    // The seats carrying the stacks the part before left, when as many carry them as the next part deals; otherwise the
    // part rolls its own.
    private IReadOnlyList<PartyRole>? SeatsWith(Func<int, bool> stacks, int count)
    {
        var seats = PerRole.All
            .Where(role => world.Party.Get(role) is { } member && member.IsAlive() && stacks(TopDynamis.Of(member)))
            .ToList();
        return seats.Count == count ? seats : null;
    }

    // As Delta leaves it for Sigma, Omega-M on the off tank; as Sigma leaves it for Omega, Omega-F on the main tank.
    private SimEnemy? SpawnOmega(TopP5RunDynamisPart first) => first switch
    {
        TopP5RunDynamisPart.Delta => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OmegaMDynamis, NameId: BNpcNameId.OmegaMDynamis, Level: 90, Targetable: false,
            EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.OmegaMDynamis,
            InitialModeAttributeFlags: 0x10, Placement: new Placement(Vector3.Zero, MathF.PI),
            Statuses: [new SpawnStatus(StatusId.OmegaM)])),
        TopP5RunDynamisPart.Sigma => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OmegaMDynamis, NameId: BNpcNameId.OmegaMDynamis, Level: 90, Targetable: true,
            EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.OmegaMDynamis,
            InitialModeAttributeFlags: 0x32, Placement: new Placement(Vector3.Zero, MathF.PI),
            Statuses: [new SpawnStatus(StatusId.OmegaM)])),
        _ => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OmegaMDynamis, NameId: BNpcNameId.OmegaMDynamis, Level: 90, Targetable: true,
            EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.OmegaMDynamis,
            InitialModeAttributeFlags: 0x32, Placement: new Placement(Vector3.Zero, MathF.PI),
            Statuses: [new SpawnStatus(StatusId.OmegaF, 492)], ModelState: 0xB)),
    };

    // The client drops an actor control sent before it has the actor.
    private void OnceThere(SimEnemy? enemy, Action<SimEnemy> act)
    {
        if (enemy is null || enemy.PacketSpawnFailed || !enemy.IsActive) return;
        if (enemy.PacketSpawnPending) world.Events.Add(LookAgainIn, () => OnceThere(enemy, act));
        else act(enemy);
    }

    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        Music.Play(instanceWorld, StartsAt);
        instanceWorld.Events.Add(TheMusicStops - StartsAt, () => instanceWorld.SwitchBgm(PhaseMusic.Silence));
    }

    public void Tick(float delta, float elapsed)
    {
        if (omega is { Targetable: true, Target: { } target }) omega.KeepFacing(target);
        else omega?.KeepFacing(null);
        soFar?.Tick();
    }

    public void OnActionResolved(ActionResolved resolved) => playing?.OnActionResolved(resolved);
    public void OnStatusAdded(StatusAdded added) => playing?.OnStatusAdded(added);
    public void OnStatusLost(StatusLost lost) => playing?.OnStatusLost(lost);
    public void OnTetherEnded(TetherEnded ended) => playing?.OnTetherEnded(ended);
}
