using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P7DragonKing.DsrP7Timeline;
using static AnoMech.Scenarios.Umad.UmadBots;
using Dodge = AnoMech.Scenarios.Dsr.P7ExaflaresEdge.DsrP7ExaflaresEdgeLpduAi;

namespace AnoMech.Scenarios.Dsr.P7DragonKing;

public sealed class DsrP7DragonKingLpduAi : IScenarioAi<DsrP7DragonKingState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float Done = 0.1f;
    private const float Reacts = 0.04f;
    private const float Provokes = 0.7f;
    private const float AlternativeEndOver = -8.6f;

    private const float BlastedOut = 10.3f;
    private const float BlastedIn = 7.2f;
    private const float CloseTogether = 0.6f;
    private const float BeforeTheSword = 8.6f;
    private const float SecondBlastAt = 10.8f;
    private const float ThirdBlastAt = 11f;
    private const float ShortOfOpposite = 10f * MathF.PI / 180f;

    private const float SwordGone = 0.7f;

    private const float HeldElsewhere = 4f;
    private const float SettlesAfter = 2.5f;
    private const float TooLateToCross = 2.5f;
    private const float WatchesTheTanks = 1.5f;
    private const float OutOfATanksReach = 4.2f;
    private const float ClearsTheMiddle = 4.5f;
    private const float RoundAt = 8.8f;
    private const float Step = MathF.PI / 6f;

    private static readonly Vector2 AtTheEndOfTheWorld = new(0f, 9.3f);
    private static readonly Vector2 InFront = new(0f, -9.2f);
    private static readonly Vector2 FrontFlank = new(7.4f, -6.2f);
    private static readonly Vector2 OnTheWayRound = new(7.8f, -4.8f);
    private static readonly Vector2 Flank = new(8.4f, 1.1f);
    private static readonly Vector2 Nearest = new(0f, 1.1f);

    private static readonly Dictionary<PartyRole, Vector2> Behind = new()
    {
        [MainTank] = new(-1.8f, 8.6f), [OffTank] = new(1.8f, 8.6f), [RegenHealer] = new(-0.9f, 8f), [ShieldHealer] = new(1f, 8.1f),
        [MeleeDpsA] = new(-1.1f, 6.4f), [MeleeDpsB] = new(1.2f, 6.3f), [PhysRangedDps] = new(-2.7f, 7.2f), [CasterDps] = new(2.8f, 7.1f),
    };

    private static readonly Dictionary<DsrP7Corner, Vector2> TowersOut = new()
    {
        [DsrP7Corner.FrontLeft] = new(-7.8f, -4.5f), [DsrP7Corner.FrontRight] = new(7.8f, -4.5f), [DsrP7Corner.Rear] = new(0f, 9f),
    };
    private static readonly Dictionary<DsrP7Corner, Vector2> TowersIn = new()
    {
        [DsrP7Corner.FrontLeft] = new(-6f, -3.4f), [DsrP7Corner.FrontRight] = new(6f, -3.4f), [DsrP7Corner.Rear] = new(0f, 6.9f),
    };

    private DsrP7DragonKingState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private bool turnedAbout;
    private int turnsAsked;

    public void Run(DsrP7DragonKingState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        turnedAbout = false;
        turnsAsked = -1;
        world.Events.Add(0f, () => Place(world, seat => Want(seat, clock.StartsAt)));
        for (var i = 1; i < Edges.Count; i++)
        {
            var taker = DsrP7DragonKingState.FirstAfter(i);
            clock.Add(Edges[i].At + Provokes, () => TakesHim(taker));
        }
    }

    public void Tick(DsrP7DragonKingState s, SimWorld w, float delta)
    {
        WatchHisFacing(clock.Now);
        Drive(world, (seat, member) =>
        {
            var now = clock.Now - (int)seat * Reacts;
            return Walk(Flat(member.Position), Want(seat, now), now);
        });
    }

    private void TakesHim(PartyRole seat)
    {
        if (world.Party.Get(seat) is not { } tank || !tank.IsAlive() || state.Thordan is not { } thordan || thordan.Target == tank) return;
        if (tank is ISimPartyMember member && TankPresses.HasAnInvulnerability(member.ClassJob)) member.UseAction(JobActions.Provoke, thordan);
        else thordan.Provoke(tank);
    }

    private Vector2 Want(PartyRole seat, float now)
    {
        if (now < AlternativeEndOver) return AtTheEndOfTheWorld + Shoulder(seat);
        var nth = EdgeAsOf(now);
        if (nth < 0) return AroundHim(seat, nth, now);
        var (edge, flames) = (Edges[nth], state.Flames[nth]);
        var after = now - edge.At;
        if (after >= OverAfter(edge)) return AroundHim(seat, nth, now);
        return Turned(edge.Kind switch
        {
            DsrP7EdgeKind.Exaflare => Dodge.Spot(after, flames),
            DsrP7EdgeKind.AkhMorn => InTheTower(TowerOf(seat), after, flames && after < edge.SwordAfter + SwordGone),
            _ => RoundHim(state.Gigaflares[edge.Nth], after, flames),
        }, state.EdgeFacing) + Shoulder(seat) * (edge.Kind == DsrP7EdgeKind.Gigaflare ? CloseTogether : 1f);
    }

    private static int EdgeAsOf(float now) => Edges.Count(edge => now >= edge.At + Dodge.BarRead) - 1;

    private static float OverAfter(DsrP7Edge edge) => edge.Kind switch
    {
        DsrP7EdgeKind.Exaflare => Dodge.Over,
        DsrP7EdgeKind.AkhMorn => AkhMornHitsAgainAfter + (edge.Hits - 2) * AkhMornEvery + Done,
        _ => GigaflareBlastsAfter[^1] + Done,
    };

    private static DsrP7Corner TowerOf(PartyRole seat) => seat switch
    {
        MainTank or OffTank => DsrP7Corner.Rear,
        _ => DsrLpdu.InGroupOne(seat) ? DsrP7Corner.FrontLeft : DsrP7Corner.FrontRight,
    };

    private static Vector2 InTheTower(DsrP7Corner tower, float after, bool outOfTheFlames)
        => after < Dodge.SwordRead ? Flat(tower.At(8f, MathF.PI)) : (outOfTheFlames ? TowersOut : TowersIn)[tower];

    private static Vector2 RoundHim(DsrP7Gigaflare gigaflare, float after, bool flames)
    {
        var way = gigaflare.Clockwise ? 1f : -1f;
        if (after < Dodge.SwordRead) return Opposite(0, BeforeTheSword);
        if (after < SwordLands + Done) return Opposite(0, flames ? BlastedOut : BlastedIn);
        return after < GigaflareBlastsAfter[1] + Done ? Opposite(1, SecondBlastAt, ShortOfOpposite) : Opposite(2, ThirdBlastAt);

        Vector2 Opposite(int blast, float radius, float shortOf = 0f)
            => Flat(Compass.AtBearing(gigaflare.Bearing(blast) + MathF.PI - way * shortOf, radius));
    }

    private static readonly float SwordLands = Edges.First(edge => edge.Kind == DsrP7EdgeKind.Gigaflare).SwordAfter;

    private Vector2 AroundHim(PartyRole seat, int nth, float now)
    {
        var facing = PlannedAfter(nth) + (turnedAbout ? MathF.PI : 0f);
        var member = world.Party.Get(seat);
        var first = state.Enmity?.First ?? world.Party.Get(DsrP7DragonKingState.FirstAfter(nth));
        var second = state.Enmity?.Second ?? world.Party.Get(DsrLpdu.RolePartner(DsrP7DragonKingState.FirstAfter(nth)));
        var wayRound = nth >= 0 && Edges[nth].Kind == DsrP7EdgeKind.Exaflare && now < Edges[nth].FirstTrinityAt + TrinityHitsAfter + Done;
        var spot = member == first ? wayRound ? Aside(OnTheWayRound, SideOf(seat)) : InFront
            : member == second ? wayRound ? Aside(Flank, SideOf(seat)) : Aside(FrontFlank, SideAcrossFrom(first, seat, facing))
            : member is not null && member == BaiterAsOf(nth, now, first, second) ? Nearest : Behind[seat];
        var at = Turned(spot, facing);
        return spot == Nearest || !TheTrinitiesAreOn(nth, now) ? at : OutOfReachOf(first, OutOfReachOf(second, at));
    }

    private static bool TheTrinitiesAreOn(int nth, float now)
        => nth >= 0 && HitsAfter(Edges[nth]) is [var firstHits, var secondHits] && now >= firstHits - WatchesTheTanks && now < secondHits + Done;

    private static float[] HitsAfter(DsrP7Edge edge) => [edge.FirstTrinityAt + TrinityHitsAfter, edge.SecondTrinityAt + TrinityHitsAfter];

    private Vector2 OutOfReachOf(SimCharacter? tank, Vector2 spot)
    {
        if (tank is null || world.Party.IsBotDriven(tank)) return spot;
        var at = Flat(tank.Position);
        if (Vector2.Distance(at, spot) >= OutOfATanksReach) return spot;
        var (tankAt, spotAt) = (at.Length(), spot.Length());
        var apart = MathF.Acos(Math.Clamp((tankAt * tankAt + spotAt * spotAt - OutOfATanksReach * OutOfATanksReach) / MathF.Max(2f * tankAt * spotAt, 0.01f), -1f, 1f));
        var side = MathF.IEEERemainder(BearingOf(spot) - BearingOf(at), 2f * MathF.PI) < 0f ? -1f : 1f;
        return Flat(Compass.AtBearing(BearingOf(at) + side * apart, spotAt));
    }

    private float PlannedAfter(int nth) => nth >= 0 && Edges[nth].Kind == DsrP7EdgeKind.Exaflare ? state.EdgeFacing : state.FacingAt(nth + 1);

    private static float SideOf(PartyRole seat) => seat == MainTank ? -1f : 1f;

    private float SideAcrossFrom(SimCharacter? first, PartyRole seat, float facing)
    {
        if (first is null || world.Party.IsBotDriven(first)) return SideOf(seat);
        var across = Turned(Flat(first.Position), 2f * MathF.PI - facing).X;
        return MathF.Abs(across) > HeldElsewhere ? -MathF.Sign(across) : SideOf(seat);
    }

    private static Vector2 Aside(Vector2 spot, float side) => new(spot.X * side, spot.Y);

    private SimCharacter? BaiterAsOf(int nth, float now, SimCharacter? first, SimCharacter? second)
    {
        if (nth < 0) return null;
        var hitsAt = HitsAfter(Edges[nth]);
        var which = Array.FindIndex(hitsAt, hits => now < hits + Done);
        if (which < 0) return null;
        var turn = nth * 2 + which;
        return Enumerable.Range(0, 6).Select(i => world.Party.Get(DsrP7DragonKingState.Baiter(turn + i)))
            .FirstOrDefault(member => member.IsAlive() && member != first && member != second && !Holds(member!));

        bool Holds(SimCharacter member) => member.FindStatus(StatusId.PhysicalVulnerabilityUp) is { } status && status.RemainingTime > hitsAt[which] + Done - now;
    }

    private void WatchHisFacing(float now)
    {
        var nth = EdgeAsOf(now);
        if (nth != turnsAsked) (turnsAsked, turnedAbout) = (nth, false);
        if (nth < 0) return;
        var edge = Edges[nth];
        if (now < edge.At + OverAfter(edge) + SettlesAfter || now > HitsAfter(edge)[0] - TooLateToCross) return;
        if (state.Enmity?.First is not { } first || world.Party.IsBotDriven(first)) return;
        var at = Flat(first.Position);
        if (at.Length() < HeldElsewhere) return;
        var ahead = Turned(at, 2f * MathF.PI - PlannedAfter(nth)).Y;
        if (MathF.Abs(ahead) > HeldElsewhere) turnedAbout = ahead > 0f;
    }

    private Vector2 Walk(Vector2 from, Vector2 to, float now)
    {
        if (EdgeAsOf(now) is >= 0 and var nth && Edges[nth] is { Kind: DsrP7EdgeKind.Gigaflare } edge
            && now - edge.At is var after && after >= SwordLands + Done && after < OverAfter(edge))
            return OnTheRing(from, to, state.Gigaflares[edge.Nth].Clockwise ? 1f : -1f);
        if (from.Length() < ClearsTheMiddle || to.Length() < ClearsTheMiddle || PassesBy(from, to) >= ClearsTheMiddle) return to;
        var turn = MathF.IEEERemainder(BearingOf(to) - BearingOf(from), 2f * MathF.PI);
        return OnTheRing(from, to, turn < 0f ? -1f : 1f);
    }

    private static Vector2 OnTheRing(Vector2 from, Vector2 to, float way)
    {
        var left = ((BearingOf(to) - BearingOf(from)) * way % (2f * MathF.PI) + 2f * MathF.PI) % (2f * MathF.PI);
        var steps = MathF.Floor((left - 0.05f) / Step);
        if (steps < 1f || left > 5.5f) return to;
        return Flat(Compass.AtBearing(BearingOf(to) - way * steps * Step, MathF.Max(RoundAt, to.Length())));
    }

    private static float BearingOf(Vector2 at) => Compass.BearingOf(Lift(at));

    private static float PassesBy(Vector2 from, Vector2 to)
    {
        var along = to - from;
        var t = Math.Clamp(-Vector2.Dot(from, along) / MathF.Max(along.LengthSquared(), 0.01f), 0f, 1f);
        return (from + along * t).Length();
    }

    private static Vector2 Turned(Vector2 northern, float rotation)
    {
        var (sin, cos) = MathF.SinCos(MathF.PI - rotation);
        return new(northern.X * cos - northern.Y * sin, northern.X * sin + northern.Y * cos);
    }
}
