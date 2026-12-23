using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P5KingThordan;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

// DSR P5 from just before Death of the Heavens to the Meteor Circles: Doom on four, Heavy Impact's
// rings walking out from Guerrique while Lightning Storm spreads everyone around the dives, the
// cleansing puddles Wings of Salvation leaves where the non-Dooms stood, then the markers' Burning
// Chains broken by Faith Unmoving's knockback under the two gazes, and Heavensflame's spreads.
public sealed class DsrP5DeathOfTheHeavensScenario : IScenario
{
    public string Name => "Death of the Heavens";
    public IPhase Phase => DsrZone.P5;
    public float BgmSecondsAtStart => 84.4f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP5DeathOfTheHeavensAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP5DeathOfTheHeavensSettingsWindow settingsWindow = new();

    // UNVERIFIED: both only bounded; a chain holds at 34y and is gone by 36y, set to the strict end,
    // and a puddle cleanses somewhere between 1y and 1.5y.
    private const float ChainBreakDistance = 36f;
    // UNVERIFIED: the whole phase's own; it breaks somewhere from 32y to 36y.
    private const float PhaseChainBreakDistance = 34f;
    private const float PuddleReach = 1.5f;
    private const float PuddleShowsAfterResolve = 0.78f;
    private const float SpentPuddleFadeOut = 3.2f;
    private const float ChainsAfterMarkers = 4f;

    private SimWorld world = null!;
    private DsrP5DeathOfTheHeavensState state = null!;
    private SimEnemy? thordan, grinnaux, charibert, noudenet, guerrique, zephirin, vedrfolnir, vidofnir, darkscale;
    private readonly List<SimEnemy> meteorCircles = new();
    private readonly List<SimEventObject> livePuddles = new();
    private Twisters twisters = null!;

    // The whole phase's actors when it hosts this one (P5 King Thordan II), which has the Meteor Circles and all after.
    private DsrP5Court? court;

    // Where Wings of Salvation's circles were put down, and each player's symbol once they are out.
    internal List<Vector3> Wings { get; } = [];
    internal IReadOnlyDictionary<PartyRole, PlaystationMarker> Symbols { get; private set; } = new Dictionary<PartyRole, PlaystationMarker>();

    public void Run(SimWorld worldParam, int? selectedAi)
        => Play(worldParam, new DsrP5DeathOfTheHeavensState(worldParam.Rng, worldParam.Party.PlayerRole, settingsWindow.Overrides),
            selectedAi is { } idx && idx < AiStrats.Count ? (IScenarioAi<DsrP5DeathOfTheHeavensState>)AiStrats[idx] : null, null);

    // Plays `rolled` from `startsAt` on this scenario's own clock, on the actors of the phase hosting it when there is one.
    internal void Play(SimWorld worldParam, DsrP5DeathOfTheHeavensState rolled, IScenarioAi<DsrP5DeathOfTheHeavensState>? ai, DsrP5Court? hosting,
        float startsAt = 0f)
    {
        world = worldParam;
        state = rolled;
        court = hosting;
        var clock = new PhaseClock(world.Events, startsAt);
        Wings.Clear();
        Symbols = new Dictionary<PartyRole, PlaystationMarker>();
        meteorCircles.Clear();
        livePuddles.Clear();
        twisters = new Twisters(world, EObjId.Twister, DirectorEventId, TwisterSpec.ShowsAfterSnapshot, TwisterSpec.Reach, TwisterSpec.AvoidRadius);
        ai?.Run(state, world);

        if (court is null)
        {
            world.Events.Add(0.00f, SpawnActors);
            world.Events.Add(41.28f, SpawnMeteorCircles);
            world.Events.Add(43.28f, () => ListInEnemyList(meteorCircles, true));
        }
        else
        {
            TakeOver(court);
            clock.Add(0.00f, LineUp);
        }
        clock.Add(0.00f, DesignateDoomed);
        clock.Add(0.92f, KnightsAppear);
        clock.Add(2.00f, () => thordan?.Cast(ActionId.DeathOfTheHeavens, animationLock: 3.1f));
        clock.Add(6.73f, () => thordan?.VoiceLine(VoiceLineId.DeathOfTheHeavens));
        clock.Add(9.07f, () => thordan?.SetTargetable(false));
        clock.Add(9.10f, () => Warp([thordan, vedrfolnir], ActionTimelineId.WarpStart));
        clock.Add(9.10f, () => Warp([vidofnir, darkscale], ActionTimelineId.WarpStart2));
        clock.Add(9.17f, () => Warp([noudenet, guerrique, zephirin, charibert, grinnaux], ActionTimelineId.WarpStart));
        clock.Add(10.60f, LandForDeathOfTheHeavens);
        clock.Add(10.67f, () => Warp([guerrique, zephirin, thordan, vedrfolnir], ActionTimelineId.WarpEnd));
        clock.Add(10.67f, () => Warp([vidofnir, darkscale], ActionTimelineId.WarpEnd2));
        clock.Add(10.78f, () => ListInEnemyList([vidofnir, zephirin, darkscale, vedrfolnir, guerrique], true));
        clock.Add(12.88f, () => world.Map.AddEffect(MapEffect.EyeOpens, (byte)state.Eye.Index()));
        clock.Add(13.00f, () => darkscale?.Cast(court is null ? Actions.Deathstorm : DsrP5Actions.Deathstorm));
        clock.Add(15.20f, () => guerrique?.Cast(ActionId.HeavyImpact, animationLock: 3.1f));
        clock.Add(15.20f, () => guerrique?.CastFromHelper(court is null ? Actions.HeavyImpactHit : DsrP5Actions.HeavyImpactHit));
        clock.Add(17.10f, () => zephirin?.Cast(Actions.SpearOfTheFury));
        clock.Add(17.10f, () => vedrfolnir?.Cast(Actions.TwistingDive));
        clock.Add(17.10f, () => darkscale?.Cast(Actions.Cauterize));
        clock.Add(17.10f, () => thordan?.Cast(ActionId.LightningStorm, animationLock: 2.1f));
        clock.Add(17.10f, () => vidofnir?.Cast(ActionId.WingsOfSalvation, animationLock: 3.1f));
        clock.Add(22.13f, () => Warp([noudenet, charibert, grinnaux], ActionTimelineId.WarpEnd));
        clock.Add(22.57f, () => Leave(guerrique));
        clock.Add(22.82f, () => ListInEnemyList([charibert, grinnaux, noudenet], true));
        clock.Add(23.13f, () => HeavyImpactRing(0));
        clock.Add(23.20f, WingsOfSalvation);
        clock.Add(23.25f, LightningStorm);
        clock.Add(23.75f, twisters.LeaveWhereEveryoneStands);
        clock.Add(25.00f, () => HeavyImpactRing(1));
        clock.Add(26.87f, () => HeavyImpactRing(2));
        clock.Add(27.18f, () => Leave(zephirin));
        clock.Add(28.13f, twisters.Fade);
        clock.Add(28.77f, () => HeavyImpactRing(3));
        clock.Add(29.20f, twisters.Despawn);
        clock.Add(29.21f, () => ListInEnemyList([darkscale, vedrfolnir], false));
        clock.Add(31.23f, MarkPlaystationAndChainPairs);
        clock.Add(31.28f, () => charibert?.Cast(ActionId.Heavensflame, animationLock: 2.1f));
        clock.Add(31.28f, () => thordan?.Cast(ActionId.DragonsGaze, animationLock: 2.1f));
        clock.Add(32.37f, () => noudenet?.Cast(ActionId.HolyMeteor, animationLock: 2.1f));
        clock.Add(32.37f, () => grinnaux?.Cast(Actions.FaithUnmoving));
        clock.Add(35.42f, () => ListInEnemyList([vidofnir], false));
        clock.Add(35.48f, () => Warp([vidofnir], ActionTimelineId.WarpStart2));
        clock.Add(36.37f, () => world.Map.AddEffect(MapEffect.EyeGlares, (byte)state.Eye.Index()));
        clock.Add(36.43f, Gazes);
        clock.Add(37.30f, () => world.Map.AddEffect(MapEffect.EyeCloses, (byte)state.Eye.Index()));
        clock.Add(38.33f, HolyChainOnUnbrokenChains);
        clock.Add(38.57f, () => Warp([thordan], ActionTimelineId.WarpStart));
        clock.Add(38.85f, Heavensflame);
        clock.Add(40.97f, PulseMeteorCircleMarks);
        clock.Add(41.63f, () => Leave(grinnaux));
        clock.Add(41.70f, () => Leave(charibert));
        clock.Add(42.47f, () => Leave(noudenet));
    }

    public void RunInstanceEvents(SimWorld instanceWorld) => instanceWorld.Party.LimitBreak.Set(2f);

    public void OnActionResolved(ActionResolved resolved) => LeavePuddleWhereWingsLanded(resolved);

    public void OnStatusLost(StatusLost lost) => KillUncleansedDoom(lost);

    public void Tick(float delta, float elapsed)
    {
        CleanseWhoeverStepsInAPuddle();
        twisters.SetOffSteppedInto((stepper, spot) => thordan?.CastFromHelper(Actions.Twister, stepper, at: new Placement(spot, 0f)));
    }

    private void DesignateDoomed()
    {
        foreach (var role in state.Doomed)
            world.Party.Get(role)?.Designate(Designations.Doomed);
    }

    private void SpawnActors()
    {
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KingThordanP5,
            NameId: BNpcNameId.KingThordan,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, 0f),
            InitialModeAttributeFlags: 0x10,
            LayoutId: LayoutId.KingThordanP5,
            Appearance: Appearance.KingThordan,
            Statuses: [new SpawnStatus(StatusId.LightOfAscalon, 1)],
            AnimationState: 0x11));
        grinnaux = SpawnHidden(BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux, LayoutId.SerGrinnaux, Appearance.SerGrinnaux, new Placement(new Vector3(-8.49f, 0f, -8.49f), 0.79f));
        charibert = SpawnHidden(BNpcBaseId.SerCharibert, BNpcNameId.SerCharibert, LayoutId.SerCharibert, Appearance.SerCharibert, new Placement(new Vector3(8.49f, 0f, -8.49f), -0.79f));
        noudenet = SpawnHidden(BNpcBaseId.SerNoudenet, BNpcNameId.SerNoudenet, LayoutId.SerNoudenet, Appearance.SerNoudenet, new Placement(new Vector3(-8.49f, 0f, 8.49f), 2.36f));
        zephirin = SpawnHidden(BNpcBaseId.SerZephirin, BNpcNameId.SerZephirin, LayoutId.SerZephirin, Appearance.SerZephirin, new Placement(new Vector3(0f, 0f, 12f), MathF.PI));
        guerrique = SpawnHidden(BNpcBaseId.SerGuerrique, BNpcNameId.SerGuerrique, LayoutId.SerGuerrique, Appearance.SerGuerrique, new Placement(new Vector3(8.49f, 0f, 8.49f), -2.36f));
        vidofnir = SpawnHidden(BNpcBaseId.VidofnirP5, BNpcNameId.Vidofnir, LayoutId.VidofnirP5, null, new Placement(new Vector3(-15f, 0f, 0f), MathF.PI / 2f));
        darkscale = SpawnHidden(BNpcBaseId.DarkscaleP5, BNpcNameId.Darkscale, LayoutId.DarkscaleP5, null, new Placement(new Vector3(0f, 0f, -15f), 0f));
        vedrfolnir = SpawnHidden(BNpcBaseId.Vedrfolnir, BNpcNameId.Vedrfolnir, LayoutId.Vedrfolnir, null, new Placement(new Vector3(15f, 0f, 0f), -MathF.PI / 2f), modeAttributeFlags: 0x10);
    }

    private void TakeOver(DsrP5Court of)
        => (thordan, grinnaux, charibert, noudenet, guerrique, zephirin, vedrfolnir, vidofnir, darkscale)
            = (of.Thordan, of.Grinnaux, of.Charibert, of.Noudenet, of.Guerrique, of.Zephirin, of.Vedrfolnir, of.Vidofnir, of.Darkscale);

    // Where SpawnActors has them, for actors the hosting phase spawned elsewhere.
    private void LineUp()
    {
        grinnaux?.TeleportTo(new Placement(new Vector3(-8.49f, 0f, -8.49f), 0.79f));
        charibert?.TeleportTo(new Placement(new Vector3(8.49f, 0f, -8.49f), -0.79f));
        noudenet?.TeleportTo(new Placement(new Vector3(-8.49f, 0f, 8.49f), 2.36f));
        zephirin?.TeleportTo(new Placement(new Vector3(0f, 0f, 12f), MathF.PI));
        guerrique?.TeleportTo(new Placement(new Vector3(8.49f, 0f, 8.49f), -2.36f));
        vidofnir?.TeleportTo(new Placement(new Vector3(-15f, 0f, 0f), MathF.PI / 2f));
        darkscale?.TeleportTo(new Placement(new Vector3(0f, 0f, -15f), 0f));
        vedrfolnir?.TeleportTo(new Placement(new Vector3(15f, 0f, 0f), -MathF.PI / 2f));
    }

    private SimEnemy? SpawnHidden(uint bnpcBaseId, uint nameId, uint layoutId, NpcAppearance? appearance, Placement placement, byte? modeAttributeFlags = null)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: placement,
            InitialModeAttributeFlags: modeAttributeFlags,
            LayoutId: layoutId,
            Appearance: appearance));

    private void KnightsAppear()
    {
        foreach (var knight in new[] { noudenet, guerrique, zephirin, charibert, grinnaux })
            knight?.PlayActionTimeline(TimelineId.KnightAppears);
        Warp([vedrfolnir], ActionTimelineId.WarpEnd);
        Warp([vidofnir, darkscale], ActionTimelineId.WarpEnd2);
    }

    private static void Warp(SimEnemy?[] actors, ushort timeline)
    {
        foreach (var actor in actors) actor?.PlayActionTimeline(timeline);
    }

    private static void ListInEnemyList(IEnumerable<SimEnemy?> actors, bool listed)
    {
        foreach (var actor in actors) actor?.SetVisibleInEnemyList(listed);
    }

    private static void Leave(SimEnemy? knight)
    {
        knight?.SetVisibleInEnemyList(false);
        knight?.PlayActionTimeline(TimelineId.KnightLeaves);
    }

    // The knights as Guerrique north, the dragons as Darkscale north.
    private void LandForDeathOfTheHeavens()
    {
        guerrique?.TeleportTo(state.Guerrique.Apply(new Placement(new Vector3(0f, 0f, -9f), 0f)));
        noudenet?.TeleportTo(state.Guerrique.Apply(new Placement(new Vector3(0f, 0f, 9f), MathF.PI)));
        charibert?.TeleportTo(state.Guerrique.Apply(new Placement(new Vector3(9f, 0f, 0f), -MathF.PI / 2f)));
        grinnaux?.TeleportTo(state.Guerrique.Apply(new Placement(Vector3.Zero, 0f)));
        zephirin?.TeleportTo(state.Darkscale.Apply(new Placement(new Vector3(19.92f, 0f, -11.5f), -1.05f)));
        vedrfolnir?.TeleportTo(state.Darkscale.Apply(new Placement(new Vector3(19.92f, 0f, 11.5f), -2.09f)));
        vidofnir?.TeleportTo(state.Darkscale.Apply(new Placement(new Vector3(-23f, 0f, 0f), MathF.PI / 2f)));
        darkscale?.TeleportTo(state.Darkscale.Apply(new Placement(new Vector3(0f, 0f, -23f), 0f)));
        thordan?.TeleportTo(state.Thordan.Apply(new Placement(new Vector3(0f, 0f, -25f), 0f)));
    }

    private void HeavyImpactRing(int ring) => guerrique?.CastFromHelper((court is null ? Actions.HeavyImpactRings : DsrP5Actions.HeavyImpactRings)[ring]);

    private IEnumerable<SimCharacter> Alive() => world.Party.ActiveMembers().Where(m => m.IsAlive());

    private void WingsOfSalvation()
    {
        foreach (var member in Alive())
            if (member is ISimPartyMember { Role: var role } && !state.IsDoomed(role))
            {
                Wings.Add(member.Position);
                vidofnir?.CastFromHelper(Actions.WingsOfSalvationHit, member.Position, at: new Placement(member.Position, MathF.PI));
            }
    }

    private void LeavePuddleWhereWingsLanded(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != ActionId.WingsOfSalvationHit) return;
        var spot = resolved.Origin.Position;
        world.Events.Add(PuddleShowsAfterResolve, () => SpawnPuddle(spot));
    }

    private void SpawnPuddle(Vector3 spot)
    {
        if (world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = EObjId.WingsOfSalvationPuddle,
                Placement = new Placement(spot, 0f),
                EventId = DirectorEventId,
                TargetableStatus = 5,
                Arg2 = (0x50u + (uint)livePuddles.Count) << 16 | 3,
            }) is { } puddle)
            livePuddles.Add(puddle);
    }

    // The first to step in spends it, Doomed or not.
    private void CleanseWhoeverStepsInAPuddle()
    {
        foreach (var puddle in livePuddles.ToList())
        {
            var stepper = Alive().FirstOrDefault(m => Vector3.Distance(m.Position, puddle.Position) <= PuddleReach);
            if (stepper is null) continue;
            stepper.RemoveStatus(StatusId.Doom);
            puddle.DirectorEObjMod(7);
            world.Events.Add(SpentPuddleFadeOut, puddle.Despawn);
            livePuddles.Remove(puddle);
        }
    }

    private static void KillUncleansedDoom(StatusLost lost)
    {
        if (lost is { StatusId: StatusId.Doom, Reason: StatusLossReason.Expired })
            lost.Holder.DieOfStatus(lost.StatusId, "Doom ran out; step into a Wings of Salvation puddle to cleanse it");
    }

    private void LightningStorm()
    {
        foreach (var member in Alive().ToList())
            thordan?.CastFromHelper(Actions.LightningStormHit, member);
    }

    private void MarkPlaystationAndChainPairs()
    {
        var markers = state.Markers(Circles(world, state));
        Symbols = markers;
        foreach (var member in Alive())
            if (markers.TryGetValue(((ISimPartyMember)member).Role, out var marker))
                member.AttachLockonVfx(LockonId.Circle + (uint)marker);
        world.Events.Add(ChainsAfterMarkers, () => ChainMarkedPairs(markers));
    }

    // The two living Dooms standing farthest apart.
    public static IReadOnlyCollection<PartyRole> Circles(SimWorld world, DsrP5DeathOfTheHeavensState state)
    {
        var doomed = world.Party.ActiveMembers()
            .Where(m => m.IsAlive() && m is ISimPartyMember { Role: var role } && state.IsDoomed(role))
            .Cast<ISimPartyMember>().ToList();
        return doomed.SelectMany(a => doomed.Where(b => a.Role < b.Role).Select(b => (a, b)))
            .OrderByDescending(pair => Vector3.DistanceSquared(pair.a.Position, pair.b.Position))
            .Select(pair => new[] { pair.a.Role, pair.b.Role })
            .FirstOrDefault() ?? doomed.Select(m => m.Role).ToArray();
    }

    private void ChainMarkedPairs(IReadOnlyDictionary<PartyRole, PlaystationMarker> markers)
    {
        foreach (var pair in markers.GroupBy(e => e.Value))
        {
            var members = pair.Select(e => world.Party.Get(e.Key)).Where(m => m is not null && m.IsAlive()).ToList();
            if (members.Count != 2) continue;
            world.Tether(members[0], members[1], TetherId.BurningChains, duration: 15f, debuffStatusId: StatusId.BurningChains)
                .BreaksWhen(t => t.StretchGt(court is null ? ChainBreakDistance : PhaseChainBreakDistance));
        }
    }

    private void HolyChainOnUnbrokenChains()
    {
        var unbroken = world.Children.OfType<SimTether>().Where(t => t.IsActive && t.TetherId == TetherId.BurningChains).ToList();
        if (unbroken.Count == 0) return;
        thordan?.CastFromHelper(court is null ? Actions.HolyChain : DsrP5Actions.HolyChain);
        foreach (var chain in unbroken) chain.Despawn();
    }

    private void Gazes()
    {
        thordan?.CastFromHelper(court is null ? Actions.DragonsGazeHit : DsrP5Actions.DragonsGazeHit);
        thordan?.CastFromHelper(court is null ? Actions.DragonsGlory : DsrP5Actions.DragonsGlory, at: state.Eye.Apply(new Placement(new Vector3(0f, 6.5f, -Geometry.P5EyeRadius), 0f)));
    }

    private void Heavensflame()
    {
        foreach (var member in Alive().ToList())
            charibert?.CastFromHelper(Actions.HeavensflameHit, member);
    }

    private void PulseMeteorCircleMarks()
    {
        foreach (var mark in world.Children.OfType<SimEventObject>().Where(o => o.EObjRowId == EObjId.MeteorCircleMark))
            mark.PlayBeat(1, 0x2);
    }

    private void SpawnMeteorCircles()
    {
        foreach (var point in Direction.All)
            if (SpawnMeteorCircle(world, point) is { } meteor)
                meteorCircles.Add(meteor);
    }

    internal static SimEnemy? SpawnMeteorCircle(SimWorld world, Direction point) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: BNpcBaseId.MeteorCircle,
        NameId: BNpcNameId.MeteorCircle,
        Level: Level,
        Targetable: true,
        EnemyList: EnemyListMode.Manual,
        Placement: point.Apply(new Placement(new Vector3(0f, 0f, -14f), 0f)),
        DisplayFlags: 0x40003,
        Engaged: false,
        LayoutId: LayoutId.MeteorCircle));
}
