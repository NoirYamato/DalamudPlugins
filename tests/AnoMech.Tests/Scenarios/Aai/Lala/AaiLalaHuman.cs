using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Aai.Lala;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// Which of the four tiles at Symmetric Surge a human goes to: its strat's, its partner's or one of the other pair's two.
public enum AaiLalaTaken { Own, Partners, OtherHalf, AcrossFromOwn }

// How a scripted human plays its seat against Lala: the strat it plays, its pace, how late it reacts to what it sees, how far off its
// spots it stands, toward `AsideBearing`, where there is room for it, and how many degrees off it turns its unseen side. At Planar
// Tactics it may play the routes mirrored over the gap's diagonal; at Symmetric Surge it stands so far off its tile's middle toward
// its strat's spot (none, or the other way), and may drop its circle on the other side of the next one.
internal sealed record AaiLalaHumanPlay(PartyRole Seat, int Strat, AssHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    float TurnsOff = 0f, bool TakesTheOtherTwo = false, AaiLalaTaken Tile = AaiLalaTaken.Own, bool Mirrored = false, float OffItsTilesMiddle = 1.6f,
    bool SpreadsOnTheOtherSide = false)
{
    public bool IsEu => Strat == 0;
}

// It plays the party finder strats from what a player sees, on spots of its own: the signs, the arrows, the orbs and the cubes. What
// they leave clear, and which way to face, it works out for itself.
internal sealed class AaiLalaHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;
    private const float Quarter = MathF.PI / 2f;
    private const float MarchStarts = 102.4f, MarchEnds = 108.5f;

    private readonly AaiLalaHumanPlay play;
    private AaiLalaState state = null!;
    private PhaseClock clock = null!;
    private ScenarioProbe probe = null!;
    private float lastTick;
    private List<Vector2>? circles;

    // The circles stay where they dropped, so the clear spot is looked for again only when the row or the side asked for changes.
    private ((int, float, int) Asked, Vector2 Spot)? clearSpot;

    private AaiLalaHuman(AaiLalaHumanPlay play) => this.play = play;

    public static ScenarioRun Play(AaiLalaHumanPlay play, int seed, Action<AaiLalaStateOverrides>? pin = null, float? stopAt = null, Action<ScenarioProbe>? look = null)
    {
        var human = new AaiLalaHuman(play);
        return ScenarioRun.Execute(typeof(AaiLalaScenario), play.Strat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((AaiLalaStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            StopAt = stopAt,
            Probe = look is null ? human.Tick : human.Tick + look,
        });
    }

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        probe = p;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((AaiLalaScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (clock.Now is > CirclesDrop and < CirclesDrop + 1f) circles ??= PartySeats.Light.Roles.Select(Where).ToList();
        if (delta <= 0f || me.MovementLocked || clock.Now is > MarchStarts and < MarchEnds) return;
        var at = Flat(me.Position);
        Walk(me, Goal(at), Facing(at), delta);
    }

    private Vector2 Where(PartyRole role) => probe.Member(role) is { } member ? Flat(member.Position) : Vector2.Zero;

    private Vector2 Goal(Vector2 at)
    {
        var seen = clock.Now - play.Late;
        if (seen < 0.3f && state.StartsAt == 0f) return at;
        return seen switch
        {
            < 5f when play.Seat == MainTank => new(0f, 5.5f),
            < 20.3f => Aside(Loose),
            < 26.3f => InTheOpenQuarter(state.Blights[0]),
            < 35.7f => Aside(Loose),
            < 47.1f => InTheMiddleTile,
            < 53.1f => InTheOpenQuarter(state.Blights[1]),
            < 57.8f => InTheMiddleTile,
            < 62.9f => RoundTheMiddle,
            < 86.6f => Aside(Loose),
            < MarchEnds + 0.6f => WhereMyMarchStarts(at),
            < 144.9f => Aside(Loose),
            < 160.1f => ForMyHits(clock.Now),
            < 160.6f when Takes == 4 => at,
            < 166.1f => InTheOpenQuarter(state.Blights[2]),
            < 209.0f => Aside(Loose),
            < PowerfulLight + 0.05f => InTile(MyTile, new(play.OffItsTilesMiddle * AwayFromPartner, play.OffItsTilesMiddle * (NextRowIsNorth ? -1f : 1f))),
            < CirclesDrop + 0.05f => InTile(MyTile with { Row = NextRow }, new(3f * AwayFromPartner, SpreadsToward * 3f)),
            < 239.1f => ClearOfTheCircles(at),
            < 270.9f => Aside(Loose),
            < 282.3f => InTheMiddleTile,
            < 288.3f => InTheOpenQuarter(state.Blights[3]),
            < 293.0f => InTheMiddleTile,
            < 298.1f => RoundTheMiddle,
            _ => Aside(Loose),
        };
    }

    // Which way to stand, where it matters.
    private float? Facing(Vector2 at)
    {
        var seen = clock.Now - play.Late;
        return clock.Now switch
        {
            > 40f and < 58f when seen > 36f => UnseenTo(state.FirstAnalysis, clock.Now < 47f ? state.FirstAnalysis.FirstOrb : state.FirstAnalysis.LastOrb, at),
            > 58f and < 62.6f => TurnedTo(state.FirstAnalysis, at),
            > 92.47f and < MarchEnds when seen > 92.47f => SetsOffFacing,
            > 275f and < 293f when seen > 271f => UnseenTo(state.SecondAnalysis, clock.Now < 282.2f ? state.SecondAnalysis.FirstOrb : state.SecondAnalysis.LastOrb, at),
            > 293f and < 298f => TurnedTo(state.SecondAnalysis, at),
            _ => null,
        };
    }

    private Vector2 Loose => play.Seat switch
    {
        MainTank => new(0f, -5.8f),
        MeleeDpsA => new(2.5f, 5f),
        RegenHealer => new(-2.5f, 7.5f),
        _ => new(4.5f, 6.5f),
    };

    // ---- the signs

    // Clockwise quarters a sign makes.
    private static int Quarters(AaiLalaSign sign) => (sign.IsFive ? 5 : 3) * (sign.Arrow == AaiLalaTurn.Clockwise ? 1 : -1);

    // Clockwise quarters from a front to that side.
    private static int From(AaiLalaSide side) => side switch { AaiLalaSide.Front => 0, AaiLalaSide.Right => 1, AaiLalaSide.Back => 2, _ => 3 };

    // She faces north.
    private Vector2 InTheOpenQuarter(AaiLalaBlight blight) =>
        Aside(Clockwise(new(0f, -2.7f), From(blight.Opens) + Quarters(blight.Sign)) + Loose * 0.05f, atMost: 0.6f);

    private float UnseenTo(AaiLalaAnalysis analysis, AaiLalaTile orb, Vector2 at) => FacingThatTurns(at, new(orb.East * 8f, orb.South * 8f), From(analysis.Unseens[play.Seat].Side));

    private float TurnedTo(AaiLalaAnalysis analysis, Vector2 at) =>
        FacingThatTurns(at, Vector2.Zero, From(analysis.Unseens[play.Seat].Side) + Quarters(analysis.Unseens[play.Seat].Sign));

    private float FacingThatTurns(Vector2 at, Vector2 source, int sideIsClockwise) => Bearing(source - at) + sideIsClockwise * Quarter + play.TurnsOff * MathF.PI / 180f;

    private Vector2 InTheMiddleTile => Aside(play.Seat switch
    {
        MainTank => new(0.3f, -2.4f),
        MeleeDpsA => new(2.4f, 0.3f),
        RegenHealer => new(-2.4f, -0.3f),
        _ => new(-0.3f, 2.4f),
    });

    private Vector2 RoundTheMiddle => Aside(Vector2.Normalize(InTheMiddleTile) * 4.2f);

    // ---- Planar Tactics

    // With the gap in the south-west.
    private (Vector2 From, float Heading) MyMarch => play.Mirrored
        ? (new(-MyUnmirroredMarch.From.Y, -MyUnmirroredMarch.From.X), MyUnmirroredMarch.Heading == Quarter ? MathF.PI : Quarter)
        : MyUnmirroredMarch;

    private (Vector2 From, float Heading) MyUnmirroredMarch => state.Mines[play.Seat] switch
    {
        AaiLalaMines.One => (new(-13.6f, 6f), Quarter),
        AaiLalaMines.Three => (new(7.8f, 13.4f), MathF.PI),
        _ => GoesBesideTheOne ? (new(-13.6f, 2f), Quarter) : (new(-16.4f, -7.6f), Quarter),
    };

    private int GapIsClockwise => state.MineGap switch { AaiLalaCorner.SouthWest => 0, AaiLalaCorner.NorthWest => 1, AaiLalaCorner.NorthEast => 2, _ => 3 };

    // The two with one of the stacks goes to the pair that has none; with both or none on the twos either goes to either.
    private bool GoesBesideTheOne
    {
        get
        {
            var twos = state.Mines.Where(held => held.Value == AaiLalaMines.Two).Select(held => held.Key).Order().ToList();
            var other = twos.Single(two => two != play.Seat);
            if (IsMarked(play.Seat) == IsMarked(other)) return twos[0] == play.Seat != play.TakesTheOtherTwo;
            return IsMarked(play.Seat) != IsMarked(state.Mines.Single(held => held.Value == AaiLalaMines.One).Key);
        }
    }

    private bool IsMarked(PartyRole role) => state.MineMarkers.Contains(role);

    private Vector2 WhereMyMarchStarts(Vector2 at)
    {
        if (clock.Now > MarchStarts) return at;
        return Clockwise(Aside(MyMarch.From), GapIsClockwise);
    }

    private float SetsOffFacing => MyMarch.Heading - GapIsClockwise * Quarter + Quarters(state.MarchSigns[play.Seat]) * Quarter;

    // ---- Spatial Tactics

    private int Takes => (int)state.Hits[play.Seat] + 1;

    // With the orb in the north: every cube goes off along its row and its column, and the row in the middle is left by the pulses.
    private Vector2 ForMyHits(float now) => Clockwise(Aside(Takes switch
    {
        1 => new Vector2(now < 153.4f + play.Late ? -1.4f : -7.4f, 0.5f),
        2 => new(0f, -0.6f),
        3 => new(7.6f, 0.6f),
        _ => new(now < 157.0f + play.Late ? 9.6f : 14f, -0.6f),
    }), state.SpatialArray.Quarters);

    // ---- Symmetric Surge

    private const float PowerfulLight = 222.71f, CirclesDrop = 231.68f;

    // With the bright corner in the north-east and the golems in the west: the columns at 0 and 8, the rows from -8 to 16.
    private readonly record struct Tile(int Column, int Row);

    private bool GolemsBurnTheFirstRow => state.GolemRows == AaiLalaGolemRows.FirstAndThird;

    private bool IsUpper => play.Seat is MainTank or MeleeDpsA != play.Tile is AaiLalaTaken.OtherHalf or AaiLalaTaken.AcrossFromOwn;

    private bool IsNearTheGolems =>
        (play.IsEu ? play.Seat is MeleeDpsA or RegenHealer : play.Seat is MainTank or PhysRangedDps) != play.Tile is AaiLalaTaken.Partners or AaiLalaTaken.AcrossFromOwn;

    private Tile MyTile => new(IsNearTheGolems ? 0 : 1, (IsUpper, GolemsBurnTheFirstRow) switch { (true, true) => 0, (true, false) => -1, (false, true) => 2, _ => 1 });

    // The golems' row beside it, which is left once they have fired.
    private int NextRow => (IsUpper, GolemsBurnTheFirstRow) switch { (true, true) => -1, (true, false) => 0, (false, true) => 1, _ => 2 };

    private bool NextRowIsNorth => NextRow < MyTile.Row;
    private float AwayFromPartner => MyTile.Column == 0 ? -1f : 1f;

    // NA's tank and melee drop their circles by the tiles they lit, which are the row on the bright corner's side in the other layout.
    private float SpreadsToward => (!IsUpper || !play.IsEu && GolemsBurnTheFirstRow ? 1f : -1f) * (play.SpreadsOnTheOtherSide ? -1f : 1f);

    private Vector2 InTile(Tile tile, Vector2 off) =>
        Clockwise(new Vector2(tile.Column, tile.Row) * 8f + Vector2.Clamp(Aside(off), new(-3.5f), new(3.5f)), state.Plot.Quarters);

    // Between its own circle and its partner's, off the tiles that are lit: as near its strat's spot as there is room to stand, and on
    // that spot where there is none that a player would find.
    private Vector2 ClearOfTheCircles(Vector2 at)
    {
        if (circles is not { } dropped) return at;
        var asked = (NextRow, SpreadsToward, state.Plot.Quarters);
        if (clearSpot is { } known && known.Asked == asked) return known.Spot;
        const float RoomToStand = 0.7f;
        var row = NextRow * 8f;
        var between = Clockwise(new(4f, row - SpreadsToward * 2.5f), state.Plot.Quarters);
        var clear = new List<Vector2>();
        for (var x = -4f; x <= 12f; x += 0.25f)
            for (var z = row - 3.5f; z <= row + 3.5f; z += 0.25f)
                if (Clockwise(new(x, z), state.Plot.Quarters) is var spot && dropped.Min(one => Vector2.Distance(one, spot)) >= 8f + RoomToStand) clear.Add(spot);
        var nearest = clear.Count == 0 ? between : clear.MinBy(spot => Vector2.Distance(spot, between));
        clearSpot = (asked, nearest);
        return nearest;
    }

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

    private static Vector2 Clockwise(Vector2 spot, int quarters)
    {
        for (var turn = 0; turn < (quarters % 4 + 4) % 4; turn++) spot = new(-spot.Y, spot.X);
        return spot;
    }

    private static Vector2 Turned(Vector2 way, float by) => new(way.X * MathF.Cos(by) + way.Y * MathF.Sin(by), way.Y * MathF.Cos(by) - way.X * MathF.Sin(by));

    private static float Bearing(Vector2 way) => MathF.Atan2(way.X, way.Y);

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
