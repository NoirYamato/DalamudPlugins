using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;
using AnoMech.Scenarios.Top;
using AnoMech.Scenarios.Umad;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5Constants;
using Part = AnoMech.Scenarios.Dsr.P5KingThordan.DsrP5KingThordanPart;

namespace AnoMech.Scenarios.Dsr.P5KingThordan;

// DSR P5, King Thordan II, from his arrival to his yielding, on the clock of Incarnation's cast bar. Wrath and Death of
// the Heavens play in their own scenarios on this one's court; here are his arrival, his swings and busters, the Meteor
// Circles, and everything after the last of them, which hangs on when it falls.
public sealed partial class DsrP5KingThordanScenario : IScenario, IStartsFromAPart
{
    // Where each hosted scenario's own clock starts.
    public const float WrathClock = 22.78f;
    public const float DeathClock = 83.04f;

    // His music comes in as he lands.
    private const float MusicFrom = -1.27f;

    public string Name => "King Thordan II";
    public IPhase Phase => DsrZone.P5;

    public float BgmSecondsAtStart => MathF.Max(0f, StartsAt - MusicFrom);

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;

    private readonly DsrP5KingThordanSettingsWindow settingsWindow = new();
    private readonly IReadOnlyList<IScenarioAi> strats = [new DsrP5KingThordanLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    private readonly DsrP5WrathOfTheHeavensScenario wrath = new();
    private readonly DsrP5DeathOfTheHeavensScenario death = new();
    private SimWorld world = null!;
    private DsrP5KingThordanState state = null!;
    private PhaseClock clock = null!;
    private IScenarioAi<DsrP5KingThordanState>? strat;
    private DsrP5Court court = null!;
    private UmadBoss king = null!;
    private DsrMistakes mistakes = null!;
    private TopP6LimitBreaks? limitBreaks;
    private HeardInvulnerabilities? heard;
    private bool hostsWrath, hostsDeath;

    internal DsrP5KingThordanState? State => state;

    private float StartsAt => DsrP5KingThordanParts.FightClock(settingsWindow.Overrides.Parts?.First
        ?? StartFromSetting.Of(settingsWindow.Overrides.StartFrom, DsrP5KingThordanParts.All));

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP5KingThordanState(world, settingsWindow.Overrides);
        clock = new PhaseClock(world.Events, state.StartsAt);
        mistakes = new DsrMistakes(world);
        heard?.Dispose();
        heard = new HeardInvulnerabilities(world);
        limitBreaks?.Dispose();
        limitBreaks = new TopP6LimitBreaks(world);
        limitBreaks.Resolved += StrikeTheMeteors;
        state.LimitBreaks = limitBreaks;

        court = DsrP5Court.Spawn(world, King(state.StartsWith, KingStands()), Standing);
        king = new UmadBoss(world, court.Thordan, HeldFirstBy());
        state.King = king;

        strat = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<DsrP5KingThordanState>)AiStrats[idx] : null;
        strat?.Run(state, world);

        Lines();
        GaugeRises();
        if (state.StartsWith == Part.Opening) Opening();
        FirstSwings();
        hostsWrath = state is { StartsWith: <= Part.Quaga, EndsWith: >= Part.Wrath };
        if (hostsWrath) wrath.Play(world, state.Wrath, null, court, state.StartsAt - WrathClock);
        if (state.EndsWith >= Part.Quaga) FirstBusters();
        hostsDeath = state is { StartsWith: <= Part.Meteors, EndsWith: >= Part.Death };
        if (hostsDeath)
        {
            death.Play(world, state.Death, null, court, state.StartsAt - DeathClock);
            state.Wings = death.Wings;
        }
        if (state.EndsWith >= Part.Meteors) MeteorCircles();
        FindTheFightAsItIs();
    }

    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        if (StartsAt >= MusicFrom) return;
        instanceWorld.Events.Add(0f, () => instanceWorld.SwitchBgm(NoMusic));
        instanceWorld.Events.Add(MusicFrom - StartsAt, () => instanceWorld.SwitchBgm(BgmId.AlternativeEnd));
    }

    public void Tick(float delta, float elapsed)
    {
        limitBreaks?.Tick();
        if (hostsWrath) wrath.Tick(delta, elapsed);
        if (hostsDeath)
        {
            death.Tick(delta, elapsed);
            state.Symbols = death.Symbols;
        }
        strat?.Tick(state, world, delta);
        king.Tick();
        mistakes.Tick();
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (hostsWrath) wrath.OnActionResolved(resolved);
        if (hostsDeath) death.OnActionResolved(resolved);
    }

    public void OnStatusAdded(StatusAdded added)
    {
        mistakes.Hear(added);
        FillFromHeavensflame(added);
    }

    public void OnStatusLost(StatusLost lost)
    {
        if (hostsDeath) death.OnStatusLost(lost);
    }

    // His dragons serve him till he puts the Eye's power on, and two of the three then make way for their other selves.
    private void Opening()
    {
        SimEnemy?[] dragons =
        [
            Dragon(P5BNpcBaseId.OpeningDarkscale, BNpcNameId.Darkscale, new Placement(new Vector3(-15f, 0f, 0f), MathF.PI / 2f)),
            Dragon(P5BNpcBaseId.OpeningVidofnir, BNpcNameId.Vidofnir, new Placement(new Vector3(11f, 0f, 0f), -MathF.PI / 2f)),
            court.Vedrfolnir,
        ];
        clock.Add(-2.11f, () => Warps.Play(world, king.Enemy, ActionTimelineId.WarpEnd));
        clock.Add(-0.15f, () =>
        {
            king.Enemy?.SetTargetable(true);
            foreach (var dragon in dragons) world.Tether(dragon, king.Enemy, P5TetherId.TheDragonsServe, duration: 9.8f);
        });
        clock.Add(0f, () => king.Enemy?.Cast(P5ActionId.Incarnation, animationLock: 3.1f));
        clock.Add(7.09f, () => king.Enemy?.Cast(P5ActionId.TheDragonsEye, animationLock: 2.1f));
        clock.Add(9.64f, () => Each(dragons, dragon => dragon.SetTargetable(false)));
        clock.Add(9.73f, () => Each(dragons, dragon => dragon.PlayActionTimeline(ActionTimelineId.WarpStart)));
        clock.Add(10.70f, () => king.Enemy?.AddStatus(StatusId.LightOfAscalon, statusParam: 1));
        clock.Add(10.89f, () =>
        {
            king.Enemy?.SetAnimationState(0, 1);
            king.Enemy?.SetAnimationState(1, 1);
        });
        clock.Add(13.81f, () => Each(dragons.Take(2), dragon => dragon.Despawn()));
    }

    // UNVERIFIED: no layout instance is known for these two, and whether the enemy list has them.
    private SimEnemy? Dragon(uint baseId, uint nameId, Placement placement) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: baseId,
        NameId: nameId,
        Level: Level,
        Targetable: true,
        EnemyList: EnemyListMode.Manual,
        Placement: placement));

    private static void Each(IEnumerable<SimEnemy?> enemies, Action<SimEnemy> act)
    {
        foreach (var enemy in enemies.OfType<SimEnemy>()) act(enemy);
    }

    private void FirstSwings()
    {
        foreach (var at in FirstSwingsAt) clock.Add(at, () => king.Swing(DsrP5Actions.AutoAttack));
        if (state.EndsWith >= Part.Wrath) CallsHisKnights(at: 20.55f, checkpointAt: 20.36f, step: 0xF);
    }

    // From the middle of the floor, and not turning to anyone until the Heavens he calls for are over.
    private void CallsHisKnights(float at, float checkpointAt, uint step)
    {
        clock.Add(checkpointAt, () => world.Map.DirectorUpdate(DirectorCheckpoint, 0x1, step));
        clock.Add(at, () =>
        {
            king.Stance = UmadBossStance.Fixed;
            king.Enemy?.TurnTo(0f);
            king.Enemy?.Cast(P5ActionId.JumpToTheCentre, Vector3.Zero, animationLock: 0.6f);
        });
        clock.Add(at + 1.12f, () => king.Enemy?.Cast(P5ActionId.KnightsOfTheRound, animationLock: 1.6f));
    }
}
