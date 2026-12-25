using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amt.Darya;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// How a scripted human plays its seat against Darya: its pace, how late it reacts to what it sees and how far off its spots it
// stands, toward `AsideBearing`, where there is room for it. Parties lay the fight out in more than one way, so it may take another
// quarter at the first call, the other end at a march, another of the eight tiles at Aqua Spear and either side at Sea Shackles. It
// may also march from `Behind` the middle, step over to its tile from the one next to it at the last moment, wait for the bubbles
// by her with its Far Shore partner, `ByHer` from the north, and take the ring across from the one its side would have.
internal sealed record AmtDaryaHumanPlay(PartyRole Seat, AssHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    AmtDaryaCorner? Quarter = null, bool MarchesTheOtherWay = false, AmtDaryaTile? Tile = null, bool EndsInTheEast = false,
    float? Behind = null, bool StepsOverToItsTile = false, float? ByHer = null, bool TakesTheOtherRing = false);

// It plays the party finder strat from what a player sees, on spots of its own: the icons and where the animals stand, the arrows and
// the marks, the puddles, the rings and the bubbles. What they leave clear it works out for itself.
internal sealed class AmtDaryaHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;
    private const float MarchesFar = 18f;

    private readonly AmtDaryaHumanPlay play;
    private AmtDaryaState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;

    private AmtDaryaHuman(AmtDaryaHumanPlay play) => this.play = play;

    public static ScenarioRun Play(AmtDaryaHumanPlay play, int seed, Action<AmtDaryaStateOverrides>? pin = null, float? stopAt = null, Action<ScenarioProbe>? look = null)
    {
        var human = new AmtDaryaHuman(play);
        return ScenarioRun.Execute(typeof(AmtDaryaScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((AmtDaryaStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            StopAt = stopAt,
            WriteArtifactsOnFailure = false,
            Probe = look is null ? human.Tick : human.Tick + look,
        });
    }

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((AmtDaryaScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked || IsWhereAMarchLeftIt) return;
        Walk(me, Goal(), Facing(), delta);
    }

    private float Seen => clock.Now - play.Late;

    // From the march on, until what it was for has gone off.
    private bool IsWhereAMarchLeftIt => clock.Now > 90.4f && Seen < 94.7f || clock.Now > 166.1f && Seen < 170.75f;

    private Vector2 Goal() => Seen switch
    {
        < 30f => Aside(Quarter * 5f),
        < 62f => AtTheFirstCall(),
        < 84f => Aside(Quarter * 5f),
        < 94.7f => ToTheFreeCorner().Start,
        < 108.8f => Aside(Quarter * 4f),
        < 122.4f => BehindTheWalls(),
        < 155.5f => Aside(Quarter * 5f),
        < 170.75f => ToTheRing().Start,
        < 187f => OutOfTheBubble(),
        < 192.95f => play.StepsOverToItsTile ? Seen < 190.95f ? OnMyTile(4.5f, 17.5f) : OnMyTile(-6f, 17f) : OnMyTile(-8f, 16f),
        < 212.6f => OnMyTile(1f, 14.3f),
        < 224.4f => ClearOf(state.SecondCall, Seen < 217.65f ? 0 : Seen < 220.72f ? 1 : 2),
        < 233.85f => BaitsAndCrosses(),
        < 254.3f => OnMyTile(1f, 14.3f),
        < 266.93f => ClearOf(state.ThirdCall, Seen < 257.62f ? 0 : Seen < 260.72f ? 1 : Seen < 263.8f ? 2 : 3),
        < 273.4f => OutOfTheLastCones(),
        < 284.1f => Aside(MyWay * 4.6f),
        _ => WithMyShackle(),
    };

    private float? Facing() => Seen switch
    {
        > 84f and < 91f when clock.Now < 90.6f => Bearing(ToTheFreeCorner().End) - TurnOf(state.FirstOrder.Arrows[play.Seat]),
        > 155.5f and < 167f when clock.Now < 166.4f => Bearing(ToTheRing().End) - TurnOf(state.SecondOrder.Arrows[play.Seat]),
        _ => null,
    };

    private static float TurnOf(AmtDaryaArrow arrow) => arrow switch
    {
        AmtDaryaArrow.Forward => 0f,
        AmtDaryaArrow.Back => MathF.PI,
        AmtDaryaArrow.Left => MathF.PI / 2f,
        _ => -MathF.PI / 2f,
    };

    // ---- the first call

    private Vector2 Quarter => play.Quarter is { } other ? Of(other) : play.Seat switch
    {
        MainTank => new(-1f, -1f),
        PhysRangedDps => new(1f, -1f),
        RegenHealer => new(-1f, 1f),
        _ => new(1f, 1f),
    };

    private static Vector2 Of(AmtDaryaCorner corner) => corner switch
    {
        AmtDaryaCorner.NorthWest => new(-1f, -1f),
        AmtDaryaCorner.NorthEast => new(1f, -1f),
        AmtDaryaCorner.SouthEast => new(1f, 1f),
        _ => new(-1f, 1f),
    };

    private Vector2 AtTheFirstCall()
    {
        if (Seen < 40f) return Aside(Quarter * 10f);
        if (Seen < 53.05f) return Aside(ClearInMyQuarter(state.FirstCall[Seen < 43.65f ? 0 : Seen < 46.85f ? 1 : Seen < 49.87f ? 2 : 3]));

        // The cones take two quarters across from each other, so a step over either axis is out of the second pair.
        var firstTakesMine = Quarter.X * Quarter.Y < 0f == (state.FirstCones == AmtDaryaDiagonal.NorthEastSouthWest);
        var stands = new Vector2(firstTakesMine ? -Quarter.X : Quarter.X, Quarter.Y);
        return Aside(new(stands.X * (Seen < 58.12f ? 1.8f : -1.8f), stands.Y * 6f));
    }

    private Vector2 ClearInMyQuarter(AmtDaryaWave wave)
    {
        if (!wave.IsLanes)
            return Quarter * (wave.Stands[0].Wall is AmtDaryaWall.East or AmtDaryaWall.West ? new Vector2(9f, 18.4f) : new Vector2(18.4f, 9f));
        var columns = wave.Stands.Where(stand => stand.Wall is AmtDaryaWall.North or AmtDaryaWall.South);
        var rows = wave.Stands.Where(stand => stand.Wall is AmtDaryaWall.East or AmtDaryaWall.West);
        return Quarter * new Vector2(HasTheInnerLane(columns, Quarter.X) ? 16.6f : 9.4f, HasTheInnerLane(rows, Quarter.Y) ? 16.6f : 9.4f);
    }

    private static bool HasTheInnerLane(IEnumerable<AmtDaryaStand> lanes, float side) => lanes.Any(lane => lane.Along == (int)side);

    // ---- the marches

    // Tank and ranged march together, healer and melee too, unless that puts both Tidalspouts on one pair.
    private static bool IsInTheTanksPair(PartyRole seat, AmtDaryaOrder order)
    {
        var isUsual = order.Marked.Contains(MainTank) != order.Marked.Contains(PhysRangedDps);
        return seat == MainTank || seat == (isUsual ? PhysRangedDps : MeleeDpsA);
    }

    // The tank's pair has the first free corner clockwise from the way she looks.
    private (Vector2 Start, Vector2 End) ToTheFreeCorner()
    {
        var free = Enum.GetValues<AmtDaryaCorner>().Select(Of).Where(corner => !state.Puddles.Any(puddle => Vector2.Distance(puddle, corner * 12f) < 1f))
            .OrderBy(corner => ClockwiseFrom(state.LooksTo, corner)).ToList();
        var end = free[IsInTheTanksPair(play.Seat, state.FirstOrder) != play.MarchesTheOtherWay ? 0 : 1] * 16f;
        return Marching(end);
    }

    private static float ClockwiseFrom(AmtDaryaWall looks, Vector2 corner)
    {
        var from = looks switch { AmtDaryaWall.North => MathF.PI, AmtDaryaWall.East => MathF.PI / 2f, AmtDaryaWall.South => 0f, _ => -MathF.PI / 2f };
        return ((from - Bearing(corner)) % MathF.Tau + MathF.Tau) % MathF.Tau;
    }

    private (Vector2 Start, Vector2 End) Marching(Vector2 end) =>
        (play.Behind is { } behind ? Vector2.Normalize(end) * -behind : Aside(end - Vector2.Normalize(end) * MarchesFar), end);

    // Looking at the bubble that is still whole, the tank's pair has the right-hand ring.
    private float MySide => IsInTheTanksPair(play.Seat, state.SecondOrder) != play.MarchesTheOtherWay ? 1f : -1f;

    private Vector2 Whole => -Way(state.CrackedBubble);

    private Vector2 WithTheWholeOne(float toMySide, float towardIt) => new Vector2(-Whole.Y, Whole.X) * MySide * toMySide + Whole * towardIt;

    private bool FirstConesAreAlongTheBubbles => state.TreasuresCones == AmtDaryaAxis.NorthSouth == (Whole.X == 0f);

    // Which cones come first shows only as they start.
    private (Vector2 Start, Vector2 End) ToTheRing() => Marching(Seen < 160.3f ? new(0f, MarchesFar) :
        Seen < 164.65f ? WithTheWholeOne(12f, 12f) : FirstConesAreAlongTheBubbles ? WithTheWholeOne(13.6f, 10.8f) : WithTheWholeOne(10.8f, 13.6f));

    private Vector2 OutOfTheBubble() => Seen switch
    {
        < 173.75f => Aside(FirstConesAreAlongTheBubbles ? WithTheWholeOne(3.2f, 7.2f) : WithTheWholeOne(7.2f, 3.2f), 0.7f),
        < 177.2f => Aside(WithTheWholeOne(3f, -8.6f)),
        _ => Aside(MyWay * 4f),
    };

    // ---- Ceaseless Current: healer, tank, melee and ranged on the diagonal from where the walls start

    private Vector2 BehindTheWalls()
    {
        var spot = play.Seat switch
        {
            RegenHealer => Seen < 113.85f ? new Vector2(-10f, -10f) : Seen < 118f ? new(-14.2f, -17.2f) : new(-17.2f, -14.2f),
            MainTank => Seen < 113.85f ? new(-2f, -2f) : Seen < 115.95f ? new(-1.8f, -3f) : Seen < 118f ? new(-5.6f, -8.6f) : new(-8.6f, -5.6f),
            MeleeDpsA => Seen < 113.85f ? new(5.8f, 5.8f) : Seen < 118f ? new(5.6f, 8.4f) : new(2.8f, 0.4f),
            _ => Seen < 113.85f ? new(13.9f, 13.9f) : Seen < 118f ? new(13.8f, 16.8f) : Seen < 120.05f ? new(15.6f, 13.2f) : new(9.8f, 7.2f),
        };
        if (state.WallsCones == AmtDaryaAxis.NorthSouth) spot = new(spot.Y, spot.X);
        return Aside(spot * -Of(state.WallsStartAt), 0.4f);
    }

    // ---- Aqua Spear and the calls after it, on the three tiles beside its own that stay clear

    private AmtDaryaTile MyTile => play.Tile ?? play.Seat switch
    {
        MainTank => new(-1, -2),
        PhysRangedDps => new(2, -1),
        RegenHealer => new(-1, 2),
        _ => new(-2, 1),
    };

    private Vector2 MyWay => Math.Abs(MyTile.East) == 2 ? new(Math.Sign(MyTile.East), 0f) : new(0f, Math.Sign(MyTile.South));

    // `aside` runs away from its own tile, along the wall; `outward` from the middle to the wall.
    private Vector2 OnMyTile(float aside, float outward)
    {
        var away = Math.Abs(MyTile.East) == 2 ? new Vector2(0f, -Math.Sign(MyTile.South)) : new Vector2(-Math.Sign(MyTile.East), 0f);
        return Aside(MyWay * outward + away * aside, 0.6f);
    }

    private Vector2 ClearOf(IReadOnlyList<AmtDaryaWave> call, int wave) => LanesOf(call[wave]) switch
    {
        2 => OnMyTile(0.4f, 9.6f),
        1 => OnMyTile(1f, 14.6f),
        _ => wave == 3 ? OnMyTile(5.4f, 13.8f) : OnMyTile(6f, 15.4f),
    };

    private static int LanesOf(AmtDaryaWave wave) => wave.Stands.Max(stand => Math.Abs(stand.Along));

    private bool CrossesByHer => play.Seat is MainTank or MeleeDpsA;

    // Three circles, each where it stands as it comes, and then a row and a column of its own for the cross.
    private Vector2 BaitsAndCrosses()
    {
        var bait = Seen < 226.75f ? 0 : Seen < (LanesOf(state.SecondCall[3]) == 1 ? 229.2f : 228.75f) ? 1 : Seen < 230.76f ? 2 : 3;
        (float Aside, float Outward)[] baits = (LanesOf(state.SecondCall[3]), CrossesByHer) switch
        {
            (2, true) => [(0.4f, 9.6f), (0.4f, 18.4f), (5.4f, 14.8f), (-0.6f, 8f)],
            (2, false) => [(0.4f, 9.6f), (-2f, 18.2f), (2.8f, 15.4f), (9f, 17f)],
            (1, true) => [(1f, 14.6f), (7.8f, 16.2f), (2f, 17.8f), (0f, 8.2f)],
            (1, false) => [(1f, 14.6f), (9.4f, 17.6f), (1.2f, 17.8f), (7f, 13.4f)],
            (_, true) => [(8.2f, 16.6f), (0f, 18.2f), (2.2f, 13.4f), (-0.8f, 7.7f)],
            _ => [(8.2f, 16.6f), (0f, 18f), (0.6f, 12.8f), (9f, 16f)],
        };
        return OnMyTile(baits[bait].Aside, baits[bait].Outward);
    }

    // Each quarter of the room is one cone's, and the inner of its tiles lies in two of them.
    private Vector2 OutOfTheLastCones()
    {
        if (LanesOf(state.ThirdCall[3]) == 0 && Seen < 267.4f) return OnMyTile(2.4f, 14.3f);
        var stands = MyWay * 7.4f + new Vector2(MathF.Abs(MyWay.Y), MathF.Abs(MyWay.X)) * 1.9f;
        var isInTheFirst = stands.X * stands.Y < 0f == (state.LastCones == AmtDaryaDiagonal.NorthEastSouthWest);
        var goesAcross = isInTheFirst == Seen < 269.75f;
        return Aside(goesAcross ? stands - new Vector2(MathF.Abs(MyWay.Y), MathF.Abs(MyWay.X)) * 3.8f : stands, 0.6f);
    }

    // ---- Sea Shackles, with the first two bubbles' side at its back as it goes for the ring

    private Vector2 WithMyShackle()
    {
        var side = play.EndsInTheEast ? 1f : -1f;
        var last = -Way(state.FirstBubbles);
        var goesRound = last.X != 0f;
        if (play.ByHer is { } bearing && Seen < (goesRound ? 296.45f : 295.55f)) return Turned(new(0f, -3.4f), bearing * MathF.PI / 180f);
        if (Seen < 295.55f) return Aside(new(side * 8.5f, 0f), 0.6f);
        if (play.TakesTheOtherRing) side = -side;
        var mine = goesRound ? new Vector2(0f, side) : new Vector2(side, 0f);
        Vector2 At(float toMySide, float towardTheLast) => Aside(mine * toMySide + last * towardTheLast, 0.4f);
        if (goesRound && Seen < 297.55f) return At(9.5f, 0f);
        return Seen switch
        {
            < 299.43f => At(6.5f, -4f),
            < 301.43f => At(7.5f, 2.6f),
            < 303.43f => At(10f, 9.6f),
            < 306.16f => At(15.7f, 15.7f),
            _ => At(15.2f, -11.4f),
        };
    }

    private static Vector2 Way(AmtDaryaWall wall) => wall switch
    {
        AmtDaryaWall.North => new(0f, -1f),
        AmtDaryaWall.East => new(1f, 0f),
        AmtDaryaWall.South => new(0f, 1f),
        _ => new(-1f, 0f),
    };

    // ---- walking

    private void Walk(SimCharacter me, Vector2 to, float? facing, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        ((FakeLocalPlayerInput)Natives.PlayerInput).MovementInputActive = far >= 0.01f;
        if (far < 0.01f)
        {
            if (facing is { } way) me.SetPosition(new Placement(me.Position, way));
            return;
        }
        var speed = play.Pace == AssHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot, float atMost = 1f) =>
        spot + Turned(new(0f, -1f), play.AsideBearing * MathF.PI / 180f) * MathF.Min(play.Aside, atMost);

    private static Vector2 Turned(Vector2 way, float by) => new(way.X * MathF.Cos(by) + way.Y * MathF.Sin(by), way.Y * MathF.Cos(by) - way.X * MathF.Sin(by));

    private static float Bearing(Vector2 way) => MathF.Atan2(way.X, way.Y);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
