using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using static AnoMech.Scenarios.Ucob.P2Nael.UcobP2NaelScenario;

namespace AnoMech.Scenarios.Ucob.P2Nael;

public sealed class UcobP2NaelLpduAi : IScenarioAi<UcobP2NaelState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float StackFromHer = 3.7f;
    private const float TankFromHer = 2.95f;
    private const float ChariotOut = 11.5f;
    private const float RavenDiveSpread = 7f;
    private const float ThunderFromHer = 4.0f;
    private const float ThunderAside = 100f;
    private const float AwayFromHer = 6f;
    private const float WingsTurn = 90f;
    private const float WingsClear = 4.9f;
    private const float NovaClear = 5.9f;
    private const float PatchClear = 2.3f;
    private const float InsideTheWall = 21f;
    private const float SeesTheBars = 0.1f;
    private const float ReadsTheQuote = 0.6f;
    private const float FormsBefore = 2.0f;
    private const float ThunderGoesOutBefore = 2.5f;
    private const float FireOutAfterTether = 0.6f;
    private const float SkipsTheFireBefore = 3.0f;
    private const float DiveLocksAfterTheMarker = 5.2f;
    private const float ProvokeAfterRavensbeak = 0.5f;
    private const float DiveHalfWidth = 10f;
    private const float DiveClear = 11.2f;
    private const float DiveWatchedFor = 3.2f;
    private const float LateStart = 0.2f;
    private const float StepsPastTheLine = 0.5f;
    private const float CauterizeLands = 4.0f;
    private const float ClearOfTheDalamudDive = 6.3f;

    private static readonly IReadOnlyDictionary<PartyRole, (float Bearing, float Radius)> BeforeHeavensfall = new Dictionary<PartyRole, (float, float)>
    {
        [PartyRole.MainTank] = (330f, 2f), [PartyRole.OffTank] = (15f, 1f),
        [PartyRole.RegenHealer] = (210f, 6f), [PartyRole.MeleeDpsA] = (210f, 8.5f), [PartyRole.PhysRangedDps] = (255f, 8.5f),
        [PartyRole.ShieldHealer] = (150f, 6f), [PartyRole.MeleeDpsB] = (150f, 8.5f), [PartyRole.CasterDps] = (105f, 8.5f),
    };

    private static readonly IReadOnlyDictionary<PartyRole, (float Bearing, float Radius)> OnTheLines = new Dictionary<PartyRole, (float, float)>
    {
        [PartyRole.MainTank] = (337.5f, 12f), [PartyRole.OffTank] = (22.5f, 8f),
        [PartyRole.RegenHealer] = (202.5f, 12.5f), [PartyRole.MeleeDpsA] = (202.5f, 19f), [PartyRole.PhysRangedDps] = (247.5f, 19f),
        [PartyRole.ShieldHealer] = (157.5f, 12.5f), [PartyRole.MeleeDpsB] = (157.5f, 19f), [PartyRole.CasterDps] = (112.5f, 19f),
    };

    private static readonly IReadOnlyDictionary<PartyRole, (float Bearing, float Radius)> OffTheLines = new Dictionary<PartyRole, (float, float)>
    {
        [PartyRole.MainTank] = (315f, 12f), [PartyRole.OffTank] = (0f, 8f),
        [PartyRole.RegenHealer] = (225f, 12.5f), [PartyRole.MeleeDpsA] = (225f, 19f), [PartyRole.PhysRangedDps] = (270f, 19f),
        [PartyRole.ShieldHealer] = (135f, 12.5f), [PartyRole.MeleeDpsB] = (135f, 19f), [PartyRole.CasterDps] = (90f, 19f),
    };

    private static readonly IReadOnlyList<WaymarkSlot> BaitMarks = [WaymarkSlot.D, WaymarkSlot.Two, WaymarkSlot.Three];

    private UcobP2NaelState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;
    private PhaseClock clock = null!;

    private bool framed;
    private Vector2 her;
    private float facing;
    private float turn;
    private PartyRole holder;
    private Vector2? lingering;
    private FourthQuote? fourth;
    private readonly List<(Vector2 At, float LandsAt)> wingsAims = [];
    private readonly List<(Vector2 At, float LandsAt)> novaAims = [];

    public void Run(UcobP2NaelState s, SimWorld w)
    {
        state = s;
        world = w;
        ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        var moves = new PhaseMoves(ai, clock);
        framed = false;
        turn = 0f;
        holder = clock.Plays(ProvokeAt) ? PartyRole.MainTank : PartyRole.OffTank;
        lingering = null;
        fourth = null;
        wingsAims.Clear();
        novaAims.Clear();
        state.DiveSpot = Lift(Slot(PartyRole.OffTank, 1));

        world.Events.Add(0f, state.StartsWith == UcobP2NaelPart.Heavensfall ? PlaceForHeavensfall : PlaceForALaterStart);
        var wings = 0;
        foreach (var bar in WingsBarsAt.SelectMany(round => round))
        {
            var seat = state.Wings[wings++];
            clock.Add(bar, () => ReadTheWings(seat, bar));
        }
        foreach (var at in HypernovasAt) clock.Add(at, () => ReadTheHypernova(at));
        clock.Add(D, () => turn = 0f);
        moves.Provoke(ProvokeAt, PartyRole.OffTank, () => state.Nael);
        clock.Add(ProvokeAt, () => holder = PartyRole.OffTank);
    }

    private static float ProvokeAt => RavensbeakBarAt + 4.0f + ProvokeAfterRavensbeak;

    public void Tick(UcobP2NaelState s, SimWorld w, float delta)
    {
        var now = clock.Now;
        if (now < ConeBarsAt[0] + SeesTheBars || now > SheFalls) return;
        if (!framed && now >= DalamudDiveAt + 0.05f) FrameOnHer();
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member || !member.IsAlive()) continue;
            if (Want(seat, member, now) is not { } spot) continue;
            Go(member, Inside(spot), SpeedFor(seat, member, spot, now));
        }
    }

    private void PlaceForHeavensfall()
    {
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            var (bearing, radius) = BeforeHeavensfall[seat];
            member.StopMoving();
            member.SetPosition(new Placement(Lift(radius * Dir(bearing)), 0f).Face(Vector3.Zero));
        }
    }

    private void PlaceForALaterStart()
    {
        FrameOnHer();
        foreach (var seat in PerRole.All)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            var spot = Inside(Want(seat, member, clock.Now) ?? Home(seat));
            member.StopMoving();
            member.SetPosition(new Placement(Lift(spot), 0f).Face(Lift(her)));
        }
    }

    private void FrameOnHer()
    {
        framed = true;
        her = state.Nael is { } nael ? Flat(nael.Position) : OffTheLines[PartyRole.OffTank].Radius * Dir(0f);
        facing = her.LengthSquared() > 0.25f ? BearingOf(-her) : 180f;
    }

    private void ReadTheWings(PartyRole seat, float bar)
    {
        if (!framed || world.Party.Get(seat) is not { } member) return;
        var aim = Flat(member.Position);
        wingsAims.Add((aim, bar + WingsLandAfter));
        if (Vector2.Distance(aim, Her(StackFromHer, turn)) < WingsClear + 0.6f || Vector2.Distance(aim, Her(TankFromHer, turn)) < WingsClear + 0.6f)
            turn = NextClearTurn(bar);
    }

    private float NextClearTurn(float now)
    {
        for (var step = 1; step <= 3; step++)
        {
            var next = turn + WingsTurn * step;
            if (PendingWings(now).All(aim => Vector2.Distance(aim, Her(StackFromHer, next)) >= WingsClear + 0.6f)) return next;
        }
        return turn + WingsTurn;
    }

    private void ReadTheHypernova(float at)
    {
        if (state.Nael is not { } nael) return;
        var from = Flat(nael.Position);
        var farthest = world.Party.ActiveMembers().Where(member => member.IsAlive()).MaxBy(member => Vector2.Distance(Flat(member.Position), from));
        if (farthest is not null) novaAims.Add((Flat(farthest.Position), at + HypernovaPuddleAfter));
    }

    private Vector2? Want(PartyRole seat, SimCharacter member, float now)
    {
        if (now < ConeBarsAt[1] + SeesTheBars) return Slot(seat, 0);
        if (now < DalamudDiveAt + 0.1f) return Slot(seat, 1);
        if (!framed) return null;
        if (now < D) return Avoid(seat, member, now, QuoteFormation(seat, member, now) ?? Duty(seat, member, now) ?? Home(seat));
        return Avoid(seat, member, now, Divebombs(seat, member, now));
    }

    private Vector2 Slot(PartyRole seat, int set)
    {
        var (bearing, radius) = (state.ConesOffset[set] ? OffTheLines : OnTheLines)[seat];
        return radius * Dir(bearing);
    }

    private Vector2 Home(PartyRole seat) => seat == holder ? Her(TankFromHer, turn) : Her(StackFromHer, turn);

    private Vector2 Her(float radius, float turnDegrees) => her + radius * Dir(facing + turnDegrees);

    private Vector2? QuoteFormation(PartyRole seat, SimCharacter member, float now)
    {
        for (var quote = 0; quote < UcobP2NaelState.Quotes - 1; quote++)
        {
            var said = QuoteAt[quote];
            var first = said + QuoteFirstMoveAfter;
            var then = said + QuoteSecondMoveAfter;
            if (now < said + ReadsTheQuote || now > then + 0.1f) continue;
            var (firstMove, secondMove) = Moves(quote);
            if (now <= first + 0.1f)
                return now >= first - FormsBefore ? Formation(firstMove, seat, member, now) : null;
            return Formation(secondMove, seat, member, now, after: firstMove);
        }
        return null;
    }

    private (UcobQuoteMove First, UcobQuoteMove Then) Moves(int quote)
    {
        var second = state.QuoteSecondLine[quote];
        return quote switch
        {
            0 => (UcobQuoteMove.Dynamo, second ? UcobQuoteMove.Beam : UcobQuoteMove.Chariot),
            1 => (UcobQuoteMove.Beam, second ? UcobQuoteMove.Dynamo : UcobQuoteMove.Chariot),
            _ => (UcobQuoteMove.RavenDive, second ? UcobQuoteMove.Dynamo : UcobQuoteMove.Chariot),
        };
    }

    private Vector2 Formation(UcobQuoteMove move, PartyRole seat, SimCharacter member, float now, UcobQuoteMove? after = null)
    {
        switch (move)
        {
            case UcobQuoteMove.Dynamo:
                if (after == UcobQuoteMove.RavenDive) return SpreadTurn(seat) is { } spreadIn ? Her(StackFromHer, spreadIn) : Home(seat);
                var spot = Duty(seat, member, now) ?? Home(seat);
                var fromHer = spot - her;
                return fromHer.Length() > ThunderFromHer + 0.3f ? her + Vector2.Normalize(fromHer) * ThunderFromHer : spot;
            case UcobQuoteMove.Chariot:
                return Her(ChariotOut, after == UcobQuoteMove.RavenDive && SpreadTurn(seat) is { } spreadOut ? spreadOut : turn);
            case UcobQuoteMove.RavenDive:
                return SpreadTurn(seat) is { } spread ? Her(RavenDiveSpread, spread) : Her(TankFromHer, turn);
            default:
                return Home(seat);
        }
    }

    private float? SpreadTurn(PartyRole seat)
    {
        if (seat == holder) return null;
        var order = PerRole.All.Where(other => other != holder).ToList();
        return turn + 45f * (order.IndexOf(seat) + 1);
    }

    private Vector2? Duty(PartyRole seat, SimCharacter member, float now)
    {
        if (member.HasStatus(StatusId.Doom) && PatchFor(seat) is { } patch) return patch;

        for (var round = 0; round < ThundersAt.Count; round++)
        {
            var burst = ThundersAt[round] + ThunderBurstAfter;
            var goesOut = round is 1 or 3 ? FiresAt[round] + 0.1f : burst - ThunderGoesOutBefore;
            var pair = state.Thunders[round];
            if (now < goesOut || now > burst + 0.1f || !pair.Contains(seat)) continue;
            return Her(ThunderFromHer, turn + (pair[0] == seat ? ThunderAside : -ThunderAside));
        }

        var outFire = FiresAt[1];
        if (seat == state.Fires[1] && now >= outFire - FireTetherBefore + FireOutAfterTether && now <= outFire + 0.1f)
            return Her(AwayFromHer, turn + 180f);

        for (var fire = 0; fire < FiresAt.Count; fire++)
        {
            if (fire == 1 || seat == state.Fires[fire]) continue;
            var at = FiresAt[fire];
            if (now >= at - SkipsTheFireBefore && now <= at + 0.1f && member.HasStatus(StatusId.Firescorched))
                return Her(AwayFromHer, turn + 180f);
        }
        return null;
    }

    private Vector2? PatchFor(PartyRole seat) => PatchesByDoom().GetValueOrDefault(seat);

    private Dictionary<PartyRole, Vector2?> PatchesByDoom()
    {
        var patches = state.LightPatches.Patches.Select(Flat).ToList();
        var given = new Dictionary<PartyRole, Vector2?>();
        var doomed = PerRole.All
            .Select(other => (Seat: other, Member: world.Party.Get(other)))
            .Where(x => x.Member is { } m && m.IsAlive() && m.FindStatus(StatusId.Doom) is not null)
            .OrderBy(x => x.Member!.FindStatus(StatusId.Doom)!.RemainingTime)
            .ToList();
        foreach (var (other, member) in doomed)
        {
            if (patches.Count == 0)
            {
                given[other] = null;
                continue;
            }
            var at = Flat(member!.Position);
            var nearest = patches.MinBy(patch => Vector2.Distance(patch, at));
            given[other] = nearest;
            patches.Remove(nearest);
        }
        return given;
    }

    private List<Vector2> PatchesToLeave(PartyRole seat, float now)
    {
        var given = PatchesByDoom();
        if (!given.TryGetValue(seat, out var mine)) return [];
        var leave = state.LightPatches.Patches.Select(Flat).Where(patch => mine is not { } own || Vector2.Distance(patch, own) > 0.01f).ToList();
        var nextToTakeOne = given.FirstOrDefault(entry => entry.Value is null).Key;
        if (mine is null && nextToTakeOne == seat) return leave;
        leave.AddRange(wingsAims.Where(aim => now <= aim.LandsAt + LightPatchAfterWings + 0.1f).Select(aim => aim.At));
        return leave;
    }

    private static Vector2 AroundPatches(Vector2 here, Vector2 spot, IReadOnlyList<Vector2> patches)
    {
        foreach (var patch in patches)
        {
            var path = spot - here;
            var length = path.Length();
            if (length < 0.01f) continue;
            var along = Math.Clamp(Vector2.Dot(patch - here, path) / length, 0f, length);
            var closest = here + path / length * along;
            if (Vector2.Distance(closest, patch) >= PatchClear || along >= length - 0.01f) continue;
            var aside = closest - patch;
            if (aside.LengthSquared() < 0.0001f) aside = new Vector2(-path.Y, path.X);
            return patch + Vector2.Normalize(aside) * (PatchClear + 0.4f);
        }
        return spot;
    }

    private Vector2 Divebombs(PartyRole seat, SimCharacter member, float now)
    {
        for (var dive = 0; dive < UcobP2NaelState.DiveMarkerCount; dive++)
        {
            if (now < DiveMarkersAt[dive] + SeesTheBars || state.DiveMarked[dive] != seat) continue;
            var lockAt = DiveMarkersAt[dive] + DiveLocksAfterTheMarker;
            if (now < lockAt + 0.05f) return Flat(Waymark(BaitMarks[dive]));
            if (dive == 0 && now < HypernovasAt[1] + 0.05f) return lingering ??= Flat(member.Position);
        }
        return QuoteFour(seat, now) ?? Home(seat);
    }

    private Vector2? QuoteFour(PartyRole seat, float now)
    {
        if (now < QuoteFourMovesAt[0] - 2.4f) return null;
        fourth ??= PlanTheFourthQuote();
        var meteors = !state.QuoteSecondLine[3];
        if (meteors)
            return now <= QuoteFourMovesAt[1] + 0.1f && fourth.Spots.TryGetValue(seat, out var spread) ? spread : null;
        if (now <= QuoteFourMovesAt[0] + 0.05f) return fourth.Spots.GetValueOrDefault(seat, fourth.Stack);
        return now <= QuoteFourBeamAt + 0.1f ? fourth.Stack : null;
    }

    private sealed record FourthQuote(Dictionary<PartyRole, Vector2> Spots, Vector2 Stack);

    private FourthQuote PlanTheFourthQuote()
    {
        var meteors = !state.QuoteSecondLine[3];
        var dives = DiveLines(1).ToList();
        var lateDives = DiveLines(2).ToList();
        var lastBaiter = state.DiveMarked[2];
        var lastBait = lastBaiter is { } baiter && world.Party.Get(baiter) is { } member ? Flat(member.Position) : Flat(Waymark(BaitMarks[2]));
        var candidates = Candidates().Where(spot => dives.All(line => !OnTheLine(spot, line.Dragon, line.Aim, DiveClear))).ToList();
        var tank = Her(TankFromHer, turn);
        if (!candidates.Contains(tank))
            tank = candidates.Where(spot => Vector2.Distance(spot, her) <= ChariotOut).OrderBy(spot => Vector2.Distance(spot, tank)).FirstOrDefault(tank);
        var spots = new Dictionary<PartyRole, Vector2> { [holder] = tank };
        if (!meteors)
        {
            var clearOfHer = candidates.Where(spot => Vector2.Distance(spot, tank) >= ClearOfTheDalamudDive).ToList();
            var wait = clearOfHer
                .Where(spot => dives.All(line => SameSide(spot, tank, line.Dragon, line.Aim)))
                .OrderBy(spot => Vector2.Distance(spot, tank)).FirstOrDefault(tank + (ClearOfTheDalamudDive + 0.2f) * Dir(facing));
            foreach (var seat in PerRole.All.Where(seat => seat != holder)) spots[seat] = wait;
            if (lastBaiter is { } late && late != holder)
                spots[late] = clearOfHer.OrderBy(spot => Vector2.Distance(lastBait, spot) + Vector2.Distance(spot, tank)).FirstOrDefault(wait);
            return new FourthQuote(spots, tank);
        }
        var taken = new List<Vector2> { tank };
        if (lastBaiter is { } last)
        {
            spots[last] = lastBait;
            taken.Add(lastBait);
        }
        foreach (var seat in PerRole.All.Where(seat => !spots.ContainsKey(seat)))
        {
            var pick = candidates
                .Where(spot => Vector2.Distance(spot, tank) >= 6.0f && taken.All(other => Vector2.Distance(spot, other) >= 5.3f))
                .OrderBy(spot => lateDives.Any(line => OnTheLine(spot, line.Dragon, line.Aim, DiveClear)) ? 1 : 0)
                .ThenBy(spot => Vector2.Distance(spot, her))
                .Cast<Vector2?>().FirstOrDefault();
            if (pick is not { } chosen) continue;
            spots[seat] = chosen;
            taken.Add(chosen);
        }
        return new FourthQuote(spots, tank);
    }

    private IEnumerable<Vector2> Candidates()
    {
        foreach (var radius in new[] { TankFromHer, 5.5f, 8f, 10.5f, 13f, 15.5f })
            for (var step = 0; step < 24; step++)
            {
                var spot = Her(radius, turn + step * 15f);
                if (spot.Length() > InsideTheWall - 0.5f) continue;
                if ((state.Hypernovas?.Puddles ?? []).Any(puddle => Vector2.Distance(Flat(puddle), spot) < NovaClear)) continue;
                yield return spot;
            }
    }

    private static bool SameSide(Vector2 a, Vector2 b, Vector2 dragon, Vector2 aim)
    {
        var u = Vector2.Normalize(aim - dragon);
        float Across(Vector2 p) => (p - dragon).X * u.Y - (p - dragon).Y * u.X;
        return MathF.Sign(Across(a)) == MathF.Sign(Across(b));
    }

    private Vector2 Avoid(PartyRole seat, SimCharacter member, float now, Vector2 spot)
    {
        foreach (var aim in PendingWings(now)) spot = KeepOff(spot, aim, WingsClear);
        foreach (var (aim, landsAt) in novaAims)
            if (now <= landsAt + 0.2f && !LocksFirst(seat, landsAt)) spot = KeepOff(spot, aim, NovaClear);
        foreach (var puddle in state.Hypernovas?.Puddles ?? []) spot = KeepOff(spot, Flat(puddle), NovaClear);
        var here = Flat(member.Position);
        var patches = PatchesToLeave(seat, now);
        foreach (var patch in patches) spot = KeepOff(spot, patch, PatchClear);
        spot = AroundPatches(here, spot, patches);
        foreach (var (dragon, aim, lands) in LinesAbout(seat, now))
        {
            spot = OffTheLine(spot, dragon, aim);
            if (ClearAsItLands(here, spot, dragon, aim, lands - now)) continue;
            return OnTheLine(here, dragon, aim, DiveClear) ? OffTheLine(here, dragon, aim) : here;
        }
        return spot;
    }

    private static bool ClearAsItLands(Vector2 here, Vector2 spot, Vector2 dragon, Vector2 aim, float left)
    {
        var width = DiveHalfWidth + 0.6f;
        var dist = Vector2.Distance(here, spot);
        if (dist < 0.01f) return !OnTheLine(here, dragon, aim, width);
        var dir = (spot - here) / dist;
        var slowest = MathF.Min(dist, AiManager.RunSpeed * MathF.Max(0f, left - LateStart));
        var fastest = MathF.Min(dist, AiManager.SprintSpeed * MathF.Max(0f, left));
        for (var along = slowest; ; along += 0.25f)
        {
            if (OnTheLine(here + dir * MathF.Min(along, fastest), dragon, aim, width)) return false;
            if (along >= fastest) return true;
        }
    }

    private IEnumerable<(Vector2 Dragon, Vector2 Aim, float Lands)> LinesAbout(PartyRole seat, float now)
    {
        for (var dive = 0; dive < UcobP2NaelState.DiveMarkerCount; dive++)
        {
            var lands = CauterizeBarsAt[dive] + CauterizeLands;
            if (now < lands - DiveWatchedFor || now > lands + 0.1f || state.DiveMarked[dive] == seat) continue;
            foreach (var (dragon, aim) in DiveLines(dive)) yield return (dragon, aim, lands);
        }
    }

    private IEnumerable<(Vector2 Dragon, Vector2 Aim)> DiveLines(int dive)
    {
        var aim = state.DiveLocked[dive] is { } locked ? Flat(locked)
            : state.DiveMarked[dive] is { } baiter && world.Party.Get(baiter) is { } member && clock.Now > DiveMarkersAt[dive] + 3.5f ? Flat(member.Position)
            : Flat(Waymark(BaitMarks[dive]));
        foreach (var dragon in DiveSet(dive)) yield return (Rim(state.DragonSpots[dragon]), aim);
    }

    private IEnumerable<UcobDragon> DiveSet(int dive)
        => state.DiveOrder.Skip(DragonsPerDive.Take(dive).Sum()).Take(DragonsPerDive[dive]);

    private static Vector2 Rim(int spot) => Geometry.DragonRimRadius * Dir(spot * 45f);

    private static bool OnTheLine(Vector2 spot, Vector2 dragon, Vector2 aim, float clear)
    {
        var along = aim - dragon;
        if (along.LengthSquared() < 0.01f) return false;
        var u = Vector2.Normalize(along);
        var rel = spot - dragon;
        return Vector2.Dot(rel, u) > -1f && MathF.Abs(rel.X * u.Y - rel.Y * u.X) < clear;
    }

    private static Vector2 OffTheLine(Vector2 spot, Vector2 dragon, Vector2 aim)
    {
        if (!OnTheLine(spot, dragon, aim, DiveClear)) return spot;
        var u = Vector2.Normalize(aim - dragon);
        var rel = spot - dragon;
        var across = rel.X * u.Y - rel.Y * u.X;
        var normal = new Vector2(u.Y, -u.X);
        var foot = dragon + u * Vector2.Dot(rel, u);
        var clear = DiveClear + StepsPastTheLine;
        var near = foot + normal * (across >= 0f ? clear : -clear);
        var far = foot + normal * (across >= 0f ? -clear : clear);
        return near.Length() <= InsideTheWall ? near : far.Length() <= InsideTheWall ? far : near;
    }

    private bool LocksFirst(PartyRole seat, float landsAt)
    {
        for (var dive = 0; dive < UcobP2NaelState.DiveMarkerCount; dive++)
            if (state.DiveMarked[dive] == seat)
            {
                var lockAt = DiveMarkersAt[dive] + DiveLocksAfterTheMarker;
                if (lockAt <= landsAt + 0.1f && clock.Now < lockAt + 0.05f) return true;
            }
        return false;
    }

    private IEnumerable<Vector2> PendingWings(float now)
        => wingsAims.Where(aim => now <= aim.LandsAt + 0.15f).Select(aim => aim.At);

    private Vector2 KeepOff(Vector2 spot, Vector2 from, float clear)
    {
        var away = spot - from;
        if (away.Length() >= clear) return spot;
        if (away.LengthSquared() < 0.01f)
        {
            var round = spot - her;
            away = round.LengthSquared() < 0.01f ? Dir(facing + 90f) : new Vector2(-round.Y, round.X);
        }
        var pushed = from + Vector2.Normalize(away) * clear;
        if (pushed.Length() <= InsideTheWall) return pushed;
        return AlongTheWall(from, clear, pushed) ?? pushed;
    }

    private static Vector2? AlongTheWall(Vector2 from, float clear, Vector2 near)
    {
        var d = from.Length();
        if (d < 0.01f || d > InsideTheWall + clear || d < MathF.Abs(InsideTheWall - clear)) return null;
        var a = (InsideTheWall * InsideTheWall - clear * clear + d * d) / (2f * d);
        var h = MathF.Sqrt(MathF.Max(0f, InsideTheWall * InsideTheWall - a * a));
        var u = from / d;
        var mid = u * a;
        var side = new Vector2(-u.Y, u.X) * h;
        var one = mid + side;
        var two = mid - side;
        return Vector2.Distance(one, near) <= Vector2.Distance(two, near) ? one : two;
    }

    private float SpeedFor(PartyRole seat, SimCharacter member, Vector2 spot, float now)
    {
        var far = Vector2.Distance(Flat(member.Position), spot);
        var standingInOne = (state.Hypernovas?.InAPuddle(member.Position) ?? false)
                            || novaAims.Any(aim => now <= aim.LandsAt + 1.0f && Vector2.Distance(aim.At, Flat(member.Position)) < NovaClear);
        var onALine = LinesAbout(seat, now).Any(line => OnTheLine(Flat(member.Position), line.Dragon, line.Aim, DiveClear));
        return standingInOne || onALine || far > 12f ? AiManager.SprintSpeed : AiManager.RunSpeed;
    }

    private static void Go(SimCharacter member, Vector2 spot, float speed)
    {
        var heading = member.MoveDestination is { } dest ? Flat(dest) : Flat(member.Position);
        if (Vector2.Distance(heading, spot) < 0.2f) return;
        if (Vector2.Distance(Flat(member.Position), spot) < 0.15f) return;
        if (speed > AiManager.RunSpeed && member is ISimPartyMember partyMember) partyMember.UseAction(Core.UserActions.JobActions.Sprint);
        member.MoveTo(Lift(spot), speed);
    }

    private static Vector2 Inside(Vector2 spot) => spot.Length() > InsideTheWall ? Vector2.Normalize(spot) * InsideTheWall : spot;

    private static Vector3 Waymark(WaymarkSlot slot) => NeurolinksAndDivesWaymarks.First(mark => mark.Slot == slot).Offset;

    private static Vector2 Dir(float bearing)
    {
        var radians = bearing * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static float BearingOf(Vector2 v) => MathF.Atan2(v.X, -v.Y) * 180f / MathF.PI;

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 Lift(Vector2 v) => new(v.X, 0f, v.Y);
}
