using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P3Nidhogg;

public sealed class DsrP3NidhoggAi(DsrP3NidhoggAi.ArrowFacing arrowFacing) : IScenarioAi<DsrP3NidhoggState>
{
    public enum ArrowFacing
    {
        West,
        East,
    }

    public string Name => arrowFacing == ArrowFacing.West
        ? "Westhogg (NAUR): stack N; circle S, up E, down W, face west; towers H1-M1 NW, MT-R1 NE, OT-R2 SW, H2-M2 SE"
        : "[LPDU] Light PF";
    public string? Group => arrowFacing == ArrowFacing.West ? "NA" : "EU";

    private const float InRadius = 4f;
    private const float OutRadius = 10.5f;
    private const float WheelEdge = 8f;
    private const float WheelMargin = 0.5f;
    private const float StackRadius = 8.5f;
    private const float JumpRadius = 7.5f;
    private const float SecondJumpRadius = 11f;
    private const float TowerReach = 4f;
    private const float DiveBaitBeyondTower = 1f;
    private const float SecondTowerSoakBeyond = 3f;
    private const float CounterBaitBeyondTower = 1f;
    private const float NorthSwingRadius = 7.5f;
    private const float IdleRadius = 4f;
    private const float CleaveDodgeRadius = 6f;
    private const float InterceptDistance = 1.5f;
    private const float BothCirclesWithin = 6f;
    private const float OffAnInvulnerableTank = 7.5f;
    private const float SwapsTethersFrom = 83.7f;
    private const float AfterDivesRadius = 7f;
    private const float SideIdleRadius = 8f;
    private const float FirstSignalRadius = 6f;
    private const float SecondSignalRadius = 8f;
    private const float ThirdSignalRadius = 11f;
    private const float ClaimRadius = 3.5f;
    private const float GeirskogulHalfWidth = 4f;
    private const float GeirskogulLength = 62f;
    private const float GeirskogulDangerSeconds = 4.5f;
    private const float BaiterLeavesWithin = 0.3f;
    private const float LineMargin = 0.5f;
    private const float LineExitMargin = 1.5f;
    private const float DodgeCheckInterval = 0.2f;
    private const float DodgeUntil = 90f;
    private const float ArenaHalfWidth = 20f;

    private static readonly Vector3 EastSwingSpot = new(5.4f, 0f, -6.4f);
    private static readonly Vector3 WestSwingSpot = new(-5.4f, 0f, -6.4f);
    private static readonly Vector3 UnderNidhogg = new(0.2f, 0f, 2.6f);
    private static readonly Vector3 HoldingHimSouth = new(0f, 0f, 5.4f);
    private static readonly Vector3 OutOfTheSouth = new(8.9f, 0f, -0.7f);

    private static readonly Dictionary<PartyRole, Vector3> LastStandSpots = new()
    {
        [PartyRole.MainTank] = HoldingHimSouth, [PartyRole.OffTank] = new(4.1f, 0f, -10.5f),
        [PartyRole.RegenHealer] = new(-10.7f, 0f, -11.3f), [PartyRole.ShieldHealer] = new(-12.1f, 0f, 1.4f),
        [PartyRole.MeleeDpsA] = new(0.2f, 0f, -9.5f), [PartyRole.MeleeDpsB] = new(-3.6f, 0f, -9.4f),
        [PartyRole.PhysRangedDps] = new(8.3f, 0f, -8.7f), [PartyRole.CasterDps] = new(-10.6f, 0f, -5f),
    };

    private static readonly float North = 0f;
    private static readonly float East = MathF.PI / 2f;
    private static readonly float South = MathF.PI;
    private static readonly float West = 3f * MathF.PI / 2f;
    private static readonly float NorthWest = 7f * MathF.PI / 4f;
    private static readonly float NorthEast = MathF.PI / 4f;
    private static readonly float SouthEast = 3f * MathF.PI / 4f;
    private static readonly float SouthWest = 5f * MathF.PI / 4f;

    private static readonly Dictionary<PartyRole, int> HomeCounterTower = new()
    {
        [PartyRole.MainTank] = 0, [PartyRole.PhysRangedDps] = 0,
        [PartyRole.ShieldHealer] = 1, [PartyRole.MeleeDpsB] = 1,
        [PartyRole.OffTank] = 2, [PartyRole.CasterDps] = 2,
        [PartyRole.RegenHealer] = 3, [PartyRole.MeleeDpsA] = 3,
    };

    private DsrP3NidhoggState state = null!;
    private SimWorld world = null!;
    private Dictionary<PartyRole, int> counterTower = new();
    private Dictionary<PartyRole, Vector3> counterBait = new();
    private Dictionary<PartyRole, Vector3> sentTo = new();
    private Dictionary<PartyRole, int> claimedSide = new();
    private bool sidesLocked;
    private Dictionary<PartyRole, Vector3> planned = new();
    private Dictionary<SimEnemy, float> geirskogulLines = new();
    private HashSet<PartyRole> heldOutOfLines = new();
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;

    public void Run(DsrP3NidhoggState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        counterTower = new();
        counterBait = new();
        sentTo = new();
        claimedSide = new();
        sidesLocked = false;
        planned = new();
        geirskogulLines = new();
        heldOutOfLines = new();
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);

        moves.Move(0.5f, () => ByRole(Idle));
        moves.Move(19.0f, SignalIntendedSides);
        moves.Move(20.5f, SignalIntendedSides);
        moves.Move(22.0f, SignalIntendedSides);
        moves.Move(23.5f, SignalIntendedSides);
        clock.Add(24.5f, LockClaimedSides);
        moves.Move(24.6f, () => ByRole(role => Order(role) == 1 ? JumpSpot(role) : Stack()), arrivalTime: 32.8f);
        clock.Add(32.9f, () => FaceArrowJumpers(1));
        moves.Move(33.6f, () => ByRole(role => FirstRoundWheel(role, 0)), arrivalTime: 36.7f);
        moves.Move(37.1f, () => ByRole(role => Order(role) == 3 ? FirstRoundWheel(role, 1) : null), arrivalTime: 39.5f);
        moves.Move(37.1f, () => ByRole(role => Order(role) == 3 ? null : FirstRoundWheel(role, 1)), arrivalTime: 39.7f);
        world.Events.Add(MathF.Max(0f, clock.RunTime(40.0f)), DodgeGeirskogulLines);
        clock.Add(42.53f, () => StartGeirskogulLines(DiveTowers(1)));
        clock.Add(52.54f, () => StartGeirskogulLines(DiveTowers(2)));
        clock.Add(63.54f, () => StartGeirskogulLines(DiveTowers(3)));
        clock.Add(82.72f, () => StartGeirskogulLines(UntetheredCounterTowers()));
        moves.Move(40.1f, () => ByRole(role => Order(role) == 3 ? FirstRoundBait(role) : null), arrivalTime: 41.63f);
        moves.Move(40.1f, () => ByRole(role => Order(role) switch { 2 => JumpSpot(role), 1 => Stack(), _ => null }), arrivalTime: 42.8f);
        moves.Move(42.0f, () => ByRole(role => Order(role) == 3 ? InsideOwnSide(role) : null));
        clock.Add(42.9f, () => FaceArrowJumpers(2));
        moves.Move(43.5f, () => ByRole(SecondRoundSoaks), arrivalTime: 49.6f);
        moves.Move(47.1f, () => ByRole(role => Order(role) == 3 ? JumpSpot(role) : null), arrivalTime: 53.7f);
        moves.Move(52.7f, () => ByRole(role => IsSideFirst(role) ? Stack() : null), arrivalTime: 54.8f);
        clock.Add(53.9f, () => FaceArrowJumpers(3));
        moves.Move(55.1f, () => ByRole(role => ThirdRoundWheel(role, 2)), arrivalTime: 58.2f);
        moves.Move(58.6f, () => ByRole(role => ThirdRoundTower(role) is null ? null : ThirdRoundWheel(role, 3)), arrivalTime: 60.5f);
        moves.Move(58.6f, () => ByRole(role => ThirdRoundTower(role) is null ? ThirdRoundWheel(role, 3) : null), arrivalTime: 61.3f);
        moves.Move(61.6f, () => ByRole(ThirdRoundBaits), arrivalTime: 62.64f);
        moves.Move(63.0f, () => ByRole(LeaveLastTower));
        moves.Move(63.7f, () => ByRole(role => role == PartyRole.MainTank && ThirdRoundTower(role) is null ? EastSwingSpot : null), arrivalTime: 65.6f);
        moves.Move(63.7f, () => ByRole(role => role != PartyRole.MainTank && ThirdRoundTower(role) is null ? Stack() : null), arrivalTime: 67.5f);

        moves.Move(70.1f, () => ByRole(role => role == PartyRole.MainTank ? null : BehindNidhogg()), arrivalTime: 73.0f);
        moves.Move(70.2f, () => ByRole(role => role == PartyRole.MainTank ? BehindNidhogg() : null), arrivalTime: 73.0f);
        moves.Move(73.8f, () => ByRole(HomeCounterTowerSpot));
        moves.Move(75.6f, () => ByRole(CounterTowerSoak), arrivalTime: 79.8f);
        moves.Move(80.2f, () => ByRole(CounterBait), arrivalTime: 81.7f);
        moves.Move(80.2f, () => ByRole(CarryTetherOrWait));
        moves.Move(80.6f, () => ByRole(TanksTakeTethers));
        moves.Move(81.4f, () => ByRole(TanksTakeTethers));
        moves.Move(82.2f, () => ByRole(LeaveCounterBait));
        moves.Move(82.6f, () => ByRole(TanksTakeTethers));
        moves.Move(83.8f, () => ByRole(TanksTakeTethers));
        moves.Move(85.0f, () => ByRole(TanksTakeTethers));
        moves.Move(86.0f, () => ByRole(TanksTakeTethers));
        clock.Add(86.8f, InvulnerableInBothCircles);
        moves.Move(87.4f, () => ByRole(role => LastStandSpots[role]));
        moves.Move(108.1f, () => ByRole(role => role == PartyRole.MainTank ? OutOfTheSouth : null));
    }

    public Vector2?[] StartSpots() => moves.StartSpots();

    public IReadOnlyList<PartyRole> LastDiveSoakers() => PerRole.All.Where(role => ThirdRoundTower(role) is not null).ToList();

    private int Order(PartyRole role) => state.Order[role];

    private static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;

    private static Vector3 At(float bearing, float radius) => Compass.AtBearing(bearing, radius);

    private static Vector3? Idle(PartyRole role) => role == PartyRole.MainTank ? At(North, NorthSwingRadius) : At(South, IdleRadius);

    private Vector3 BehindNidhogg()
    {
        if (Nidhogg() is not { } boss) return At(South, CleaveDodgeRadius);
        var facing = new Vector3(MathF.Sin(boss.Rotation), 0f, MathF.Cos(boss.Rotation));
        return boss.Position - facing * CleaveDodgeRadius;
    }

    private Vector3? LeaveLastTower(PartyRole role)
    {
        if (ThirdRoundTower(role) is not { } tower) return null;
        var west = tower.X < -1f;
        return role == PartyRole.MainTank
            ? west ? WestSwingSpot : EastSwingSpot
            : At(west ? SouthWest : SouthEast, AfterDivesRadius);
    }

    private Vector3 OwnCounterTowerSide(PartyRole role)
        => At(counterTower.GetValueOrDefault(role, HomeCounterTower[role]) <= 1 ? East : West, SideIdleRadius);

    private static Vector3 Stack() => At(North, StackRadius);

    private bool OutAt(int wheel) => (wheel % 2 == 0) == state.OutFirst[wheel / 2];

    private SimEnemy? Nidhogg() => world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == DsrConstants.BNpcBaseId.NidhoggP3 && !e.Dead);

    private IEnumerable<SimEnemy> Clones() => world.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId == DsrConstants.BNpcBaseId.NidhoggClone && !e.Dead);

    private Vector3 StackForWheel(int wheel) => At(North, OutAt(wheel) ? OutRadius : InRadius);

    private int Side(PartyRole role)
    {
        var order = Order(role);
        if (state.OrdersWithArrows.Contains(order))
            return state.Jump[role] switch
            {
                JumpKind.High => 1,
                JumpKind.Forward => arrowFacing == ArrowFacing.West ? 2 : 0,
                _ => arrowFacing == ArrowFacing.West ? 0 : 2,
            };
        return claimedSide.TryGetValue(role, out var claimed) ? claimed : state.InOrder(order).IndexOf(role);
    }

    private IAiMove SignalIntendedSides()
    {
        ClaimSides();
        return ByRole(role => SignalSpot(Order(role), claimedSide[role]));
    }

    private void LockClaimedSides()
    {
        ClaimSides();
        sidesLocked = true;
    }

    private static Vector3 SignalSpot(int order, int side) => order switch
    {
        1 => At(SideBearing(side), FirstSignalRadius),
        2 => At(SecondSideBearing(side), SecondSignalRadius),
        _ => At(SideBearing(side), ThirdSignalRadius),
    };

    private bool IsHumanDriven(PartyRole role)
        => world.Party.Get(role) is { } member && member.IsAlive() && !world.Party.IsBotDriven(member);

    private int? SideSignalledBy(PartyRole role, int order, IEnumerable<int> openSides)
    {
        if (world.Party.Get(role) is not { } member) return null;
        var at = new Vector2(member.Position.X, member.Position.Z);
        float DistanceTo(int side) => Vector2.Distance(at, new Vector2(SignalSpot(order, side).X, SignalSpot(order, side).Z));
        return openSides.Where(side => DistanceTo(side) <= ClaimRadius).OrderBy(DistanceTo).Cast<int?>().FirstOrDefault();
    }

    private void ClaimSides()
    {
        if (sidesLocked) return;
        var claims = new Dictionary<PartyRole, int>();
        foreach (var order in new[] { 1, 2, 3 })
        {
            var group = state.InOrder(order);
            var open = Enumerable.Range(0, group.Count).ToList();
            foreach (var human in group.Where(IsHumanDriven))
            {
                if (SideSignalledBy(human, order, open) is not { } side) continue;
                claims[human] = side;
                open.Remove(side);
            }
            var bots = group.Where(role => !IsHumanDriven(role)).ToList();
            foreach (var bot in bots)
            {
                var wanted = claimedSide.TryGetValue(bot, out var previous) ? previous : group.IndexOf(bot);
                if (!open.Contains(wanted)) continue;
                claims[bot] = wanted;
                open.Remove(wanted);
            }
            foreach (var role in bots.Concat(group).Where(role => !claims.ContainsKey(role)).Distinct())
            {
                claims[role] = open[0];
                open.RemoveAt(0);
            }
        }
        claimedSide = claims;
    }

    private static float SideBearing(int side) => side switch { 0 => West, 1 => South, _ => East };

    private static float SecondSideBearing(int side) => side == 0 ? NorthWest : NorthEast;

    private bool IsSideFirst(PartyRole role) => Order(role) == 1 && Side(role) != 1;

    private Vector3 InsideOwnSide(PartyRole role) => At(SideBearing(Side(role)), InRadius);

    private Vector3 JumpSpot(PartyRole role) => Order(role) == 2
        ? At(SecondSideBearing(Side(role)), SecondJumpRadius)
        : At(SideBearing(Side(role)), JumpRadius);

    private Vector3? TowerNear(int order, Vector3 hint)
        => state.DiveTowers.TryGetValue(order, out var towers) && towers.Count > 0
            ? towers.MinBy(t => Vector3.DistanceSquared(t, hint))
            : null;

    private Vector3? FirstRoundTower(PartyRole role) => TowerNear(1, At(SideBearing(Side(role)), JumpRadius));

    private Vector3? SecondRoundTower(PartyRole role) => TowerNear(2, At(Side(role) == 0 ? NorthWest : NorthEast, SecondJumpRadius));

    private Vector3? ThirdRoundTower(PartyRole role) => Order(role) switch
    {
        2 => LastTowerNear(At(Side(role) == 0 ? West : East, JumpRadius)),
        1 when Side(role) == 1 => LastTowerNear(At(South, JumpRadius)),
        _ => null,
    };

    private Vector3? LastTowerNear(Vector3 hint) => state.StartsWith == DsrP3NidhoggPart.DiveFromGrace ? TowerNear(3, hint) : hint;

    private static Vector3 SoakForWheel(Vector3 tower, bool outside, bool fromNorthStack)
    {
        var towerRadius = new Vector2(tower.X, tower.Z).Length();
        var radius = Math.Clamp(outside ? OutRadius : InRadius, towerRadius - TowerReach, towerRadius + TowerReach);
        var safe = outside ? radius > WheelEdge + WheelMargin : radius < WheelEdge - WheelMargin;
        var bearing = outside && fromNorthStack ? Math.Clamp(Compass.BearingOf(tower), -3f * MathF.PI / 4f, 3f * MathF.PI / 4f) : Compass.BearingOf(tower);
        return safe ? At(bearing, radius) : tower;
    }

    private static Vector3 Beyond(Vector3 tower, float distance)
        => At(Compass.BearingOf(tower), new Vector2(tower.X, tower.Z).Length() + distance);

    private Vector3? FirstRoundWheel(PartyRole role, int wheel)
        => Order(role) == 3 && FirstRoundTower(role) is { } tower ? SoakForWheel(tower, OutAt(wheel), wheel == 0) : StackForWheel(wheel);

    private Vector3? FirstRoundBait(PartyRole role)
        => FirstRoundTower(role) is { } tower ? Beyond(tower, DiveBaitBeyondTower) : Stack();

    private Vector3? SecondRoundSoaks(PartyRole role)
    {
        if (IsSideFirst(role)) return SecondRoundTower(role) is { } tower ? Beyond(tower, SecondTowerSoakBeyond) : Stack();
        return Order(role) == 2 ? Stack() : null;
    }

    private Vector3? ThirdRoundWheel(PartyRole role, int wheel)
        => ThirdRoundTower(role) is { } tower ? SoakForWheel(tower, OutAt(wheel), wheel == 2) : StackForWheel(wheel);

    private Vector3? ThirdRoundBaits(PartyRole role)
        => ThirdRoundTower(role) is { } tower ? Beyond(tower, DiveBaitBeyondTower) : Stack();

    private void FaceArrowJumpers(int order)
    {
        foreach (var role in state.InOrder(order))
        {
            if (state.Jump[role] == JumpKind.High) continue;
            if (world.Party.Get(role) is not { } member || !member.IsAlive() || !world.Party.IsBotDriven(member)) continue;
            member.StopMoving();
            member.Face(member.Position + (arrowFacing == ArrowFacing.West ? -Vector3.UnitX : Vector3.UnitX) * 100f);
        }
    }

    private Vector3? CounterTowerSoak(PartyRole role)
    {
        if (counterTower.Count == 0) AssignCounterTowers();
        return DsrP3NidhoggState.CounterTower(counterTower[role]);
    }

    private static Vector3? HomeCounterTowerSpot(PartyRole role) => DsrP3NidhoggState.CounterTower(HomeCounterTower[role]);

    private static int NearestCounterTower(Vector3 position)
        => Enumerable.Range(0, 4).MinBy(i => Vector3.DistanceSquared(DsrP3NidhoggState.CounterTower(i), position));

    private void AssignCounterTowers()
    {
        counterTower = new Dictionary<PartyRole, int>(HomeCounterTower);
        var soakers = state.CounterTowerSoakers;
        var leavers = new List<PartyRole>();
        for (var tower = 0; tower < 4; tower++)
            if (soakers[tower] == 1)
                leavers.Add(HomeCounterTower.First(e => e.Value == tower && (IsTank(e.Key) || IsMelee(e.Key))).Key);
        var openings = Enumerable.Range(0, 4).SelectMany(t => Enumerable.Repeat(t, Math.Max(0, soakers[t] - 2))).ToList();
        foreach (var leaver in leavers)
        {
            var home = HomeCounterTower[leaver];
            var pick = openings.OrderBy(t => FlexPreference((t - home + 4) % 4)).First();
            openings.Remove(pick);
            counterTower[leaver] = pick;
        }
    }

    private static bool IsMelee(PartyRole role) => role is PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    private static int FlexPreference(int clockwiseSteps) => clockwiseSteps switch { 1 => 0, 3 => 1, _ => 2 };

    private Vector3? CounterBait(PartyRole role)
    {
        if (IsTank(role)) return null;
        if (counterBait.Count == 0) AssignCounterBaits();
        if (!counterBait.TryGetValue(role, out var bait)) return null;
        sentTo[role] = bait;
        return bait;
    }

    private Vector3? LeaveCounterBait(PartyRole role)
    {
        if (!counterBait.ContainsKey(role)) return null;
        var spot = OwnCounterTowerSide(role);
        sentTo[role] = spot;
        return spot;
    }

    private Vector3? CarryTetherOrWait(PartyRole role)
    {
        if (IsTank(role)) return null;
        if (counterBait.Count == 0) AssignCounterBaits();
        if (counterBait.ContainsKey(role)) return null;
        var spot = OwnCounterTowerSide(role);
        sentTo[role] = spot;
        return spot;
    }

    private void AssignCounterBaits()
    {
        if (counterTower.Count == 0) AssignCounterTowers();
        var tethered = state.TetherTower;
        var spots = Enumerable.Range(0, 4).Where(t => t != tethered)
            .Select(t => At(Compass.BearingOf(DsrP3NidhoggState.CounterTower(t)), DsrP3NidhoggState.CounterTowerRadius + CounterBaitBeyondTower)).ToList();
        foreach (var (role, home) in HomeCounterTower)
            if (!IsTank(role) && !IsMelee(role) && home != tethered && world.Party.Get(role) is { } member && member.IsAlive())
                counterBait[role] = spots.MinBy(spot => Vector3.Distance(spot, DsrP3NidhoggState.CounterTower(home)));
        var candidates = Enum.GetValues<PartyRole>().Where(r => !IsTank(r) && world.Party.Get(r) is { } m && m.IsAlive()).ToList();
        var pairs = spots.SelectMany(spot => candidates.Select(role => (spot, role, distance: Vector3.Distance(SoakingAt(role), spot))))
            .OrderBy(p => p.distance).ThenBy(p => p.role);
        foreach (var (spot, role, _) in pairs)
            if (!counterBait.ContainsKey(role) && !counterBait.ContainsValue(spot))
                counterBait[role] = spot;
    }

    private Vector3 SoakingAt(PartyRole role)
        => IsHumanDriven(role) ? world.Party.Get(role)!.Position : DsrP3NidhoggState.CounterTower(counterTower[role]);

    private Vector3? TanksTakeTethers(PartyRole role) => IsTank(role) ? TakeTether(role) : null;

    private Vector3? TakeTether(PartyRole role)
    {
        if (state.SoulTethers.Count < 2) return role == PartyRole.MainTank ? UnderNidhogg : null;
        var other = role == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
        var human = IsHumanDriven(other) ? world.Party.Get(other) : null;
        var mine = role == PartyRole.MainTank ? 0 : 1;
        if (human is not null && Holds(human, mine))
        {
            var both = Holds(human, 1 - mine);
            if (both && TankPresses.InvulnerabilityUp(human)) return OffFrom(human, role);
            if (!both && clock.Now >= SwapsTethersFrom) mine = 1 - mine;
        }
        var (source, tether) = state.SoulTethers[mine];
        if (tether.B is { } holder && ReferenceEquals(holder, world.Party.Get(role))) return mine == 0 ? UnderNidhogg : source.Position;
        var toward = tether.B is { } current ? HeadingFor(current) - source.Position : Vector3.Zero;
        toward.Y = 0f;
        return toward.LengthSquared() < 0.01f ? source.Position : source.Position + Vector3.Normalize(toward) * InterceptDistance;
    }

    private bool Holds(SimCharacter member, int tether) => ReferenceEquals(state.SoulTethers[tether].Tether.B, member);

    private void InvulnerableInBothCircles()
    {
        if (state.SoulTethers.Count < 2) return;
        foreach (var (role, other) in new[] { (PartyRole.MainTank, PartyRole.OffTank), (PartyRole.OffTank, PartyRole.MainTank) })
        {
            if (world.Party.Get(role) is not { } tank || !tank.IsAlive() || !world.Party.IsBotDriven(tank) || !IsHumanDriven(other)) continue;
            var beside = Vector3.Distance(world.Party.Get(other)!.Position, tank.Position) < BothCirclesWithin;
            if (beside || (Holds(tank, 0) && Holds(tank, 1))) TankPresses.Invulnerability(tank);
        }
    }

    private Vector3 OffFrom(SimCharacter human, PartyRole role)
    {
        var off = world.Party.Get(role)!.Position - human.Position;
        off.Y = 0f;
        return human.Position + (off.LengthSquared() < 0.01f ? At(South, 1f) : Vector3.Normalize(off)) * OffAnInvulnerableTank;
    }

    private Vector3 HeadingFor(SimCharacter member) =>
        member is ISimPartyMember { Role: var role } && !IsHumanDriven(role) && sentTo.TryGetValue(role, out var spot) ? spot : member.Position;

    private IEnumerable<Vector3> DiveTowers(int order) => state.DiveTowers.GetValueOrDefault(order) ?? [];

    private IEnumerable<Vector3> UntetheredCounterTowers()
        => Enumerable.Range(0, 4).Where(t => t != state.TetherTower).Select(DsrP3NidhoggState.CounterTower);

    private void StartGeirskogulLines(IEnumerable<Vector3> towers)
    {
        var now = world.Events.Elapsed;
        foreach (var tower in towers)
            if (Clones().MinBy(c => Vector3.DistanceSquared(c.Position, tower)) is { } clone)
                geirskogulLines[clone] = now;
    }

    private void DodgeGeirskogulLines()
    {
        var now = world.Events.Elapsed;
        var live = geirskogulLines
            .Where(l => !l.Key.Dead && now >= l.Value + BaiterLeavesWithin && now < l.Value + GeirskogulDangerSeconds)
            .Select(l => (l.Key.Position, new Vector3(MathF.Sin(l.Key.Rotation), 0f, MathF.Cos(l.Key.Rotation)))).ToList();

        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (world.Party.Get(role) is not { } bot || !bot.IsAlive() || !world.Party.IsBotDriven(bot)) continue;
            var here = bot.Position;
            var destination = planned.GetValueOrDefault(role, here);
            if (InLine(live, here, LineMargin) is { } standingIn)
            {
                if (InLine(live, destination, LineMargin) is null) ResumeIfHeld(role, bot, destination);
                else HoldAt(role, bot, ClearOfLine(standingIn, here));
            }
            else if (InLine(live, destination, LineMargin) is not null || PathCrossesLine(live, here, destination))
            {
                heldOutOfLines.Add(role);
                bot.StopMoving();
            }
            else ResumeIfHeld(role, bot, destination);
        }

        if (clock.Now + DodgeCheckInterval < DodgeUntil) world.Events.Add(DodgeCheckInterval, DodgeGeirskogulLines);
    }

    private void HoldAt(PartyRole role, SimCharacter bot, Vector3 spot)
    {
        heldOutOfLines.Add(role);
        bot.MoveTo(spot, AiManager.SprintSpeed);
    }

    private void ResumeIfHeld(PartyRole role, SimCharacter bot, Vector3 destination)
    {
        if (heldOutOfLines.Remove(role)) bot.MoveTo(destination, AiManager.RunSpeed);
    }

    private static (Vector3 Origin, Vector3 Direction)? InLine(List<(Vector3 Origin, Vector3 Direction)> lines, Vector3 point, float margin)
    {
        foreach (var line in lines)
        {
            var offset = point - line.Origin;
            var along = offset.X * line.Direction.X + offset.Z * line.Direction.Z;
            var across = MathF.Abs(offset.X * line.Direction.Z - offset.Z * line.Direction.X);
            if (along >= -margin && along <= GeirskogulLength && across <= GeirskogulHalfWidth + margin) return line;
        }
        return null;
    }

    private static bool PathCrossesLine(List<(Vector3 Origin, Vector3 Direction)> lines, Vector3 from, Vector3 to)
    {
        var steps = (int)MathF.Ceiling(Vector3.Distance(from, to) / 0.5f);
        for (var i = 1; i <= steps; i++)
            if (InLine(lines, Vector3.Lerp(from, to, i / (float)steps), LineMargin) is not null) return true;
        return false;
    }

    private static Vector3 ClearOfLine((Vector3 Origin, Vector3 Direction) line, Vector3 point)
    {
        var offset = point - line.Origin;
        var along = offset.X * line.Direction.X + offset.Z * line.Direction.Z;
        var side = offset.X * line.Direction.Z - offset.Z * line.Direction.X >= 0f ? 1f : -1f;
        var normal = new Vector3(line.Direction.Z, 0f, -line.Direction.X) * side;
        var spot = line.Origin + line.Direction * along + normal * (GeirskogulHalfWidth + LineExitMargin);
        return new Vector3(Math.Clamp(spot.X, -ArenaHalfWidth, ArenaHalfWidth), 0f, Math.Clamp(spot.Z, -ArenaHalfWidth, ArenaHalfWidth));
    }

    private IAiMove ByRole(Func<PartyRole, Vector3?> at)
    {
        var spots = Enum.GetValues<PartyRole>().Select(role => (role, spot: at(role))).ToList();
        foreach (var (role, spot) in spots)
            if (spot is { } p) planned[role] = p;
        return AiMove.Create(spots.Select(e => e.spot is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
    }
}
