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
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P7DragonKing.DsrP7Constants;
using static AnoMech.Scenarios.Dsr.P7DragonKing.DsrP7Timeline;
using Actions = AnoMech.Scenarios.Dsr.P7DragonKing.DsrP7Actions;

namespace AnoMech.Scenarios.Dsr.P7DragonKing;

// Dragon-king Thordan, from Alternative End and his arrival to his sixteenth Trinity and the enrage's bar he falls under.
// He stands in the middle and only turns: eight Edges, each with a red or blue sword, and two Trinities after each. His
// facing as an Edge's bar starts lays out its three places, so the tanks pass him over just after. Exaflare's Edge and
// the sword are the Exaflare's Edge drill's own pieces.
public sealed class DsrP7DragonKingScenario : IScenario, IStartsFromAPart
{
    public string Name => "Dragon-king Thordan";
    public IPhase Phase => DsrZone.P7;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly DsrP7DragonKingSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new DsrP7DragonKingLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    // His track starts as he turns targetable. UNVERIFIED: taken from the phase before, whose own does.
    private const float MusicAt = -0.47f;
    private const float LastTrackStopsAt = -3.51f;
    private float StartsAt => DsrP7DragonKingParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, DsrP7DragonKingParts.All));
    public float BgmSecondsAtStart => MathF.Max(0f, StartsAt - MusicAt);

    // What he calls out with each kind's first Edge starts this much before its bar.
    private const float SpeaksBefore = 0.07f;
    // How long he holds still after each: through Akh Morn's last hit, for its Edge. UNVERIFIED beyond that.
    private const float BarLock = 4.1f;
    private const float AkhMornBarLock = 2.3f;
    private const float AkhMornSwingLock = 1.5f;
    private const float TrinityLock = 1.5f;
    private const float TowerRadius = 8f;

    private static readonly Placement KingsPlace = new(new Vector3(0f, 0f, -12f), 0f);
    private static readonly Placement AlphinaudsPlace = new(new Vector3(7f, 0f, 8f), 2.78f);

    // Whichever way he faces himself.
    private const float TowersAndBlastsFace = 0f;

    private SimWorld world = null!;
    private DsrP7DragonKingState state = null!;
    private PhaseClock clock = null!;
    private HeardInvulnerabilities? invulnerabilities;
    private DsrMistakes mistakes = null!;
    private IScenarioAi<DsrP7DragonKingState>? ai;
    private SimEnemy? king;
    private SimEnemy? thordan;
    private DsrP7Enmity? enmity;

    internal DsrP7DragonKingState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP7DragonKingState(world.Rng, settingsWindow.Overrides);
        (king, thordan, enmity) = (null, null, null);
        clock = new PhaseClock(world.Events, state.StartsAt);
        invulnerabilities?.Dispose();
        invulnerabilities = new HeardInvulnerabilities(world);
        mistakes = new DsrMistakes(world);
        ai = selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<DsrP7DragonKingState>)AiStrats[idx] : null;
        ai?.Run(state, world);

        if (state.StartsWith == DsrP7DragonKingPart.FirstExaflare) Arrival();
        else world.Events.Add(0f, StandWhereTheRunStarts);
        for (var i = 0; i < Edges.Count; i++)
        {
            var (edge, flames) = (Edges[i], state.Flames[i]);
            clock.Add(edge.At, () => StartEdge(edge, flames));
        }
        for (var i = 0; i < TrinitiesAt.Count; i++)
        {
            var trinity = i;
            clock.Add(TrinitiesAt[i], () => thordan?.Cast(P7ActionId.Trinity, animationLock: TrinityLock));
            clock.Add(TrinitiesAt[i] + TrinityHitsAfter, () => TrinityHits(trinity));
        }
        Speaks(BattleTalkId.ExaflaresEdge, Edges[0].At);
        Speaks(P7BattleTalkId.AkhMornsEdge, Edges[1].At);
        Speaks(P7BattleTalkId.GigaflaresEdge, Edges[2].At);
        Speaks(P7BattleTalkId.MornAfahsEdge, MornAfahAt);
        clock.Add(MornAfahAt, MornAfah);
        clock.Add(FallsAt, Fall);
    }

    // UNVERIFIED: that the track of the phase before still plays, and when it stops, as his own.
    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        if (StartsAt >= MusicAt) return;
        instanceWorld.Events.Add(0f, () => instanceWorld.SwitchBgm(BgmId.RevengeTwofold));
        instanceWorld.Events.Add(LastTrackStopsAt - StartsAt, () => instanceWorld.SwitchBgm(NoBgm));
        instanceWorld.Events.Add(MusicAt - StartsAt, () => instanceWorld.SwitchBgm(BgmId.Dragonsong));
    }

    public void Tick(float delta, float elapsed)
    {
        mistakes.Tick();
        enmity?.Tick();
        ai?.Tick(state, world, delta);
    }

    public void OnStatusAdded(StatusAdded added) => mistakes.Hear(added);

    public void OnActionResolved(ActionResolved resolved)
    {
        if (Actions.IsAkhMornTower(resolved.Action) && resolved.Hits.Count == 0) thordan?.CastFromHelper(Actions.AkhMornEmpty);
    }

    // The king ends the world from the north of the last phase's arena and is gone with it in a white flash, out of which
    // the new floor breaks open at -4.8; a second flash hides the dragon-king until about 0.9. The flashes and the floor
    // are map effects not known, so the arenas change at once and he is seen as soon as he stands there. UNVERIFIED: when
    // behind the first flash the arena changes, that he stands there before he can be targeted, and which way he first
    // faces.
    private void Arrival()
    {
        SimEnemy? estinien = null, alphinaud = null;
        world.Events.Add(0f, () =>
        {
            world.Map.SetWeather(TheEndOfTheWorldsWeather, 0f);
            estinien = SpawnOnlooker(P7BNpcBaseId.Estinien, P7BNpcNameId.Estinien, default, EstiniensLooks, EstinienKneels);
            alphinaud = SpawnOnlooker(P7BNpcBaseId.Alphinaud, P7BNpcNameId.Alphinaud, AlphinaudsPlace, AlphinaudsLooks);
        });
        world.Events.Add(0f, () => king = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KingThordanP5,
            NameId: BNpcNameId.KingThordan,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Placement: KingsPlace,
            InitialModeAttributeFlags: 0x10,
            LayoutId: LayoutId.KingThordanP5,
            Appearance: Appearance.KingThordan,
            Statuses: [new SpawnStatus(StatusId.LightOfAscalon, 1)],
            AnimationState: 0x11)));
        clock.Add(AlternativeEndAt, () => king?.CastFromHelper(Actions.AlternativeEnd));
        clock.Add(WhiteFlashAt, () =>
        {
            foreach (var gone in new[] { king, estinien, alphinaud }) gone?.FadeOut();
            world.Map.SetPhaseWeather(Phase.Weather, freshLoad: false);
        });
        clock.Add(-3.05f, () => world.Map.BattleTalk(BNpcNameId.WanderingMinstrel, P7BattleTalkId.TheDragonKingArises, 5000, style: BattleTalkStyle.Dark));
        clock.Add(SpawnsAt, () => SpawnThordan(targetable: false));
        clock.Add(TargetableAt, () => thordan?.SetTargetable(true));
    }

    // `body` in the gear the game's sheet gives him. UNVERIFIED: how either holds himself.
    private SimEnemy? SpawnOnlooker(uint bnpcBaseId, uint nameId, Placement at, byte[] body, byte modelState = 0)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Placement: at,
            IsHostile: false,
            Appearance: (Natives.Data.BNpcBase(bnpcBaseId)?.Gear ?? new NpcAppearance()) with { Customize = body },
            ModelState: modelState));

    private void StandWhereTheRunStarts()
    {
        SpawnThordan(targetable: true);
        foreach (var left in state.LeftByTheTrinities())
        {
            if (world.Party.Get(left.Seat) is not { } member) continue;
            var status = member.AddStatus(left.StatusId, left.Seconds, statusParam: SimStatus.IsStacking(left.StatusId) ? (ushort)left.Stacks : null);
            if (thordan is not null) status.ShownAsFrom(thordan);
        }
    }

    private void SpawnThordan(bool targetable)
    {
        var edge = (int)state.StartsWith;
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.DragonKingThordan,
            NameId: BNpcNameId.DragonKingThordan,
            Level: Level,
            Targetable: targetable,
            Placement: new Placement(Vector3.Zero, state.FacingAt(edge)),
            LayoutId: LayoutId.DragonKingThordan));
        if (thordan is null) return;
        var first = DsrP7DragonKingState.FirstAfter(edge - 1);
        enmity = new DsrP7Enmity(world, thordan, first, DsrLpdu.RolePartner(first));
        (state.Thordan, state.Enmity) = (thordan, enmity);
    }

    private void Speaks(uint line, float bar) => clock.Add(bar - SpeaksBefore, () => thordan?.BattleTalk(line, 4000));

    private void StartEdge(DsrP7Edge edge, bool flames)
    {
        if (thordan is not { } boss) return;
        state.EdgeFacing = boss.Rotation;
        switch (edge.Kind)
        {
            case DsrP7EdgeKind.Exaflare:
                DsrP7ExaflaresEdgePlay.Play(world, boss, state.Exaflares[edge.Nth]);
                break;
            case DsrP7EdgeKind.AkhMorn:
                AkhMorn(boss, edge, flames);
                break;
            case DsrP7EdgeKind.Gigaflare:
                Gigaflare(boss, edge, flames);
                break;
        }
    }

    private void AkhMorn(SimEnemy boss, DsrP7Edge edge, bool flames)
    {
        var facing = state.EdgeFacing;
        boss.Cast(P7ActionId.AkhMornsEdge, animationLock: AkhMornBarLock);
        foreach (var corner in DsrP7Corners.All)
            boss.CastFromHelper(Actions.AkhMornFirstHit[corner], at: new Placement(corner.At(TowerRadius, facing), TowersAndBlastsFace));
        DsrP7ExaflaresEdgePlay.Sword(world, boss, flames, edge.SwordAfter);
        for (var again = 0; again < edge.Hits - 1; again++)
        {
            var last = again == edge.Hits - 2;
            world.Events.Add(AkhMornSwingsAfter + again * AkhMornEvery,
                () => boss.Cast(last ? P7ActionId.AkhMornsEdgeLastSwing : P7ActionId.AkhMornsEdgeSwing, animationLock: AkhMornSwingLock));
            world.Events.Add(AkhMornHitsAgainAfter + again * AkhMornEvery, () =>
            {
                foreach (var corner in DsrP7Corners.All)
                    boss.CastFromHelper(Actions.AkhMornHitsAgain(corner), at: new Placement(corner.At(TowerRadius, facing), TowersAndBlastsFace));
            });
        }
    }

    private void Gigaflare(SimEnemy boss, DsrP7Edge edge, bool flames)
    {
        boss.Cast(P7ActionId.GigaflaresEdge, animationLock: BarLock);
        for (var blast = 0; blast < Actions.GigaflareBlasts.Count; blast++)
            boss.CastFromHelper(Actions.GigaflareBlasts[blast], at: new Placement(state.Gigaflares[edge.Nth].At(blast, state.EdgeFacing), TowersAndBlastsFace));
        DsrP7ExaflaresEdgePlay.Sword(world, boss, flames, edge.SwordAfter);
    }

    // On whoever is first, second and nearest as they land, not as he swings.
    private void TrinityHits(int trinity)
    {
        if (thordan is not { } boss || enmity is null) return;
        var nearest = world.Party.ActiveMembers().Where(member => member.IsAlive()).MinBy(member => member.Placement().DistanceSq(boss.Position));
        (EnemyAction Hit, SimCharacter? On)[] hits =
            [(Actions.TrinityDark, enmity.First), (Actions.TrinityLight, enmity.Second), (Actions.TrinityNearest(DsrP7DragonKingState.Baiter(trinity)), nearest)];
        foreach (var (hit, on) in hits)
            if (on is not null) boss.CastFromHelper(hit, on, at: on.Placement());
    }

    private void MornAfah()
    {
        if (thordan is not { } boss) return;
        boss.Cast(P7ActionId.MornAfahsEdge, animationLock: BarLock);
        foreach (var corner in DsrP7Corners.All)
            boss.CastFromHelper(P7ActionId.MornAfahsEdgeTower[corner], at: new Placement(corner.At(TowerRadius, boss.Rotation), TowersAndBlastsFace));
    }

    // His towers go with him.
    private void Fall()
    {
        foreach (var helper in world.Children.OfType<SimEnemy>().Where(e => e.IsCasting && P7ActionId.MornAfahsEdgeTower.Values.Contains(e.CastActionId)).ToList())
            helper.CancelCast(CastCancelReason.Cancelled);
        thordan?.Defeat(corpseFadeDelay: 3f);
    }
}
