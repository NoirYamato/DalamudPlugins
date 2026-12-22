using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3BlackHole;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.P3ExdeathChaos.UmadP3LpduSpots;
using static AnoMech.Scenarios.Umad.UmadBots;
using static AnoMech.Scenarios.Umad.UmadConstants;
using Fight = AnoMech.Scenarios.Umad.P3ExdeathChaos.UmadP3ExdeathChaosScenario;

namespace AnoMech.Scenarios.Umad.P3ExdeathChaos;

internal class UmadP3ExdeathChaosLpduBlackHoleAi
{
    public const float FirstThunderHits = 42.63f;
    public const float SecondThunderHits = 83.94f;

    private const float ReadsIn = 0.6f;
    private const float SecondsApart = 3f;
    private const float FirstSlapRead = 16.39f + ReadsIn;
    private const float FirstSlapDone = 25f;
    private const float FirstSetDone = 39.5f;
    private const float FirstEdictFrom = 45.8f;
    private const float FirstEdictDone = 50.75f;
    private const float SecondSlapRead = 46.83f + ReadsIn;
    private const float SecondSlapDone = 55.45f;
    private const float SecondSetDone = 73.15f;
    private const float SecondEdictDone = 79.75f;
    private const float ThirdSetDone = 107.45f;
    private const float FacesNorthWestFrom = 110.5f;
    private const float ThirdSlapRead = 114.81f + ReadsIn;
    private const float FirstConesDone = 119.2f;
    private const float ConesDone = 121.2f;
    private const float ThirdSlapDone = 123.45f;
    private const float LastTetherFrom = 130.6f;
    private const float LastLookRead = 132.26f + ReadsIn;
    private const float LastWait = 134.6f;
    private const float LastTetherDone = 137.85f;
    private const float FirstPuddlesDown = 147f;
    private const float SecondPuddlesDown = 149.8f;
    private const float FirstTowerWestDone = 152.4f;
    private const float FirstTowerEastDone = 153.7f;
    private const float KeepsMovingFrom = 157.95f;
    private const float StopsMoving = 162.8f;

    private const float SlapRing = 9.5f;
    private const float StretchRing = 6.8f;
    private const float StretchRingWithChaos = 6.3f;
    private const float StretchedBy = 68f * MathF.PI / 180f;
    private const float StepsAhead = 1.2f;
    private const float LeastAhead = 0.4f;
    private const float LeavesRoom = 1.5f;
    private const float ClearOfHoles = 0.6f;
    private const float EdictClearance = 3f;
    private const float LineClearance = 11f;
    private const float FloorEdge = 18.5f;
    private const float RunsRound = 12.5f;
    private const float TurnsPerSecond = 0.62f;

    private sealed record Set(float From, float Until, int Kefka, int[][] Lines, float[] Shots);

    private static readonly Set[] Sets =
    [
        new(26f, 32.35f, 0, [[4]], [32.27f]),
        new(32.35f, FirstSetDone, 0, [[4], [0]], [39.33f]),
        new(56.36f, SecondSetDone, 1, [[4, 5, 5], [0, 0, 1], [3, 3, 3]], [62.83f, 67.93f, 73.03f]),
        new(90.77f, ThirdSetDone, 2, [[5, 6, 6], [1, 1, 2], [7, 7, 7]], [97.12f, 102.22f, 107.32f]),
        new(124.33f, LastTetherFrom + 0.05f, 3, [[6], [2]], [130.6f]),
        new(LastTetherFrom + 0.05f, LastTetherDone, 3, [[2]], [137.67f]),
    ];

    private static readonly float[] KefkaSeenAt = [14.4f, 44.8f, 72.3f, 108.9f, 130.3f];
    private static readonly float[] SortsFromAt = [25.17f, 55.7f, 89.95f, 123.83f];

    private UmadP3ExdeathChaosState state = null!;
    private SimWorld world = null!;
    private Set? set;
    private readonly List<SimCharacter> holes = [];
    private int[] tetherOfLine = [];
    private (Vector2 At, float Facing)? cones;
    private (Vector2 Holder, Vector2 Others)? apart;
    private readonly Dictionary<PartyRole, float> leavesFrom = [];

    public void Run(UmadP3ExdeathChaosState s, SimWorld w, PhaseClock clock)
    {
        state = s;
        world = w;
        set = null;
        holes.Clear();
        cones = null;
        apart = null;
        leavesFrom.Clear();
        for (var i = 0; i < SortsFromAt.Length; i++)
        {
            var kefka = i;
            clock.Add(Fight.BlackHoleClock + SortsFromAt[i], () => Rolled.ScenarioObjects.TetherSortFrom = Rolled.KefkaPosition[kefka]);
        }
        clock.Add(Fight.BlackHoleClock + 113.43f, () => cones = (Chaos, state.Chaos?.Rotation ?? 0f));
        clock.Add(Fight.BlackHoleClock + KeepsMovingFrom, () =>
        {
            foreach (var seat in PerRole.All)
                if (world.Party.Get(seat) is { } member && Flat(member.Position) is var at && at.Length() > 3f)
                    leavesFrom[seat] = MathF.Atan2(at.X, at.Y);
        });
    }

    public void Look(float now)
    {
        if (Array.FindLast(Sets, one => now >= one.From && now < one.Until) is not { } playing)
        {
            set = null;
            return;
        }
        if (playing != set)
        {
            if (Tethers.Count != playing.Lines.Length || playing.Lines.Length == 1 && holes.Contains(Tethers[0].A!) && playing.From > LastTetherFrom) return;
            set = playing;
            holes.Clear();
            holes.AddRange(Tethers.Select(tether => tether.A!));
            tetherOfLine = Enumerable.Range(0, holes.Count).ToArray();
        }
        if (now < playing.Shots[0]) tetherOfLine = KeepWhatTheyStartWith(tetherOfLine, playing.Lines.Select(line => HeldBy(Slot(line[0]))).ToArray());
        if (playing.From > LastTetherFrom && apart is null && now >= KefkaSeenAt[4]) apart = PartsFor(Flat(holes[0].Position));
    }

    public Vector2 Want(PartyRole seat, float now) => now switch
    {
        < FirstSlapRead => Middle(seat, now),
        < FirstSlapDone => Slap(seat, 0, 0),
        < FirstSetDone => Tethered(seat, now),
        < FirstEdictFrom => Thunder(seat, state.Thunders[3], SecondHit(now, FirstThunderHits), Exdeath, Outer(now)),
        < FirstEdictDone => BehindChaos(now >= SecondSlapRead ? Slap(seat, 1, 1) : Shoulder(seat) * 3f),
        < SecondSlapDone => Slap(seat, 1, 1),
        < SecondSetDone => Tethered(seat, now),
        < SecondEdictDone => Clear(BesideTheLine() + Shoulder(seat)),
        < SecondThunderHits + SecondsApart + 0.2f => Thunder(seat, state.Thunders[4], SecondHit(now, SecondThunderHits), Exdeath, Outer(now)),
        < ThirdSetDone => Tethered(seat, now),
        < ThirdSlapRead => BeforeTheCones(seat, now),
        < ConesDone => Cones(seat, now),
        < ThirdSlapDone => Slap(seat, 2, 3),
        < LastLookRead => Tethered(seat, now),
        < LastTetherDone => LastLook(seat, now),
        < FirstPuddlesDown => FromKefka(4, Prepositions(seat)),
        < SecondPuddlesDown => FromKefka(4, Corners(seat)),
        < KeepsMovingFrom => FromKefka(4, StacksAndTowers(seat, now)),
        _ => RoundTheFloor(seat, now),
    };

    private UmadP3BlackHoleState Rolled => state.BlackHole;
    private IReadOnlyList<SimTether> Tethers => Rolled.ScenarioObjects.Tethers;
    private PartyRole ChaosTank => state.ExdeathTank;
    private PartyRole ExdeathTank => state.ChaosTank;
    private Vector2 Chaos => state.Chaos is { } it ? Flat(it.Position) : Vector2.Zero;
    private Vector2 Exdeath => state.Exdeath is { } it ? Flat(it.Position) : Vector2.Zero;

    private Vector2 FromKefka(int position, Vector2 spot) => Flat(Rolled.KefkaPosition[position].Apply(Lift(spot)));
    private PartyRole Slot(int slot) => Rolled.Roles[slot];

    private Vector2 Park(float now)
    {
        var seen = Array.FindLastIndex(KefkaSeenAt, at => now >= at);
        if (seen < 0) return (Exdeath.Length() > 2f ? Vector2.Normalize(Exdeath) : Vector2.UnitX) * 8.5f;
        return FromKefka(seen, now >= ThirdSetDone ? new(-1.6f, -1.6f) : new(-6f, -6.2f));
    }

    private Vector2 Outer(float now) => Vector2.Normalize(Exdeath.Length() > 2f ? Exdeath : Park(now));

    private Vector2 Clear(Vector2 spot) => world.Obstacles.ClampOutside(spot, ClearOfHoles);

    private Vector2 Middle(PartyRole seat, float now) => Clear(InTheMiddle(seat, now));

    private Vector2 InTheMiddle(PartyRole seat, float now)
    {
        if (seat == ChaosTank) return Holds(Chaos, Vector2.Zero, ChaosReach, Shoulder(seat) * 3f);
        if (seat != ExdeathTank) return Shoulder(seat) * 3f;
        if (InTetherReach(now)) return Vector2.Normalize(Park(now)) * 2.4f;
        var spot = Holds(Exdeath, Park(now), ExdeathReach, Park(now) * 0.6f, slack: 1.5f);
        return spot.Length() > RunsRound ? Vector2.Normalize(spot) * RunsRound : spot;
    }

    private static bool InTetherReach(float now) => Sets.Any(one => now >= one.From - 1f && now < one.Until);

    private Vector2 Slap(PartyRole seat, int slap, int kefka)
    {
        var left = Rolled.SlapAttacks[slap] == ActionId.SlapHappy_Left;
        if (left) return FromKefka(kefka, new(seat == ChaosTank ? 6.7f : SlapRing, 0f)) + Shoulder(seat);
        var out1 = seat == ChaosTank ? 6.7f : SlapRing;
        return FromKefka(kefka, seat.IsTank() ? new Vector2(-0.707f, -0.707f) * out1
            : seat.IsDps() ? new Vector2(-0.707f, 0.707f) * out1 : new(-out1, 0f)) + Shoulder(seat) * 0.6f;
    }

    private Vector2 BehindChaos(Vector2 wish)
    {
        var facing = Bearing(state.Chaos?.Rotation ?? 0f);
        var ahead = Vector2.Dot(wish - Chaos, facing);
        var spot = ahead > -EdictClearance ? wish - facing * (ahead + EdictClearance) : wish;
        return spot.Length() > FloorEdge ? Vector2.Normalize(spot) * FloorEdge : spot;
    }

    private Vector2 BesideTheLine()
    {
        var along = FromKefka(2, new(0f, 1f));
        var across = FromKefka(2, new(1f, 0f));
        var facing = Bearing(state.Chaos?.Rotation ?? 0f);
        var steep = Vector2.Dot(along, facing);
        var furthest = MathF.Sqrt(FloorEdge * FloorEdge - LineClearance * LineClearance);
        float Ahead(Vector2 at) => Vector2.Dot(at - Chaos, facing);

        Vector2 Side(float sign)
        {
            var edge = across * (sign * LineClearance);
            var ahead = Ahead(edge);
            if (ahead <= -EdictClearance || MathF.Abs(steep) < 0.1f) return edge;
            return edge + along * Math.Clamp((-EdictClearance - ahead) / steep, -furthest, furthest);
        }

        return new[] { Side(1f), Side(-1f) }.OrderBy(at => Ahead(at) < -1.5f ? 0 : 1).ThenBy(at => at.Length()).First();
    }

    private Vector2 Tethered(PartyRole seat, float now)
    {
        if (set is not { } playing) return Middle(seat, now);
        var hit = Math.Min(playing.Shots.Count(shot => now > shot + 0.1f), playing.Shots.Length - 1);
        for (var line = 0; line < playing.Lines.Length; line++)
        {
            var hole = holes[tetherOfLine[line]];
            if (Tethers.FirstOrDefault(tether => ReferenceEquals(tether.A, hole)) is not { B: { } holder }) continue;
            var carries = world.Party.Get(seat) == holder;
            if (Slot(playing.Lines[line][hit]) == seat) return carries ? Stretched(seat, hole) : AheadOf(holder, hole);
            if (carries && playing.Lines[line].Take(hit).Any(slot => Slot(slot) == seat)) return Stretched(seat, hole);
        }
        return Middle(seat, now);
    }

    private Vector2 Stretched(PartyRole seat, SimCharacter hole)
    {
        var from = Flat(hole.Position);
        var spot = StretchedSpot(seat, from);
        var line = Vector2.Normalize(spot - from);
        var crowded = PerRole.All.Any(other => other != seat && world.Party.Get(other) is { } member && member.IsAlive() && Vector2.Distance(Flat(member.Position), spot) < LeavesRoom);
        return Clear(crowded ? spot - line * (StepsAhead + LeavesRoom) : spot);
    }

    private Vector2 StretchedSpot(PartyRole seat, Vector2 hole)
        => Bearing(MathF.Atan2(hole.X, hole.Y) - StretchedBy) * (seat == ChaosTank ? StretchRingWithChaos : StretchRing);

    private Vector2 AheadOf(SimCharacter holder, SimCharacter hole)
    {
        var from = Flat(holder.Position);
        var to = Flat(hole.Position);
        var length = Vector2.Distance(from, to);
        return world.Obstacles.NearestClearOnSegment(from, to, StepsAhead / length, LeastAhead / length, 1f);
    }

    private Vector2 NextTo(PartyRole seat, Vector2 boss, float reach)
    {
        var off = world.Party.Get(seat) is { } tank ? Flat(tank.Position) - boss : Vector2.UnitX;
        return off.Length() <= reach ? boss + off : boss + Vector2.Normalize(off) * (reach - 0.5f);
    }

    private int? HeldBy(PartyRole seat)
    {
        var member = world.Party.Get(seat);
        var held = holes.FindIndex(hole => Tethers.Any(tether => ReferenceEquals(tether.A, hole) && ReferenceEquals(tether.B, member)));
        return held < 0 ? null : held;
    }

    private Vector2 BeforeTheCones(PartyRole seat, float now)
        => seat == ChaosTank && now >= FacesNorthWestFrom ? FromKefka(3, new(-3.4f, -3.4f)) : Middle(seat, now);

    private Vector2 Cones(PartyRole seat, float now)
    {
        var (at, facing) = cones ?? (Chaos, state.Chaos?.Rotation ?? 0f);
        var side = Rolled.SlapAttacks[2] == ActionId.SlapHappy_Left ? 1f : -1f;
        var seated = Shoulder(seat).X * 2f;
        return BetweenTheCones(at, facing, Rolled.ImplosionAttack == ActionId.LongitudinalImplosion, now < FirstConesDone ? 0 : 1,
            FromKefka(3, new(side * 8.5f, 0f)), 8.5f + seated);
    }

    private Vector2 LastLook(PartyRole seat, float now)
    {
        if (apart is not { } spots) return Tethered(seat, now);
        if (seat != Slot(2)) return set is not null && HeldBy(Slot(2)) is null && now < LastWait ? Middle(seat, now) : spots.Others + Shoulder(seat) * 2f;
        return set is not null && HeldBy(seat) is null ? Tethered(seat, now) : spots.Holder;
    }

    private (Vector2 Holder, Vector2 Others) PartsFor(Vector2 hole)
    {
        var carriedAt = StretchedSpot(Slot(2), hole);
        bool IsClear(Vector2 at, float by) => Vector2.Distance(world.Obstacles.ClampOutside(at, by), at) < 0.01f;
        var spots =
            from side in new[] { -1f, 1f }
            from down in new[] { 0f, 2f, -2f, 4f, -4f, 6f, -6f }
            let others = FromKefka(4, new(-side * 10.3f, down))
            where IsClear(others, 1.3f)
            from outBy in new[] { 10f, 11.5f, 13f }
            from along in Enumerable.Range(-6, 13).Select(step => step * 2f)
            let holder = FromKefka(4, new(side * outBy, along))
            where holder.Length() <= FloorEdge && IsClear(holder, 1f) && Vector2.Distance(holder, hole) > 5f
            orderby DistanceToBeam(hole, holder, others) >= 6f ? 0 : 1, Vector2.Dot(others, carriedAt) < 0f ? 0 : 1, holder.Length() + MathF.Abs(down)
            select (holder, others);
        return spots.First();
    }

    private static Vector2 Prepositions(PartyRole seat) => seat switch
    {
        MainTank => new(-1.1f, -8.8f),
        OffTank => new(1.1f, -8.8f),
        RegenHealer => new(-1f, -10.8f),
        ShieldHealer => new(1f, -10.8f),
        MeleeDpsA => new(-1.2f, 7.1f),
        MeleeDpsB => new(1.2f, 7.1f),
        PhysRangedDps => new(-1.1f, 9.6f),
        _ => new(1.1f, 9.6f),
    };

    protected virtual bool StompsWest(PartyRole seat) => seat.IsTank() || seat is MeleeDpsA or MeleeDpsB;
    protected virtual bool SecondOfPair(PartyRole seat) => seat is OffTank or ShieldHealer or MeleeDpsB or CasterDps;

    private float West(PartyRole seat) => StompsWest(seat) ? -1f : 1f;

    private Vector2 Corners(PartyRole seat)
        => new(West(seat) * (SecondOfPair(seat) ? 8f : 10f), (seat.IsDps() ? 1f : -1f) * (SecondOfPair(seat) ? 10f : 9f));

    private Vector2 StacksAndTowers(PartyRole seat, float now)
    {
        var stacksFirst = Rolled.StackTargets[0].IsDps() == seat.IsDps();
        var turned = now >= (StompsWest(seat) ? FirstTowerWestDone : FirstTowerEastDone);
        return stacksFirst != turned ? Shoulder(seat) : new Vector2(West(seat) * 10f, SecondOfPair(seat) ? 1.5f : -1.5f);
    }

    private Vector2 RoundTheFloor(PartyRole seat, float now)
    {
        if (now >= StopsMoving && seat == ChaosTank) return NextTo(seat, Chaos, ChaosReach);
        if (now >= StopsMoving && seat == ExdeathTank) return NextTo(seat, Exdeath, ExdeathReach);
        var from = leavesFrom.TryGetValue(seat, out var at) ? at : (int)seat * MathF.PI / 4f;
        return Bearing(from + (MathF.Min(now, StopsMoving) - KeepsMovingFrom) * TurnsPerSecond) * RunsRound;
    }
}
