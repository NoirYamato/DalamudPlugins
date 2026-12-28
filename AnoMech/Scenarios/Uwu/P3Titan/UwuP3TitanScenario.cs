using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Scenarios.Uwu.UwuUtils;
using static AnoMech.Scenarios.Uwu.P3Titan.UwuP3TitanState;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.P3Titan;

// Titan's phase, from his landing to his fall: the landing Geocrush (R2 takes Ifrit's light after it), the busters and
// Weights of the Land, the first jump with Upheaval's bombs and the three gaols, the Tumults, the woken Landslides, the
// second jump and the healer's gaol, the merry-go-round and the last busters, weights and Tumults. The gaols are
// upstream's Titan Gaols: a gaol bursts when a bomb's Burst or another gaol's Freefire hits it, and leaves sludge that
// kills, and charges Titan every 3 s while he touches it; the fourth charge wakes him, and unwoken by the first woken
// Landslide the run fails. No health is played: the party breaks the healer's gaol on the fight's time, and Titan falls
// after the last Tumults, just before his enrage, leaving his light.
public sealed class UwuP3TitanScenario : IScenario, IStartsFromAPart
{
    public string Name => "Titan";
    public IPhase Phase => UwuZone.Titan;

    public void DrawSettings() => settingsWindow.Draw();
    public bool HasPerPlayerSettings => true;
    public void DrawPerPlayerSettings() => settingsWindow.DrawPerPlayer();
    public object SettingsOverrides => settingsWindow.Overrides;
    public StartFromPick StartFrom => settingsWindow.StartFromPick;
    public IReadOnlyList<string> SettingsConflicts => settingsWindow.Overrides.Validate().Problems;
    private readonly UwuP3TitanSettingsWindow settingsWindow = new();

    private readonly IReadOnlyList<IScenarioAi> strats = [new UwuP3TitanLpduAi()];
    public IReadOnlyList<IScenarioAi> AiStrats => strats;

    // A bar decides its hits as it ends, 0.3 s short of the sheet's cast.
    public const float WeightDecides = 2.7f;
    public const float LandslideDecides = 1.9f;
    public const float LandslideCast = 2.23f;
    public const float WokenSecondSetDecides = LandslideCast + 1.7f;
    public const float BurstDecides = 3.2f;
    public const float BurstAfterBury = 2.10f;
    // When each merry-go-round bomb comes; it shows a little later and lands (Bury) later still.
    public static readonly float[] MerryGoRoundDrops = [128.06f, 130.06f, 132.07f, 134.10f];
    public const float ShowsAfterAdd = 0.79f;
    public const float BuryAfterAdd = 1.14f;
    private const float BurstGoesAfter = 4.28f;
    public const float HealerGaolBroken = 103.86f;
    private const float BombFadesAfterBurst = 0.3f;
    // Bury and Burst reach past the bomb's own hitbox, its model's radius in game data.
    private const float BombHitbox = 1.3f;
    private const float PrisonerFreedAfter = 1.1f;
    private const float SludgeSpawnsAfter = 0.85f;
    private const float SludgeArmsAfter = 1.8f;
    // UNVERIFIED: harmless once it fades, as FRU's Holy puddles are.
    private const float SludgeFadesAfter = 14.8f;
    private const float SludgeDespawnsAfter = 18.05f;
    private const uint SludgeArg2Base = 0x50;
    // UNVERIFIED: retail kills at least 4.4y out; Titan, 4.55y hitbox, charges from 8.6y.
    public const float SludgeRadius = 5f;
    private const float SludgeAvoidRadius = SludgeRadius + 1f;
    private const float TitanChargeTick = 3f;
    private const string ShrunkenFloorDeath = "Fell off the shrunken floor";
    // A jump, from its Geocrush's start: he turns, turns untargetable, leaves, moves to the edge, shows as he lands, and
    // the floor shrinks.
    private const float TurnsBeforeJump = 2.64f;
    private const float UntargetableBeforeJump = 2.24f;
    private const float LeavesBeforeJump = 2.15f;
    private const float MovesBeforeJump = 0.09f;
    private const float ShowsAfterJump = 2.65f;
    private const float FloorShrinksAfterJump = 4.03f;
    private const float LightShowsAfterHisFall = 2.02f;
    private const float SwingAfterTheLastTumult = 1.03f;
    // UNVERIFIED: at most 1.78 s (his next swing).
    private const float BoulderLock = 1.7f;
    private const float ArenaSwitchesAfterHisFall = 3.16f;
    // Four helpers then go to the cardinals 18 y out and play a cast animation (magic/cnj_white/carel), as retail's do.
    // UNVERIFIED: whether it draws anything on a meshless helper.
    private const float HelpersToTheCardinalsAfterHisFall = 3.175f;
    private const float HelpersAnimateAfterHisFall = 3.25f;
    private const ushort HelpersTimeline = 449;
    private const float HelpersOut = 18f;
    private const float TitanWalks = 3f;
    // Where the tanks hold him after the second jump, as (bearing from his landing cardinal, distance from the middle):
    // for the healer's gaol, as the merry-go-round's bombs drop, and from its second weights on.
    private static readonly (float Bearing, float Out) GaolWindowSpot = (-8f, 2.6f);
    private static readonly (float Bearing, float Out) MerryGoRoundSpot = (-5f, 3.2f);
    private static readonly (float Bearing, float Out) LandslideSpot = (-20f, 5.3f);
    private const float WeightGoesOff = 2.5f;
    private const float SecondWeightsAt = 70.28f;
    // His first swing after the second Weight of the Land's bar comes a full swing after it goes off, woken or not.
    private const float SwingAfterTheSecondWeights = 3.03f;
    private const float SwingAfterTheSecondWeightsAt = SecondWeightsAt + WeightGoesOff + SwingAfterTheSecondWeights;

    private SimWorld world = null!;
    private SimParty party = null!;
    private UwuUtils utils = null!;
    private UwuP3TitanState state = null!;
    private BossAutoAttacks autos = null!;
    private SimEnemy? titan;
    private readonly SimEnemy?[] bombs = new SimEnemy?[6];
    private readonly SimEnemy?[] merryGoRoundBombs = new SimEnemy?[4];
    private readonly Dictionary<SimEnemy, PartyRole> gaols = [];
    private readonly List<Sludge> sludges = [];
    private float? titanChargesAt;
    private PhaseClock clock = null!;

    internal UwuP3TitanState? State => state;

    private sealed class Sludge(Vector2 centre)
    {
        public bool Armed { get; set; }

        public bool Touches(SimCharacter character) =>
            Armed && Vector2.Distance(Flat(character.Position), centre) <= SludgeRadius + character.HitboxRadius;
    }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        utils = new UwuUtils(world);
        state = new UwuP3TitanState(world.Rng, party, settingsWindow.Overrides);
        autos = new BossAutoAttacks(world, () => titan, Actions.TitanAutoAttack);
        titan = null;
        gaols.Clear();
        world.BotAttacks.First = gaol => gaols.TryGetValue(gaol, out var jailed) && jailed == state.JailedHealer;
        sludges.Clear();
        titanChargesAt = null;
        Array.Clear(bombs);
        Array.Clear(merryGoRoundBombs);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuP3TitanState>)AiStrats[idx]).Run(state, world);

        clock = new PhaseClock(world.Events, state.StartsAt);
        world.Events.Add(0f, () => utils.SpawnArenaFloor());
        world.Events.Add(0f, SpawnTitan);
        if (state.StartsWith != UwuP3TitanPart.Landing) world.Events.Add(0f, PickUpMidPhase);
        else world.Events.Add(0f, () => new FightSoFar(world, new PhaseBefore(BNpcBaseId.Garuda) { Leaving = Leaving.Stays }, new PhaseBefore(BNpcBaseId.Ifrit)).Show([titan]));
        clock.Add(2.56f, () => titan?.Cast(Actions.GeocrushLanding));
        clock.Add(5.15f, ShowsAsHeLands);
        if (clock.Plays(0f)) UwuLight.DropAt(world, 2.1f, Ground(state.IfritsLight), "Ifrit", state.TakesIfritsLight);
        clock.Add(7.93f, () => TargetableOn(PartyRole.MainTank));
        clock.Add(7.93f, () => titan?.BattleTalk(BattleTalkId.TrembleBeforeTheMightOfTheEarth, 4000));
        clock.Add(7.93f, () => autos.HoldUntil(clock.RunTime(16.06f)));
        clock.Add(7.96f, () => titan?.Cast(Actions.EarthenFury));
        // Ifrit's arena and track until here, 2.23 s after Earthen Fury hits (32 of the user's pulls, within 0.03 s).
        clock.Add(13.22f, () => UwuZone.TurnTo(world, UwuZone.TitansWeather, UwuZone.TitansTrack));
        clock.Add(16.06f, () => titan?.BattleTalk(BattleTalkId.SonsOfMan, 4000));
        clock.Add(19.19f, () => Buster(Actions.RockBuster, PartyRole.MainTank));
        clock.Add(22.31f, () => Buster(Actions.MountainBuster, PartyRole.MainTank));
        clock.Add(24.41f, () => Weights(0, bar: true));
        clock.Add(27.44f, () => Weights(1, bar: false));

        Jump(32.67f, state.FirstJumpBearing, FirstShrinkRadius, beat: 0x1, mask: 0x2);
        clock.Add(38.04f, () => TargetableOn(PartyRole.MainTank));
        clock.Add(38.04f, () => autos.HoldUntil(clock.RunTime(66.17f)));
        clock.Add(38.13f, () => titan?.Cast(ActionId.BoulderTitan, animationLock: BoulderLock));
        clock.Add(40.12f, SpawnUpheavalBombs);
        clock.Add(40.23f, () => titan?.Cast(Actions.Upheaval));
        clock.Add(40.86f, () => PopInBombs(bombs, 0, 5));
        clock.Add(41.16f, () => BuryBombs(bombs, 0, 5));
        clock.Add(43.26f, () => CastBursts(bombs, 0, 5));
        clock.Add(46.34f, RockThrowAtGaolTargets);
        clock.Add(47.44f, () => ClearBurstBombs(bombs, 0, 5));
        clock.Add(48.07f, () => bombs[5] = SpawnBomb(state.SixthBomb));
        clock.Add(48.53f, () => Landslide(0, woken: false));
        clock.Add(48.79f, () => PopInBombs(bombs, 5, 1));
        clock.Add(49.20f, () => BuryBombs(bombs, 5, 1));
        clock.Add(51.26f, () => Jail(state.GaolTargets));
        clock.Add(51.30f, () => CastBursts(bombs, 5, 1));
        clock.Add(52.13f, () => SpawnGaols(state.GaolTargets));
        clock.Add(52.96f, PopInGaols);
        clock.Add(53.00f, () => Landslide(1, woken: false));
        clock.Add(53.36f, GaolsTargetable);
        clock.Add(53.40f, () => CastGraniteImpact(Actions.GraniteImpactLong));
        clock.Add(55.44f, () => ClearBurstBombs(bombs, 5, 1));
        Tumults(57.34f, 8, 1.1157f);
        clock.Add(66.50f, () => TargetOn(PartyRole.OffTank));
        clock.Add(SecondWeightsAt, () => Weights(2, bar: true));
        clock.Add(SecondWeightsAt, () => autos.HoldUntil(clock.RunTime(SwingAfterTheSecondWeightsAt)));
        clock.Add(72.00f, FailUnlessTitanWoke);
        clock.Add(73.31f, () => Weights(3, bar: false));
        clock.Add(76.04f, () => Landslide(2, woken: true));

        Jump(87.01f, state.SecondJumpBearing, SecondShrinkRadius, beat: 0x10, mask: 0x20);
        clock.Add(92.38f, () => TargetableOn(PartyRole.OffTank));
        clock.Add(92.38f, () => titan?.BattleTalk(BattleTalkId.ForTheeMyHatredIsUnending, 4000));
        clock.Add(92.38f, () => autos.HoldUntil(clock.RunTime(93.40f)));
        clock.Add(92.47f, () => RockThrow(state.JailedHealer));
        clock.Add(92.50f, () => WalksTo(GaolWindowSpot));
        clock.Add(97.42f, () => Jail([state.JailedHealer]));
        clock.Add(98.36f, () => SpawnGaols([state.JailedHealer]));
        clock.Add(99.05f, PopInGaols);
        clock.Add(99.51f, GaolsTargetable);
        clock.Add(99.55f, () => CastGraniteImpact(Actions.GraniteImpactShort));
        clock.Add(HealerGaolBroken, BreakTheHealersGaol);
        clock.Add(104.87f, () => Landslide(3, woken: true));
        Tumults(112.23f, 6, 1.116f);
        clock.Add(119.96f, () => Buster(Actions.RockBuster, PartyRole.OffTank));
        clock.Add(124.07f, () => Buster(Actions.MountainBuster, PartyRole.OffTank));

        clock.Add(126.17f, () => titan?.Cast(ActionId.BoulderTitan, animationLock: BoulderLock));
        clock.Add(126.17f, () => TargetOn(PartyRole.MainTank));
        clock.Add(126.17f, () => WalksTo(MerryGoRoundSpot));
        clock.Add(131.00f, () => WalksTo(LandslideSpot));
        clock.Add(126.20f, ForewarnTheMerryGoRound);
        for (var i = 0; i < MerryGoRoundDrops.Length; i++)
        {
            var order = i;
            var bury = MerryGoRoundDrops[i] + BuryAfterAdd;
            clock.Add(MerryGoRoundDrops[i], () => merryGoRoundBombs[order] = SpawnBomb(state.MerryGoRoundBomb(order)));
            clock.Add(MerryGoRoundDrops[i] + ShowsAfterAdd, () => PopInBombs(merryGoRoundBombs, order, 1));
            clock.Add(bury, () => BuryBombs(merryGoRoundBombs, order, 1));
            clock.Add(bury + BurstAfterBury, () => CastBursts(merryGoRoundBombs, order, 1));
            clock.Add(bury + BurstAfterBury + BurstGoesAfter, () => ClearBurstBombs(merryGoRoundBombs, order, 1));
        }
        clock.Add(128.27f, () => Weights(4, bar: false));
        clock.Add(131.30f, () => Weights(5, bar: false));
        clock.Add(134.28f, () => Weights(6, bar: false));
        clock.Add(134.53f, () => Landslide(4, woken: true));
        clock.Add(144.92f, () => Buster(Actions.RockBuster, PartyRole.MainTank));
        clock.Add(149.01f, () => Buster(Actions.MountainBuster, PartyRole.MainTank));
        clock.Add(151.10f, () => Weights(7, bar: true));
        clock.Add(154.15f, () => Weights(8, bar: false));
        clock.Add(157.14f, () => Weights(9, bar: false));
        Tumults(161.72f, 8, 1.11f);
        clock.Add(175.00f, Falls);
    }

    // A gaol bursts when a bomb's Burst or another gaol's Freefire hits it.
    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId is not (ActionId.Burst or ActionId.Freefire)) return;
        foreach (var gaol in resolved.NpcHits.Where(npc => npc.BNpcBaseId == BNpcBaseId.GraniteGaol))
            world.Events.Add(resolved.Action.Timing.ImpactDelay, () => BreakGaol((SimEnemy)gaol));
    }

    public void Tick(float delta, float elapsed)
    {
        KillWhoeverTouchesSludge();
        ChargeTitanWhileHeTouchesSludge(elapsed);
        autos.Tick();
        if (titan is not null) state.TitanAt = Flat(titan.Position);
    }

    private SimCharacter? Get(PartyRole role) => party.Get(role);

    private static bool IsJailed(SimCharacter member) => member.HasStatus(StatusId.Fetters);

    private static Vector3 Ground(Vector2 at) => new(at.X, 0f, at.Y);

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);

    private static float Facing(Vector3 from, Vector3 to) => MathF.Atan2(to.X - from.X, to.Z - from.Z);

    // From his landing he comes down unseen in the middle. Later he stands where the phase so far left him, in the
    // middle before the first jump, on its edge after it, by the healer's gaol after the second, and woken from the
    // Landslide on.
    private void SpawnTitan()
    {
        var part = state.StartsWith;
        var woken = part >= UwuP3TitanPart.WokenLandslide;
        var at = part switch
        {
            UwuP3TitanPart.Landing or UwuP3TitanPart.FirstJump => new Placement(Vector3.Zero, MathF.PI),
            UwuP3TitanPart.MerryGoRound => new Placement(Ground(At(state.SecondJumpBearing + GaolWindowSpot.Bearing, GaolWindowSpot.Out)), 0f),
            _ => OnTheEdge(state.FirstJumpBearing),
        };
        titan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Titan,
            NameId: BNpcNameId.Titan,
            Level: Level,
            Targetable: part != UwuP3TitanPart.Landing,
            LayoutId: BNpcLayoutId.Titan,
            Visibility: part == UwuP3TitanPart.Landing ? SpawnVisibility.HiddenUntilShown : SpawnVisibility.Visible,
            Placement: at,
            Statuses: woken ? WokenAtSpawn(isUltima: false) : null,
            AnimationState: woken ? AwakenedAnimationState : (byte)0));
    }

    // A later start turns the arena and track to his at once and sets up what the phase so far leaves: Ifrit's light
    // on its taker, his tank, the floor shrunk by each jump so far, and his hold after the second Weights.
    private void PickUpMidPhase()
    {
        var part = state.StartsWith;
        UwuZone.TurnTo(world, UwuZone.TitansWeather, UwuZone.TitansTrack);
        if (Get(state.TakesIfritsLight) is { } taker && taker.IsAlive()) taker.AddStatus(StatusId.BeyondLimits);
        TargetOn(part is UwuP3TitanPart.FirstJump ? PartyRole.MainTank : PartyRole.OffTank);
        if (part > UwuP3TitanPart.FirstJump)
        {
            UwuZone.Instance.TitanArena?.PlayBeat(0x1, 0x2);
            ShrinkTheFloor(FirstShrinkRadius);
        }
        if (part > UwuP3TitanPart.SecondJump)
        {
            UwuZone.Instance.TitanArena?.PlayBeat(0x10, 0x20);
            ShrinkTheFloor(SecondShrinkRadius);
        }
        if (part == UwuP3TitanPart.WokenLandslide) autos.HoldUntil(clock.RunTime(SwingAfterTheSecondWeightsAt));
    }

    private void TargetableOn(PartyRole role)
    {
        titan?.SetTargetable(true);
        TargetOn(role);
    }

    private void WalksTo((float Bearing, float Out) spot) =>
        titan?.MoveTo(Ground(At(state.SecondJumpBearing + spot.Bearing, spot.Out)), TitanWalks);

    private void TargetOn(PartyRole role)
    {
        if (titan is null || Get(role) is not { } tank) return;
        titan.SetTarget(tank, follow: false);
        titan.KeepFacing(tank);
    }

    private void Buster(EnemyAction buster, PartyRole role)
    {
        if (Get(role) is { } tank && tank.IsAlive()) titan?.Cast(buster, tank);
    }

    private void Tumult() => titan?.Cast(Actions.TumultTitan);

    // His bar on the first of a set; a puddle under each marked player where it stands as the wave starts.
    private void Weights(int wave, bool bar)
    {
        if (titan is not { Dead: false }) return;
        if (bar) titan.Cast(Actions.WeightOfTheLandTitan);
        foreach (var role in state.WeightTargets[wave])
        {
            if (Get(role) is not { } target || !target.IsAlive() || IsJailed(target)) continue;
            var at = target.Position;
            CastOnLocation(titan, Actions.WeightOfTheLand, at);
            state.AddCircle(Flat(at), WeightRadius, clock.Now + WeightDecides);
        }
    }

    // He turns to the cardinal he jumps to as he leaves, the tell the party reads.
    private void FaceJump(float bearing)
    {
        if (titan is null) return;
        titan.KeepFacing(null);
        titan.TurnTo(Facing(titan.Position, Ground(At(bearing, JumpRadius))));
    }

    private void Jump(float castAt, float bearing, float shrinksTo, uint beat, uint mask)
    {
        clock.Add(castAt - TurnsBeforeJump, () => FaceJump(bearing));
        clock.Add(castAt - UntargetableBeforeJump, () => titan?.SetTargetable(false));
        clock.Add(castAt - LeavesBeforeJump, () => titan?.PlayActionTimeline(ActionTimelineId.WarpStart));
        clock.Add(castAt - MovesBeforeJump, () => MoveToEdge(bearing));
        clock.Add(castAt, () => titan?.Cast(Actions.GeocrushJump));
        clock.Add(castAt, () => UwuZone.Instance.TitanArena?.PlayBeat(beat, mask));
        clock.Add(castAt + ShowsAfterJump, ShowsAsHeLands);
        clock.Add(castAt + FloorShrinksAfterJump, () => ShrinkTheFloor(shrinksTo));
    }

    private void ShrinkTheFloor(float to) => world.EnforceArenaBoundary(new CircleArena(to), ShrunkenFloorDeath);

    private void MoveToEdge(float bearing) => titan?.SetPosition(OnTheEdge(bearing));

    private static Placement OnTheEdge(float bearing)
    {
        var edge = Ground(At(bearing, JumpRadius));
        return new Placement(edge, Facing(edge, Vector3.Zero));
    }

    // He stays hidden through his Geocrush's bar and shows just before it ends.
    // UNVERIFIED: retail shows him with no warp timeline; the sim needs one to reveal him.
    private void ShowsAsHeLands() => titan?.PlayActionTimeline(ActionTimelineId.WarpEnd);

    // He doesn't swing between the Tumults of a set.
    private void Tumults(float from, int count, float every)
    {
        for (var i = 0; i < count; i++) clock.Add(from + i * every, Tumult);
        var last = from + (count - 1) * every;
        clock.Add(from, () => autos.HoldUntil(clock.RunTime(last + SwingAfterTheLastTumult)));
    }

    private void FailUnlessTitanWoke()
    {
        if (!IsWoken(titan)) world.Fail("Titan wasn't woken", freeze: true);
    }

    // He aims each Landslide as its bar starts, and the party then steps out of its lines: the first at the middle from
    // where he landed, the second at a player the gaols spare, the woken ones at anyone free, the one during the healer's
    // gaol at that healer and the last at anyone but the main tank. The woken set's second lines fill the first's gaps
    // from the same facing.
    private void Landslide(int index, bool woken)
    {
        if (titan is not { Dead: false }) return;
        var rotation = LandslideAim(index) is { } aim ? Facing(titan.Position, aim) : titan.Rotation;
        titan.SetPosition(new Placement(titan.Position, rotation));
        titan.Cast(woken ? Actions.LandslideTitanWoken : Actions.LandslideTitanNormal);
        var origin = titan.Position;
        var now = clock.Now;
        Lines(origin, rotation, Geometry.TitanLandslideOffsets.ToArray(), Actions.LandslideLine, now + LandslideDecides);
        if (!woken) return;
        var second = Geometry.TitanLandslideAwakenOffsets.ToArray();
        foreach (var offset in second) state.AddLine(Flat(origin), rotation + offset, now + WokenSecondSetDecides);
        world.Events.Add(LandslideCast, () =>
        {
            foreach (var offset in second) titan?.CastFromHelper(Actions.LandslideAwaken, at: new Placement(origin, rotation + offset));
        });
    }

    private void Lines(Vector3 origin, float rotation, float[] offsets, EnemyAction action, float decides)
    {
        foreach (var offset in offsets)
        {
            titan?.CastFromHelper(action, at: new Placement(origin, rotation + offset));
            state.AddLine(Flat(origin), rotation + offset, decides);
        }
    }

    private Vector3? LandslideAim(int index)
    {
        if (state.LandslideBaitsPin is { } pin && index < pin.Count)
            return Get(pin[index]) is { } pinned && pinned.IsAlive() ? pinned.Position : null;
        if (index == 0) return Vector3.Zero;
        if (index == 3 && Get(state.JailedHealer) is { } healer && healer.IsAlive()) return healer.Position;
        var eligible = PerRole.All
            .Where(role => index switch
            {
                1 => !state.GaolTargets.Contains(role),
                4 => role != PartyRole.MainTank,
                _ => true,
            })
            .Select(Get)
            .Where(member => member is not null && member.IsAlive() && !IsJailed(member))
            .ToList();
        return eligible.Count == 0 ? null : eligible[state.LandslideRolls[index] % eligible.Count]!.Position;
    }

    private void SpawnUpheavalBombs()
    {
        var at = state.UpheavalBombs;
        for (var i = 0; i < at.Count; i++) bombs[i] = SpawnBomb(at[i]);
    }

    private SimEnemy? SpawnBomb(Vector2 at) =>
        world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.BombBoulder,
            NameId: BNpcNameId.BombBoulder,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilPopIn,
            DisplayFlags: 0x40028,
            Engaged: false,
            LayoutId: BNpcLayoutId.BombBoulder,
            Placement: new Placement(Ground(at), 0f)));

    private static void PopInBombs(SimEnemy?[] set, int from, int count)
    {
        for (var i = from; i < from + count; i++) set[i]?.ActorControl.PopIn(0);
    }

    private static void BuryBombs(SimEnemy?[] set, int from, int count)
    {
        for (var i = from; i < from + count; i++) set[i]?.Cast(Actions.Bury);
    }

    private static void CastBursts(SimEnemy?[] set, int from, int count)
    {
        for (var i = from; i < from + count; i++)
            set[i]?.Cast(Actions.Burst);
    }

    private void ClearBurstBombs(SimEnemy?[] set, int from, int count)
    {
        for (var i = from; i < from + count; i++)
        {
            if (set[i] is not { } bomb) continue;
            set[i] = null;
            world.Events.Add(BombFadesAfterBurst, bomb.FadeOut);
        }
    }

    // The party knows the corners the bombs drop on, clockwise from the first, before they drop.
    private void ForewarnTheMerryGoRound()
    {
        for (var i = 0; i < MerryGoRoundDrops.Length; i++)
        {
            var at = state.MerryGoRoundBomb(i);
            var bury = MerryGoRoundDrops[i] + BuryAfterAdd;
            state.AddCircle(at, BuryRadius + BombHitbox, bury);
            state.AddCircle(at, BurstRadius + BombHitbox, bury + BurstAfterBury + BurstDecides);
        }
    }

    // Titan throws at the last target, his helpers at the others.
    private void RockThrowAtGaolTargets()
    {
        for (var i = 0; i < state.GaolTargets.Count; i++)
        {
            if (Get(state.GaolTargets[i]) is not { } target || !target.IsAlive()) continue;
            if (i == state.GaolTargets.Count - 1) titan?.Cast(Actions.RockThrow, target);
            else titan?.CastFromHelper(Actions.RockThrowHelper, target);
        }
    }

    private void RockThrow(PartyRole role)
    {
        if (Get(role) is { } target && target.IsAlive()) titan?.Cast(Actions.RockThrow, target);
    }

    private void Jail(IEnumerable<PartyRole> roles)
    {
        foreach (var role in roles)
        {
            if (Get(role) is not { } target || !target.IsAlive()) continue;
            target.StopMoving();
            target.AddStatus(StatusId.Fetters);
            state.Jailed.Add(role);
        }
    }

    private void SpawnGaols(IEnumerable<PartyRole> roles)
    {
        foreach (var role in roles)
        {
            if (Get(role) is not { } target || !IsJailed(target)) continue;
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.GraniteGaol,
                    NameId: BNpcNameId.GraniteGaol,
                    Level: Level,
                    Visibility: SpawnVisibility.HiddenUntilPopIn,
                    LayoutId: BNpcLayoutId.GraniteGaol,
                    Placement: new Placement(target.Position, 0f))) is not { } gaol) continue;
            gaols[gaol] = role;
            state.Gaols[role] = Flat(target.Position);
        }
    }

    private void PopInGaols()
    {
        foreach (var gaol in gaols.Keys.Where(gaol => !gaol.Targetable)) gaol.ActorControl.PopIn(142);
    }

    private void GaolsTargetable()
    {
        foreach (var gaol in gaols.Keys) gaol.SetTargetable(true);
    }

    private void CastGraniteImpact(EnemyAction impact)
    {
        foreach (var gaol in gaols.Keys) gaol.Cast(impact);
    }

    // Its Freefire may burst the next gaol (OnActionResolved); the prisoner is freed ~1.1s later.
    private void BreakGaol(SimEnemy gaol)
    {
        if (!gaols.Remove(gaol, out var role)) return;
        gaol.CancelCast(CastCancelReason.Cancelled);
        gaol.Cast(Actions.Freefire);
        var at = gaol.Position;
        world.Events.Add(PrisonerFreedAfter, () => Free(role));
        world.Events.Add(SludgeSpawnsAfter, () => SpawnSludge(at));
    }

    // Broken by the party's hits, it leaves no sludge.
    private void BreakTheHealersGaol()
    {
        foreach (var (gaol, role) in gaols.Where(entry => entry.Value == state.JailedHealer).ToList())
        {
            gaols.Remove(gaol);
            gaol.Defeat();
            world.Events.Add(PrisonerFreedAfter, () => Free(role));
        }
    }

    private void SpawnSludge(Vector3 at)
    {
        var model = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.Sludge,
            Placement = new Placement(at, 0f),
            EventId = DirectorEventId,
            TargetableStatus = 5,
            Arg2 = (SludgeArg2Base + (uint)sludges.Count) << 16 | 3,
        });
        var sludge = new Sludge(Flat(at));
        sludges.Add(sludge);
        state.AddCircle(Flat(at), SludgeRadius, clock.Now + SludgeFadesAfter);
        var obstacle = world.Obstacles.Add(new CircleObstacle(Flat(at), SludgeAvoidRadius));
        world.Events.Add(SludgeArmsAfter, () => sludge.Armed = true);
        world.Events.Add(SludgeFadesAfter, () =>
        {
            model?.DirectorEObjMod(7);
            sludges.Remove(sludge);
            world.Obstacles.Remove(obstacle);
        });
        world.Events.Add(SludgeDespawnsAfter, () => model?.Despawn());
    }

    // Retail's Sludge is a DoT that kills on its holder's next server tick, 0-3s in; the sim kills on contact.
    private void KillWhoeverTouchesSludge()
    {
        foreach (var member in party.ActiveMembers().ToList())
            if (member.IsAlive() && sludges.Any(s => s.Touches(member)))
                member.Die(SimCharacterDeathExtensions.Environment, "Died to Sludge (stepped into a broken gaol's puddle)");
    }

    // A charge every 3 s while he touches a sludge; the fourth wakes him.
    private void ChargeTitanWhileHeTouchesSludge(float elapsed)
    {
        if (titan is null || IsWoken(titan)) return;
        if (!sludges.Any(s => s.Touches(titan)))
        {
            titanChargesAt = null;
            return;
        }
        titanChargesAt ??= elapsed + TitanChargeTick;
        if (elapsed < titanChargesAt) return;
        titanChargesAt += TitanChargeTick;
        if (utils.ChargeOrAwaken(titan)) titan.BattleTalk(BattleTalkId.AllMyFury, 4000);
    }

    private void Free(PartyRole role)
    {
        state.Jailed.Remove(role);
        Get(role)?.RemoveStatus(StatusId.Fetters);
    }

    // He leaves without dying, his light shows where he stood, and the floor's pieces switch back for Ultima.
    private void Falls()
    {
        if (titan is not { Dead: false } fallen || !IsWoken(fallen)) return;
        fallen.BattleTalk(BattleTalkId.HieMyChildrenIntoTheDark, 4000);
        fallen.SetTargetable(false);
        UwuZone.Instance.TitanArena?.PlayBeat(0x4, 0x8);
        world.Events.Add(0.09f, () => fallen.PlayActionTimeline(ActionTimelineId.WarpStart));
        UwuLight.Drop(world, LightShowsAfterHisFall, () => titan, "Titan", state.TakesTitansLight);
        world.Events.Add(ArenaSwitchesAfterHisFall, () =>
        {
            foreach (var arena in UwuZone.Instance.ArenasSwitchedAfterTitan) arena?.PlayBeat(0x1, 0x2);
        });
        var helpers = new List<SimEnemy?>();
        world.Events.Add(HelpersToTheCardinalsAfterHisFall, () =>
        {
            foreach (var bearing in new[] { 180f, 90f, 270f, 0f }) helpers.Add(SpawnHelper(Ground(At(bearing, HelpersOut))));
        });
        world.Events.Add(HelpersAnimateAfterHisFall, () =>
        {
            foreach (var helper in helpers) helper?.PlayActionTimeline(HelpersTimeline);
        });
    }

    private SimEnemy? SpawnHelper(Vector3 at) =>
        world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Helper,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper,
            Placement: new Placement(at, 0f)));
}
