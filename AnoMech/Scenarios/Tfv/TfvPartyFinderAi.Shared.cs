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
    private const float InsideTheGap = 3.4f, PastTheGap = 11.3f;
    private const float FreeToWalkAfter = 7.05f, OutThroughTheGapAfter = 7.6f, LeavesTogetherAfter = 7.3f, GoesRoundAfter = 9.2f, SettledAfter = 8.1f;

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

    private static Vector2? TurnRoundTheMiddle(Vector2 gap, Vector2 to)
    {
        if (MathF.Abs(gap.X) > 1f) return new(MathF.Sign(gap.X) * 9.5f, MathF.Sign(to.Y) * 11.5f);
        return MathF.Sign(gap.Y) == MathF.Sign(to.Y) ? null : new(MathF.Sign(to.X) * 11.5f, MathF.Sign(gap.Y) * 6f);
    }

    private Vector2 ExitOf(TfvBoundsRoll roll, float bar, PartyRole role, Func<PartyRole, bool> firstToTheNorth, Func<PartyRole, bool> firstToTheWest)
    {
        var northAndSouth = MathF.Abs(roll.LastGaps[0].Y) > 0.5f;
        var way = northAndSouth
            ? firstToTheNorth(role) ? -Vector2.UnitY : Vector2.UnitY
            : firstToTheWest(role) ? -Vector2.UnitX : Vector2.UnitX;
        if (fight.Now < bar + SettledAfter) theHumanGoesTheOtherWay = GoesTheOtherWay(role_ => northAndSouth
            ? firstToTheNorth(role_) ? -Vector2.UnitY : Vector2.UnitY
            : firstToTheWest(role_) ? -Vector2.UnitX : Vector2.UnitX);
        return theHumanGoesTheOtherWay ? -way : way;
    }

    private bool theHumanGoesTheOtherWay;

    private bool GoesTheOtherWay(Func<PartyRole, Vector2> wayOf) =>
        Human is { } human && WhereTheHumanIs is { } at && Vector2.Dot(at, wayOf(human)) < -1.2f;

    private static float SafeColumn(TfvComboRoll roll) => roll.HitsTheMiddle ? 8.7f : 3.9f;

    private static bool IsSafeFromTheBlade(TfvComboRoll roll, Vector2 spot) => roll.HitsTheMiddle ? MathF.Abs(spot.X) > 8.2f : MathF.Abs(spot.X) < 4.4f;

    private void Combo(int time, float bar, float from, Vector2 at)
    {
        var roll = state.Combos[time];
        var stands = new Vector2(at.X < 0f ? -SafeColumn(roll) : SafeColumn(roll), at.Y);
        walker.Go(from, Together(stands));
        if (roll.Adds != TfvGriefsPart.Fire) return;
        var drops = bar + TfvCombos.PuddlesAfter(roll);
        Vector2? clear = null;
        walker.Go(drops + 0.05f, role => (clear ??= ClearOfTheFire(roll, stands)) + Beside(role));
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

    private const float ChainsBreakFor = TfvChains.BreaksPast + 1f, OutOfTheMiddle = 3.5f;

    private Vector2 ChainSpot(PartyRole role, int time)
    {
        var planned = state.ChainSpots == TfvChainSpots.Uptime ? UptimeChains : SafetyChains;
        if (Human is not { } human || WhereTheHumanIs is not { } at || at.Length() < OutOfTheMiddle) return planned[role];
        var heads = HumansHeading();
        var (layout, taken, _) = ((IReadOnlyDictionary<PartyRole, Vector2>[])[planned, state.ChainSpots == TfvChainSpots.Uptime ? SafetyChains : UptimeChains, MirroredUptimeChains, MirroredSafetyChains])
            .SelectMany(layout => layout.Select(spot => (layout, spot.Key, OffTo(spot.Value) - (layout == planned ? 1f : 0f) - (layout == planned && spot.Key == human ? 1f : 0f))))
            .MinBy(one => one.Item3);
        return Dealt(layout, human, taken, time)[role];

        float OffTo(Vector2 spot)
        {
            if (heads is not { } way) return Vector2.Distance(spot, at);
            var along = MathF.Max(0f, Vector2.Dot(spot - at, way));
            return Vector2.Distance(at + way * along, spot) + 0.15f * along;
        }
    }

    private (float Time, Vector2 At, Vector2? Way) humanSeen = (float.NegativeInfinity, default, null);

    private Vector2? HumansHeading()
    {
        if (WhereTheHumanIs is not { } at || fight.Now <= humanSeen.Time) return humanSeen.Way;
        var went = at - humanSeen.At;
        return (humanSeen = (fight.Now, at, went.Length() > (fight.Now - humanSeen.Time) * 2f ? Vector2.Normalize(went) : null)).Way;
    }

    private IReadOnlyDictionary<PartyRole, Vector2> Dealt(IReadOnlyDictionary<PartyRole, Vector2> layout, PartyRole human, PartyRole taken, int time)
    {
        PartyRole[] seats = [.. layout.Keys.Where(seat => seat != human)], spots = [.. layout.Keys.Where(spot => spot != taken)];
        return Orders(spots).Select(order => seats.Zip(order).Append((human, taken)).ToDictionary(one => one.Item1, one => layout[one.Item2]))
            .OrderBy(dealt => new[] { T, H }.Count(support => Vector2.Distance(dealt[support], dealt[fight.Chains.ChainedTo(time, support)]) < ChainsBreakFor))
            .ThenBy(dealt => seats.Sum(seat => Vector2.Distance(dealt[seat], layout[seat]))).First();
    }

    private static IEnumerable<PartyRole[]> Orders(PartyRole[] of) =>
        of.Length < 2 ? [of] : of.SelectMany(first => Orders([.. of.Where(one => one != first)]).Select(rest => (PartyRole[])[first, .. rest]));

    private const float LaneOfTheSideWindows = 13.4f;

    private float Lane(int time, float mark, int window)
    {
        var planned = (window - 1) * LaneOfTheSideWindows;
        if (fight.Now < mark + 2f || Human is not { } human || WhereTheHumanIs is not { } at) return planned;
        if (state.SpinelashOn[time] == human) return at.X;
        for (var other = 0; other < 3; other++)
            if (!fight.Spinelash.IsBroken(other) && MathF.Abs(at.X - TfvSpinelash.WindowAt(other)) < 4f) return (other - 1) * LaneOfTheSideWindows;
        return planned;
    }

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
