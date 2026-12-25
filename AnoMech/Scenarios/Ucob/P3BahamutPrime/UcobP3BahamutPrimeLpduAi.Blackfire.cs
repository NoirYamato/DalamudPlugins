using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

public sealed partial class UcobP3BahamutPrimeLpduAi
{
    private const float BlackfireGathers = 6.5f;
    private const float WalksToNael = 8.45f;
    private const float WalkSpeed = 3.5f;
    private const float WalksAtMost = 15.8f;
    private const float TakesThePreSpots = 13.0f;
    private const float ReadsTheMarkers = 15.9f;
    private const float StepsIntoTheTowers = 20.2f;
    private const float LeavesTheTowers = 22.1f;
    private const float TakesAFrame = 0.1f;
    private const float KeepsClear = 0.9f;
    private const float SearchStep = 0.5f;
    private const int SearchRings = 40;
    private const int SearchDirections = 24;
    private const float SidesApart = 1.5f;
    private const float PathsGraze = 0.2f;
    private const float CaughtPast = 0.2f;
    private const float WayOutNearerBy = 1f;
    private const float WayOnInHand = 0.1f;
    private const float StepReached = 0.5f;
    private static readonly Vector2 HoldsHimAfterBlackfire = new(3.5f, 1f);
    private static readonly Vector2 PartyAfterBlackfire = new(-5f, 1f);
    private const float TurnsHimFrom = 75f;
    private const float KeepsHisSpotWhile = 60f;
    private const float SettlesWhereToStand = 31f;
    private const float WatchesTheBreathsFrom = 33f;
    private const float WatchesTheBreathsUntil = 42.6f;
    private const float StaysOutOfTheBreath = 60f;
    private static readonly float[] HoldsHimAt = [3.6f, 5.5f, 7.5f];
    private const float StaysInTheTower = 2.4f;
    private const float WaitsBesideTheTower = 29f;
    private static readonly Vector2 MarkedStack = new(0f, 8f);
    private static readonly Vector2 DpsPreSpot = new(-6f, -8f);
    private static readonly Vector2 SupportPreSpot = new(6f, -8f);

    private float hazardsAt = float.NaN;
    private List<(Vector2 At, float Keep)>? hazards;
    private UcobP3PuddleMap? map;
    private UcobP3PuddleMap? walkMap;
    private readonly Dictionary<PartyRole, Vector2> goals = [];
    private readonly Dictionary<PartyRole, Vector2> settledGoals = [];
    private readonly Dictionary<PartyRole, Vector2> waysOut = [];
    private readonly Dictionary<PartyRole, Vector2> waysOn = [];
    private readonly Dictionary<PartyRole, (UcobP3PuddleMap Map, Vector2 Goal, Vector2 Step)> steps = [];
    private Vector2? heldFrom;
    private Stretch? stretch;

    private readonly record struct Stretch(Frame Frame, float SettlesAt, float BreathsFrom, float BreathsUntil);

    private Frame BlackfireFrame => new(Vector2.Zero, 45f * (int)state.BlackfireNaelSpot);

    private Stretch AfterBlackfire => new(BlackfireFrame, B + SettlesWhereToStand, B + WatchesTheBreathsFrom, B + WatchesTheBreathsUntil);

    private Vector2 Blackfire(PartyRole seat, float now)
    {
        var frame = BlackfireFrame;
        if (now < B + WalksToNael) return Middle;
        if (now < B + TakesThePreSpots) return frame.At(new Vector2(0f, -MathF.Min(WalksAtMost, WalkSpeed * (now - B - WalksToNael))));
        if (now < B + ReadsTheMarkers)
            return Clear(frame.At(UcobP3BahamutPrimeState.Dps.Contains(seat) ? DpsPreSpot : SupportPreSpot), now);
        if (now >= B + LeavesTheTowers + TakesAFrame) return Regroup(seat, now, PartyRole.OffTank, AfterBlackfire);
        if (state.BlackfireMarked.Contains(seat) || TowerOf(seat) is not { } tower) return Clear(frame.At(MarkedStack), now);
        if (now < B + StepsIntoTheTowers) return Clear(frame.At(tower - WaitsBesideTheTower * MathF.Sign(Wrap(tower)), TowerRadius), now);
        var centre = frame.At(tower, TowerRadius);
        if (now >= B + LeavesTheTowers) return Clear(centre, now);
        return Clear(centre, now, spot => Vector2.Distance(spot, centre) <= StaysInTheTower);
    }

    private Vector2 Regroup(PartyRole seat, float now, PartyRole holderBefore, Stretch along)
    {
        if (stretch != along)
        {
            stretch = along;
            goals.Clear();
            settledGoals.Clear();
            waysOut.Clear();
            waysOn.Clear();
            steps.Clear();
            heldFrom = null;
        }
        var holder = Holder(holderBefore);
        if (Member(seat) is not { } me) return Middle;
        var from = Flat(me.Position);
        if (IsCaught(from, Hazards(now))) return WayOut(seat, from, now);
        waysOut.Remove(seat);
        waysOn.Remove(seat);
        if (seat == holder) return StepToward(seat, from, TankGoal(holder, now), now);
        var step = StepToward(seat, from, PartyGoal(seat, now), now);
        if (now < along.BreathsFrom || now >= along.BreathsUntil || Member(holder) is not { } tank) return step;
        var faces = new List<Vector2> { Flat(tank.Position) - Bahamut };
        if (heldFrom is { } held && world.Party.IsBotDriven(tank)) faces.Add(held - Bahamut);
        bool InTheBreath(Vector2 spot) => faces.Any(face => AngleBetween(spot - Bahamut, face) < StaysOutOfTheBreath);
        if (InTheBreath(from)) return TryClear(from, now, spot => !InTheBreath(spot), from) ?? step;
        var length = Vector2.Distance(from, step);
        var breathed = InTheBreath(step);
        for (var walked = SearchStep; walked < length && !breathed; walked += SearchStep)
            breathed = InTheBreath(Vector2.Lerp(from, step, walked / length));
        if (!breathed) return step;
        steps.Remove(seat);
        return from;
    }

    private Vector2 WayOut(PartyRole seat, Vector2 from, float now)
    {
        if (waysOn.TryGetValue(seat, out var on) && IsClear(on, Hazards(now))) return on;
        var map = WalkMap(now);
        var nearest = TryClear(from, now, spot => map.InSight(from, spot)) ?? Clear(from, now);
        if (WayOn(from, nearest, now) is { } open) return waysOn[seat] = open;
        if (waysOut.TryGetValue(seat, out var picked) && IsClear(picked, Hazards(now))
            && Vector2.Distance(from, picked) < Vector2.Distance(from, nearest) + WayOutNearerBy)
            return picked;
        return waysOut[seat] = nearest;
    }

    private Vector2? WayOn(Vector2 from, Vector2 nearest, float now)
    {
        var landing = state.HypernovaAims.Where(aim => now < aim.Since + HypernovaPuddleAfter).ToList();
        if (landing.Count == 0 || TryClear(stretch!.Value.Frame.At(PartyAfterBlackfire), now) is not { } party) return null;
        var open = WalkMap(now).From(party);
        if (UcobP3PuddleMap.Reaches(open, nearest)) return null;
        var lies = Hazards(now).Where(hazard => landing.All(aim => Flat(aim.At) != hazard.At)).ToList();
        bool WalksClear(Vector2 spot) => lies.All(hazard =>
            UcobP3PuddleMap.DistanceToSegment(hazard.At, from, spot) >= MathF.Min(hazard.Keep, Vector2.Distance(from, hazard.At)) - PathsGraze);
        var inTime = AiManager.SprintSpeed * (landing.Min(aim => aim.Since) + HypernovaPuddleAfter - now - WayOnInHand);
        return TryClear(from, now, spot => Vector2.Distance(from, spot) <= inTime && UcobP3PuddleMap.Reaches(open, spot) && WalksClear(spot));
    }

    private Vector2 StepToward(PartyRole seat, Vector2 from, Vector2 goal, float now)
    {
        var around = WalkMap(now);
        var step = around.NextStep(from, goal);
        if (StepUnderWay(seat, around, goal, from) is { } last && Vector2.Dot(last - from, step - from) < 0f) return last;
        return TakeStep(seat, around, goal, step);
    }

    private Vector2? StepUnderWay(PartyRole seat, UcobP3PuddleMap around, Vector2 goal, Vector2 from)
        => steps.TryGetValue(seat, out var last) && last.Map == around && last.Goal == goal
            && Vector2.Distance(from, last.Step) > StepReached && around.InSight(from, last.Step) ? last.Step : null;

    private Vector2 TakeStep(PartyRole seat, UcobP3PuddleMap around, Vector2 goal, Vector2 step)
    {
        steps[seat] = (around, goal, step);
        return step;
    }

    private Vector2 PartyGoal(PartyRole seat, float now)
    {
        if (Member(seat) is not { } me) return Middle;
        if (settledGoals.TryGetValue(seat, out var settled)) return settled;
        Hazards(now);
        if (goals.TryGetValue(seat, out var known)) return known;
        var (frame, settlesAt, _, _) = stretch!.Value;
        var goal = TryClear(frame.At(PartyAfterBlackfire), now, spot => frame.X(spot) <= -SidesApart, Flat(me.Position)) ?? Hold(seat, now);
        if (now >= settlesAt) settledGoals[seat] = goal;
        return goals[seat] = goal;
    }

    private Vector2 TankGoal(PartyRole holder, float now)
    {
        if (Member(holder) is not { } tank) return Middle;
        var (frame, _, breathsFrom, _) = stretch!.Value;
        var from = Flat(tank.Position);
        var hazards = Hazards(now);
        var others = PerRole.All.Where(seat => seat != holder && Member(seat) is { } other && other.IsAlive())
            .SelectMany(seat => world.Party.IsBotDriven(Member(seat)!)
                ? now < breathsFrom ? new[] { PartyGoal(seat, now) } : new[] { PartyGoal(seat, now), Flat(Member(seat)!.Position) }
                : new[] { Flat(Member(seat)!.Position) }).ToList();
        float Clearance(Vector2 spot) => others.Count == 0 ? 180f : others.Min(other => AngleBetween(spot, other));
        var reached = WalkMap(now).From(from);
        if (heldFrom is { } kept && (now >= breathsFrom || kept.Length() <= HoldsHimAt[^1] + SearchStep)
            && IsClear(kept, hazards) && UcobP3PuddleMap.Reaches(reached, kept) && Clearance(kept) >= KeepsHisSpotWhile)
            return kept;
        if (TryClear(frame.At(HoldsHimAfterBlackfire), now, spot => frame.X(spot) >= SidesApart && Clearance(spot) >= TurnsHimFrom, from) is { } preferred)
            return (heldFrom = preferred).Value;
        Vector2? best = null;
        var bestClearance = float.MinValue;
        var spots = HoldsHimAt.SelectMany(distance => Enumerable.Range(0, SearchDirections).Select(step => distance * Dir(step * 360f / SearchDirections)))
            .Append(from);
        foreach (var spot in spots)
        {
            if (!IsClear(spot, hazards) || !UcobP3PuddleMap.Reaches(reached, spot) || (spot == from && bestClearance >= KeepsHisSpotWhile)) continue;
            var clearance = Clearance(spot);
            if (clearance <= bestClearance) continue;
            best = spot;
            bestClearance = clearance;
        }
        heldFrom = best;
        return best ?? Hold(holder, now);
    }

    private Vector2 Hold(PartyRole seat, float now) => Member(seat) is { } me ? Clear(Flat(me.Position), now) : Middle;

    private static float AngleBetween(Vector2 a, Vector2 b)
    {
        if (a.Length() < 0.01f || b.Length() < 0.01f) return 0f;
        return MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(a), Vector2.Normalize(b)), -1f, 1f)) * 180f / MathF.PI;
    }

    private float? TowerOf(PartyRole seat)
    {
        var soakers = PerRole.All.Where(other => !state.BlackfireMarked.Contains(other)).ToList();
        if (!soakers.Contains(seat)) return null;
        if (UcobP3BahamutPrimeState.Tanks.Contains(seat)) return 45f;
        if (UcobP3BahamutPrimeState.Healers.Contains(seat)) return 135f;
        return soakers.Where(UcobP3BahamutPrimeState.Dps.Contains).ToList().IndexOf(seat) == 0 ? 225f : 315f;
    }

    private static float Wrap(float bearing) => bearing > 180f ? bearing - 360f : bearing;

    private List<(Vector2 At, float Keep)> Hazards(float now)
    {
        if (hazardsAt == now && hazards is { } known) return known;
        hazardsAt = now;
        goals.Clear();
        return hazards = state.HypernovaAims.Where(aim => now < aim.Since + HypernovaPuddleAfter + HypernovaPuddle.Lasts)
            .Select(aim => (Flat(aim.At), HypernovaPuddle.Radius + KeepsClear))
            .Concat(state.LiquidHell.Puddles.Select(puddle => (Flat(puddle), Geometry.LiquidHellPuddleRadius + KeepsClear)))
            .Concat(state.Twisters.Live.Select(twister => (Flat(twister), Geometry.TwisterTouch + KeepsClear)))
            .Concat(state.MegaflarePuddleAims.Where(aim => now < aim.Since + MegaflarePuddleLandsAfter)
                .Select(aim => (Flat(aim.At), MegaflarePuddleRadius + KeepsClear)))
            .ToList();
    }

    private UcobP3PuddleMap Map(float now)
    {
        var paths = Hazards(now).Select(hazard => (hazard.At, hazard.Keep - PathsGraze)).ToList();
        if (map is null || !map.Hazards.SequenceEqual(paths)) map = new UcobP3PuddleMap(paths, WallKeepsOff);
        return map;
    }

    private UcobP3PuddleMap WalkMap(float now)
    {
        var hazards = Hazards(now);
        if (walkMap is null || !walkMap.Hazards.SequenceEqual(hazards)) walkMap = new UcobP3PuddleMap(hazards, WallKeepsOff, noDeeper: true);
        return walkMap;
    }

    private Vector2 Clear(Vector2 want, float now, Func<Vector2, bool>? fits = null) => TryClear(want, now, fits) ?? InsideTheWall(want);

    private static float Margin(Vector2 spot, List<(Vector2 At, float Keep)> hazards)
        => hazards.Count == 0 ? float.MaxValue : hazards.Min(hazard => Vector2.Distance(spot, hazard.At) - hazard.Keep);

    private static bool IsClear(Vector2 spot, List<(Vector2 At, float Keep)> hazards) => Margin(spot, hazards) >= 0f;

    private static bool IsCaught(Vector2 spot, List<(Vector2 At, float Keep)> hazards) => Margin(spot, hazards) < -CaughtPast;

    private Vector2? TryClear(Vector2 want, float now, Func<Vector2, bool>? fits = null, Vector2? from = null)
    {
        var hazards = Hazards(now);
        if (from is { } inside && IsCaught(inside, hazards)) return Clear(inside, now);
        var reached = from is { } start ? WalkMap(now).From(start) : null;
        bool Fits(Vector2 spot) => spot.Length() <= WallKeepsOff && (fits?.Invoke(spot) ?? true) && (reached is null || UcobP3PuddleMap.Reaches(reached, spot));
        want = InsideTheWall(want);
        if (IsClear(want, hazards) && Fits(want)) return want;
        for (var ring = 1; ring <= SearchRings; ring++)
        {
            Vector2? best = null;
            var bestMargin = 0f;
            for (var step = 0; step < SearchDirections; step++)
            {
                var spot = want + ring * SearchStep * Dir(step * 360f / SearchDirections);
                var margin = Margin(spot, hazards);
                if (margin < 0f || (best is not null && margin <= bestMargin) || !Fits(spot)) continue;
                best = spot;
                bestMargin = margin;
            }
            if (best is { } found) return found;
        }
        return null;
    }
}
