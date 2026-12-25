using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Aai.Ketuduke;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// How a scripted human plays its seat against Ketuduke: the strat it plays, its pace, how late it reacts to what it sees and how far
// off its spots it stands, toward `AsideBearing`, where there is room for it, and which side of its snake it spreads on.
internal sealed record AaiKetudukeHumanPlay(PartyRole Seat, int Strat, AssHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f, bool CounterClockwise = false)
{
    public bool IsEu => Strat == 0;
}

// It plays the party finder strats from what a player sees, on spots of its own: it reads the crystals, the winds and the rows off the
// floor. Among the blown bubbles alone it walks the strat's own way, which is what a player learns there.
internal sealed class AaiKetudukeHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;
    private const ushort ArmsLength = 1209;
    private const float PressesArmsLengthAt = 208.7f;
    private const float LastGaleLater = 220.9f, LastTidesLater = 181.06f;

    private readonly AaiKetudukeHumanPlay play;
    private AaiKetudukeState state = null!;
    private PhaseClock clock = null!;
    private IReadOnlyList<AaiKetudukePartyFinderAi.Step> amongTheBubbles = [];
    private float lastTick;
    private bool pressed;

    private AaiKetudukeHuman(AaiKetudukeHumanPlay play) => this.play = play;

    public static ScenarioRun Play(AaiKetudukeHumanPlay play, int seed, Action<AaiKetudukeStateOverrides>? pin = null, float? stopAt = null, Action<ScenarioProbe>? look = null)
    {
        var human = new AaiKetudukeHuman(play);
        return ScenarioRun.Execute(typeof(AaiKetudukeScenario), play.Strat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((AaiKetudukeStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            StopAt = stopAt,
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
            state = ((AaiKetudukeScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
            AaiKetudukePartyFinderAi strat = play.IsEu ? new AaiKetudukePartyFinderEuAi() : new AaiKetudukePartyFinderNaAi();
            amongTheBubbles = strat.AmongTheBubbles(state.BlowingBubblesFirst, state.Blowers)[play.Seat];
        }
        if (!pressed && state.AngrySeasFirst == AaiHydro.Stacks && clock.Now is > PressesArmsLengthAt and < PressesArmsLengthAt + 1f)
        {
            pressed = true;
            me.AddStatus(ArmsLength, 6f);
        }
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(Flat(me.Position)), delta);
    }

    private bool IsASupport => play.Seat is MainTank or RegenHealer;

    // The tank and the ranged in the north, the healer and the melee in the south.
    private float MyHalf => play.Seat is MainTank or PhysRangedDps ? -1f : 1f;

    private Vector2 Goal(Vector2 at)
    {
        var seen = clock.Now - play.Late;
        if (seen < 0.3f && state.StartsAt == 0f) return at;
        return seen switch
        {
            < 21.7f when play.Seat == MainTank => new(0f, 7f),
            < 52.3f => Aside(Loose),
            < 65.3f => Aside(BeforeTheWinds(state.FirstGale)),
            < 85.5f => Aside(Loose),
            // The ways between the bubbles have half a yalm to spare, and half of that for a player half a second behind.
            < 108.4f => Aside(amongTheBubbles.Last(step => step.At <= seen).Spot, atMost: play.Late > 0.25f ? 0.25f : 0.5f),
            < 120.4f => Aside(Loose),
            < 135.2f => BetweenTheTides(seen, state.FirstRows, state.FirstTides),
            < 167.5f => Aside(Loose),
            < 187.2f => AtMySnake(seen),
            < 207f => Aside(Loose),
            < 218f => AtTheSeas(at, seen),
            < 240.6f => RoundTheOrbs(seen),
            < 52.3f + LastGaleLater => Aside(Loose),
            < 65.3f + LastGaleLater => Aside(BeforeTheWinds(state.LastGale)),
            < 120.4f + LastTidesLater => Aside(Loose),
            < 135.2f + LastTidesLater => BetweenTheTides(seen - LastTidesLater, state.LastRows, state.LastTides),
            _ => Aside(Loose),
        };
    }

    private Vector2 Loose => play.Seat switch
    {
        MainTank => new(0f, -7.5f),
        MeleeDpsA => new(2f, 5f),
        RegenHealer => new(-3f, 8.5f),
        _ => new(4f, 8f),
    };

    // ---- the gales

    private static bool BlowsFirstOver(AaiGale gale, Vector2 spot) => gale.Winds == AaiWinds.FirstNorthEastAndSouthWest ? spot.X * spot.Y < 0f : spot.X * spot.Y > 0f;

    // The first wind goes along x to the other side, the second along z.
    private static Vector2 Carried(AaiGale gale, Vector2 spot)
    {
        if (BlowsFirstOver(gale, spot)) spot.X += spot.X < 0f ? 20f : -20f;
        return spot with { Y = spot.Y + (spot.Y < 0f ? 20f : -20f) };
    }

    private static float RoomFromTheCrystals(AaiGale gale, Vector2 spot) =>
        gale.Blocks.Min(block => Carried(gale, block.Spot) is var lies && block.LiesNorthToSouth ? MathF.Abs(spot.X - lies.X) : MathF.Abs(spot.Y - lies.Y)) - 5f;

    // In a bubble it ends on the other half, where the first wind blew; bound, on its own, there too if it is stacks and beside it if not.
    private Vector2 BeforeTheWinds(AaiGale gale)
    {
        var isAfloat = IsASupport == (gale.Bubbled == AaiPair.Supports);
        return Middles.Where(spot => spot.Y * MyHalf > 0f).Single(spot =>
        {
            var ends = isAfloat ? Carried(gale, spot) : spot;
            return RoomFromTheCrystals(gale, ends) > 2f && BlowsFirstOver(gale, ends) == (isAfloat || gale.Hydro == AaiHydro.Stacks)
                                                       && (!isAfloat || !BlowsFirstOver(gale, spot));
        });
    }

    private static readonly float[] Lanes = [-15f, -5f, 5f, 15f];
    private static IEnumerable<Vector2> Middles => Lanes.SelectMany(x => Lanes.Select(z => new Vector2(x, z)));

    // ---- the tides

    // On the line that parts the rows, over whichever side of it is clear, out of the circle or inside the ring.
    private Vector2 BetweenTheTides(float seen, AaiStrewnBubbles rows, AaiTides tides)
    {
        var isFirst = seen < 131.1f;
        var far = seen > 126f && isFirst == (tides == AaiTides.OutThenIn) ? 15.7f : 5.6f;
        var goesOff = isFirst ? rows.First : rows.Second;
        return Aside(new[] { new Vector2(2.3f, far * MyHalf), new Vector2(-2.3f, far * MyHalf) }.Single(spot => !goesOff.Any(row => IsInTheRow(row, spot))));
    }

    private static bool IsInTheRow(Placement row, Vector2 spot)
    {
        var from = Flat(row.Position);
        var way = new Vector2(MathF.Sin(row.Rotation), MathF.Cos(row.Rotation));
        var along = Vector2.Dot(spot - from, way);
        return along is > 0f and < 20f && (spot - from - way * along).Length() < 5f;
    }

    // ---- the snakes

    private static readonly PartyRole[] InOrder = [MainTank, RegenHealer, MeleeDpsA, PhysRangedDps];

    // A bubble takes a snake on the floor, and a bound one a snake in a bubble. In Europe the higher of the two with a net takes the first
    // from north; in America the north's two count from north and the south's two back from it, melee for tank where that leaves both of a net in one half.
    private AaiCardinal MySnake()
    {
        var net = state.SnakeNets[play.Seat];
        var theirs = AaiSnakes.Clockwise.Where(cardinal => state.Snakes.Bubbled.Contains(cardinal) == (net == AaiNet.Bind)).ToList();
        var other = InOrder.Single(role => role != play.Seat && state.SnakeNets[role] == net);
        if (play.IsEu) return theirs[Array.IndexOf(InOrder, play.Seat) < Array.IndexOf(InOrder, other) ? 0 : 1];
        var changed = state.SnakeNets[MainTank] == state.SnakeNets[PhysRangedDps];
        return theirs[play.Seat == PhysRangedDps || play.Seat == (changed ? MeleeDpsA : MainTank) ? 0 : 1];
    }

    private Vector2 AtMySnake(float seen)
    {
        var way = MySnake() switch
        {
            AaiCardinal.North => new Vector2(0f, -1f),
            AaiCardinal.East => new(1f, 0f),
            AaiCardinal.South => new(0f, 1f),
            _ => new(-1f, 0f),
        };
        if (seen > 177.75f) return Aside(way * 12f, atMost: 0.8f);
        var beside = play.CounterClockwise ? new Vector2(way.Y, -way.X) : new Vector2(-way.Y, way.X);
        var clear = Middles.Where(spot => RoomAmongTheSnakes(spot) > 2f && Vector2.Dot(spot, way) > 0f && Vector2.Dot(spot, beside) > 0f).Single();
        return Aside(new(TowardTheCorner(clear.X), TowardTheCorner(clear.Y)), atMost: 0.7f);
    }

    // Fifteen yalms from everyone and clear of the crystals.
    private static float TowardTheCorner(float along) => MathF.Sign(along) * (MathF.Abs(along) < 10f ? 8.5f : 11.6f);

    private float RoomAmongTheSnakes(Vector2 spot) =>
        state.Snakes.Blocks.Min(block => block.LiesNorthToSouth ? MathF.Abs(spot.X - block.Spot.X) : MathF.Abs(spot.Y - block.Spot.Y)) - 5f;

    // ---- Angry Seas

    // Tank and ranged go east. The spreads take a corner each, the supports north; the stacks the middle of their side.
    private Vector2 AtTheSeas(Vector2 at, float seen)
    {
        // They throw it where it is to be.
        if (clock.Now > 210.7f && seen < 212.3f) return at;
        var (side, half) = (play.Seat is MainTank or PhysRangedDps ? 1f : -1f, IsASupport ? -1f : 1f);
        if (state.AngrySeasFirst == AaiHydro.Spreads)
            return seen < 212.3f ? Aside(new(side * 6.4f, half * 8.6f), atMost: 0.8f) : Aside(new(side * 12f, 0f));
        return seen < 212.3f ? Aside(new(side * 6.4f, 0f), atMost: 0.8f) : Aside(new(side * 14f, half * 14f));
    }

    // ---- Fluke Typhoon

    private Vector2 RoundTheOrbs(float seen)
    {
        var orbs = state.Orbs;
        var east = orbs.Side == AaiSide.East;
        var rides = play.Seat == (east ? PhysRangedDps : RegenHealer);
        var takesTheCorner = play.Seat == (east ? RegenHealer : PhysRangedDps);
        var staysBeside = play.Seat == (east ? MainTank : MeleeDpsA);
        // The orbs have fallen on one side, the bubble in a corner of it.
        var (side, corner) = (east ? 1f : -1f, MathF.Sign(orbs.FreeBubble.Y));
        if (seen > 237.3f)
            return Aside(rides ? new(-side * 10f, corner * 15f) : takesTheCorner ? new(-side * 10f, -corner * 15f) : new(staysBeside ? side * 14f : -side * 14f, 0f));
        if (rides) return seen < 224.4f ? Aside(new(side * 5f, corner * 8f)) : orbs.FreeBubble;
        if (staysBeside) return Aside(new(side * 6.5f, corner * 4.5f));
        return Aside(new(-side * (seen < 224.4f ? 10f : 18.4f), takesTheCorner ? -corner * 7.5f : corner * 6f));
    }

    // ---- walking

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
        return Vector2.Clamp(spot + new Vector2(MathF.Sin(bearing), -MathF.Cos(bearing)) * MathF.Min(play.Aside, atMost), new(-19.4f), new(19.4f));
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
