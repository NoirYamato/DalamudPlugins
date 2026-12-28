using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P1Fatebreaker.FruP1Constants;
using Actions = AnoMech.Scenarios.Fru.P1Fatebreaker.FruP1Actions;

namespace AnoMech.Scenarios.Fru.P1Fatebreaker;

// Fatebreaker's phase, from the pull to his fall: Cyclonic Break, Powder Mark Trail, Utopian Sky and its images, the
// images' Cyclonic Break with Turn of the Heavens, both Burnt Strikes and Bound of Faith, Burnished Glory, Fall of
// Faith, then Burnt Strike from the middle with its towers. No health is played: he falls just before his enrage. He
// swings at his target between his casts: the main tank, the off tank from the first Powder Mark Trail and the main
// tank again from the second.
public sealed class FruP1FatebreakerScenario : IScenario, IStartsFromAPart
{
    public string Name => "Fatebreaker";
    public IPhase Phase => FruZone.P1;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    private readonly FruP1FatebreakerSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new FruP1FatebreakerLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    public float BgmSecondsAtStart
        => FruP1FatebreakerParts.FightClock(StartFromSetting.Of(settingsWindow.Overrides.StartFrom, FruP1FatebreakerParts.All));

    public const float ImagesRing = 20f;
    public const float HalosRing = 15f;
    public const float PreyFromTheMiddle = 5.6f;
    public static readonly Vector2[] TowerSpots = [new(13.11f, -9.18f), new(16f, 0f), new(13.11f, 9.18f)];
    // Fog fills the arena through Utopian Sky: an image shows only to a player close to it, so each reads their own
    // sword. UNVERIFIED: how close (the game's fog decides it), and that it fades in and out rather than warping.
    public const float ImageShowsWithin = 7f;
    public const float ImageHidesBeyond = 8f;
    private const float ImageSightEvery = 0.1f;

    private const float FirstSwing = 0.53f;
    private const float SwingEvery = 3.03f;
    private const float WalksToTheMiddle = 5.5f;
    private const float ImageLeavesAfter = 1.5f;
    private const float CycloneTurn = MathF.PI / 8f;
    // A carried status runs from when it showed: Powder Mark Trail's own as its bar released, its vulnerability with
    // the hit, Burnished Glory's bleed with its hit.
    private const float PowderMarkShowed = 24.66f;
    private const float PowderMarkVulnerabilityShowed = 25.46f;
    private const float PowderMarkVulnerabilitySeconds = 14f;
    private const float FirstBleedShowed = 87.83f;
    private const float SecondBleedShowed = 123.27f;
    private const float FallOfFaithBar = 9f;

    private static readonly Vector3 FatebreakerPull = new(0f, 0f, -10f);
    private static readonly float[] FallOfFaithTethersAt = [93.3f, 96.5f, 99.0f, 101.5f];
    // The boss tethers first, then the images on NW, N and NE.
    private static readonly int[] FallOfFaithImages = [-1, 7, 0, 1];

    private SimWorld world = null!;
    private SimParty party = null!;
    private FruP1FatebreakerState state = null!;
    private SimEnemy? fatebreaker;
    private readonly List<SimEnemy> utopianImages = [];
    private readonly List<bool> utopianImagesShown = [];
    private readonly List<SimEnemy> halos = [];
    private readonly SimEnemy?[] boundImages = new SimEnemy?[2];
    private readonly SimEnemy?[] faithImages = new SimEnemy?[4];
    private BossAutoAttacks autos = null!;
    private PhaseClock clock = null!;

    internal FruP1FatebreakerState? State => state;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new FruP1FatebreakerState(world.Rng, settingsWindow.Overrides);
        fatebreaker = null;
        utopianImages.Clear();
        utopianImagesShown.Clear();
        halos.Clear();
        Array.Clear(boundImages);
        Array.Clear(faithImages);
        autos = new BossAutoAttacks(world, () => fatebreaker, Actions.AutoAttack, FirstSwing, SwingEvery);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<FruP1FatebreakerState>)AiStrats[idx]).Run(state, world);

        clock = new PhaseClock(world.Events, state.StartsAt);
        world.Events.Add(0f, SpawnFatebreaker);
        if (state.StartsWith != FruP1FatebreakerPart.Pull) world.Events.Add(0f, PickUpMidPhase);
        clock.Add(0.3f, () => Says(P1BattleTalk.OnlyOneFitToProtectHer));
        clock.Add(0.6f, () => fatebreaker?.MoveTo(Vector3.Zero, WalksToTheMiddle));
        clock.Add(2.6f, () => TakesHisTarget(PartyRole.MainTank));

        clock.Add(7.7f, () => autos.HoldUntil(clock.RunTime(27.05f)));
        clock.Add(7.7f, () => fatebreaker?.Cast(Fire(state.FirstCyclonicBreak) ? Actions.CyclonicBreakFire : Actions.CyclonicBreakLightning));
        // UNVERIFIED to better than half a second: when each of his two barks comes.
        clock.Add(14.0f, () => fatebreaker?.VoiceLine(VoiceLineId.NoMatchForMe));
        CyclonicBreak(() => fatebreaker, state.FirstCyclonicBreak, 14.79f);
        clock.Add(19.66f, PowderMarkTrail);
        clock.Add(24.5f, () => fatebreaker?.VoiceLine(VoiceLineId.AFeebleSeal));
        clock.Add(24.7f, () => TakesHisTarget(PartyRole.OffTank));
        clock.Add(28.75f, Reposition);

        clock.Add(31.4f, () => Says(P1BattleTalk.ShowMeYourStrength));
        clock.Add(31.48f, () => fatebreaker?.Cast(Fire(state.UtopianSky) ? Actions.UtopianSkyFire : Actions.UtopianSkyLightning));
        clock.Add(35.46f, () => fatebreaker?.SetTargetable(false));
        clock.Add(35.5f, SpawnUtopianImages);
        clock.Add(38.8f, () => world.Map.SetWeather(UtopianSkyFog));
        clock.Add(38.8f, () => { foreach (var image in utopianImages) image.AddStatus(P1StatusId.Concealed); });
        clock.Add(40.7f, () => RaisedSwords(image => image.SetModelState(SwordRaised)));
        clock.Add(40.72f, () => RaisedSwords(image => image.CastFromHelper(Actions.BlastingZoneBar)));
        clock.Add(40.77f, () => BurnMark(PartyRole.MainTank, PartyRole.OffTank));
        clock.Add(49.26f, SecondCyclonicBreak);
        clock.Add(49.76f, () => RaisedSwords(image => image.Cast(Actions.BlastingZone)));
        clock.Add(49.9f, () => { foreach (var image in utopianImages) image.RemoveStatus(P1StatusId.Concealed); });
        clock.Add(49.9f, () => world.Map.SetWeather(P1Weather));
        clock.Add(50.55f, Sinbound);
        clock.Add(51.5f, () => FadeAll(utopianImages));
        CyclonicBreak(() => cycloneImage, state.SecondCyclonicBreak, 56.87f);
        clock.Add(57.29f, TurnOfTheHeavens);
        clock.Add(57.29f, BurntStrikeLightningFromTheWest);
        clock.Add(63.31f, BurntStrikeFireFromTheNorth);
        clock.Add(64.3f, SpawnHalos);
        clock.Add(65.0f, SpawnBoundImages);
        clock.Add(65.28f, TetherBoundOfFaith);
        clock.Add(65.33f, () => Bound((image, prey) => image.Cast(Actions.BoundOfFaith, prey)));
        clock.Add(65.4f, () => Leave(cycloneImage));
        clock.Add(65.4f, () => Leave(turnImage));
        clock.Add(65.6f, () => Bound((_, prey) => { prey.AddStatus(P1StatusId.Prey); prey.AddStatus(P1StatusId.FatedBurnMark, P1StatusId.FatedBurnMarkLasts); }));
        clock.Add(67.39f, () => Brightfire());
        clock.Add(68.5f, () => Leave(westImage));
        clock.Add(74.8f, () => Leave(northImage));
        clock.Add(75.93f, () => Bound(Fetter));
        clock.Add(75.93f, UntetherBoundOfFaith);
        clock.Add(76.5f, () => FadeAll(halos));
        clock.Add(77.99f, () => Bound((image, prey) => image.Cast(Actions.SolemnChargeBoundOfFaith, prey)));
        clock.Add(79.32f, () => Bound((image, prey) => image.CastFromHelper(Actions.SinsmokeBoundOfFaith, prey, at: prey.Placement())));
        clock.Add(79.7f, () => { foreach (var member in world.Party.ActiveMembers()) member.RemoveStatus(P1StatusId.Prey); });
        clock.Add(80.8f, () => { foreach (var image in boundImages) Leave(image); });

        // Utopian Sky's leap takes him out of sight; he drops back into the middle as he turns targetable.
        // UNVERIFIED: that warp_end is his return, and that it comes with his targetability.
        clock.Add(80.64f, () => fatebreaker?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        clock.Add(80.64f, () => fatebreaker?.SetTargetable(true));
        clock.Add(80.64f, () => autos.HoldUntil(clock.RunTime(81.78f)));
        clock.Add(81.89f, () => fatebreaker?.Cast(Actions.BurnishedGlory));
        clock.Add(81.89f, () => autos.HoldUntil(clock.RunTime(89.84f)));

        clock.Add(93.0f, SpawnFaithImages);
        clock.Add(93.2f, () => autos.HoldUntil(clock.RunTime(116.15f)));
        for (var tether = 0; tether < FruP1FatebreakerState.FallOfFaithTethers; tether++) FallOfFaith(tether);

        clock.Add(117.33f, () => fatebreaker?.Cast(Actions.BurnishedGlory));
        clock.Add(117.33f, () => autos.HoldUntil(clock.RunTime(124.21f)));
        clock.Add(125.83f, PowderMarkTrail);
        clock.Add(125.83f, () => autos.HoldUntil(clock.RunTime(133.17f)));
        clock.Add(130.9f, () => TakesHisTarget(PartyRole.MainTank));
        clock.Add(133.3f, Reposition);
        clock.Add(135.7f, Towers);
        clock.Add(135.86f, BurntStrikeFromTheMiddle);
        clock.Add(135.86f, () => autos.HoldUntil(clock.RunTime(146.31f)));
        clock.Add(146.81f, () => BurnMark(PartyRole.OffTank, PartyRole.MainTank));
        clock.Add(150.3f, () => fatebreaker?.Defeat(3f));
        clock.Add(151.1f, () => Says(P1BattleTalk.OnlyICanProtectHer));
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (Actions.TowerNeeds(resolved.Action) is { } needs && resolved.Hits.Count < needs && fatebreaker is { } boss)
            boss.CastFromHelper(Actions.IsFireTower(resolved.Action) ? Actions.UnmitigatedExplosionFire : Actions.UnmitigatedExplosionLightning,
                at: resolved.Origin);
    }

    public void Tick(float delta, float elapsed) => autos.Tick();

    private static bool Fire(FruP1Element element) => element == FruP1Element.Fire;

    private SimCharacter? Get(PartyRole role) => party.Get(role);

    private SimCharacter? Living(PartyRole role) => Get(role) is { } member && member.IsAlive() ? member : null;

    // From the pull he stands on A, facing the party; later he is in the middle on the tank the phase has given him.
    private void SpawnFatebreaker()
    {
        var pull = state.StartsWith == FruP1FatebreakerPart.Pull;
        fatebreaker = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P1BNpcBaseId.Fatebreaker,
            NameId: P1BNpcNameId.Fatebreaker,
            Level: Level,
            Targetable: true,
            Placement: new Placement(pull ? FatebreakerPull : Vector3.Zero, 0f)));
        if (!pull) TakesHisTarget(PartyRole.OffTank);
    }

    // A later start sets up what the phase so far leaves: the main tank's Powder Mark Trail and its vulnerability as
    // Utopian Sky begins, the bleed of the Burnished Glory before, and his swings as they would come.
    private void PickUpMidPhase()
    {
        var now = state.StartsAt;
        switch (state.StartsWith)
        {
            case FruP1FatebreakerPart.UtopianSky:
                if (Living(PartyRole.MainTank) is { } marked)
                {
                    marked.AddStatus(P1StatusId.PowderMarkTrail, PowderMarkShowed + Actions.PowderMarkSeconds - now);
                    marked.AddStatus(StatusId.PhysicalVulnerabilityUp, PowderMarkVulnerabilityShowed + PowderMarkVulnerabilitySeconds - now);
                }
                autos.HoldUntil(clock.RunTime(31.6f));
                break;
            case FruP1FatebreakerPart.FallOfFaith:
                Bleed(FirstBleedShowed + Actions.BleedSeconds - now);
                autos.HoldUntil(clock.RunTime(89.84f));
                break;
            case FruP1FatebreakerPart.Towers:
                Bleed(SecondBleedShowed + Actions.BleedSeconds - now);
                autos.HoldUntil(clock.RunTime(124.21f));
                break;
        }
    }

    private void Bleed(float seconds)
    {
        foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()).ToList())
            member.AddStatus(P1StatusId.BurnishedGloryBleed, seconds);
    }

    private void TakesHisTarget(PartyRole tank)
    {
        if (fatebreaker is null || Living(tank) is not { } target) return;
        fatebreaker.SetTarget(target, follow: false);
        fatebreaker.KeepFacing(target);
    }

    private void Reposition()
    {
        if (fatebreaker is null) return;
        fatebreaker.Cast(Actions.FatebreakerReposition);
        fatebreaker.SetPosition(new Placement(Vector3.Zero, fatebreaker.Rotation));
    }

    private SimEnemy? cycloneImage;
    private SimEnemy? turnImage;
    private SimEnemy? westImage;
    private SimEnemy? northImage;

    // Proteans from the caster at everyone at `at`, then its cones three times: on the proteans' bearings, between them,
    // on them again. The pairs or spreads go off with the first. The client plays each cone along its helper's facing, so
    // each helper faces the player its protean is aimed at.
    private void CyclonicBreak(Func<SimEnemy?> caster, FruP1Element element, float at)
    {
        var bearings = new List<float>();
        clock.Add(at, () =>
        {
            bearings.Clear();
            if (caster() is not { } source) return;
            foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()).ToList())
            {
                var toward = source.Placement().Face(member.Position);
                bearings.Add(toward.Rotation);
                source.CastFromHelper(Actions.CyclonicBreakProtean, member, at: toward);
            }
        });
        clock.Add(at + 2.05f, () => FollowUps(caster(), bearings, 0f));
        clock.Add(at + 2.09f, () => PairsOrSpreads(caster(), element));
        clock.Add(at + 4.1f, () => FollowUps(caster(), bearings, CycloneTurn));
        clock.Add(at + 6.15f, () => FollowUps(caster(), bearings, 0f));
    }

    private static void FollowUps(SimEnemy? source, IReadOnlyList<float> bearings, float turn)
    {
        if (source is null) return;
        foreach (var bearing in bearings)
            source.CastFromHelper(Actions.CyclonicBreakFollowUp, at: new Placement(source.Position, bearing + turn));
    }

    // Fire pairs the supports with a partner each; lightning spreads everyone.
    private void PairsOrSpreads(SimEnemy? source, FruP1Element element)
    {
        if (source is null) return;
        var fire = Fire(element);
        foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()).ToList())
        {
            if (fire && member is ISimPartyMember { Role: var role } && role.IsDps()) continue;
            source.CastFromHelper(fire ? Actions.SinsmokePairs : Actions.SinsmiteSpread, member, at: member.Placement());
        }
    }

    private void PowderMarkTrail()
    {
        if (fatebreaker?.Target is not { } tank || !tank.IsAlive()) return;
        tank.AttachLockonVfx(P1LockonId.PowderMarkTrail);
        fatebreaker.Cast(Actions.PowderMarkTrail, tank);
    }

    // On the marked tank and whoever stands nearest it.
    private void BurnMark(PartyRole marked, PartyRole fallback)
    {
        if (fatebreaker is null) return;
        var tank = party.ActiveMembers().FirstOrDefault(member => member.IsAlive() && member.HasStatus(P1StatusId.PowderMarkTrail))
                   ?? Living(marked) ?? Living(fallback);
        if (tank is null) return;
        fatebreaker.CastFromHelper(Actions.BurnMark, tank, at: tank.Placement());
        if (party.ActiveMembers().Where(member => member != tank && member.IsAlive())
                .MinBy(member => Vector3.DistanceSquared(member.Position, tank.Position)) is { } nearest)
            fatebreaker.CastFromHelper(Actions.BurnMark, nearest, at: nearest.Placement());
    }

    private SimEnemy? SpawnImage(Vector2 at, float rotation, SpawnVisibility visibility = SpawnVisibility.Visible) =>
        world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: P1BNpcBaseId.FatebreakersImage,
            NameId: P1BNpcNameId.FatebreakersImage,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: visibility,
            Placement: new Placement(new Vector3(at.X, 0f, at.Y), rotation)));

    private SimEnemy? SpawnImageFacingTheMiddle(int eighth) => SpawnImage(FruLpdu.Direction(eighth) * ImagesRing, FacingTheMiddle(eighth));

    private static float FacingTheMiddle(float eighths) => -eighths * MathF.PI / 4f;

    private static void Leave(SimEnemy? image)
    {
        if (image is { Dead: false }) image.FadeOut();
    }

    private static void FadeAll(List<SimEnemy> actors)
    {
        foreach (var actor in actors) Leave(actor);
        actors.Clear();
    }

    private void SpawnUtopianImages()
    {
        utopianImages.Clear();
        utopianImagesShown.Clear();
        for (var eighth = 0; eighth < 8; eighth++)
        {
            if (SpawnImage(FruLpdu.Direction(eighth) * ImagesRing, FacingTheMiddle(eighth), SpawnVisibility.HiddenUntilShown) is not { } image)
                continue;
            utopianImages.Add(image);
            utopianImagesShown.Add(false);
        }
        ShowTheImagesNearThePlayer();
    }

    private void ShowTheImagesNearThePlayer()
    {
        if (utopianImages.Count == 0) return;
        if (party.Player is { } player)
            for (var i = 0; i < utopianImages.Count; i++)
            {
                var image = utopianImages[i];
                // The client drops a timeline sent before it has the actor, so an image is shown only once it's there.
                if (image.PacketSpawnPending || image.PacketSpawnFailed) continue;
                var apart = Vector2.Distance(new Vector2(player.Position.X, player.Position.Z), new Vector2(image.Position.X, image.Position.Z));
                if (!utopianImagesShown[i] && apart <= ImageShowsWithin) image.PlayActionTimeline(ActionTimelineId.WarpEnd);
                else if (utopianImagesShown[i] && apart > ImageHidesBeyond) image.PlayActionTimeline(ActionTimelineId.WarpStart);
                else continue;
                utopianImagesShown[i] = !utopianImagesShown[i];
            }
        world.Events.Add(ImageSightEvery, ShowTheImagesNearThePlayer);
    }

    private void RaisedSwords(Action<SimEnemy> act)
    {
        foreach (var eighth in state.RaisedSwords)
            if (eighth < utopianImages.Count) act(utopianImages[eighth]);
    }

    // Fire stacks on both healers; lightning spreads everyone.
    private void Sinbound()
    {
        if (fatebreaker is null) return;
        if (Fire(state.UtopianSky))
        {
            foreach (var healer in new[] { PartyRole.RegenHealer, PartyRole.ShieldHealer })
                if (Living(healer) is { } target) fatebreaker.CastFromHelper(Actions.SinboundFireIII, target, at: target.Placement());
            return;
        }
        foreach (var member in party.ActiveMembers().Where(member => member.IsAlive()).ToList())
            fatebreaker.CastFromHelper(Actions.SinboundThunderIII, member, at: member.Placement());
    }

    // The client drops a cast sent before it has the actor, its bar and its blade's fire or lightning with it, so an
    // image that casts as it comes casts once it is there.
    private void OnceThere(SimEnemy? image, Action<SimEnemy> act)
    {
        if (image is null || image.PacketSpawnFailed || !image.IsActive) return;
        if (image.PacketSpawnPending) world.Events.Add(LookAgainIn, () => OnceThere(image, act));
        else act(image);
    }

    private const float LookAgainIn = 0.02f;

    private void SecondCyclonicBreak()
    {
        cycloneImage = SpawnImage(Vector2.Zero, MathF.PI);
        OnceThere(cycloneImage, image => image.Cast(Fire(state.SecondCyclonicBreak) ? Actions.ImageCyclonicBreakFire : Actions.ImageCyclonicBreakLightning));
    }

    private void TurnOfTheHeavens()
    {
        turnImage = SpawnImage(new Vector2(0f, -7.5f), 0f);
        OnceThere(turnImage, image => image.Cast(Fire(state.TurnOfTheHeavens) ? Actions.TurnOfTheHeavensFire : Actions.TurnOfTheHeavensLightning));
    }

    // From W, its line then Burnout's wider one.
    private void BurntStrikeLightningFromTheWest()
    {
        westImage = SpawnImage(new Vector2(-ImagesRing, 0f), MathF.PI / 2f);
        OnceThere(westImage, image =>
        {
            image.Cast(Actions.BurntStrikeLightning);
            image.CastFromHelper(Actions.Burnout);
        });
    }

    // From A, its line then Blastburn throwing everyone out from it.
    private void BurntStrikeFireFromTheNorth()
    {
        northImage = SpawnImage(new Vector2(0f, -ImagesRing), 0f);
        OnceThere(northImage, image =>
        {
            image.Cast(Actions.BurntStrikeFire);
            image.CastFromHelper(Actions.Blastburn);
        });
    }

    // Eight halos round the middle: small Brightfires on one side, large on the other. The small ones are of the element
    // Turn of the Heavens is not.
    private void SpawnHalos()
    {
        halos.Clear();
        var smallAreLevin = Fire(state.TurnOfTheHeavens);
        for (var eighth = 0; eighth < 8; eighth++)
        {
            var small = IsSmallHalo(eighth);
            var levin = small == smallAreLevin;
            var at = FruLpdu.Direction(eighth) * HalosRing;
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: levin ? P1BNpcBaseId.HaloOfLevin : P1BNpcBaseId.HaloOfFlame,
                    NameId: levin ? P1BNpcNameId.HaloOfLevin : P1BNpcNameId.HaloOfFlame,
                    Level: Level,
                    Targetable: false,
                    EnemyList: EnemyListMode.Never,
                    Placement: new Placement(new Vector3(at.X, 0f, at.Y), FacingTheMiddle(eighth)))) is { } halo)
                halos.Add(halo);
        }
    }

    // West: N, NW, W, SW; east: NE, E, SE, S.
    public static bool IsSmallHaloOn(FruP1Side side, int eighth) => side == FruP1Side.West ? eighth is 0 or 5 or 6 or 7 : eighth is 1 or 2 or 3 or 4;

    private bool IsSmallHalo(int eighth) => IsSmallHaloOn(state.SmallHalos, eighth);

    private void Brightfire()
    {
        for (var eighth = 0; eighth < halos.Count; eighth++)
            halos[eighth].Cast(IsSmallHalo(eighth) ? Actions.BrightfireSmall : Actions.BrightfireLarge);
    }

    private static readonly Vector2[] BoundImageSpots = [new(-14.14f, 14.14f), new(14.14f, 14.14f)];

    private void SpawnBoundImages()
    {
        boundImages[0] = SpawnImage(BoundImageSpots[0], FacingTheMiddle(5));
        boundImages[1] = SpawnImage(BoundImageSpots[1], FacingTheMiddle(3));
    }

    private readonly SimTether?[] boundTethers = new SimTether?[2];

    private void Says(uint line)
    {
        if (fatebreaker is { } boss)
            world.Map.DirectorUpdate(P1BattleTalk.Director, line, P1BattleTalk.Shows, P1BNpcNameId.Fatebreaker, boss.EntityId);
    }

    private void TetherBoundOfFaith()
    {
        for (var i = 0; i < 2; i++)
            if (boundImages[i] is { } image && Living(state.BoundOfFaith[i]) is { } prey)
                boundTethers[i] = world.Tether(image, prey, P1TetherId.Fire);
    }

    private void UntetherBoundOfFaith()
    {
        for (var i = 0; i < 2; i++)
        {
            boundTethers[i]?.Despawn();
            boundTethers[i] = null;
        }
    }

    private void Bound(Action<SimEnemy, SimCharacter> act)
    {
        for (var i = 0; i < 2; i++)
            if (boundImages[i] is { } image && Living(state.BoundOfFaith[i]) is { } prey) act(image, prey);
    }

    // They hold their prey where it is but free to act, which the sim can't read off the status's sheet row.
    private void Fetter(SimEnemy image, SimCharacter prey)
    {
        image.Cast(Actions.FloatingFetters, prey);
        world.Events.Add(Actions.FettersTakeHold, () =>
        {
            if (prey.IsAlive()) prey.AddStatus(SimOnlyStatus.Rooted, Actions.FettersSeconds - Actions.FettersTakeHold);
        });
    }

    private void SpawnFaithImages()
    {
        for (var i = 1; i < faithImages.Length; i++) faithImages[i] = SpawnImageFacingTheMiddle(FallOfFaithImages[i]);
    }

    private readonly SimTether?[] faithTethers = new SimTether?[4];

    // Each tether's caster bars Fall of Faith on its prey; as the bar ends the prey is fettered, then charged, then hit
    // by fire's cone stack out from the middle or lightning's cones from its spot at the three nearest it, each helper
    // facing its own player.
    private void FallOfFaith(int tether)
    {
        var tetheredAt = FallOfFaithTethersAt[tether];
        var fire = Fire(state.FallOfFaithElements[tether]);
        var resolves = tetheredAt + FallOfFaithBar + (tether == 0 ? 0.1f : 0f) - 0.04f;
        Func<SimEnemy?> caster = () => tether == 0 ? fatebreaker : faithImages[tether];
        Func<SimCharacter?> prey = () => Living(state.FallOfFaith[tether]);
        clock.Add(tetheredAt, () =>
        {
            if (caster() is { } source && prey() is { } target)
                faithTethers[tether] = world.Tether(source, target, fire ? P1TetherId.Fire : P1TetherId.Lightning);
        });
        clock.Add(tetheredAt + (tether == 0 ? 0.15f : 0f), () =>
        {
            if (caster() is { } source && prey() is { } target)
                source.Cast(fire ? Actions.FallOfFaithFire : Actions.FallOfFaithLightning, target);
        });
        if (tether == 0)
            clock.Add(resolves + 0.66f, () =>
            {
                if (fatebreaker is { } source && prey() is { } target)
                    source.CastFromHelper(P1ActionId.FettersHit, target, at: new Placement(Vector3.Zero, 0f));
            });
        clock.Add(resolves + 0.73f, () =>
        {
            faithTethers[tether]?.Despawn();
            faithTethers[tether] = null;
            if (caster() is { } source && prey() is { } target) Fetter(source, target);
        });
        clock.Add(resolves + 2.78f, () =>
        {
            if (caster() is { } source && prey() is { } target)
                source.Cast(fire ? Actions.SolemnChargeFire : Actions.SolemnChargeLightning, target);
        });
        if (fire)
            clock.Add(resolves + 4.12f, () =>
            {
                if (caster() is { } source && prey() is { } target)
                    source.CastFromHelper(Actions.Sinblaze, at: new Placement(target.Position, OutFromTheMiddle(target.Position)));
            });
        else
        {
            clock.Add(resolves + 4.12f, () =>
            {
                if (caster() is { } source && prey() is { } target)
                    source.CastFromHelper(Actions.SinsmiteFallOfFaith, target, at: target.Placement());
            });
            clock.Add(resolves + 4.43f, () =>
            {
                if (caster() is not { } source || prey() is not { } target) return;
                var nearest = party.ActiveMembers().Where(member => member != target && member.IsAlive())
                    .OrderBy(member => Vector3.DistanceSquared(member.Position, target.Position)).Take(3).ToList();
                foreach (var member in nearest)
                    source.CastFromHelper(Actions.BowShock, member, at: target.Placement().Face(member.Position), originator: target);
            });
        }
        if (tether > 0) clock.Add(resolves + 5.5f, () => Leave(faithImages[tether]));
    }

    private static float OutFromTheMiddle(Vector3 from) =>
        new Vector2(from.X, from.Z).Length() > 0.01f ? MathF.Atan2(from.X, from.Z) : MathF.PI;

    // Three towers on one side that take six in all, and Fatebreaker's line down the middle: fire's Blastburn throws
    // everyone out from it, lightning's Burnout widens it.
    private void Towers()
    {
        if (fatebreaker is null) return;
        var fire = Fire(state.BurntStrike);
        for (var tower = 0; tower < TowerSpots.Length; tower++)
        {
            var spot = TowerSpots[tower];
            fatebreaker.CastFromHelper(Actions.Tower(state.TowerCounts[tower], fire),
                at: new Placement(new Vector3(spot.X * state.TowerSide, 0f, spot.Y), 0f));
        }
    }

    private static readonly Placement DownTheMiddle = new(new Vector3(0f, 0f, -40f), 0f);

    // His bar shows on him; the line it draws runs the arena's length, from a helper at its north end.
    private void BurntStrikeFromTheMiddle()
    {
        if (fatebreaker is null) return;
        var fire = Fire(state.BurntStrike);
        var line = fire ? Actions.BurntStrikeFireCentre : Actions.BurntStrikeLightningCentre;
        fatebreaker.Cast(line.ActionId, animationLock: line.Cast.AnimationLock);
        fatebreaker.CastFromHelper(line, at: DownTheMiddle);
        fatebreaker.CastFromHelper(fire ? Actions.BlastburnCentre : Actions.BurnoutCentre, at: DownTheMiddle);
    }
}
