using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P4CrystallizeTime.FruP4CrystallizeTimeRoutes;
using static AnoMech.Scenarios.Fru.P4UsurperOracle.FruP4CrystallizeTimeFastDragon;
using static AnoMech.Scenarios.Fru.P4UsurperOracle.FruP4UsurperOracleState;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

public sealed partial class FruP4UsurperOracleLpduAi
{
    private const float CrystallizeRunSpeed = 6f;
    private const float CrystallizeSprintSpeed = 7.8f;
    private const float RewindScale = 10f / 23.74f;
    private const float AeroKnockbackEndsAt = 27.45f;
    private const float StopCleansingAt = 41.1f;
    private const float ArrivalMargin = 0.25f;
    private const float AeroReach = 15f;
    private const float FragmentClearance = 9f;
    private const float CrystallizeEndsAt = 61f;
    private const float HumansPuddleKeepOut = 1.5f;
    private const float ReachOfAPuddle = 7f;

    private static readonly PartyRole[] WestToEast =
    [
        PartyRole.ShieldHealer, PartyRole.RegenHealer, PartyRole.OffTank, PartyRole.MainTank,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];
    private static readonly Dictionary<PartyRole, (float Off, float Ring)> CrystallizeSpiritTakerSpots = new()
    {
        [PartyRole.MainTank] = (-80f, 17f),
        [PartyRole.OffTank] = (80f, 17f),
        [PartyRole.RegenHealer] = (-30f, 10f),
        [PartyRole.ShieldHealer] = (30f, 10f),
        [PartyRole.MeleeDpsA] = (-100f, 5f),
        [PartyRole.MeleeDpsB] = (100f, 5f),
        [PartyRole.PhysRangedDps] = (-150f, 10f),
        [PartyRole.CasterDps] = (150f, 10f),
    };

    private readonly Dictionary<PartyRole, CrystallizeTimeAssignment> assignments = new();
    private readonly Dictionary<PartyRole, CrystallizeTimeAssignment> puddleTargets = new();
    private readonly HashSet<PartyRole> knockedByAero = [];
    private readonly HashSet<PartyRole> holdingClaw = [];
    private readonly HashSet<PartyRole> holdingFang = [];
    private readonly Dictionary<PartyRole, int> moveOrders = new();
    private readonly Dictionary<PartyRole, CircleObstacle> humansPuddles = new();

    private FruP4CrystallizeTimeState Crystal => state.Crystallize;

    private float CrystallizeElapsed => clock.Now - CrystallizeAt;

    private void PlanCrystallizeTime()
    {
        puddleTargets.Clear();
        knockedByAero.Clear();
        holdingClaw.Clear();
        holdingFang.Clear();
        moveOrders.Clear();
        humansPuddles.Clear();
        AssignSidesByPriority();
        var ct = CrystallizeAt;
        clock.Add(ct + 15.5f, () => FollowRoute(BesideTheSlowHourglass(Crystal.SlowNorthwest), arriveBy: 22.7f));
        clock.Add(ct + 23.3f, () => FollowRoute(TowardTheFirstHourglass(Crystal.SlowNorthwest), arriveBy: 25.9f));
        clock.Add(ct + 25.9f, RememberWhoAeroKnocksBack);
        clock.Add(ct + 26f, () => FollowRoute(PUDDLE_DODGE));
        clock.Add(ct + 26.7f, () => FollowRoute(AsTheAeroKnocksBack(Crystal.SlowNorthwest), arriveBy: 28.2f));
        clock.Add(ct + 28.5f, () => FollowRoute(AfterTheSecondHourglass(Crystal.SlowNorthwest), arriveBy: 28.8f));
        clock.Add(ct + 29.8f, () => FollowRoute(NorthPastTheSecondStrip(Crystal.East), arriveBy: 31.5f));
        clock.Add(ct + 31.5f, () => FollowRoute(Crystal.East ? POST_EARLY_SOAK_E : POST_EARLY_SOAK_W, arriveBy: 32f));
        clock.Add(ct + 34.35f, () => FollowRoute(IntoTheSecondStrip(Crystal.East)));
        clock.Add(ct + 36.3f, () => FollowRoute(IntoTheThirdStrip(Crystal.East), only: HasItsPuddle));
        clock.Add(ct + 36.5f, () => FollowRoute(TowardTheCorner(Crystal.Corner), arriveBy: 38.1f, only: HasNoPuddleToTake));
        clock.Add(ct + 38.4f, () => FollowRoute(IntoTheFourthStrip(Crystal.East), only: IsBesideItsPuddle));
        clock.Add(ct + 38.9f, () => FollowRoute(IntoTheCorner(Crystal.Corner), arriveBy: 40.2f, only: HasNoPuddleToTake));
        clock.Add(ct + 38.9f, () => FollowRoute(OffThePuddleIntoTheCorner(Crystal.Corner), arriveBy: 40.2f, only: HasBeenCleansed));
        clock.Add(ct + StopCleansingAt, () => MoveEveryBot(RewindSpot, arriveBy: 42.5f));
        clock.Add(ct + 45.0f, () => MoveEveryBot(CrystallizeSpiritTakerSpread, arriveBy: 47.9f));
    }

    private void TickCrystallizeTime()
    {
        if (CrystallizeElapsed is < 0f or >= CrystallizeEndsAt) return;
        foreach (var bot in Bots())
        {
            var role = ((ISimPartyMember)bot).Role;
            ReactToClawCaught(bot, role);
            ReactToFangCleansed(bot, role);
        }
        ChasePuddles();
        KeepBotsOffHumansPuddles();
    }

    private void AssignSidesByPriority()
    {
        assignments.Clear();
        foreach (var role in PerRole.All)
            assignments[role] = Crystal.Debuff(role) switch
            {
                CrystallizeDebuff.RedAero => IsWestOfPair(role) ? CrystallizeTimeAssignment.AeroWest : CrystallizeTimeAssignment.AeroEast,
                CrystallizeDebuff.RedIce => IsWestOfPair(role) ? CrystallizeTimeAssignment.IceWest : CrystallizeTimeAssignment.IceEast,
                CrystallizeDebuff.BlueEruption => CrystallizeTimeAssignment.Eruption,
                CrystallizeDebuff.BlueIce => CrystallizeTimeAssignment.Ice,
                CrystallizeDebuff.BlueDarkness => CrystallizeTimeAssignment.Darkness,
                _ => CrystallizeTimeAssignment.Water,
            };
    }

    private bool IsWestOfPair(PartyRole role) => WestToEast.First(r => Crystal.Debuff(r) == Crystal.Debuff(role)) == role;

    private PartyRole RoleOf(CrystallizeTimeAssignment assignment) => assignments.First(a => a.Value == assignment).Key;

    private List<SimCharacter> Bots() => world.Party.ActiveMembers().Where(world.Party.IsBotDriven).ToList();

    private void FollowRoute(IReadOnlyDictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination> route, float? arriveBy = null, Func<PartyRole, bool>? only = null)
    {
        foreach (var (assignment, destination) in route)
        {
            var role = RoleOf(assignment);
            if (world.Party.Get(role) is not { } bot || !bot.IsAlive() || !world.Party.IsBotDriven(bot)) continue;
            if (only is not null && !only(role)) continue;
            if (destination.Puddle is { } source && HasItsPuddle(role))
            {
                CancelPendingMove(role);
                puddleTargets[role] = source;
            }
            else
            {
                var leaveNoSoonerThan = knockedByAero.Contains(role) ? AeroKnockbackEndsAt : 0f;
                MoveLeavingAsLateAsPossible(bot, role, destination.Position, arriveBy, leaveNoSoonerThan);
            }
        }
    }

    private bool HasBeenCleansed(PartyRole role) => !world.Party.Get(role)!.HasStatus(StatusId.Wyrmfang);

    private bool HasItsPuddle(PartyRole role) => !HasBeenCleansed(role) && Crystal.DragonPuddles.ContainsKey(RoleOf(PuddleOf(assignments[role])));

    private bool HasNoPuddleToTake(PartyRole role) => FruP4CrystallizeTimeState.IsRed(Crystal.Debuff(role)) || (!HasBeenCleansed(role) && !HasItsPuddle(role));

    private bool IsBesideItsPuddle(PartyRole role)
        => HasItsPuddle(role) && Vector3.Distance(world.Party.Get(role)!.Position, Crystal.DragonPuddles[RoleOf(PuddleOf(assignments[role]))]) < ReachOfAPuddle;

    private void MoveEveryBot(Func<PartyRole, Vector3> spot, float arriveBy)
    {
        puddleTargets.Clear();
        foreach (var bot in Bots())
        {
            var role = ((ISimPartyMember)bot).Role;
            MoveLeavingAsLateAsPossible(bot, role, spot(role), arriveBy);
        }
    }

    private void MoveLeavingAsLateAsPossible(SimCharacter bot, PartyRole role, Vector3 destination, float? arriveBy, float leaveNoSoonerThan = 0f)
    {
        var elapsed = CrystallizeElapsed;
        var walk = Vector2.Distance(new Vector2(bot.Position.X, bot.Position.Z), new Vector2(destination.X, destination.Z)) / CrystallizeRunSpeed;
        var leaveAt = MathF.Max(MathF.Max(elapsed, leaveNoSoonerThan), arriveBy is { } deadline ? deadline - ArrivalMargin - walk : 0f);
        var speed = leaveAt + walk > arriveBy ? CrystallizeSprintSpeed : CrystallizeRunSpeed;
        var order = CancelPendingMove(role);
        if (leaveAt <= elapsed)
        {
            bot.MoveTo(destination, speed);
            return;
        }
        world.Events.Add(leaveAt - elapsed, () =>
        {
            if (moveOrders[role] == order && bot.IsAlive()) bot.MoveTo(destination, speed);
        });
    }

    private void MoveNow(SimCharacter bot, PartyRole role, Vector3 destination)
    {
        CancelPendingMove(role);
        bot.MoveTo(destination, CrystallizeRunSpeed);
    }

    private int CancelPendingMove(PartyRole role) => moveOrders[role] = moveOrders.GetValueOrDefault(role) + 1;

    private void RememberWhoAeroKnocksBack()
    {
        var aeros = Crystal.Holders(CrystallizeDebuff.RedAero).Select(world.Party.Get).OfType<SimCharacter>().ToList();
        foreach (var member in world.Party.ActiveMembers())
            if (member is ISimPartyMember slot && aeros.Any(aero => aero != member && Vector3.Distance(aero.Position, member.Position) <= AeroReach))
                knockedByAero.Add(slot.Role);
    }

    private void ReactToClawCaught(SimCharacter bot, PartyRole role)
    {
        if (bot.HasStatus(StatusId.Wyrmclaw))
        {
            holdingClaw.Add(role);
            return;
        }
        if (!holdingClaw.Remove(role) || Crystal.Debuff(role) != CrystallizeDebuff.RedAero) return;
        var escape = Crystal.East ? POST_EARLY_SOAK_E : POST_EARLY_SOAK_W;
        MoveNow(bot, role, escape[assignments[role]].Position);
    }

    private void ReactToFangCleansed(SimCharacter bot, PartyRole role)
    {
        if (bot.HasStatus(StatusId.Wyrmfang))
        {
            holdingFang.Add(role);
            return;
        }
        if (!holdingFang.Remove(role) || CrystallizeElapsed >= StopCleansingAt) return;
        puddleTargets.Remove(role);
        MoveLeavingAsLateAsPossible(bot, role, OffThePuddle(Crystal.Corner)[assignments[role]].Position, arriveBy: null, LeavesThePuddleNoSoonerThan(Crystal.Corner, assignments[role]));
    }

    private void ChasePuddles()
    {
        foreach (var (role, source) in puddleTargets)
            if (world.Party.Get(role) is { } bot && bot.IsAlive() && Crystal.DragonPuddles.TryGetValue(RoleOf(source), out var puddle))
                bot.MoveTo(puddle, CrystallizeSprintSpeed);
    }

    private void KeepBotsOffHumansPuddles()
    {
        foreach (var role in PerRole.All)
        {
            var puddle = PuddleAHumanNeeds(role);
            if (humansPuddles.TryGetValue(role, out var kept) && kept.Center != puddle)
            {
                world.Obstacles.Remove(kept);
                humansPuddles.Remove(role);
            }
            if (puddle is { } at && !humansPuddles.ContainsKey(role))
                humansPuddles[role] = world.Obstacles.Add(new CircleObstacle(at, HumansPuddleKeepOut));
        }
    }

    private Vector2? PuddleAHumanNeeds(PartyRole role)
    {
        if (!world.Party.IsHuman(role) || !world.Party.Get(role)!.HasStatus(StatusId.Wyrmfang)) return null;
        return Crystal.DragonPuddles.TryGetValue(RoleOf(PuddleOf(assignments[role])), out var puddle) ? new Vector2(puddle.X, puddle.Z) : null;
    }

    private Vector3 RewindSpot(PartyRole role)
    {
        var leadEast = Crystal.Corner is CrystallizeCorner.NW or CrystallizeCorner.SE ? FruLpdu.InGroupOne(role) : !FruLpdu.InGroupOne(role);
        var front = role.IsTank() ? 22.7f : 20.5f;
        var back = role.IsTank() ? 18.2f : 15.4f;
        var north = (Crystal.North ? 1 : -1) * (leadEast ? back : front);
        var east = (Crystal.East ? 1 : -1) * (leadEast ? front : back);
        return new Vector3(east * RewindScale, 0, -north * RewindScale);
    }

    private float CornerBearing => Crystal.Corner switch
    {
        CrystallizeCorner.NW => 315f,
        CrystallizeCorner.NE => 45f,
        CrystallizeCorner.SE => 135f,
        _ => 225f,
    };

    private Vector3 CrystallizeSpiritTakerSpread(PartyRole role)
    {
        var (off, ring) = CrystallizeSpiritTakerSpots[role];
        var direction = FruLpdu.Bearing((CornerBearing + off) * MathF.PI / 180f);
        var fragment = new Vector2(FruP4CrystallizeTimeState.FragmentPosition.X, FruP4CrystallizeTimeState.FragmentPosition.Z);
        while (ring > 0f && Vector2.Distance(direction * ring, fragment) < FragmentClearance) ring -= 0.25f;
        var spot = direction * ring;
        return new Vector3(spot.X, 0f, spot.Y);
    }
}
