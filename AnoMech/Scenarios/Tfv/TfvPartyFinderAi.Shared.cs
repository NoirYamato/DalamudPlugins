using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

public sealed partial class TfvPartyFinderAi
{
    private const float InsideTheGap = 0.4f, PastTheGap = 11.3f, IciclesAreDownAfter = 9.15f, IciclesHitBeforeTheyLand = 0.3f, SlowestSprint = 7.4f;
    private const float FreeToWalkAfter = 7.05f, OutThroughTheGapAfter = 7.72f, LeavesTogetherAfter = 7.3f, GoesRoundAfter = 9.2f, SettledAfter = 7.72f;

    private void WaitsInTheMiddle(float at) => walker.Go(at, Together(Vector2.Zero));

    private void OneExitForAll(int time, float bar, Vector2 then, float by)
    {
        var roll = state.Bounds[time];
        if (roll.GetOut)
        {
            var gap = roll.LastGaps[0] * PastTheGap;
            walker.Go(bar + LeavesTogetherAfter, role => gap + Beside(role) * 0.5f, sprints: true);
            if (TurnRoundTheMiddle(gap, then) is { } turn) walker.Go(bar + GoesRoundAfter, role => turn + Beside(role), sprints: true);
            walker.Go(bar + GoesRoundAfter + Vector2.Distance(gap, TurnRoundTheMiddle(gap, then) ?? gap) / AiManager.SprintSpeed, Together(then), sprints: true);
        }
        else
            walker.Go(by, Together(then));
    }

    private bool OutrunsTheIcicles(TfvBoundsRoll roll, float bar, Vector2 from, Vector2 to)
    {
        if (Passes(from, to) < TfvBoundsRoll.Ring + 0.5f) return false;
        var far = Vector2.Distance(from, to);
        return Enumerable.Range(0, roll.Landings.Count).Select(i => (Walls: roll.Landings[i], In: MathF.Max(0f, bar + TfvBounds.LandsAfter(roll, i) - IciclesHitBeforeTheyLand - fight.Now)))
            .All(landing =>
            {
                var then = far < 0.01f ? from : Vector2.Lerp(from, to, MathF.Min(1f, landing.In * SlowestSprint / far));
                return landing.Walls.Select(wall => TfvBoundsRoll.WayOf(wall) * TfvBoundsRoll.Ring).All(wall =>
                    (landing.In <= 0f || Vector2.Distance(then, wall) > TfvBoundsRoll.IcicleRadius + 0.6f) && TfvFlameLeads.Off(wall, then, to) > TfvBounds.WallHolds + 0.3f);
            });
    }

    private bool GoesRoundAPool(PartyRole role, Vector2 to) =>
        TfvPuddle.All.Any(pool => pool.Colour != walker.ColourOf(role) && TfvFlameLeads.Off(pool.At, At(role), to) < pool.Radius + 0.5f);

    private static Vector2? TurnRoundTheMiddle(Vector2 gap, Vector2 to)
    {
        if (MathF.Abs(gap.X) > 1f) return new(MathF.Sign(gap.X) * 9.5f, MathF.Sign(to.Y) * 11.5f);
        return MathF.Sign(gap.Y) == MathF.Sign(to.Y) ? null : new(MathF.Sign(to.X) * 11.5f, MathF.Sign(gap.Y) * 6f);
    }

    private static bool GapsAreNorthAndSouth(TfvBoundsRoll roll) => MathF.Abs(roll.LastGaps[0].Y) > 0.5f;

    private Vector2 ExitOf(TfvBoundsRoll roll, float bar, PartyRole role, Func<PartyRole, bool> firstToTheNorth, Func<PartyRole, bool> firstToTheWest) =>
        SideOf(role, one => GapsAreNorthAndSouth(roll)
            ? firstToTheNorth(one) ? -Vector2.UnitY : Vector2.UnitY
            : firstToTheWest(one) ? -Vector2.UnitX : Vector2.UnitX, settles: bar + SettledAfter);

    private PartyRole? makesRoom;

    private Vector2 SideOf(PartyRole role, Func<PartyRole, Vector2> planned, float settles)
    {
        if (fight.Now < settles) makesRoom = MakesRoom(planned);
        return makesRoom is not null && (role == Human || role == makesRoom) ? -planned(role) : planned(role);
    }

    private PartyRole? MakesRoom(Func<PartyRole, Vector2> planned) =>
        Human is { } human && WhereTheHumanIs is { } at && Vector2.Dot(at, planned(human)) < -1.2f
            ? PartySeats.Light.Roles.Where(role => planned(role) != planned(human)).OrderBy(role => TfvFight.IsSupport(role) != TfvFight.IsSupport(human)).First()
            : null;

    private static float SafeColumn(TfvComboRoll roll) => roll.HitsTheMiddle ? 8.7f : 3.9f;

    private static bool IsSafeFromTheBlade(TfvComboRoll roll, Vector2 spot) => roll.HitsTheMiddle ? MathF.Abs(spot.X) > 8.2f : MathF.Abs(spot.X) < 4.4f;

    private void Combo(int time, float bar, float from, Vector2 at, Func<PartyRole, bool>? goesWest = null)
    {
        var roll = state.Combos[time];
        Vector2 Stands(bool west) => new(west ? -SafeColumn(roll) : SafeColumn(roll), at.Y);
        bool IsWest(PartyRole role) => goesWest?.Invoke(role) ?? at.X < 0f;
        walker.Go(from, role => Stands(IsWest(role)) + Beside(role));
        if (roll.Adds != TfvGriefsPart.Fire) return;
        var drops = bar + TfvCombos.PuddlesAfter(roll);
        Dictionary<bool, Vector2> clear = [];
        walker.Go(drops + 0.05f, role =>
        {
            var west = IsWest(role);
            if (!clear.ContainsKey(west)) clear[west] = ClearOfTheFire(roll, Stands(west));
            return clear[west] + Beside(role);
        });
    }

    private const float ClearOfAFire = 6.9f;

    private Vector2 ClearOfTheFire(TfvComboRoll roll, Vector2 from) => NearestClear(from, fight.Combos.Puddles, spot => IsSafeFromTheBlade(roll, spot) && LeavesTheOtherColour(T, spot));

    private bool LeavesTheOtherColour(PartyRole role, Vector2 spot) =>
        walker.ColourOf(role) is not { } keeps || TfvPuddle.All.All(puddle => puddle.Colour == keeps || Vector2.Distance(puddle.At, spot) > puddle.Radius + 0.9f);

    private static Vector2 NearestClear(Vector2 from, IReadOnlyList<Vector2> fires, Func<Vector2, bool>? allowed = null)
    {
        bool Clear(Vector2 spot) => !fires.Any(fire => Vector2.Distance(fire, spot) < ClearOfAFire) && allowed?.Invoke(spot) != false;
        if (Clear(from)) return from;
        var best = from;
        var nearest = float.PositiveInfinity;
        for (var x = -Geometry.EastWall + 1f; x <= Geometry.EastWall - 1f; x += 0.5f)
        for (var z = -Geometry.SouthWall + 1f; z <= Geometry.SouthWall - 1f; z += 0.5f)
        {
            var spot = new Vector2(x, z);
            var far = Vector2.Distance(spot, from);
            if (far < nearest && Clear(spot)) (best, nearest) = (spot, far);
        }
        return best;
    }

    private void Baits(float first, Func<PartyRole, IReadOnlyList<Vector2>?> spotsOf)
    {
        for (var time = 0; time <= TfvEruptions.Times; time++)
        {
            var which = time;
            walker.Go(time == 0 ? first - 4f : first + (time - 1) * TfvEruptions.Every + 0.05f, role =>
                spotsOf(role) is not { } spots ? null : NearestClear(spots[which % spots.Count], fight.Eruptions.Burning, spot => !fight.Gaol.IsShut || Vector2.Distance(spot, Geometry.Gaol) > PastTheGaol));
        }
    }

    private const float PastTheGaol = 8.5f;

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> UptimeChains = new Dictionary<PartyRole, Vector2>
        { [T] = new(-10f, -13.5f), [M] = new(17f, -6.3f), [H] = new(-17f, 6.3f), [R] = new(10f, 13.5f) };
    private static readonly IReadOnlyDictionary<PartyRole, Vector2> SafetyChains = new Dictionary<PartyRole, Vector2>
        { [T] = new(-10.1f, 0f), [M] = new(8f, -6.4f), [H] = new(-18.1f, 13f), [R] = new(18f, -13f) };

    private static IReadOnlyDictionary<PartyRole, Vector2> Mirrored(IReadOnlyDictionary<PartyRole, Vector2> spots) =>
        spots.ToDictionary(spot => spot.Key, spot => spot.Value with { X = -spot.Value.X });

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> MirroredUptimeChains = Mirrored(UptimeChains), MirroredSafetyChains = Mirrored(SafetyChains);

    private const float RunsPastItsSpot = 6f, ChainsBreakFor = TfvChains.BreaksPast + 1f - RunsPastItsSpot, OutOfTheMiddle = 3.5f;

    private const float CrossesReach = 3.4f, TimeToGoRound = 1.4f, KeepsOffTheMiddle = 8.6f, WalksAt = 6f, NearASpot = 4f;

    private Vector2? ChainSpot(PartyRole role, int time, Func<PartyRole, Vector2, Vector2>? firstTo = null)
    {
        if (WhereToTakeTheCross(role, time, firstTo) is not { } spot) return null;
        return fight.Chains.Hold(fight.World.Party.Get(role)) ? PastIt(spot, At(fight.Chains.ChainedTo(time, role))) : spot;
    }

    private static Vector2 PastIt(Vector2 spot, Vector2 partner)
    {
        if (Vector2.Distance(spot, partner) < 1f) return spot;
        var past = spot + Vector2.Normalize(spot - partner) * RunsPastItsSpot;
        return new(Math.Clamp(past.X, -Geometry.EastWall + 1.2f, Geometry.EastWall - 1.2f), Math.Clamp(past.Y, -Geometry.SouthWall + 1.2f, Geometry.SouthWall - 1.2f));
    }

    private Vector2? WhereToTakeTheCross(PartyRole role, int time, Func<PartyRole, Vector2, Vector2>? firstTo)
    {
        var planned = state.ChainSpots == TfvChainSpots.Uptime ? UptimeChains : SafetyChains;
        if (Human is not { } human || WhereTheHumanIs is not { } at || at.Length() < OutOfTheMiddle) return planned[role];
        if (fight.Now >= fight.Chains.BindsAt) return At(role);
        IReadOnlyDictionary<PartyRole, Vector2>[] layouts = [UptimeChains, SafetyChains, MirroredUptimeChains, MirroredSafetyChains];
        var undecided = HumansHeading() is not { } heading ? !layouts.SelectMany(layout => layout.Values).Any(spot => Vector2.Distance(spot, at) < NearASpot) : firstTo is not null && IsOnlyLeaving(at, heading);
        if (undecided && (firstTo is null || Passes(at, firstTo(human, planned[human])) > TfvBoundsRoll.Ring)) return planned[role];
        if (undecided && fight.Now < fight.Chains.BindsAt - TimeToGoRound) return null;
        if (fight.Now > dealt.Time)
            dealt = (fight.Now, layouts
                .SelectMany(layout => layout.SelectMany(taken => Dealt(layout, human, taken.Key).Select(spots => (Spots: spots, Cost: CostOf(spots, layout, taken.Key)))))
                .MinBy(one => one.Cost).Spots);
        return ClearOfTheLate(role, dealt.Spots, human);

        float CostOf(IReadOnlyDictionary<PartyRole, Vector2> spots, IReadOnlyDictionary<PartyRole, Vector2> layout, PartyRole taken) =>
            MathF.Min(OffTheHumansWay(spots[human]), layout == planned && taken == human && firstTo is not null ? OffTheHumansWay(firstTo(human, spots[human])) : float.PositiveInfinity) - (layout == planned ? taken == human ? 1.2f : 0.6f : 0f) - (Same(spots, dealt.Spots) ? 0.6f : 0f)
            + 100f * new[] { T, H }.Count(support => Vector2.Distance(spots[support], spots[fight.Chains.ChainedTo(time, support)]) < ChainsBreakFor)
            + 0.05f * spots.Where(spot => spot.Key != human).Max(spot => Vector2.Distance(spot.Value, At(spot.Key)))
            + 0.02f * spots.Where(spot => spot.Key != human).Sum(spot => Vector2.Distance(spot.Value, At(spot.Key)))
            + 20f * CrossedAsTheyAreBound(spots, human) + (firstTo is null ? 0f : 50f * spots.Count(spot => spot.Key != human && Passes(At(spot.Key), firstTo(spot.Key, spot.Value)) < KeepsOffTheMiddle));

        static bool Same(IReadOnlyDictionary<PartyRole, Vector2> one, IReadOnlyDictionary<PartyRole, Vector2> other) =>
            other.Count > 0 && one.All(spot => other[spot.Key] == spot.Value);
    }

    private static bool IsOnlyLeaving(Vector2 at, Vector2 heading) =>
        at.Length() < TfvBoundsRoll.Ring + 5f && MathF.Min(MathF.Abs(at.X), MathF.Abs(at.Y)) < 1.5f && Vector2.Dot(heading, Vector2.Normalize(at)) > 0.94f;

    private int CrossedAsTheyAreBound(IReadOnlyDictionary<PartyRole, Vector2> spots, PartyRole human)
    {
        if (float.IsPositiveInfinity(fight.Chains.BindsAt)) return 0;
        var bound = spots.Select(spot => spot.Key == human ? AsItIsBound(human, spot.Value, WalksAt) : AsItIsBound(spot.Key, ClearOfTheLate(spot.Key, spots, human), AiManager.SprintSpeed)).ToList();
        return bound.SelectMany((one, i) => bound.Skip(i + 1).Where(other => MathF.Abs(one.X - other.X) < CrossesReach || MathF.Abs(one.Y - other.Y) < CrossesReach)).Count();
    }

    private Vector2 AsItIsBound(PartyRole role, Vector2 spot, float speed)
    {
        var (way, far) = (spot - At(role), MathF.Max(0f, fight.Chains.BindsAt - fight.Now) * speed);
        return way.Length() <= far ? spot : At(role) + Vector2.Normalize(way) * far;
    }

    private Vector2 ClearOfTheLate(PartyRole role, IReadOnlyDictionary<PartyRole, Vector2> spots, PartyRole human)
    {
        var spot = ClearOfTheHumansCross(spots[role], spots[human]);
        if (float.IsPositiveInfinity(fight.Chains.BindsAt) || AsItIsBound(role, spot, AiManager.SprintSpeed) != spot) return spot;
        foreach (var (other, its) in spots)
        {
            if (other == role || other == human) continue;
            var going = ClearOfTheHumansCross(its, spots[human]);
            var bound = AsItIsBound(other, going, AiManager.SprintSpeed);
            if (bound != going) spot = new(OffIt(spot.X, bound.X), OffIt(spot.Y, bound.Y));
        }
        return spot;
    }

    private static float OffIt(float one, float other) => MathF.Abs(one - other) >= CrossesReach + 0.2f ? one : other + (one < other ? -1f : 1f) * (CrossesReach + 0.6f);

    private Vector2 ClearOfTheHumansCross(Vector2 spot, Vector2 humansSpot)
    {
        if (Human is not { } human || float.IsPositiveInfinity(fight.Chains.BindsAt)) return spot;
        var its = HumansHeading() is null && Vector2.Distance(At(human), humansSpot) < NearASpot ? At(human) : AsItIsBound(human, humansSpot, WalksAt);
        return new(OffIt(spot.X, its.X), OffIt(spot.Y, its.Y));
    }


    private static float Passes(Vector2 from, Vector2 to)
    {
        var way = to - from;
        return way.LengthSquared() < 0.01f ? from.Length() : (from + way * Math.Clamp(-Vector2.Dot(from, way) / way.LengthSquared(), 0f, 1f)).Length();
    }

    private (float Time, IReadOnlyDictionary<PartyRole, Vector2> Spots) dealt = (float.NegativeInfinity, new Dictionary<PartyRole, Vector2>());

    private static IEnumerable<IReadOnlyDictionary<PartyRole, Vector2>> Dealt(IReadOnlyDictionary<PartyRole, Vector2> layout, PartyRole human, PartyRole taken)
    {
        PartyRole[] seats = [.. layout.Keys.Where(seat => seat != human)], spots = [.. layout.Keys.Where(spot => spot != taken)];
        return Orders(spots).Select(order => seats.Zip(order).Append((human, taken)).ToDictionary(one => one.Item1, one => layout[one.Item2]));
    }

    private static IEnumerable<PartyRole[]> Orders(PartyRole[] of) =>
        of.Length < 2 ? [of] : of.SelectMany(first => Orders([.. of.Where(one => one != first)]).Select(rest => (PartyRole[])[first, .. rest]));

    private const float LaneOfTheSideWindows = 13.4f;

    private (int Time, int Window) lane = (-1, 0);

    private float Lane(int time, float mark, int window)
    {
        if (lane.Time != time) lane = (time, StillWhole(window));
        if (fight.Now < mark + 0.3f || Human is not { } human || WhereTheHumanIs is not { } at) return LaneOf(lane.Window);
        if (state.SpinelashOn[time] == human) return at.X;
        if (fight.Now < mark + TfvSpinelash.HitsAfter) lane = (time, GoesToward(at, StillWhole(window)) ?? lane.Window);
        return LaneOf(lane.Window);
    }

    private int StillWhole(int planned) =>
        fight.Spinelash.IsBroken(planned) ? ((int[])[1, 2, 0]).Where(window => !fight.Spinelash.IsBroken(window)).DefaultIfEmpty(planned).First() : planned;

    private int? GoesToward(Vector2 at, int planned)
    {
        var whole = Enumerable.Range(0, 3).Where(window => !fight.Spinelash.IsBroken(window)).OrderBy(window => MathF.Abs(at.X - LaneOf(window))).ToList();
        if (HumansHeading() is not { } heading || MathF.Abs(heading.X) < 0.5f)
            return whole.Where(window => MathF.Abs(at.X - LaneOf(window)) < 4f).Select(window => (int?)window).FirstOrDefault();
        var ahead = whole.Where(window => (LaneOf(window) - at.X) * heading.X > -2f).ToList();
        return ahead.Contains(planned) ? planned : ahead.Select(window => (int?)window).FirstOrDefault();
    }

    private static float LaneOf(int window) => (window - 1) * LaneOfTheSideWindows;

    private void SharesTheLash(int time, float mark, int window, float from)
    {
        walker.Go(from, role =>
        {
            var human = WhereTheHumanIs;
            var front = Human is { } seat && seat != T ? MathF.Max(-13.5f, MathF.Min(-3.6f, human!.Value.Y - 2.2f)) : -3.6f;
            var behind = Human == T ? MathF.Min(10f, MathF.Max(0f, human!.Value.Y + 2.4f)) : 0f;
            var x = Lane(time, mark, window);
            return role switch
            {
                T => new(x, front),
                M => new(x, behind),
                H => new(x + 0.5f, behind + 1.2f),
                _ => new(x - 0.5f, behind + 2.4f),
            };
        });
    }
}
