using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P3UltimateRelativity;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P3Oracle.FruP3OracleState;
using static AnoMech.Scenarios.Fru.P3UltimateRelativity.FruP3UltimateRelativityState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P3Oracle;

// Ultimate Relativity, upstream's scenario's timeline and rules on the phase's clock: its 0 falls at 24.0, as the Oracle
// reaches the middle. Then Shell Crusher, and time comes back with the stun's end.
// UNVERIFIED: when the weather, the floor and the hourglasses go back after the stun, taken from Crystallize Time's.
public sealed partial class FruP3OracleScenario
{
    private const float TimeComesBack = 81.5f;

    private readonly SimEnemy?[] hourglasses = new SimEnemy?[8];
    private readonly Vector3[] laserDirections = new Vector3[8];
    private readonly List<SimTether> speedTethers = [];
    private readonly Dictionary<PartyRole, Vector3> returns = new();

    private FruP3UltimateRelativityState Relativity => state.Relativity;

    private void ResetRelativity()
    {
        Array.Clear(hourglasses);
        Array.Clear(laserDirections);
        speedTethers.Clear();
        returns.Clear();
    }

    private void UltimateRelativity()
    {
        clock.Add(24.87f, StopTime);
        clock.Add(24.87f, () => OracleBattleTalk(0xC));
        // A start here leaves out Hell's Judgment, the cast before it. Whatever follows the fight by her casts counts this one
        // for that: the same bar, called off as the real one begins.
        clock.Add(24.8f, () => oracle?.Cast(Actions.UltimateRelativity));
        clock.Add(24.9f, () => oracle?.CancelCast(CastCancelReason.Silent));
        clock.Add(25.0f, () => oracle?.Cast(Actions.UltimateRelativity));
        clock.Add(29.9f, () => OracleBattleTalk(0xD));
        clock.Add(RelativityAt + AssignAt, AssignDebuffs);
        clock.Add(RelativityAt + AssignAt, SpawnHourglasses);
        clock.Add(39.0f, TetherHourglasses);
        clock.Add(43.8f, () => SetHourglasses(MapEffect.RelativityHourglassFlowing, _ => true));
        clock.Add(44.65f, SpeedUpAndSlowDownHourglasses);
        for (var wave = 0; wave < 3; wave++)
        {
            var w = wave;
            clock.Add(RelativityAt + HourglassFlowAt(w), () => SetHourglasses(MapEffect.RelativityHourglassDraining, clock => Wave(clock) == w));
            clock.Add(RelativityAt + FireAt(w), () => ResolveFire(w));
            clock.Add(RelativityAt + LaserStartAt(w), () => StartLasers(w));
            if (w < 2) clock.Add(RelativityAt + ReturnAt(earlyReturn: w == 0), () => SaveReturns(earlyReturn: w == 0));
            clock.Add(RelativityAt + LaserHitAt(w, 0), () => FireFirstLasers(w));
            for (var shot = 1; shot < LaserShots; shot++)
            {
                var s = shot;
                clock.Add(RelativityAt + LaserHitAt(w, s), () => SweepLasers(w, s));
            }
        }
        clock.Add(RelativityAt + StunAt, () => LivingMembers().ForEach(member => member.AddStatus(StatusId.Stun, StunEndAt - StunAt)));
        clock.Add(RelativityAt + RewindAt, Rewind);
        clock.Add(RelativityAt + FinalAt, ResolveReturnDebuffs);
        clock.Add(79.79f, () => oracle?.Cast(ActionId.ShellCrusherCast, animationLock: 0.2f));
        clock.Add(TimeComesBack, TimeComesBackToTheArena);
        clock.Add(TimeComesBack + 0.2f, RemoveHourglasses);
        clock.Add(83.17f, ShellCrusher);
    }

    private void StopTime()
    {
        world.Map.SetWeather(WeatherId.TimeStop, 0f);
        world.Map.AddEffect(MapEffect.FreezeFloor, MapEffect.OracleStage);
    }

    private void TimeComesBackToTheArena()
    {
        world.Map.SetWeather(WeatherId.Oracle, 0f);
        world.Map.AddEffect(MapEffect.ThawFloor, MapEffect.OracleStage);
        SetHourglasses(MapEffect.HourglassHide, _ => true);
    }

    private void RemoveHourglasses()
    {
        foreach (var hourglass in hourglasses) hourglass?.Despawn();
        Array.Clear(hourglasses);
    }

    private void OracleBattleTalk(uint line)
    {
        if (oracle is { } boss) world.Map.DirectorUpdate(0x80000027U, line, 0x2U, BNpcNameId.Oracle, boss.EntityId);
    }

    private void AssignDebuffs()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (Living(role) is not { } member) continue;
            if (role == Relativity.IceHolder) member.AddStatus(StatusId.DarkBlizzardWaiting, FireAt(1) - AssignAt);
            else member.AddStatus(StatusId.DarkFireWaiting, FireAt(FireWave(Relativity.Debuff(role))) - AssignAt);
            var finalDebuff = Relativity.Shadoweye(role) ? StatusId.ShadoweyeWaiting
                : Relativity.DarkWater(role) ? StatusId.DarkWaterWaiting : StatusId.DarkEruptionWaiting;
            member.AddStatus(finalDebuff, FinalAt - AssignAt);
            member.AddStatus(StatusId.ReturnWaiting, ReturnAt(Relativity.EarlyReturn(role)) - AssignAt);
            member.AddStatus(StatusId.RelativityClock, 42f);
        }
        for (var wave = 0; wave < 3; wave++)
            Living(Relativity.Darkness(wave))?.AddStatus(StatusId.UnholyDarknessWaiting, FireAt(wave) - AssignAt);
    }

    private void SpawnHourglasses()
    {
        for (var clock = 0; clock < 8; clock++)
        {
            hourglasses[clock] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.SorrowsHourglassP3,
                NameId: BNpcNameId.DelightsHourglass,
                Level: Level,
                EnemyList: EnemyListMode.Always,
                Placement: new Placement(Relativity.Hourglass(clock), Facing(-Relativity.Direction(clock))),
                LayoutId: LayoutId.RelativityHourglass));
        }
        SetHourglasses(MapEffect.RelativityHourglassShow, _ => true);
    }

    private void SetHourglasses(uint effect, Func<int, bool> clocks)
    {
        for (var clock = 0; clock < 8; clock++)
            if (clocks(clock)) world.Map.AddEffect(effect, Relativity.HourglassSlot(clock));
    }

    private static float Facing(Vector3 direction) => MathF.Atan2(direction.X, direction.Z);

    private static bool Quickened(int clock) => Wave(clock) == 0;
    private static bool Slowed(int clock) => Wave(clock) == 2;

    private void TetherHourglasses()
    {
        oracle?.Cast(ActionId.Speed, animationLock: 3.1f);
        for (var clock = 0; clock < 8; clock++)
            if (Quickened(clock) || Slowed(clock))
                speedTethers.Add(world.Tether(hourglasses[clock], oracle, Quickened(clock) ? TetherId.Quicken : TetherId.Slow));
    }

    private void SpeedUpAndSlowDownHourglasses()
    {
        speedTethers.ForEach(tether => tether.Despawn());
        speedTethers.Clear();
        for (var clock = 0; clock < 8; clock++)
            if (Quickened(clock) || Slowed(clock))
                oracle?.CastFromHelper(Quickened(clock) ? Actions.Quicken : Actions.Slow, hourglasses[clock]);
    }

    private void ResolveFire(int wave)
    {
        foreach (var role in Enum.GetValues<PartyRole>().Where(role => Relativity.HasFire(role, wave)))
            CastOn(Actions.DarkFire, role);
        if (wave == 1) CastOn(Actions.DarkBlizzard, Relativity.IceHolder);
        CastOn(Actions.UnholyDarkness, Relativity.Darkness(wave));
    }

    private void CastOn(EnemyAction action, PartyRole role)
    {
        if (Living(role) is { } target) oracle?.CastFromHelper(action, target);
    }

    private void StartLasers(int wave)
    {
        for (var clock = 0; clock < 8; clock++)
        {
            if (Wave(clock) != wave) continue;
            var param = Relativity.Clockwise(clock) ? HourglassClockwiseParam : HourglassCounterclockwiseParam;
            hourglasses[clock]?.AddStatus(StatusId.HourglassRotation, 4f, statusParam: param);
            hourglasses[clock]?.Cast(ActionId.SinboundMeltdownCast, animationLock: 0.2f);
        }
        SetHourglasses(MapEffect.RelativityHourglassEmptying, clock => Wave(clock) == wave);
    }

    // The first shot goes at whoever stands nearest the hourglass; the rest sweep on from there.
    private void FireFirstLasers(int wave)
    {
        for (var clock = 0; clock < 8; clock++)
        {
            if (Wave(clock) != wave) continue;
            var origin = Relativity.Hourglass(clock);
            var bait = party.ActiveMembers().MinBy(member => Vector3.DistanceSquared(member.Position, origin));
            var offset = bait is null ? Vector3.Zero : bait.Position - origin;
            laserDirections[clock] = offset.LengthSquared() > 0.0001f ? Vector3.Normalize(offset) : -Relativity.Direction(clock);
            hourglasses[clock]?.CastFromHelper(Actions.SinboundMeltdownFirst, at: new Placement(origin, Facing(laserDirections[clock])));
        }
    }

    private void SweepLasers(int wave, int shot)
    {
        for (var clock = 0; clock < 8; clock++)
            if (Wave(clock) == wave)
                hourglasses[clock]?.CastFromHelper(Actions.SinboundMeltdownRest, at: new Placement(Relativity.Hourglass(clock), SweepFacing(clock, shot)));
    }

    private float SweepFacing(int clock, int shot)
    {
        var angle = (Relativity.Clockwise(clock) ? 1 : -1) * shot * MathF.PI / 12f;
        var d = laserDirections[clock];
        return Facing(new Vector3(d.X * MathF.Cos(angle) - d.Z * MathF.Sin(angle), 0f, d.X * MathF.Sin(angle) + d.Z * MathF.Cos(angle)));
    }

    private void SaveReturns(bool earlyReturn)
    {
        foreach (var role in Enum.GetValues<PartyRole>().Where(role => Relativity.EarlyReturn(role) == earlyReturn))
        {
            if (Living(role) is not { } member) continue;
            returns[role] = member.Position;
            member.AddStatus(StatusId.Return, StunAt - ReturnAt(earlyReturn));
            world.PlaceGroundVfx(VfxId.ReturnMarker, member.Position);
        }
    }

    // Players keep the facing they have now, not the one they had when the Return was saved.
    private void Rewind()
    {
        foreach (var (role, position) in returns)
            Living(role)?.CarryTo(position, TimelineId.Rewind);
    }

    private void ResolveReturnDebuffs()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (!Relativity.Shadoweye(role))
                CastOn(Relativity.DarkWater(role) ? Actions.DarkWater : Actions.DarkEruption, role);
            else if (Living(role) is { } holder)
                oracle?.CastFromHelper(Actions.Shadoweye, originator: holder);
        }
    }

    private void ShellCrusher()
    {
        if (Living(Relativity.ShellCrusherTarget) is { } target) oracle?.Cast(Actions.ShellCrusher, target);
    }
}
