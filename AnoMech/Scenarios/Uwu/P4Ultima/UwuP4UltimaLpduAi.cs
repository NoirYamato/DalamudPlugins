using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaState;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

public sealed partial class UwuP4UltimaLpduAi : IScenarioAi<UwuP4UltimaState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float PlanSpeed = 6f;
    private const float ReactionDelay = 0.3f;
    private const float DepartSpread = 0.3f;
    private const float SearchStep = 0.5f;
    private const int WaysTried = 400;
    private const float HazardMargin = 1.2f;
    private const float TightMargin = 0.9f;
    private const float LeastMargin = 0.7f;
    private const float RoomTie = 0.05f;
    private const float Spread = 0.6f;
    private const float TightSpread = 0.3f;
    private const float WallRadius = 17.5f;
    private const float Reach = 19f;

    private static readonly Vector2 WaymarkA = new(-0.125f, -7f);
    private static readonly Vector2 WaymarkOne = new(-0.125f, -18f);
    private static readonly Vector2 WaymarkFour = new(-0.125f, 0f);

    private static readonly float[] Margins = [HazardMargin, TightMargin, LeastMargin];

    private readonly Dictionary<(Vector2, float, float, float), List<Vector2>> wayOnCache = [];
    private UwuP4UltimaState state = null!;
    private SimWorld world = null!;

    internal sealed record Beat(float At, Func<Vector2?[]> Spots, bool Plans = false, float Jitter = 0.3f, float? Arrival = null, float Until = float.MaxValue,
        float? ThenAt = null, float ThenUntil = float.MaxValue);

    public void Run(UwuP4UltimaState s, SimWorld w)
    {
        Bind(s, w);
        var ai = new AiManager(world);
        world.Events.Add(0f, () => PutEveryoneOn(StartSpots(state.Parts.First)));
        foreach (var beat in Beats())
            ai.Move(beat.At, () => AiMove.Create(SpotsOf(beat)).NaturalOrder(), beat.Jitter, beat.Arrival);
        foreach (var press in Presses()) PressAt(press);
    }

    internal void Bind(UwuP4UltimaState s, SimWorld w)
    {
        state = s;
        world = w;
    }

    internal IReadOnlyList<Beat> Beats()
    {
        var parts = state.Parts;
        var beats = new List<Beat>();
        if (parts.Plays(UwuP4Part.BeyondLimits)) beats.AddRange(BeyondLimitsBeats(parts.Start(UwuP4Part.BeyondLimits)));
        if (parts.Plays(UwuP4Part.Predation)) beats.AddRange(PredationBeats(parts.Start(UwuP4Part.Predation)));
        if (parts.Plays(UwuP4Part.Annihilation)) beats.AddRange(AnnihilationBeats(parts.Start(UwuP4Part.Annihilation)));
        if (parts.Plays(UwuP4Part.Suppression)) beats.AddRange(SuppressionBeats(parts.Start(UwuP4Part.Suppression)));
        if (parts.Plays(UwuP4Part.AethericBoom)) beats.AddRange(AethericBoomBeats(parts.Start(UwuP4Part.AethericBoom)));
        return beats;
    }

    private Vector2?[] StartSpots(UwuP4Part first) => first switch
    {
        UwuP4Part.BeyondLimits => EveryoneInTheMiddle(),
        UwuP4Part.Suppression => AfterAnnihilation(),
        UwuP4Part.AethericBoom => ForTheSecondUltima(),
        _ => ActiveOne(),
    };

    private void PutEveryoneOn(Vector2?[] spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(new Vector3(state.UltimaAt.X, 0f, state.UltimaAt.Y)));
        }
    }

    private static Vector2?[] Ring(Vector2 anchor, float spread)
    {
        var spots = new Vector2?[8];
        for (var slot = 0; slot < 8; slot++) spots[slot] = anchor + SpreadOffset(slot, spread);
        return spots;
    }

    private static Vector2 SpreadOffset(int slot, float spread)
    {
        var angle = slot * MathF.PI / 4f;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * spread;
    }

    private static Vector2?[] Only(PartyRole seat, Vector2 spot)
    {
        var spots = new Vector2?[8];
        spots[(int)seat] = spot;
        return spots;
    }

    private static Vector2?[] Only(IEnumerable<PartyRole> seats, Func<PartyRole, Vector2> spot)
    {
        var spots = new Vector2?[8];
        foreach (var seat in seats) spots[(int)seat] = spot(seat);
        return spots;
    }

    private static Vector2 Turn(Vector2 v, float degrees) => At(BearingOf(v) + degrees, v.Length());

    internal Vector2?[] SpotsOf(Beat beat) => beat.Plans ? Plan(beat) : beat.Spots();

    private Vector2?[] Plan(Beat beat)
    {
        var spots = beat.Spots();
        var depart = beat.At + ReactionDelay;
        var planned = (Vector2?[])spots.Clone();
        var then = beat.ThenAt is { } thenAt ? (thenAt, beat.ThenUntil) : ((float, float)?)null;
        wayOnCache.Clear();
        for (var slot = 0; slot < 8; slot++)
        {
            if (spots[slot] is not { } preferred || world.Party.Get(slot) is not { } member || !member.IsAlive()) continue;
            var from = Flat(member.Position);
            Vector2? spot = null;
            if (then is not null)
                foreach (var margin in Margins)
                    if ((spot = NearestClear(preferred, from, beat.At, depart, beat.Until, margin, then)) is not null) break;
            if (spot is null)
                foreach (var margin in Margins)
                    if ((spot = NearestClear(preferred, from, beat.At, depart, beat.Until, margin)) is not null) break;
            planned[slot] = spot ?? Roomiest(preferred, from, beat.At, depart, beat.Until);
        }
        return planned;
    }

    internal Vector2? NearestClear(Vector2 preferred, Vector2 from, float now, float depart, float until = float.MaxValue,
        float margin = HazardMargin, (float At, float Until)? then = null)
    {
        var hazards = state.Hazards.Where(hazard => hazard.At > now && hazard.At <= until).ToList();
        if (hazards.Count == 0 && then is null) return preferred;
        var steps = Steps(preferred);
        var candidates = new List<(Vector2 Spot, float Shift)>();
        for (var i = -steps; i <= steps; i++)
            for (var j = -steps; j <= steps; j++)
            {
                var offset = new Vector2(i, j) * SearchStep;
                var spot = preferred + offset;
                if (spot.Length() > Reach) continue;
                if (!hazards.All(hazard => ClearAsItLands(from, spot, depart, hazard, margin))) continue;
                candidates.Add((spot, offset.Length()));
            }
        var ordered = candidates.OrderBy(candidate => candidate.Shift);
        if (then is not { } next) return ordered.Select(candidate => (Vector2?)candidate.Spot).FirstOrDefault();
        return ordered.Take(WaysTried).Where(candidate => HasAWayOn(candidate.Spot, preferred, next.At, next.Until, margin))
            .Select(candidate => (Vector2?)candidate.Spot).FirstOrDefault();
    }

    private bool HasAWayOn(Vector2 from, Vector2 preferred, float now, float until, float margin)
    {
        var hazards = state.Hazards.Where(hazard => hazard.At > now && hazard.At <= until).ToList();
        var depart = now + ReactionDelay;
        foreach (var spot in ClearSpots(preferred, now, until, margin, hazards))
            if (hazards.All(hazard => ClearAsItLands(from, spot, depart, hazard, margin))) return true;
        return false;
    }

    private List<Vector2> ClearSpots(Vector2 preferred, float now, float until, float margin, List<Hazard> hazards)
    {
        var key = (preferred, now, until, margin);
        if (wayOnCache.TryGetValue(key, out var cached)) return cached;
        var steps = Steps(preferred);
        var clear = new List<Vector2>();
        for (var i = -steps; i <= steps; i++)
            for (var j = -steps; j <= steps; j++)
            {
                var spot = preferred + new Vector2(i, j) * SearchStep;
                if (spot.Length() <= Reach && hazards.All(hazard => !hazard.Catches(spot, margin))) clear.Add(spot);
            }
        return wayOnCache[key] = clear;
    }

    private Vector2 Roomiest(Vector2 preferred, Vector2 from, float now, float depart, float until)
    {
        var hazards = state.Hazards.Where(hazard => hazard.At > now && hazard.At <= until).ToList();
        var steps = Steps(preferred);
        var best = preferred;
        float[]? bestRoom = null;
        var spots = new List<Vector2>();
        for (var i = -steps; i <= steps; i++)
            for (var j = -steps; j <= steps; j++)
            {
                var spot = preferred + new Vector2(i, j) * SearchStep;
                if (spot.Length() <= Reach) spots.Add(spot);
            }
        foreach (var spot in spots.OrderBy(spot => Vector2.Distance(spot, preferred)))
        {
            var room = hazards.Select(hazard => RoomAsItLands(from, spot, depart, hazard)).OrderBy(r => r).ToArray();
            if (bestRoom is not null && !Roomier(room, bestRoom)) continue;
            best = spot;
            bestRoom = room;
        }
        return best;
    }

    private static bool Roomier(float[] room, float[] than)
    {
        for (var i = 0; i < room.Length; i++)
        {
            if (room[i] > than[i] + RoomTie) return true;
            if (room[i] < than[i] - RoomTie) return false;
        }
        return false;
    }

    private static int Steps(Vector2 preferred) => (int)MathF.Ceiling((Reach + preferred.Length()) / SearchStep);

    private static float RoomAsItLands(Vector2 from, Vector2 to, float depart, Hazard hazard) =>
        WhereItMayBe(from, to, depart, hazard.At).Min(hazard.Clearance);

    private static bool ClearAsItLands(Vector2 from, Vector2 to, float depart, Hazard hazard, float margin) =>
        !WhereItMayBe(from, to, depart, hazard.At).Any(spot => hazard.Catches(spot, margin));

    private static IEnumerable<Vector2> WhereItMayBe(Vector2 from, Vector2 to, float depart, float at)
    {
        var distance = Vector2.Distance(from, to);
        var direction = distance > 0.01f ? (to - from) / distance : Vector2.Zero;
        var least = MathF.Min(distance, PlanSpeed * MathF.Max(0f, at - depart - DepartSpread));
        var most = MathF.Min(distance, AiManager.RunSpeed * MathF.Max(0f, at - depart + ReactionDelay));
        for (var walked = least; walked < most; walked += SearchStep) yield return from + direction * walked;
        yield return from + direction * most;
    }

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
}
