using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
using AnoMech.Scenarios.Top;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Constants;
using Actions = AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr.DsrP6Actions;

namespace AnoMech.Scenarios.Dsr.P6NidhoggHraesvelgr;

// The whole phase on its own clock, whose 0 is both dragons turning targetable: Wyrmsbreath, Akh Afah and Hallowed Wings
// under Nidhogg's Cauterize, Wroth Flames on upstream's drill's own pieces, Akh Afah and Hallowed Wings under Hot Wing or
// Hot Tail, Wyrmsbreath again with the debuffs carried into both dragons' Cauterizes, and Touchdown, with Mortal Vow
// passed on every 34 s. It ends as both dragons fall, on the clock, their health falling along it from the start.
public sealed partial class DsrP6NidhoggHraesvelgrScenario : IScenario, IStartsFromAPart
{
    public string Name => "Nidhogg and Hraesvelgr";
    public IPhase Phase => DsrZone.P6;

    public IReadOnlyList<IScenarioAi> AiStrats => strats;
    private readonly IReadOnlyList<IScenarioAi> strats = [new DsrP6NidhoggHraesvelgrLpduAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly DsrP6NidhoggHraesvelgrSettingsWindow settingsWindow = new();

    // The dragons' track starts as they show.
    private static readonly PhaseMusic Music = new(BgmId.RevengeTwofold, -0.16f);
    private float StartsAt => DsrP6NidhoggHraesvelgrParts.FightClock(settingsWindow.Overrides.StartsWith);
    public float BgmSecondsAtStart => Music.SecondsIn(StartsAt);

    // Each dragon swings at its main target at these moments and no other.
    public static readonly float[] NidhoggSwingsAt =
        [5.26f, 8.38f, 21.61f, 56.60f, 59.72f, 91.90f, 95.02f, 123.45f, 126.58f, 129.69f, 141.94f];
    public static readonly float[] HraesvelgrSwingsAt =
    [
        5.30f, 8.42f, 21.65f, 24.73f, 56.64f, 59.76f, 62.84f, 82.67f, 85.75f, 88.82f, 91.94f, 95.06f, 123.50f, 126.62f, 129.74f, 141.98f,
    ];

    // The party's gauge, creeping by 220 units every 3 s. UNVERIFIED: how full P5 leaves it is the party's doing.
    private const float GaugeEmptyAt = -67.9f;
    private const float GaugeFullAt = 341.1f;

    public const float NidhoggFalls = 166.60f;
    public const float HraesvelgrBeaten = 168.46f;
    public const float HraesvelgrFalls = 170.51f;
    // UNVERIFIED.
    private const float CorpsesFadeAfter = 3f;

    private const float TheBattleToTheSouthComes = 1.96f;

    private static readonly Placement NidhoggsPlace = new(new Vector3(-P6Geometry.DragonsStand, 0f, 0f), MathF.PI / 2f);
    private static readonly Placement HraesvelgrsPlace = new(new Vector3(P6Geometry.DragonsStand, 0f, 0f), -MathF.PI / 2f);

    private readonly DsrP6WrothFlamesScenario wrothFlames = new()
    {
        FlameBlastAction = Actions.FlameBlast,
        EntangledPyreAction = Actions.EntangledPyre,
        // UNVERIFIED.
        FiresBurnAfter = 2.2f,
    };

    private SimWorld world = null!;
    private SimParty party = null!;
    private PhaseClock clock = null!;
    private DsrP6NidhoggHraesvelgrState state = null!;
    private DsrMistakes mistakes = null!;
    private IScenarioAi<DsrP6NidhoggHraesvelgrState>? ai;
    private SimEnemy? nidhogg, hraesvelgr;
    private HeardInvulnerabilities? invulnerabilities;
    private TopP6LimitBreaks? limitBreaks;

    internal DsrP6NidhoggHraesvelgrState? State => state;
    internal TopP6LimitBreaks? LimitBreaks => limitBreaks;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new DsrP6NidhoggHraesvelgrState(world.Rng, party, settingsWindow.Overrides);
        clock = new PhaseClock(world.Events, state.StartsAt, state.EndsAt);
        mistakes = new DsrMistakes(world);
        invulnerabilities?.Dispose();
        invulnerabilities = new HeardInvulnerabilities(world);
        limitBreaks?.Dispose();
        limitBreaks = new TopP6LimitBreaks(world);
        ResetTheBreaths();
        ResetHealth();
        ResetTheLastCauterizes();

        SpawnTheDragons();
        if (state.StartsWith == DsrP6NidhoggHraesvelgrPart.Wyrmsbreath)
            world.Events.Add(0f, () => new FightSoFar(world, DsrFightSoFar.ThroughTheKingsSecond).Show([nidhogg, hraesvelgr]));
        TheBattleToTheSouth();
        ai = selectedAi is { } index && index < AiStrats.Count ? (IScenarioAi<DsrP6NidhoggHraesvelgrState>)AiStrats[index] : null;
        ai?.Run(state, world);

        world.Events.Add(0f, () =>
        {
            limitBreaks?.Rebuild(clock.RunTime(GaugeEmptyAt), clock.RunTime(GaugeFullAt));
            limitBreaks?.SetGauge(TopP6LimitBreaks.RebuiltBars(state.StartsAt, GaugeEmptyAt, GaugeFullAt));
        });
        clock.Add(-3.19f, () => world.Map.DirectorUpdate(DirectorCheckpoint, 0x1, TheDragonsStep));
        Lines();
        foreach (var at in NidhoggSwingsAt) clock.Add(at, () => Swing(nidhogg, Actions.NidhoggSwing, PartyRole.MainTank));
        foreach (var at in HraesvelgrSwingsAt) clock.Add(at, () => Swing(hraesvelgr, Actions.HraesvelgrSwing, PartyRole.OffTank));

        Wyrmsbreath(0, tethersAt: 11.45f);
        TheMortalVow();
        AkhAfah(0, AkhAfahBarsAt[0]);
        HallowedWings(0, barAt: 42.79f);
        NidhoggDivesUnderTheFirstWings();
        WrothFlames();
        AkhAfah(1, AkhAfahBarsAt[1]);
        HallowedWings(1, barAt: 110.85f);
        clock.Add(112.85f, () => HotWingOrHotTail(1));
        Wyrmsbreath(1, tethersAt: 131.78f);
        TheLastCauterizes();
        TheDragonsFall();
    }

    // P5's music stops just before the dragons come.
    public void RunInstanceEvents(SimWorld instanceWorld) => Music.Play(instanceWorld, StartsAt);

    public void Tick(float delta, float elapsed)
    {
        limitBreaks?.Tick();
        StretchTheTethers();
        ShowTheHealthTether();
        ShowHealth(elapsed);
        wrothFlames.BleedWhoeverStandsInAFire();
        BurnWhoeverActsUnderPyretic(elapsed);
        mistakes.Tick();
        ai?.Tick(state, world, delta);
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        CountTheBreaths(resolved);
        FollowTheVow(resolved);
        wrothFlames.PunishMortalVowPass(resolved);
        BreakTheOath(resolved);
        wrothFlames.LeaveFireWhereAkhMornLanded(resolved);
        wrothFlames.EntangledPyreOnALoneHolder(resolved);
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnStatusLost(StatusLost lost)
    {
        wrothFlames.FlamesGoOff(lost);
        TurnTheDebuffs(lost);
    }

    public void OnTetherEnded(TetherEnded ended) { }

    private void Lines()
    {
        clock.Add(-3.15f, () => world.Map.BattleTalk(BNpcNameId.WanderingMinstrel, BattleTalkId.MinstrelBeforeTheDragons, 5000, style: BattleTalkStyle.Dark));
        clock.Add(2.07f, () => nidhogg?.BattleTalk(P6BattleTalkId.WrigglingMaggots, 4000));
        // UNVERIFIED: that he says it, and as Hraesvelgr, only while his oath holds.
        clock.Add(28.90f, () =>
        {
            if (!OathBroken) hraesvelgr?.BattleTalk(P6BattleTalkId.ISworeToShiva, 4000);
        });
        clock.Add(HraesvelgrBeaten, () => hraesvelgr?.BattleTalk(P6BattleTalkId.IThankThee, 4000));
    }

    // Both come unseen at their places and show and turn targetable together at 0; a later start finds them there. They
    // never turn or walk, only fly to a dive's start and back.
    private void SpawnTheDragons()
    {
        var arrives = state.StartsAt < 0f;
        nidhogg = Dragon(BNpcBaseId.NidhoggP6, BNpcNameId.Nidhogg, LayoutId.NidhoggP6, NidhoggsPlace, 0x10, arrives, null);
        hraesvelgr = Dragon(BNpcBaseId.HraesvelgrP6, BNpcNameId.Hraesvelgr, LayoutId.HraesvelgrP6, HraesvelgrsPlace, null, arrives,
            arrives ? null :
            [
                new SpawnStatus(P6StatusId.HraesvelgrsForm, P6StatusId.HraesvelgrsFormParam), new SpawnStatus(P6StatusId.Neurolink),
                new SpawnStatus(P6StatusId.SolemnVow),
            ]);
        state.Nidhogg = nidhogg;
        state.Hraesvelgr = hraesvelgr;
        wrothFlames.Attach(world, state.WrothFlames, nidhogg);

        world.Events.Add(clock.RunTime(MathF.Max(state.StartsAt, 0f)), () =>
        {
            nidhogg?.SetTarget(MainTarget(PartyRole.MainTank), follow: false);
            hraesvelgr?.SetTarget(MainTarget(PartyRole.OffTank), follow: false);
        });
        clock.Add(0f, () =>
        {
            nidhogg?.SetTargetable(true);
            hraesvelgr?.SetTargetable(true);
            hraesvelgr?.AddStatus(P6StatusId.HraesvelgrsForm, statusParam: P6StatusId.HraesvelgrsFormParam);
            hraesvelgr?.AddStatus(P6StatusId.Neurolink);
            hraesvelgr?.AddStatus(P6StatusId.SolemnVow);
        });
        clock.Add(0.06f, () =>
        {
            Warps.Play(world, nidhogg, ActionTimelineId.WarpEnd);
            Warps.Play(world, hraesvelgr, ActionTimelineId.WarpEnd);
        });
    }

    private SimEnemy? Dragon(uint baseId, uint nameId, uint layoutId, Placement at, byte? attributeFlags, bool arrives, IReadOnlyList<SpawnStatus>? statuses)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: baseId, NameId: nameId, Level: Level, Targetable: !arrives,
            Visibility: arrives ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
            Placement: at, InitialModeAttributeFlags: attributeFlags, LayoutId: layoutId, Statuses: statuses));

    // Its tank, or the other one once he is down.
    private SimCharacter? MainTarget(PartyRole tank) => party.Living(tank) ?? party.Living(DsrLpdu.RolePartner(tank)) ?? party.ActiveMembers().FirstOrDefault();

    private void Swing(SimEnemy? dragon, EnemyAction swing, PartyRole tank)
    {
        if (dragon is null || MainTarget(tank) is not { } target) return;
        if (dragon.Target != target) dragon.SetTarget(target, follow: false);
        dragon.Cast(swing, target);
    }

    private void TheBattleToTheSouth()
    {
        var battle = new DsrBackgroundBattle(world, clock, DsrBackgroundBattle.WhileHraesvelgrFights);
        world.Events.Add(clock.RunTime(MathF.Max(state.StartsAt, TheBattleToTheSouthComes)), () => battle.Arrive());
        battle.Swing(TheBattleToTheSouthComes, HraesvelgrFalls + CorpsesFadeAfter);
    }

    // Off to a dive's start or back, by the warp's own timelines. UNVERIFIED but for Hraesvelgr's in Wroth Flames.
    private void Flies(Func<SimEnemy?> who, float leavesAt, float arrivesAt, Func<Placement> to)
    {
        clock.Add(leavesAt, () => who()?.SetTargetable(false));
        clock.Add(leavesAt + 0.03f, () => who()?.PlayActionTimeline(ActionTimelineId.WarpStart));
        ComesDown(who, arrivesAt, to);
    }

    private void ComesDown(Func<SimEnemy?> who, float arrivesAt, Func<Placement> to)
    {
        clock.Add(arrivesAt, () =>
        {
            who()?.TeleportTo(to());
            who()?.SetTargetable(true);
        });
        clock.Add(arrivesAt + 0.07f, () => who()?.PlayActionTimeline(ActionTimelineId.WarpEnd));
    }

    private static Placement DiveStart(float x, DsrP6Half from)
        => from == DsrP6Half.North
            ? new Placement(new Vector3(x, 0f, -P6Geometry.DiveStarts), 0f)
            : new Placement(new Vector3(x, 0f, P6Geometry.DiveStarts), MathF.PI);

    private void WrothFlames()
    {
        clock.Add(62.88f, () => nidhogg?.Cast(ActionId.WrothFlames, animationLock: 2.6f));
        Flies(() => hraesvelgr, 65.86f, 67.02f, () => wrothFlames.DiveStart);
        clock.Add(66.89f, wrothFlames.HandOutFlames);
        // UNVERIFIED: the three waves' arrivals.
        clock.Add(67.51f, () => wrothFlames.SpawnOrbs(0));
        clock.Add(69.53f, () => wrothFlames.SpawnOrbs(1));
        clock.Add(72.71f, () => wrothFlames.SpawnOrbs(2));
        clock.Add(68.18f, () => AkhMorn(DsrActions.AkhMorn, 0));
        clock.Add(71.25f, () => hraesvelgr?.Cast(DsrActions.HraesvelgrCauterize));
        clock.Add(74.49f, () => wrothFlames.FlameBlast(0));
        clock.Add(76.24f, () => hraesvelgr?.SetTargetable(false));
        clock.Add(76.49f, () => wrothFlames.FlameBlast(1));
        clock.Add(77.82f, () => AkhMorn(DsrActions.AkhMornFollowUp, 1));
        clock.Add(79.38f, () => AkhMorn(DsrActions.AkhMornFollowUp, 2));
        clock.Add(79.49f, () => wrothFlames.FlameBlast(2));
        clock.Add(80.94f, () => AkhMorn(DsrActions.AkhMornFollowUp, 3));
        ComesDown(() => hraesvelgr, 81.43f, () => HraesvelgrsPlace);
        clock.Add(82.59f, () => HotWingOrHotTail(0));
    }

    private void AkhMorn(EnemyAction hit, int nth)
        => nidhogg?.Cast(hit, wrothFlames.AkhMornTarget(nth));

    private void HotWingOrHotTail(int turn)
    {
        if (state.Band[turn] == DsrP6Band.HotWing) wrothFlames.HotWing();
        else wrothFlames.HotTail();
    }

    // Mortal Vow goes with Nidhogg, and so does its Atonement. UNVERIFIED: that Hraesvelgr stands beaten for these 2 s and
    // only then goes down.
    private void TheDragonsFall()
    {
        clock.Add(NidhoggFalls, () =>
        {
            nidhogg?.Defeat(CorpsesFadeAfter);
            foreach (var member in party.ActiveMembers())
            {
                member.RemoveStatus(StatusId.MortalVow);
                member.RemoveStatus(StatusId.MortalAtonement);
            }
        });
        clock.Add(HraesvelgrBeaten, () =>
        {
            hraesvelgr?.CancelCast(CastCancelReason.Interrupted);
            hraesvelgr?.RemoveStatus(P6StatusId.HraesvelgrsForm);
            hraesvelgr?.RemoveStatus(P6StatusId.Neurolink);
        });
        clock.Add(HraesvelgrFalls, () => hraesvelgr?.Defeat(CorpsesFadeAfter));
    }
}
