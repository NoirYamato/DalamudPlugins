using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Top;
using static AnoMech.Scenarios.Dsr.IntermissionRewind.DsrRewindConstants;
using static AnoMech.Scenarios.Top.TopP6Constants;

namespace AnoMech.Scenarios.Dsr.IntermissionRewind;

// The rewind between P4 and P5, back in P1's Vault: the Planar Prison and Charibert's Brightwings again, while a tank's
// limit break 3 has to be on Haurchefant as Ser Zephirin's spear lands on him. Held up, he keeps it off until Charibert
// is gone and the party breaks it; without one he falls and the run has failed.
public sealed class DsrRewindScenario : IScenario, IStartsFromAPart
{
    public string Name => "Rewind";
    public IPhase Phase => DsrZone.Intermission;

    public float BgmSecondsAtStart => MathF.Max(0f, StartsAt - At.Music);

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly DsrRewindSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrRewindLpduAi()];

    private float StartsAt => DsrRewindParts.FightClock(settingsWindow.Overrides.Part);

    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private DsrRewindState state = null!;
    private DsrMistakes mistakes = null!;
    private DsrBrightwings brightwings = null!;
    private DsrHaurchefant underTheSpear = null!;
    private TopP6LimitBreaks? limitBreaks;
    private SimEnemy? grinnaux;
    private SimEnemy? charibert;
    private SimEnemy? adelphel;
    private float? limitBreakOnHimFrom;

    internal DsrRewindState? LastState { get; private set; }
    internal TopP6LimitBreaks? LimitBreaks => limitBreaks;
    internal DsrHaurchefant UnderTheSpear => underTheSpear;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        limitBreaks?.Dispose();
        state = new DsrRewindState(world.Party.PlayerRole, JobOf, settingsWindow.Overrides);
        LastState = state;
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new DsrMistakes(world);
        brightwings = new DsrBrightwings(world);
        underTheSpear = new DsrHaurchefant(world);
        limitBreaks = new TopP6LimitBreaks(world);
        limitBreaks.Resolved += OnLimitBreak;
        state.LimitBreaks = limitBreaks;
        (grinnaux, charibert, adelphel) = (null, null, null);
        limitBreakOnHimFrom = null;

        TheKnights();
        if (selectedAi is { } strat) ((IScenarioAi<DsrRewindState>)AiStrats[strat]).Run(state, world);
        DsrPlanarPrison.Play(world, clock, At.PlanarPrison, () => grinnaux);
        brightwings.Play(clock, At.PlanarPrison, () => charibert, () => adelphel);
        brightwings.CutAlready(clock, At.PlanarPrison, DsrBrightwingsLpdu.Pairs);
        underTheSpear.Play(clock, At.PlanarPrison, zephirinComes: -3.73f, haurchefantComes: -3.73f, HeldUp);
        TheLimitBreak();
        TheSpearBreaks();
        ShowTheirHealth();
    }

    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        if (StartsAt >= At.Music) return;
        instanceWorld.Events.Add(0f, () => instanceWorld.SwitchBgm(NoBgm));
        instanceWorld.Events.Add(At.Music - StartsAt, () => instanceWorld.SwitchBgm(DsrConstants.BgmId.Rewind));
    }

    // The three of the prison: out of sight on their spots, in at 15.41 and gone as the prison ends, all but Charibert, who
    // stays for his Pure of Heart. A later start finds them standing there.
    private void TheKnights()
    {
        const float prison = At.PlanarPrison;
        clock.Add(prison - 3.73f, () => SpawnTheKnights(SpawnVisibility.HiddenUntilShown));
        clock.Add(prison - 2.23f, () =>
        {
            DsrKnights.WarpIn(world, grinnaux);
            DsrKnights.WarpIn(world, charibert);
            DsrKnights.WarpIn(world, adelphel);
        });
        clock.Add(prison - 1.29f, () => DsrKnights.Grinnaux.Says(RewindYell.ThisEndsHere));
        clock.Add(prison + 0.45f, () => InTheFight(true));
        clock.Add(prison + 2.98f, () => DsrKnights.Charibert.Says(RewindYell.AndNowTheFinalCurtain));
        clock.Add(prison + DsrHaurchefant.ZephirinLeavesAt, () =>
        {
            DsrKnights.Leaves(world, grinnaux);
            DsrKnights.Leaves(world, adelphel);
        });
        clock.Add(At.CharibertLeaves, () =>
        {
            charibert?.CancelCast(CastCancelReason.Cancelled);
            InTheFight(false);
        });
        clock.Add(At.CharibertLeaves + 0.09f, () => DsrKnights.Leaves(world, charibert));

        if (clock.Plays(prison)) return;
        SpawnTheKnights(SpawnVisibility.Visible);
        InTheFight(true);
    }

    private void SpawnTheKnights(SpawnVisibility visibility)
    {
        charibert = DsrKnights.Charibert.Spawn(world, DsrBrightwings.CharibertStands, visibility, enemyList: EnemyListMode.Manual);
        if (!clock.Plays(At.PlanarPrison + DsrPlanarPrison.Lasts)) return;
        grinnaux = DsrKnights.Grinnaux.Spawn(world, DsrPlanarPrison.GrinnauxStands, visibility);
        adelphel = DsrKnights.Adelphel.Spawn(world, DsrBrightwings.AdelphelStands, visibility);
    }

    private void InTheFight(bool inIt)
    {
        charibert?.SetTargetable(inIt);
        charibert?.SetVisibleInEnemyList(inIt);
    }

    // The gauge comes full out of P4, and one limit break spends it for good. A start past the press finds it spent and
    // what is left of the limit break on everyone.
    private void TheLimitBreak()
    {
        var spentAt = DsrRewindLpduAi.PressesAt;
        if (clock.Plays(spentAt))
        {
            limitBreaks!.SetGauge(TopP6LimitBreaks.Bars);
            return;
        }
        limitBreaks!.Rebuild(clock.RunTime(spentAt), clock.RunTime(spentAt) + GaugeFillsIn);
        limitBreaks.SetGauge(TopP6LimitBreaks.RebuiltBars(state.StartsAt, spentAt, spentAt + GaugeFillsIn));
        var left = spentAt + LimitBreakReachesHimAfter + P6Duration.TankLimitBreak3Lasts - state.StartsAt;
        if (left <= 0f || LimitBreakStatusOf(LimitBreakHandler.ActionId(JobOf(state.LimitBreakTank), TopP6LimitBreaks.Bars)) is not { } status) return;
        world.Events.Add(0f, () =>
        {
            foreach (var member in world.Party.ActiveMembers()) member.AddStatus(status, left);
            underTheSpear.Haurchefant?.AddStatus(status, left);
        });
    }

    // The party has it from TopP6LimitBreaks; Haurchefant, whom that doesn't know, is given it here.
    private void OnLimitBreak(TopP6LimitBreakPress press)
    {
        limitBreaks?.Rebuild(world.Events.Elapsed, world.Events.Elapsed + GaugeFillsIn);
        if (!press.Is(TopP6LimitBreakKind.Tank) || LimitBreakStatusOf(press.ActionId) is not { } status) return;
        world.Events.Add(LimitBreakReachesHimAfter, () =>
        {
            if (underTheSpear.Haurchefant is not { } haurchefant) return;
            limitBreakOnHimFrom = clock.Now;
            haurchefant.AddStatus(status, P6Duration.TankLimitBreak3Lasts);
        });
    }

    private static ushort? LimitBreakStatusOf(uint actionId) => P6StatusId.TankLimitBreak3Of.TryGetValue(actionId, out var status) ? status : null;

    // Asked as the spear has struck him, a moment after its last chance.
    private bool HeldUp()
    {
        limitBreaks?.CatchUp();
        if (limitBreakOnHimFrom is { } from && from <= LimitBreakOnHimBy && clock.Now < from + P6Duration.TankLimitBreak3Lasts) return true;
        var why = WhyHeFalls();
        clock.Add(At.PlanarPrison + DsrHaurchefant.FallsAt, () => world.Fail($"Haurchefant fell to the Spear of the Fury: {why}"));
        return false;
    }

    private string WhyHeFalls() => limitBreakOnHimFrom switch
    {
        null when limitBreaks is { StarvedOfGauge: true } => "another limit break had spent the gauge, and a tank's limit break 3 has to be on him as the spear lands",
        null => "no tank limit break 3 was on him; press it as the spear's bar runs out, about a second before it lands",
        > LimitBreakOnHimBy => "the tank limit break 3 came too late; press it about a second before the spear lands",
        _ => "the tank limit break 3 had run out as the spear landed; it lasts 8 s, so hold it until the spear's bar runs out",
    };

    // With Charibert gone the spear itself can be broken, under a Pierce that would be Haurchefant's end.
    private void TheSpearBreaks()
    {
        clock.Add(At.HaurchefantFalters, () => IfHeldUp(underTheSpear.Falters));
        clock.Add(At.SpearTargetable, () => IfHeldUp(() =>
        {
            underTheSpear.Spear?.SetTargetable(true);
            underTheSpear.Spear?.SetVisibleInEnemyList(true);
        }));
        clock.Add(At.Pierce, () => IfHeldUp(() => underTheSpear.Spear?.Cast(DsrRewindActions.Pierce, underTheSpear.Haurchefant)));
        clock.Add(At.SpearBreaks, () => IfHeldUp(() =>
        {
            underTheSpear.Spear?.Defeat();
            underTheSpear.Haurchefant?.RemoveStatus(DsrHaurchefant.StatusId.Holds);
        }));
        clock.Add(At.SpearBreaks + 0.1f, () => IfHeldUp(() => underTheSpear.Haurchefant?.Cast(DsrRewindActions.HaurchefantIsFreed)));
        clock.Add(At.SpearBreaks + 0.9f, () => IfHeldUp(() => underTheSpear.Haurchefant?.SetModelState(HaurchefantStandsFree)));
        clock.Add(At.SpearBreaks + 2.95f, () => IfHeldUp(() => underTheSpear.Says(RewindYell.YouAreUnharmed)));
    }

    private void IfHeldUp(Action act)
    {
        if (underTheSpear.HeldUp) act();
    }

    private const float HealthFrom = 29.85f;
    private const float HealthEvery = 1.069f;
    private const float SpearHurtFrom = 56.5f;
    private const float SpearHurtEvery = 0.5f;

    private void ShowTheirHealth()
    {
        if (!clock.Plays(HealthFrom))
            world.Events.Add(0f, () => DsrKnights.OnceThere(world, underTheSpear.Haurchefant, ShowHaurchefants));
        for (var at = HealthFrom; at < HaurchefantsHealth[^1].At; at += HealthEvery) clock.Add(at, ShowHaurchefants);
        clock.Add(At.PureOfHeartLands + 0.01f, ShowHaurchefants);
        for (var at = SpearHurtFrom; at < At.SpearBreaks; at += SpearHurtEvery)
        {
            var left = (At.SpearBreaks - at) / (At.SpearBreaks - SpearHurtFrom + SpearHurtEvery);
            clock.Add(at, () => IfHeldUp(() => DsrHealth.Show(world, underTheSpear.Spear, left)));
        }
    }

    private void ShowHaurchefants() => IfHeldUp(() => DsrHealth.Show(world, underTheSpear.Haurchefant, HaurchefantsShare(clock.Now)));

    internal static float HaurchefantsShare(float at)
    {
        var next = HaurchefantsHealth.TakeWhile(point => point.At <= at).Count();
        if (next == 0) return HaurchefantsHealth[0].Share;
        if (next == HaurchefantsHealth.Count) return HaurchefantsHealth[^1].Share;
        var (from, to) = (HaurchefantsHealth[next - 1], HaurchefantsHealth[next]);
        return from.Share + (to.Share - from.Share) * (at - from.At) / (to.At - from.At);
    }

    // A seat whose player isn't on a tank's job is pressed for with the job its bot would have.
    internal static bool PlaysATank(uint job) => TopP6LimitBreaks.KindOf(job) == TopP6LimitBreakKind.Tank
        && LimitBreakHandler.ActionId(job, TopP6LimitBreaks.Bars) != 0;

    private uint JobOf(PartyRole tank)
        => world.Party.Get(tank) is ISimPartyMember { ClassJob: var job } && PlaysATank(job) ? job : PartyPresets.Standard[(int)tank].ClassJob;

    public void Tick(float delta, float elapsed)
    {
        limitBreaks?.Tick();
        mistakes.Tick();
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);
    public void OnStatusLost(StatusLost lost) => brightwings.Hear(lost);
}
