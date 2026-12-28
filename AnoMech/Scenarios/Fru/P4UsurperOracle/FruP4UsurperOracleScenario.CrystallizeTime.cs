using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P4CrystallizeTime.FruP4CrystallizeTimeState;
using static AnoMech.Scenarios.Fru.P4UsurperOracle.FruP4UsurperOracleState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

// Crystallize Time: upstream's Crystallize Time scenario's timeline and rules on the phase's clock, its 0 falling at
// 84.46. The bosses walk from their Akh Morn spots to the middle first, the hourglasses come before the debuffs for overlays
// that look for them then (UNVERIFIED that the game's do), the dragon heads fly as they do in the clears and not upstream's
// circle, Spirit Taker jumps at the clears' moment, 0.36 s before upstream's, and both walk back to their Akh Morn spots after.
public sealed partial class FruP4UsurperOracleScenario
{
    private const float PuddleLifetime = 17.8f;
    private const float PuddleGrace = 1f;
    private const float PuddleRadius = 1f;
    private const float PuddleDelay = 0.9f;
    private const float PuddleFadeOut = 3.3f;
    // Each puddle's Arg2 index counts from here in drop order, east before west.
    private const uint PuddleArg2Base = 0x50;
    // The ModelScale row the heads spawn at, and the Activate state that shrinks them at their first catch.
    private const byte DragonSpawnScale = 8;
    private const uint DragonShrunkState = 4;
    private const float DragonSpeed = 2.94f;
    // On Crystallize Time's own clock: a whole lap after they set off.
    private const float DragonsVanishAt = 46.67f;
    private static readonly Vector3 UsurperCrystallizeSpot = new(0f, 0f, 5f);

    private readonly SimEnemy?[] hourglasses = new SimEnemy?[6];
    private readonly SimEnemy?[] dragons = new SimEnemy?[2];
    private readonly int[] dragonCatches = new int[2];
    private readonly float[] dragonReadyAt = new float[2];
    private readonly PartyRole?[] lastCatcher = new PartyRole?[2];
    private readonly List<SimTether> speedTethers = [];
    private readonly Dictionary<PartyRole, (float DroppedAt, SimEventObject? Visual)> puddles = new();
    private readonly Dictionary<PartyRole, Vector3> returns = new();

    private FruP4CrystallizeTimeState Crystal => state.Crystallize;

    // Crystallize Time's own clock, from its cast.
    private float CrystallizeElapsed => clock.Now - CrystallizeAt;

    private void ResetCrystallize()
    {
        Array.Clear(hourglasses);
        Array.Clear(dragons);
        Array.Clear(dragonCatches);
        Array.Clear(lastCatcher);
        Array.Fill(dragonReadyAt, DragonsMoveAt + DragonHitCooldown);
        speedTethers.Clear();
        puddles.Clear();
        returns.Clear();
    }

    private void CrystallizeTime()
    {
        clock.Add(83.61f, () => TurnToward(usurper, UsurperCrystallizeSpot));
        clock.Add(83.61f, () => TurnToward(oracle, Vector3.Zero));
        clock.Add(83.61f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        clock.Add(83.61f, () => oracle?.Cast(ActionId.OracleReposition, animationLock: 1.1f));
        clock.Add(84.21f, () => MoveFacingTravel(usurper, UsurperCrystallizeSpot));
        clock.Add(84.21f, () => MoveFacingTravel(oracle, Vector3.Zero));
        clock.Add(84.21f, MoveWyrmWithUsurper);
        clock.Add(84.71f, () => usurper?.SetRotation(0f));
        clock.Add(84.71f, () => oracle?.SetRotation(MathF.PI));
        clock.Add(85.36f, () => world.Map.SetWeather(WeatherId.TimeStop, 0f));
        clock.Add(85.36f, () => world.Map.AddEffect(MapEffect.FreezeFloor, MapEffect.OracleStage));
        clock.Add(85.36f, () => BattleTalk(oracle, 0xE, BNpcNameId.Oracle));
        clock.Add(85.36f, () => usurper?.SetTarget(LivingTank(PartyRole.MainTank), follow: false));
        clock.Add(85.36f, () => oracle?.SetTarget(LivingTank(PartyRole.OffTank), follow: false));
        clock.Add(85.46f, () => usurper?.Cast(Actions.CrystallizeTimeUsurper));
        clock.Add(85.46f, () => oracle?.Cast(Actions.CrystallizeTimeOracle));
        clock.Add(90.46f, () => BattleTalk(oracle, 0xF, BNpcNameId.Oracle));
        clock.Add(96.06f, SpawnHourglasses);
        clock.Add(CrystallizeAt + DebuffsAt, AssignDebuffs);
        clock.Add(96.26f, () => usurper?.AddStatus(StatusId.UsurperReturnWaiting, 113.26f - 96.26f, sourceObject: WaveReturnSource(second: false)));
        clock.Add(96.26f, () => usurper?.AddStatus(StatusId.UsurperReturnWaiting, 119.26f - 96.26f, sourceObject: WaveReturnSource(second: true)));
        clock.Add(96.26f, () => SetHourglassScenery(MapEffect.RelativityHourglassShow, 0, 1, 2, 3, 4, 5));
        clock.Add(96.46f, EdgeOfOblivion);
        clock.Add(98.56f, () => usurper?.SetTargetable(false));
        clock.Add(98.56f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        clock.Add(98.56f, DespawnGreatWyrm);
        clock.Add(99.56f, TetherHourglasses);
        clock.Add(99.56f, () => oracle?.SetTargetable(false));
        clock.Add(99.66f, () => oracle?.Cast(ActionId.Speed, animationLock: 3.1f));
        clock.Add(CrystallizeAt + DragonsSpawnAt, SpawnDragons);
        clock.Add(101.36f, () => SetHourglassScenery(MapEffect.RelativityHourglassFlowing, 0, 1, 2, 3, 4, 5));
        clock.Add(104.36f, () => SetHourglassScenery(MapEffect.RelativityHourglassDraining, Crystal.HourglassPair(0)));
        clock.Add(104.66f, () => FlyDragonsTo(9.19f, -9.19f));
        clock.Add(105.16f, () => speedTethers.ForEach(t => t.Despawn()));
        clock.Add(105.26f, SpeedUpAndSlowDownHourglasses);
        clock.Add(105.96f, () => Maelstrom(0));
        clock.Add(106.36f, () => SetHourglassScenery(MapEffect.RelativityHourglassDraining, Crystal.HourglassPair(1)));
        clock.Add(107.43f, () => FlyDragonsTo(13f, 0f));
        clock.Add(108.26f, () => SetHourglassScenery(MapEffect.RelativityHourglassDraining, Crystal.HourglassPair(2)));
        clock.Add(108.26f, () => oracle?.PlayActionTimeline(TimelineId.OracleHide));
        clock.Add(108.36f, () => CastOnHolders(CrystallizeDebuff.BlueWater, Actions.DarkWater));
        clock.Add(110.26f, () => usurper?.SetPosition(Vector3.Zero));
        clock.Add(110.26f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        clock.Add(110.36f, Fireworks);
        clock.Add(110.81f, () => FlyDragonsTo(9.19f, 9.19f));
        clock.Add(111.46f, () => Maelstrom(1));
        clock.Add(112.46f, () => TurnToward(usurper, Crystal.WaveOrigin(false, 0)));
        clock.Add(112.46f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        clock.Add(113.16f, () => MoveFacingTravel(usurper, Crystal.WaveOrigin(false, 0)));
        clock.Add(113.26f, () => usurper?.AddStatus(StatusId.UsurperReturn, 141.26f - 113.26f, sourceObject: WaveReturnSource(second: false)));
        clock.Add(113.26f, () => CastOnHolders(CrystallizeDebuff.BlueDarkness, Actions.UnholyDarkness));
        clock.Add(113.66f, () => usurper?.SetRotation(WaveRotation(second: false)));
        clock.Add(113.66f, () => world.PlaceGroundVfx(VfxId.TidalLightOrigin, Crystal.WaveOrigin(false, 0)));
        clock.Add(113.76f, () => TidalLight(second: false));
        clock.Add(114.20f, () => FlyDragonsTo(0f, 13f));
        clock.Add(116.41f, () => Maelstrom(2));
        clock.Add(117.58f, () => FlyDragonsTo(-9.19f, 9.19f));
        clock.Add(118.86f, () => TurnToward(usurper, Crystal.WaveOrigin(true, 0)));
        clock.Add(118.86f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        clock.Add(119.26f, () => usurper?.AddStatus(StatusId.UsurperReturn, 136.26f - 119.26f, sourceObject: WaveReturnSource(second: true)));
        clock.Add(119.56f, () => MoveFacingTravel(usurper, Crystal.WaveOrigin(true, 0)));
        clock.Add(120.06f, () => usurper?.SetRotation(WaveRotation(second: true)));
        clock.Add(120.06f, () => world.PlaceGroundVfx(VfxId.TidalLightOrigin, Crystal.WaveOrigin(true, 0)));
        clock.Add(120.16f, () => TidalLight(second: true));
        clock.Add(120.96f, () => FlyDragonsTo(-13f, 0f));
        clock.Add(124.35f, () => FlyDragonsTo(-9.19f, -9.19f));
        clock.Add(127.36f, Quietus);
        clock.Add(127.36f, () => oracle?.SetPosition(new Placement(UsurperCrystallizeSpot, 0f)));
        clock.Add(127.46f, () => oracle?.PlayActionTimeline(TimelineId.OracleShow));
        clock.Add(127.73f, () => FlyDragonsTo(0f, -13f));
        clock.Add(CrystallizeAt + ReturnSavedAt, SaveReturns);
        clock.Add(129.56f, () => oracle?.Cast(ActionId.SpiritTakerCast, animationLock: 0.2f));
        clock.Add(130.66f, () => TurnToward(usurper, Vector3.Zero));
        clock.Add(130.66f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        clock.Add(CrystallizeAt + DragonsVanishAt, VanishHungryHeads);
        clock.Add(131.36f, () => MoveFacingTravel(usurper, Vector3.Zero));
        clock.Add(131.86f, () => usurper?.SetRotation(0f));
        clock.Add(131.96f, () => usurper?.Cast(ActionId.HallowedWingsCast, animationLock: 1.4f));
        clock.Add(132.60f, () => SpiritTaker(Crystal.SpiritTakerTarget, landsShort: false));
        clock.Add(135.23f, PunishHungryHeads);
        clock.Add(CrystallizeAt + StunAt, () => LivingMembers().ForEach(m => m.AddStatus(StatusId.Stun, StunEndsAt - StunAt)));
        clock.Add(137.26f, Rewind);
        clock.Add(138.06f, () => PositionUsurperForWaves(second: false));
        clock.Add(138.16f, () => usurper?.Cast(Actions.HallowedWingsKnockback));
        clock.Add(140.76f, () => usurper?.Cast(Actions.HallowedWingsSwap));
        clock.Add(142.56f, () => PositionUsurperForWaves(second: true));
        clock.Add(142.76f, () => usurper?.Cast(Actions.HallowedWingsKnockback));
        clock.Add(146.96f, () => world.Map.SetWeather(WeatherId.Oracle, 0f));
        clock.Add(146.96f, () => world.Map.AddEffect(MapEffect.ThawFloor, MapEffect.OracleStage));
        clock.Add(146.96f, () => SetHourglassScenery(MapEffect.HourglassHide, 0, 1, 2, 3, 4, 5));
        clock.Add(147.16f, RemoveHourglasses);
        clock.Add(147.16f, () => TurnToward(usurper, UsurperAkhMornSpot));
        clock.Add(147.16f, () => TurnToward(oracle, OracleAkhMornSpot));
        clock.Add(147.16f, () => usurper?.Cast(ActionId.Unnamed, animationLock: 1.1f));
        clock.Add(147.16f, () => oracle?.Cast(ActionId.OracleReposition, animationLock: 1.1f));
        clock.Add(147.76f, () => MoveFacingTravel(usurper, UsurperAkhMornSpot));
        clock.Add(147.76f, () => MoveFacingTravel(oracle, OracleAkhMornSpot));
        clock.Add(147.76f, SpawnGreatWyrm);
        clock.Add(148.26f, () => oracle?.SetRotation(MathF.PI / 4));
        clock.Add(148.36f, () => usurper?.SetRotation(-MathF.PI / 4));
        clock.Add(148.36f, () => wyrm?.SetRotation(-0.6f));
        clock.Add(AkhMornAt[1], () => usurper?.SetTargetable(true));
        clock.Add(AkhMornAt[1], () => oracle?.SetTargetable(true));
    }

    // UNVERIFIED: the Great Wyrm goes with the Usurper as she leaves the field and comes back with her.
    private void DespawnGreatWyrm()
    {
        wyrm?.Despawn();
        wyrm = null;
    }

    // Retail's two instances come from two of its helpers; any two distinct sources keep them apart.
    private GameObjectId WaveReturnSource(bool second) => second ? usurper?.GameObjectId ?? default : default;

    // TODO: retail also shows an actor-bound clock (VFX 1001, d1049_stlp_b0k1) over each player until their Return is
    // saved; there's no way to attach a VFX sheet row to an actor.
    private void AssignDebuffs()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (Living(role) is not { } member) continue;
            var debuff = Crystal.Debuff(role);
            var cleanseBy = debuff == CrystallizeDebuff.RedIce ? RedIceCleanseBy : CleanseBy;
            member.AddStatus(IsRed(debuff) ? StatusId.Wyrmclaw : StatusId.Wyrmfang, cleanseBy - DebuffsAt);
            var (spell, at) = debuff switch
            {
                CrystallizeDebuff.RedAero => (StatusId.DarkAeroWaiting, 25.9f),
                CrystallizeDebuff.BlueEruption => (StatusId.DarkEruptionWaiting, 25.9f),
                CrystallizeDebuff.BlueWater => (StatusId.DarkWaterWaiting, 23.9f),
                CrystallizeDebuff.BlueDarkness => (StatusId.UnholyDarknessWaiting, 28.8f),
                _ => (StatusId.DarkBlizzardWaiting, 25.9f),
            };
            member.AddStatus(spell, at - DebuffsAt);
            member.AddStatus(StatusId.CrystallizeReturnWaiting, ReturnSavedAt - DebuffsAt);
            member.AddStatus(StatusId.RelativityClock, 37f);
        }
        foreach (var role in Crystal.Quietus)
            Living(role)?.AddStatus(StatusId.QuietusWaiting, 42.9f - DebuffsAt);
    }

    // The hourglass itself is scenery in its MapEffect slot; the BNpc only casts and holds tethers.
    private void SpawnHourglasses()
    {
        for (var i = 0; i < hourglasses.Length; i++)
            hourglasses[i] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.SorrowsHourglassP4,
                NameId: BNpcNameId.SorrowsHourglass,
                Level: Level,
                Placement: new Placement(Hourglass(i), MathF.Atan2(-Hourglass(i).X, -Hourglass(i).Z)),
                LayoutId: LayoutId.CrystallizeHourglass));
    }

    private void SetHourglassScenery(uint scenery, params int[] indexes)
    {
        foreach (var i in indexes) world.Map.AddEffect(scenery, (byte)(MapEffect.CrystallizeFirstHourglass + i));
    }

    private void TetherHourglasses()
    {
        foreach (var i in Crystal.HourglassPair(0)) speedTethers.Add(world.Tether(hourglasses[i], oracle, TetherId.Quicken));
        foreach (var i in Crystal.HourglassPair(2)) speedTethers.Add(world.Tether(hourglasses[i], oracle, TetherId.Slow));
    }

    private void SpeedUpAndSlowDownHourglasses()
    {
        foreach (var i in Crystal.HourglassPair(0)) oracle?.CastFromHelper(Actions.Quicken, hourglasses[i]);
        foreach (var i in Crystal.HourglassPair(2)) oracle?.CastFromHelper(Actions.Slow, hourglasses[i]);
    }

    private void Maelstrom(int wave)
    {
        SetHourglassScenery(MapEffect.RelativityHourglassEmptying, Crystal.HourglassPair(wave));
        foreach (var i in Crystal.HourglassPair(wave)) hourglasses[i]?.Cast(Actions.Maelstrom);
    }

    private void RemoveHourglasses()
    {
        foreach (var hourglass in hourglasses) hourglass?.Despawn();
        Array.Clear(hourglasses);
    }

    private void CastOnHolders(CrystallizeDebuff debuff, EnemyAction action)
    {
        foreach (var role in Crystal.Holders(debuff))
            if (Living(role) is { } holder)
                oracle?.CastFromHelper(action, holder);
    }

    private void Fireworks()
    {
        CastOnHolders(CrystallizeDebuff.RedAero, Actions.DarkAero);
        CastOnHolders(CrystallizeDebuff.BlueEruption, Actions.DarkEruption);
        CastOnHolders(CrystallizeDebuff.RedIce, Actions.DarkBlizzard);
        CastOnHolders(CrystallizeDebuff.BlueIce, Actions.DarkBlizzard);
    }

    // Retail kills its holder alone, with no action.
    private static void KillUncleansed(StatusLost lost)
    {
        if (lost is { StatusId: StatusId.Wyrmclaw or StatusId.Wyrmfang, Reason: StatusLossReason.Expired })
            lost.Holder.DieOfStatus(lost.StatusId, "not cleansed");
    }

    private void PositionUsurperForWaves(bool second)
        => usurper?.SetPosition(new Placement(Crystal.WaveOrigin(second, 0), WaveRotation(second)));

    private float WaveRotation(bool second)
    {
        var direction = Crystal.WaveDirection(second);
        return MathF.Atan2(direction.X, direction.Z);
    }

    // Four strips 10y deep, 2s apart.
    private void TidalLight(bool second)
    {
        usurper?.Cast(ActionId.TidalLightCast, animationLock: 2.1f);
        var direction = Crystal.WaveDirection(second);
        for (var step = 0; step < 4; step++)
        {
            var strip = new Placement(Crystal.WaveOrigin(second, step), MathF.Atan2(direction.X, direction.Z));
            if (step == 0) usurper?.CastFromHelper(Actions.TidalLightFirst, at: strip);
            else world.Events.Add(1.1f + 2f * step, () => usurper?.CastFromHelper(Actions.TidalLightRest, at: strip));
        }
    }

    private void Quietus()
    {
        foreach (var role in Crystal.Quietus)
            if (party.Get(role) is { } carrier)
                oracle?.CastFromHelper(Actions.Quietus, at: carrier.Placement());
    }

    private void SaveReturns()
    {
        foreach (var member in party.ActiveMembers().ToList())
        {
            if (member is not ISimPartyMember slot) continue;
            returns[slot.Role] = member.Position;
            member.AddStatus(StatusId.Return, StunAt - ReturnSavedAt);
            world.PlaceGroundVfx(VfxId.ReturnMarker, member.Position);
        }
    }

    private void Rewind()
    {
        foreach (var (role, position) in returns)
            Living(role)?.CarryTo(position, TimelineId.Rewind);
    }

    private void SpawnDragons()
    {
        for (var side = 0; side < 2; side++)
        {
            var west = side == 0;
            dragons[side] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.DrachenWanderer,
                NameId: BNpcNameId.DrachenWanderer,
                Level: Level,
                Placement: new Placement(new Vector3(west ? -2 : 2, 0, -13), west ? -MathF.PI / 2 : MathF.PI / 2),
                LayoutId: LayoutId.DrachenWanderer,
                ModelScale: DragonSpawnScale));
        }
    }

    private void TickCrystallize()
    {
        var elapsed = CrystallizeElapsed;
        if (elapsed >= DragonsMoveAt)
            for (var side = 0; side < 2; side++) TickDragon(side, elapsed);
        TickPuddles(elapsed);
    }

    // The heads fly from corner to corner of an octagon 13 y out, one either way round. One nobody has fed twice goes on
    // past the south and up the other's side until it is back in the north.
    private void FlyDragonsTo(float outward, float z)
    {
        for (var side = 0; side < 2; side++)
            if (IsHungry(side)) dragons[side]?.MoveTo(new Vector3(side == 0 ? -outward : outward, 0f, z), DragonSpeed);
    }

    // A head catches the first player it touches without stopping, and vanishes after its second catch. Whoever it just
    // caught has to step out of it before it can catch again.
    private void TickDragon(int side, float elapsed)
    {
        if (dragons[side] is not { } head || dragonCatches[side] >= 2 || elapsed >= DragonsVanishAt) return;
        var position = head.Position;
        var contact = dragonCatches[side] == 0 ? DragonInitialContactRadius : DragonContactRadius;
        if (lastCatcher[side] is { } previous
            && (Living(previous) is not { } catcher || Vector3.Distance(catcher.Position, position) > DragonInitialContactRadius))
            lastCatcher[side] = null;
        if (elapsed < dragonReadyAt[side]) return;
        var target = party.ActiveMembers()
            .Where(m => m is ISimPartyMember slot && slot.Role != lastCatcher[side])
            .Where(m => Vector3.Distance(m.Position, position) <= contact)
            .MinBy(m => Vector3.DistanceSquared(m.Position, position));
        if (target is not ISimPartyMember caught) return;
        lastCatcher[side] = caught.Role;
        dragonReadyAt[side] = elapsed + DragonHitCooldown;
        head.CastFromHelper(Actions.LongingOfTheLost, target, at: new Placement(position, head.Rotation));
        var puddleIndex = PuddleArg2Base + (uint)(dragonCatches[side] * 2 + (side == 0 ? 1 : 0));
        world.Events.Add(PuddleDelay, () => DropPuddle(caught.Role, position, elapsed + PuddleDelay, puddleIndex));
        if (dragonCatches[side] == 0) head.Activate(DragonShrunkState);
        if (++dragonCatches[side] < 2) return;
        head.StopMoving();
        head.Cast(ActionId.DrachenWandererDisappear, animationLock: 4.1f);
        world.Events.Add(4.2f, head.Despawn);
    }

    private bool IsHungry(int side) => dragons[side] is not null && dragonCatches[side] < 2;

    private void VanishHungryHeads()
    {
        for (var side = 0; side < 2; side++)
            if (IsHungry(side) && dragons[side] is { } head)
            {
                head.Cast(ActionId.DrachenWandererDisappear, animationLock: 4.1f);
                world.Events.Add(4.2f, head.Despawn);
            }
    }

    private void PunishHungryHeads()
    {
        var hungry = IsHungry(0) ? dragons[0] : IsHungry(1) ? dragons[1] : null;
        hungry?.CastFromHelper(Actions.JoylessDragonsong, at: new Placement(Vector3.Zero, 0f));
    }

    private void DropPuddle(PartyRole catcher, Vector3 position, float elapsed, uint arg2Index)
    {
        var visual = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.DragonPuddle,
            Placement = new Placement(position, 0f),
            EventId = DirectorEventId,
            TargetableStatus = 5,
            Arg2 = arg2Index << 16 | 3,
        });
        puddles[catcher] = (elapsed, visual);
        Crystal.AddDragonPuddle(catcher, position);
    }

    // A puddle cleanses Wyrmfang off the first player to step in it, but never its own catcher's.
    // UNVERIFIED: stepped in without Wyrmfang, it's simply spent.
    private void TickPuddles(float elapsed)
    {
        foreach (var (catcher, puddle) in puddles.ToList())
        {
            if (elapsed - puddle.DroppedAt >= PuddleLifetime)
            {
                RemovePuddle(catcher, puddle.Visual);
                continue;
            }
            if (elapsed - puddle.DroppedAt < PuddleGrace) continue;
            var position = Crystal.DragonPuddles[catcher];
            var stepper = party.ActiveMembers()
                .FirstOrDefault(m => m is ISimPartyMember slot && slot.Role != catcher && Vector3.Distance(m.Position, position) <= PuddleRadius);
            if (stepper is null) continue;
            stepper.RemoveStatus(StatusId.Wyrmfang);
            puddle.Visual?.DirectorEObjMod(7);
            world.Events.Add(PuddleFadeOut, () => puddle.Visual?.Despawn());
            puddles.Remove(catcher);
            Crystal.RemoveDragonPuddle(catcher);
        }
    }

    private void RemovePuddle(PartyRole catcher, SimEventObject? visual)
    {
        visual?.Despawn();
        puddles.Remove(catcher);
        Crystal.RemoveDragonPuddle(catcher);
    }
}
