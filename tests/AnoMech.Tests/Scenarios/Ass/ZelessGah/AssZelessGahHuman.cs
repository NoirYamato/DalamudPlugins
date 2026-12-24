using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ass.ZelessGah;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Ass.ZelessGah.AssZelessGahConstants;

namespace AnoMech.Tests;

// How a scripted human plays its seat against Zeless Gah: its pace, how late it reacts to what it sees and how far off its
// spots it stands, toward `AsideBearing`, where the wires and the shared spots leave room for it.
internal sealed record AssZelessGahHumanPlay(PartyRole Seat, AssHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f);

// It plays the party finder strat from what a player sees, on spots of its own: it reads the arrows, the fonts and the cones off
// the floor and lines up at the beacons with whoever it is paired with.
internal sealed class AssZelessGahHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;
    private const float Clear = 1.5f;
    private const float SeesACutAfter = 0.2f;

    private readonly AssZelessGahHumanPlay play;
    private AssZelessGahState state = null!;
    private PhaseClock clock = null!;
    private ScenarioProbe probe = null!;
    private float lastTick;
    private int cuts;
    private float cutAt = float.NegativeInfinity;
    private Vector2? leftFrom;

    private AssZelessGahHuman(AssZelessGahHumanPlay play) => this.play = play;

    public static ScenarioRun Play(AssZelessGahHumanPlay play, int seed, Action<AssZelessGahStateOverrides>? pin = null)
        => ScenarioRun.Execute(typeof(AssZelessGahScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((AssZelessGahStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            Probe = new AssZelessGahHuman(play).Tick,
        });

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        probe = p;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((AssZelessGahScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (state.FirstWires.Concat(state.LastWires).Count(wire => wire.IsCut) is var now && now != cuts) (cuts, cutAt) = (now, clock.Now);
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(me), delta);
    }

    private Vector2 Him => Flat(state.ZelessGah!.Position);

    private Vector2 Where(PartyRole role) => probe.Member(role) is { } member ? Flat(member.Position) : Vector2.Zero;

    private bool IsTheTank => play.Seat == MainTank;

    private Vector2 Goal(SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        var at = Flat(me.Position);
        if (seen < 0.3f && state.StartsAt == 0f) return at;
        return seen switch
        {
            < 5f when IsTheTank => new(0f, 6f),
            < 36.0f => Aside(Loose),
            < 49.2f => ClearOfTheBalls(at),
            < 60.2f => LinedUp(at, state.FirstStrikes),
            < 63.9f => ToTheMiddle,
            < 68.8f => OutOfTheFracture,
            < 84.2f => Aside(Loose),
            < 119.9f => AtTheFirstWires(me, at, seen),
            < 159.0f => Aside(Loose),
            < 169.6f => Aside(TheEndThatTakesMe),
            < 176.0f => Aside(MyBait),
            < 182.6f => Aside(MySecondBait),
            < 185.5f => Aside(Loose),
            < 190.4f => OutOfTheFracture,
            < 211.0f => Aside(Loose),
            < 223.9f => Aside(InMyTile, atMost: 0.7f),
            < 235.0f => LinedUp(at, state.LastStrikes),
            < 238.6f => ToTheMiddle,
            < 262.0f => Aside(Loose),
            _ when state.PlaysTheLastWires => AtTheLastWires(me, at, seen),
            < 292.2f => Aside(Quarter * new Vector2(9f, 9.2f)),
            _ => Quarter * new Vector2(14f, 15f),
        };
    }

    private Vector2 Loose => play.Seat switch
    {
        MainTank => new(0f, -9.2f),
        MeleeDpsA => new(2f, 6f),
        RegenHealer => new(-4f, 10f),
        _ => new(4f, 11f),
    };

    private Vector2 Quarter => new(play.Seat is MainTank or RegenHealer ? -1f : 1f, play.Seat is MainTank or MeleeDpsA ? -1f : 1f);

    private Vector2 OutOfTheFracture => IsTheTank ? Him + Toward(Him, Where(MainTank)) * 9.2f : OnTheFloor(Him - Toward(Him, Where(MainTank)) * 6.5f);

    private Vector2 ToTheMiddle
    {
        get
        {
            leftFrom ??= Him;
            if (clock.Now > 100f && clock.Now < 234f) leftFrom = null;
            var from = leftFrom is { } spot && spot.Length() >= 1f ? Vector2.Normalize(spot) : Vector2.UnitY;
            return from * (IsTheTank ? -9.2f : 6.5f);
        }
    }

    // ---- the portals

    private static Vector2 TurnsTo(AssPortal portal)
    {
        var end = new Vector2(MathF.Sin(portal.Faces), MathF.Cos(portal.Faces)) * 10f;
        return portal.Pivot + (portal.Clockwise ? new Vector2(-end.Y, end.X) : new Vector2(end.Y, -end.X));
    }

    private const float BallsReach = 12f;

    // Away from the ball that goes to one side of its half; a DPS by the far wall, tank and healer further in.
    private Vector2 ClearOfTheBalls(Vector2 at)
    {
        var balls = state.BallPortals.Select(TurnsTo).ToList();
        var half = Quarter.Y;
        var beside = half > 0f ? balls[0] : balls[2];
        var across = half > 0f ? balls[1] : balls[3];
        var away = -MathF.Sign(beside.X);
        var wish = play.Seat is MeleeDpsA or PhysRangedDps ? new Vector2(away * 14f, half * 11f)
            : MathF.Abs(across.Y) < 5f ? new Vector2(away * 3f, half * 13f) : new Vector2(away * 9f, 0f);
        return Dodge(at, Aside(wish), reach: 4f, spot => balls.Min(ball => Vector2.Distance(spot, ball) - BallsReach));
    }

    private Vector2 TheEndThatTakesMe
    {
        get
        {
            var portal = state.OwnPortals[play.Seat];
            var half = portal is AssOwnPortal.OuterNorth or AssOwnPortal.InnerNorth ? -1f : 1f;
            var (inner, outer) = state.FloorPortals.Select(one => (To: TurnsTo(one.Portal), From: one.Portal.Pivot))
                .Single(one => one.From.Y * half > 0f && MathF.Abs(one.To.Y) < 10f);
            return portal is AssOwnPortal.OuterNorth or AssOwnPortal.OuterSouth ? outer : inner;
        }
    }

    // One of a half straight out and one to the side, wide enough that the cone at it passes the other half by.
    private Vector2 MyBait => state.OwnPortals[play.Seat] switch
    {
        AssOwnPortal.OuterNorth => new(-8f, -7f),
        AssOwnPortal.InnerNorth => new(0f, -17f),
        AssOwnPortal.InnerSouth => new(0f, 17f),
        _ => new(8f, 7f),
    };

    private Vector2 MySecondBait => state.OwnPortals[play.Seat] switch
    {
        AssOwnPortal.OuterNorth => new(0f, -17f),
        AssOwnPortal.InnerNorth => new(-7f, -8f),
        AssOwnPortal.InnerSouth => new(7f, 8f),
        _ => new(0f, 17f),
    };

    private Vector2 InMyTile
    {
        get
        {
            var fonts = state.FontPortals.Select(TurnsTo).ToList();
            var rows = new[] { -15f, -5f, 5f, 15f }.Where(row => MathF.Abs(row - fonts[0].Y) > 5f && MathF.Abs(row - fonts[1].Y) > 5f).ToList();
            var columns = new[] { -10f, 0f, 10f }.Where(column => MathF.Abs(column - fonts[2].X) > 5f).ToList();
            return new Vector2(columns[Quarter.X < 0f ? 0 : 1], rows[Quarter.Y < 0f ? 0 : 1]) + Quarter * 3.7f;
        }
    }

    // ---- the beacons

    // In front of its partner when the partner was jumped on, behind when it was itself.
    private Vector2 LinedUp(Vector2 at, IReadOnlyList<PartyRole> struck)
    {
        var supports = new[] { MainTank, RegenHealer };
        var dps = new[] { MeleeDpsA, PhysRangedDps };
        var mine = supports.Contains(play.Seat) ? supports : dps;
        var others = supports.Contains(play.Seat) ? dps : supports;
        // Tank with melee and healer with ranged, but where he jumped on both of a pair.
        var bothOfAPair = supports.Zip(dps).Any(pair => struck.Contains(pair.First) && struck.Contains(pair.Second));
        var partner = bothOfAPair ? mine.Single(role => role != play.Seat) : others[Array.IndexOf(mine, play.Seat)];
        var way = Toward(Him, Where(partner));
        return OnTheFloor(Him + way * (struck.Contains(play.Seat) ? 11.5f : 8f), by: 14.5f, along: 19.5f);
    }

    // ---- the wires

    private bool HasSeenTheCut => clock.Now - cutAt >= SeesACutAfter + play.Late;

    private bool IsMyTurn(IReadOnlyList<AssWire> wires, AssWireColour colour, AssNumber number, SimCharacter me) =>
        wires.Where(wire => wire.Colour == colour && !wire.IsCut).MinBy(wire => wire.Number)?.Number == number
        && HasSeenTheCut && !me.HasStatus(StatusId.MagicVulnerabilityUp);

    private static bool IsAllCut(IReadOnlyList<AssWire> wires, AssWireColour colour) => wires.All(wire => wire.Colour != colour || wire.IsCut);

    private const float FirstConesLand = 106.98f, SecondConesLand = 108.98f, SecondFontsFire = 117.84f;

    private Vector2 AtTheFirstWires(SimCharacter me, Vector2 at, float seen)
    {
        var number = state.FirstNumbers[play.Seat];
        var mine = state.FirstWires.Single(wire => wire.Colour == AssWireColour.Orange && wire.Number == number).At;
        var corner = mine > 0f ? new Vector2(1f, -1f) : new Vector2(-1f, 1f);
        var off = MathF.Abs(mine) > 2f ? 4.7f : 6.3f;
        var orangeFirst = state.FirstFonts == AssFontSide.North;
        var first = orangeFirst ? AssWireColour.Orange : AssWireColour.Blue;
        var (column, row) = (state.SafeColumn, state.SafeRow);

        if (!IsAllCut(state.FirstWires, first))
        {
            var waits = corner * (orangeFirst ? new Vector2(off, off + 1.5f) : new Vector2(off + 1.5f, off));
            if (seen < 95.2f || !IsMyTurn(state.FirstWires, first, number, me)) return waits;
            return orangeFirst ? waits with { X = mine } : waits with { Y = -mine };
        }
        if (seen < SecondConesLand + 0.05f)
        {
            var shadow = seen < FirstConesLand + 0.05f ? state.ShadowsTurnBy[0] : state.ShadowsTurnBy[0] + MathF.PI / 6f;
            var wish = orangeFirst ? new Vector2(column, corner.Y * (off + 3f)) : new Vector2(corner.X * (off + 3f), row);
            return Dodge(at, wish, reach: 5f, spot => MathF.Min(MathF.Min(
                orangeFirst ? 5f - MathF.Abs(spot.X - column) : 5f - MathF.Abs(spot.Y - row),
                orangeFirst ? spot.Y * corner.Y - 3f : spot.X * corner.X - 3f),
                seen < 102f ? 99f : FromTheCones(spot, shadow)));
        }
        if (!state.FirstWires.All(wire => wire.IsCut))
        {
            var waits = orangeFirst ? new Vector2(column, corner.Y * off) : new Vector2(corner.X * off, row);
            if (!IsMyTurn(state.FirstWires, orangeFirst ? AssWireColour.Blue : AssWireColour.Orange, number, me)) return waits;
            return orangeFirst ? waits with { Y = -mine } : waits with { X = mine };
        }
        var tanksWay = state.FirstWires.Single(wire => wire.Colour == AssWireColour.Orange && wire.Number == state.FirstNumbers[MainTank]).At > 0f ? 1f : -1f;
        return orangeFirst
            ? new(tanksWay * (IsTheTank ? 12f : -5f), row)
            : new(column, tanksWay * (IsTheTank ? -11f : 8f));
    }

    // Everything turned so that the first rod stands at +X and the third at +Y: the wires 1 to 4 of the first axis are then at
    // X = 3, 5, -3 and -5, the second axis' at Y.
    private Vector2 AtTheLastWires(SimCharacter me, Vector2 at, float seen)
    {
        var number = state.LastNumbers[play.Seat];
        var (towardFirst, towardThird) = (Vector2.Normalize(state.LastRods[0]), Vector2.Normalize(state.LastRods[2]));
        var firstAxis = towardFirst.X != 0f ? AssWireColour.Orange : AssWireColour.Blue;
        var secondAxis = towardFirst.X != 0f ? AssWireColour.Blue : AssWireColour.Orange;
        var isInner = number is AssNumber.First or AssNumber.Third;
        var side = isInner ? -1.1f : 1.1f;
        var spot = number <= AssNumber.Second ? OneOrTwo() : ThreeOrFour();
        return spot ?? (seen < 317.6f && seen >= 312.3f ? OutOfTheFracture : Aside(Loose));

        Vector2 On(float x, float y) => towardFirst * x + towardThird * y;
        bool IsCut(AssWireColour axis, AssNumber which) => state.LastWires.Single(wire => wire.Colour == axis && wire.Number == which).IsCut;

        Vector2? OneOrTwo() => seen switch
        {
            < 268.5f => null,
            < 279.3f => On(1.2f, side),
            < 290.4f when !IsCut(firstAxis, number) => IsMyTurn(state.LastWires, firstAxis, number, me) && (isInner || seen > 280.5f) ? On(isInner ? 3f : 5f, side) : On(1.2f, side),
            < 290.4f when !IsCut(firstAxis, AssNumber.Fourth) => On(1.2f, side),
            < 290.4f => On(-9.3f, side * 2f),
            < 292.2f => On(-12f, side * 2f),
            < 295.4f => On(-1.2f, side),
            _ when !IsCut(secondAxis, number) => IsMyTurn(state.LastWires, secondAxis, number, me) ? On(side, isInner ? 3f : 5f) : On(side, -1.2f),
            _ when !IsAllCut(state.LastWires, secondAxis) => On(side, -1.2f),
            _ => AfterTheCuts(On(side * 4f, -9f)),
        };

        Vector2? ThreeOrFour() => seen switch
        {
            < 268.5f => null,
            < 280.5f => On(9.3f, side * 2f),
            < 292.2f when !IsCut(firstAxis, AssNumber.Second) || !IsCut(firstAxis, number) && me.HasStatus(StatusId.MagicVulnerabilityUp) => On(9.3f, side * 2f),
            < 292.2f when !IsCut(firstAxis, number) => IsMyTurn(state.LastWires, firstAxis, number, me) ? On(isInner ? -3f : -5f, side) : On(-1.2f, side),
            < 292.2f when !IsCut(firstAxis, AssNumber.Fourth) => On(-1.2f, side),
            < 292.2f => On(12f, side * 2f),
            < 295.4f => On(1.2f, side),
            < 300.4f when !IsCut(secondAxis, AssNumber.Second) => On(1.2f, side),
            < 300.4f => On(side * 4.5f, 9.3f),
            _ when !IsCut(secondAxis, number) => IsMyTurn(state.LastWires, secondAxis, number, me) ? On(side, isInner ? -3f : -5f) : On(side, 0f),
            _ when !IsAllCut(state.LastWires, secondAxis) => On(side, 0f),
            _ => AfterTheCuts(On(side * 4f, 8.5f)),
        };

        Vector2? AfterTheCuts(Vector2 lastSpot)
        {
            if (seen < 307.15f) return Dodge(at, at, reach: 5f, place => FromTheCones(place, state.ShadowsTurnBy[1] + (seen < 305.15f ? 0f : MathF.PI / 6f)));
            return seen < 310.5f ? lastSpot : null;
        }
    }

    // How far a spot is from the six cones that come from the middle, the first of them `turned` from the south.
    private static float FromTheCones(Vector2 spot, float turned)
    {
        const float apart = MathF.PI / 3f, halfACone = MathF.PI / 12f;
        var off = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(spot.X, spot.Y) - turned, apart)) - halfACone;
        return spot.Length() * MathF.Sin(off);
    }

    private const float LooksEvery = 0.1f;
    private float lookedAt = float.NegativeInfinity;
    private Vector2 goes;

    // Nearest to where it stands and to `there`, among the places near it with room to spare, or with the most room there is.
    private Vector2 Dodge(Vector2 at, Vector2 there, float reach, Func<Vector2, float> room)
    {
        if (clock.Now - lookedAt < LooksEvery) return goes;
        lookedAt = clock.Now;
        var places = new List<(Vector2 Spot, float Room)>();
        for (var x = -reach; x <= reach; x += 0.5f)
            for (var z = -reach; z <= reach; z += 0.5f)
                if (there + new Vector2(x, z) is var spot && MathF.Abs(spot.X) < 14.5f && MathF.Abs(spot.Y) < 19.5f) places.Add((spot, room(spot)));
        var enough = MathF.Min(Clear, places.Max(place => place.Room) - 0.1f);
        return goes = places.Where(place => place.Room >= enough).MinBy(place => Vector2.Distance(place.Spot, at) * 0.5f + Vector2.Distance(place.Spot, there)).Spot;
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        ((FakeLocalPlayerInput)Natives.PlayerInput).MovementInputActive = far >= 0.01f;
        if (far < 0.01f) return;
        var speed = play.Pace == AssHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot, float atMost = 1f)
    {
        var bearing = play.AsideBearing * MathF.PI / 180f;
        return OnTheFloor(spot + new Vector2(MathF.Sin(bearing), -MathF.Cos(bearing)) * MathF.Min(play.Aside, atMost));
    }

    private static Vector2 OnTheFloor(Vector2 spot, float by = 14.5f, float along = 19.5f) => Vector2.Clamp(spot, new(-by, -along), new(by, along));

    private static Vector2 Toward(Vector2 from, Vector2 to) => Vector2.Distance(from, to) < 0.1f ? Vector2.UnitY : Vector2.Normalize(to - from);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
