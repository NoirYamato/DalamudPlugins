using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

public sealed partial class UcobP3BahamutPrimeLpduAi
{
    private const float HeavensfallGathers = 6.5f;
    private const float SpreadsFromTheDives = 8.95f;
    private const float StepsOffTheirTwisters = 13.35f;
    private const float WalksInForTheKnockback = 15.45f;
    private const float RidesTheKnockback = 19.9f;
    private const float WalksIntoTheTowers = 21.1f;
    private const float LeavesForTheCones = 22.45f;
    private const float LeavesTheFireball = 0.2f;
    private const float SettlesAfterHeavensfall = 46f;
    private const float WatchesHeavensfallBreathsFrom = 47.5f;
    private const float WatchesHeavensfallBreathsUntil = 53.6f;
    private const float SpreadRing = 19f;
    private const float InnerSpreadRing = 16f;
    private const float SpreadsApart = 6.5f;
    private const float SpreadStep = 5f;
    private const float InnerRingCosts = 15f;
    private const float StaysOffTheDives = 1.5f;
    private const float DivesReach = 60f;
    private const float MegaflareDiveHalfWidth = 6f;
    private const float TwistingDiveHalfWidth = 4f;
    private const float StepsInFromTheTwister = 3.5f;
    private const float RidesFrom = 7.5f;
    private const float RidesFromAtLeast = 4.5f;
    private const float RidesFromAtMost = 10f;
    private const float KeepsToTheTowerLine = 4f;
    private const float MegaflarePuddleRadius = 6f;
    private const float ConeEdge = 3f;
    private const float LeavesAConeWithin = 1.5f;
    private const float StaysOffTheMiddle = 4.5f;
    private const float ComesInTo = 6f;
    private const float FireballCatchesFrom = 2.5f;
    private const float ConesSqueezePastPuddles = 0.4f;
    private const float ShutsAGapWithin = 0.75f;
    private const float SteersPastBy = 0.3f;
    private const float ComesInAfterTheLastNova = 0.05f;
    private const float StepsInAfterTheHit = 0.1f;
    private const int RightLane = 4;
    private const int LeftLane = 12;
    private const float WaitRing = 16f;
    private const float FarWaitRing = 18f;
    private const float AheadOuterRing = 20f;
    private const float AheadInnerRing = 14f;
    private const float DodgesTheNovaBy = 6f;

    private static readonly float MegaflarePuddleLandsAfter = Actions.MegaflarePuddle.ResolvesAfter() + 0.15f;
    private static readonly float ConesLandAfter = Actions.ThermionicBurst.ResolvesAfter();
    private static readonly float StacksForTheFireball = ThermionicBurstBarsAt[^1] + ConesLandAfter + StepsInAfterTheHit;
    private static readonly float ComesIn = HeavensfallHypernovasAt[^1] + ComesInAfterTheLastNova;

    private Dictionary<PartyRole, Vector2>? diveSpread;
    private UcobP3PuddleMap? coneMap;
    private IReadOnlyList<(Vector2 At, float Keep)>? coneMapPuddles;
    private List<(Vector2 A, Vector2 B)> coneMapGaps = [];
    private int coneMapLanes;
    private UcobP3PuddleMap? grazedMap;
    private IReadOnlyList<(Vector2 At, float Keep)>? grazedMapPuddles;

    private Stretch AfterHeavensfall => new(new Frame(Vector2.Zero, 270f), H + SettlesAfterHeavensfall,
        H + WatchesHeavensfallBreathsFrom, H + WatchesHeavensfallBreathsUntil);

    private float HeavensfallNael => state.HeavensfallBearingOf(UcobP3Boss.Nael);

    private Vector2? Heavensfall(PartyRole seat, float now)
    {
        if (now < H + SpreadsFromTheDives) return Clear(Middle, now);
        if (now < H + StepsOffTheirTwisters) return Clear(DiveSpread(seat), now);
        if (now < H + WalksInForTheKnockback)
        {
            var spread = DiveSpread(seat);
            return Clear(state.HeavensfallTwisters.Contains(seat) ? spread * (1f - StepsInFromTheTwister / spread.Length()) : spread, now);
        }
        var bearing = HeavensfallTowerBearing(HeavensfallNael, HeavensfallTowerSlot(seat));
        if (now < H + RidesTheKnockback) return RideSpot(seat, bearing, now);
        if (now < H + WalksIntoTheTowers) return null;
        if (now < H + LeavesForTheCones) return WallKeepsOff * Dir(bearing);
        if (now < StacksForTheFireball) return ConeSpot(seat, now);
        if (now < HeavensfallFireballAt + Actions.HeavensfallFireball.ResolvesAfter() + LeavesTheFireball) return StackSpot(seat, now);
        return Regroup(seat, now, PartyRole.OffTank, AfterHeavensfall);
    }

    private Vector2 DiveSpread(PartyRole seat)
    {
        diveSpread ??= SolveDiveSpread();
        return diveSpread.TryGetValue(seat, out var spot) ? spot : SpreadRing * Dir(SpreadBearing(seat));
    }

    private Dictionary<PartyRole, Vector2> SolveDiveSpread()
    {
        var lines = DiveLines().ToList();
        var taken = PerRole.All.Select(Member).OfType<SimCharacter>()
            .Where(member => member.IsAlive() && !world.Party.IsBotDriven(member)).Select(member => Flat(member.Position)).ToList();
        var candidates = new[] { SpreadRing, InnerSpreadRing }
            .SelectMany(ring => Enumerable.Range(0, (int)(360f / SpreadStep)).Select(step => (Ring: ring, Bearing: step * SpreadStep)))
            .Where(candidate => lines.All(line => !OnTheLine(candidate.Ring * Dir(candidate.Bearing), line, StaysOffTheDives)))
            .ToList();
        var spots = new Dictionary<PartyRole, Vector2>();
        foreach (var seat in PerRole.All)
        {
            if (Member(seat) is not { } me || !me.IsAlive() || !world.Party.IsBotDriven(me)) continue;
            var preferred = SpreadBearing(seat);
            var pick = candidates.Where(candidate => taken.All(other => Vector2.Distance(other, candidate.Ring * Dir(candidate.Bearing)) >= SpreadsApart))
                .OrderBy(candidate => AngleOff(candidate.Bearing, preferred) + (candidate.Ring < SpreadRing ? InnerRingCosts : 0f))
                .Select(candidate => (Vector2?)(candidate.Ring * Dir(candidate.Bearing)))
                .FirstOrDefault();
            var spot = pick ?? SpreadRing * Dir(preferred);
            spots[seat] = spot;
            taken.Add(spot);
        }
        return spots;
    }

    private float SpreadBearing(PartyRole seat)
    {
        var spot = UcobSeats.SpotOf(seat);
        return HeavensfallNael + (spot.IsLeft() ? -1f : 1f) * (45f * spot.Number() - 22.5f);
    }

    private IEnumerable<(Vector2 From, Vector2 Along, float HalfWidth)> DiveLines()
    {
        if (state.Bahamut is { } him) yield return (Flat(him.Position), Dir(BearingOf(him.Rotation)), MegaflareDiveHalfWidth);
        if (state.Twintania is { } her) yield return (Flat(her.Position), Dir(BearingOf(her.Rotation)), TwistingDiveHalfWidth);
    }

    private static bool OnTheLine(Vector2 spot, (Vector2 From, Vector2 Along, float HalfWidth) line, float margin)
    {
        var offset = spot - line.From;
        var along = Vector2.Dot(offset, line.Along);
        var across = MathF.Abs(offset.X * line.Along.Y - offset.Y * line.Along.X);
        return along >= -margin && along <= DivesReach + margin && across < line.HalfWidth + margin;
    }

    private int HeavensfallTowerSlot(PartyRole seat)
    {
        var spot = UcobSeats.SpotOf(seat);
        var half = UcobP3BahamutPrimeState.HeavensfallSlots / 2;
        var side = spot.IsLeft()
            ? state.HeavensfallTowers.Where(slot => slot >= half).OrderByDescending(slot => slot).ToList()
            : state.HeavensfallTowers.Where(slot => slot < half).OrderBy(slot => slot).ToList();
        if (side.Count >= 4) return side[spot.Number() - 1];
        var all = state.HeavensfallTowers.OrderBy(slot => slot).ToList();
        return all[PerRole.All.ToList().IndexOf(seat) % all.Count];
    }

    private Vector2 RideSpot(PartyRole seat, float bearing, float now)
    {
        var from = Member(seat) is { } me ? Flat(me.Position) : Middle;
        var want = RidesFrom * Dir(bearing);
        var goal = TryClear(want, now, spot => AngleOff(BearingFrom(Middle, spot), bearing) <= KeepsToTheTowerLine
            && spot.Length() >= RidesFromAtLeast && spot.Length() <= RidesFromAtMost) ?? want;
        return Map(now).NextStep(from, goal);
    }

    private Vector2 ConeSpot(PartyRole seat, float now)
    {
        if (Member(seat) is not { } me) return Middle;
        var from = Flat(me.Position);
        var want = ConeLane(seat, now);
        var map = ConeMap(now);
        var reached = map.From(from);
        var walled = Array.TrueForAll(reached, steps => steps <= 0);
        bool Fits(Vector2 spot) => ConeFits(spot, now) && (walled || UcobP3PuddleMap.Reaches(reached, spot));
        var toward = TryClear(want, now, Fits);
        var goal = ConeFree(from, now, now + LeavesAConeWithin) ? toward ?? from
            : toward is { } ahead && map.InSight(from, ahead) ? ahead : TryClear(from, now, Fits) ?? want;
        return StepUnderWay(seat, map, goal, from) ?? TakeStep(seat, map, goal, map.NextStep(from, goal));
    }

    private Vector2 ConeLane(PartyRole seat, float now)
    {
        var spot = UcobSeats.SpotOf(seat);
        var turn = state.HeavensfallTurn == UcobP3Turn.Clockwise ? 1 : -1;
        var first = spot.IsLeft() ? LeftLane : RightLane;
        if (now >= ComesIn) return ComesInTo * Dir(LaneBearing(first));
        var side = PerRole.All.Where(other => UcobSeats.SpotOf(other).IsLeft() == spot.IsLeft()).OrderBy(HeavensfallTowerSlot).ToList();
        var waits = new[] { (Lane(first + turn), AheadOuterRing), (Lane(first + turn), AheadInnerRing), (Lane(first - turn), WaitRing), (Lane(first - 2 * turn), FarWaitRing) }
            .OrderBy(wait => wait.Item1).ThenBy(wait => wait.Item2).ToList();
        var (wait, waitRing) = waits[side.IndexOf(seat)];
        var nova = state.HeavensfallHypernovas.ToList().IndexOf(seat);
        var ring = nova >= 0 && now >= HeavensfallHypernovasAt[nova] ? waitRing - DodgesTheNovaBy : waitRing;
        var lane = wait == Lane(first + turn) && now >= LaneStruckAt(first) + StepsInAfterTheHit ? first : wait;
        return ring * Dir(LaneBearing(lane));
    }

    private float LaneBearing(int lane) => HeavensfallNael + HeavensfallSlotDegrees * lane;

    private static int Lane(int lane) => (lane % UcobP3BahamutPrimeState.HeavensfallSlots + UcobP3BahamutPrimeState.HeavensfallSlots) % UcobP3BahamutPrimeState.HeavensfallSlots;

    private float LaneStruckAt(int lane)
    {
        var turn = state.HeavensfallTurn == UcobP3Turn.Clockwise ? 1 : -1;
        for (var pair = 0; pair < ThermionicBurstBarsAt.Count; pair++)
            if (Lane(RightLane + turn * pair) == lane || Lane(LeftLane + turn * pair) == lane)
                return ThermionicBurstBarsAt[pair] + ConesLandAfter;
        return float.NegativeInfinity;
    }

    private bool ConeFree(Vector2 spot, float from, float until)
    {
        if (spot.Length() < 0.5f) return false;
        var bearing = BearingFrom(Middle, spot);
        for (var lane = 0; lane < UcobP3BahamutPrimeState.HeavensfallSlots; lane++)
        {
            if (AngleOff(bearing, LaneBearing(lane)) >= Actions.ThermionicBurstHalfAngle + ConeEdge) continue;
            var struck = LaneStruckAt(lane);
            if (struck >= from && struck <= until) return false;
        }
        return true;
    }

    private bool ConeFits(Vector2 spot, float now) => spot.Length() >= StaysOffTheMiddle && ConeFree(spot, now, now + LeavesAConeWithin)
        && UcobP3PuddleMap.Reaches(GrazedMap(now).From(Middle), spot);

    private UcobP3PuddleMap GrazedMap(float now)
    {
        var puddles = Map(now).Hazards;
        if (grazedMap is null || !ReferenceEquals(grazedMapPuddles, puddles))
        {
            grazedMapPuddles = puddles;
            grazedMap = new UcobP3PuddleMap(Grazed(puddles), WallKeepsOff);
        }
        return grazedMap;
    }

    private static List<(Vector2 At, float Keep)> Grazed(IReadOnlyList<(Vector2 At, float Keep)> puddles)
        => puddles.Select(puddle => (puddle.At, puddle.Keep - ConesSqueezePastPuddles)).ToList();

    private UcobP3PuddleMap ConeMap(float now)
    {
        var lanes = 0;
        for (var lane = 0; lane < UcobP3BahamutPrimeState.HeavensfallSlots; lane++)
        {
            var struck = LaneStruckAt(lane);
            if (struck >= now && struck <= now + LeavesAConeWithin) lanes |= 1 << lane;
        }
        var puddles = Map(now).Hazards;
        var gaps = GapsTooNarrow();
        if (coneMap is null || coneMapLanes != lanes || !ReferenceEquals(coneMapPuddles, puddles) || !coneMapGaps.SequenceEqual(gaps))
        {
            coneMapLanes = lanes;
            coneMapPuddles = puddles;
            coneMapGaps = gaps;
            coneMap = new UcobP3PuddleMap(Grazed(puddles), WallKeepsOff, lanes == 0 && gaps.Count == 0 ? null
                : spot => (lanes != 0 && InTheLanes(spot, lanes)) || gaps.Any(gap => UcobP3PuddleMap.DistanceToSegment(spot, gap.A, gap.B) < ShutsAGapWithin));
        }
        return coneMap;
    }

    private List<(Vector2 A, Vector2 B)> GapsTooNarrow()
    {
        var standing = world.Obstacles.All.OfType<CircleObstacle>().ToList();
        return standing.SelectMany((a, i) => standing.Skip(i + 1)
            .Where(b => Vector2.Distance(a.Center, b.Center) < a.Radius + b.Radius + 2f * SteersPastBy).Select(b => (a.Center, b.Center))).ToList();
    }

    private bool InTheLanes(Vector2 spot, int lanes)
    {
        if (spot.Length() < 0.5f) return true;
        var bearing = BearingFrom(Middle, spot);
        for (var lane = 0; lane < UcobP3BahamutPrimeState.HeavensfallSlots; lane++)
            if ((lanes & (1 << lane)) != 0 && AngleOff(bearing, LaneBearing(lane)) < Actions.ThermionicBurstHalfAngle + ConeEdge) return true;
        return false;
    }

    private Vector2 StackSpot(PartyRole seat, float now)
    {
        if (Member(seat) is not { } me) return Middle;
        var index = PerRole.All.ToList().IndexOf(seat);
        var middle = TryClear(Middle, now) ?? Middle;
        var goal = seat != state.HeavensfallFireball && Member(state.HeavensfallFireball) is { } marked && marked.IsAlive()
            && Vector2.Distance(Flat(marked.Position), middle) > FireballCatchesFrom ? Flat(marked.Position) : middle;
        var from = Flat(me.Position);
        var stands = goal + StackedAround * Dir(index * 45f);
        return UcobP3PuddleMap.Reaches(ConeMap(now).From(from), stands) ? Map(now).NextStep(from, stands) : from;
    }

    private static float AngleOff(float a, float b)
    {
        var off = MathF.Abs(((a - b) % 360f + 360f) % 360f);
        return off > 180f ? 360f - off : off;
    }
}
