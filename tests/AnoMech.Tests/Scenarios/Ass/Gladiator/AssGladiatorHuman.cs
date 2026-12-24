using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Ass.Gladiator;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public enum AssHumanPace { Walking, Sprinting }

// How a scripted human plays its seat against the Gladiator: its pace, how late it reacts to what it sees, how far off its
// spots it stands, toward `AsideBearing`, which of the two mixed cells and of a pair's two sides it takes (its seat's by
// default), and as the healer which way from the boss it takes Sculptor's Passion.
internal sealed record AssGladiatorHumanPlay(PartyRole Seat, AssHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f,
    bool? MixedCell = null, bool? FarSide = null, float? PassionBearing = null);

// It plays the party finder strat from what a player sees, on spots of its own.
internal sealed class AssGladiatorHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;

    private static readonly float[] RushBars = [28.11f, 47.26f, 264.15f, 283.39f];
    private const float RushAheadHits = 38.6f, RushBehindHits = 40.6f, RushStarts = 28.11f;
    private static readonly float[] Passions = [62.25f, 298.40f];
    private const float PassionHits = 5.4f;

    private const float TheRingShows = 100.8f, TheRingIsOut = 110.5f, TheSecondCurse = 114.05f, TheRingIsDone = 115.4f;
    private const float FirstHeads = 138.2f, FirstWalls = 151.55f, FirstHeadsGo = 153.9f;
    private const float TheFatesShow = 174.6f, SecondWalls = 186.6f, SecondHeadsGo = 189f;
    private const float TheBossIsBack = 207.6f, TheChainsShow = 215f, TheFirstPairIsOut = 221.32f, TheCirclesAreDone = 223.6f;
    private const float TheTowersShow = 228.3f, TheFirstBurst = 234.4f, TheTowersAreDone = 238.6f;

    // The step in has 1.2 s between two circles, which nobody makes half a second late or off its spot.
    private const float StepsInWithin = 0.25f;

    private readonly AssGladiatorHumanPlay play;
    private AssGladiatorState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;

    private AssGladiatorHuman(AssGladiatorHumanPlay play) => this.play = play;

    public static ScenarioRun Play(AssGladiatorHumanPlay play, int seed, Action<AssGladiatorStateOverrides>? pin = null)
        => ScenarioRun.Execute(typeof(AssGladiatorScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((AssGladiatorStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            Probe = new AssGladiatorHuman(play).Tick,
        });

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((AssGladiatorScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(p, me), delta);
    }

    private Vector2 Goal(ScenarioProbe p, SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        if (seen < 0.3f && state.StartsAt == 0f) return Flat(me.Position);
        for (var wave = 0; wave < RushBars.Length; wave++)
        {
            var on = seen - RushBars[wave] + RushStarts;
            if (on is >= RushStarts + 0.5f and < RushBehindHits + 0.1f) return Aside(ByTheCorner(wave, beyond: on > RushAheadHits + 0.05f));
        }
        foreach (var passion in Passions)
            if (seen >= passion && clock.Now < passion + PassionHits) return InTheLine(p);

        return seen switch
        {
            >= TheRingShows and < TheRingIsOut => Aside(Diagonal(Ring + 1.6f)),
            >= TheRingIsOut and < TheRingIsDone => Aside(AfterTheRing(seen)),
            >= FirstHeads and < FirstWalls => Aside(state.Hateful.SafeCell(Quarter) + InTheSouthEast),
            >= FirstWalls and < FirstHeadsGo => Aside(state.Hateful.SafeCell(Quarter) - InTheSouthEast),
            >= TheFatesShow and < SecondWalls => Aside(MyDoubleCell + InTheSouthEast),
            >= SecondWalls and < SecondHeadsGo => Aside(MyDoubleCell - InTheSouthEast),
            >= TheBossIsBack and < TheChainsShow => Aside(Quarter),
            >= TheChainsShow and < TheFirstPairIsOut - 1.8f => Aside(LastCorner * 13.5f),
            >= TheFirstPairIsOut - 1.8f and < TheCirclesAreDone => LastCorner * (clock.Now - MathF.Min(play.Late, StepsInWithin) < TheFirstPairIsOut ? 8.8f : 2.8f),
            >= TheTowersShow and < TheFirstBurst => Aside(MySide * (state.Lines[play.Seat] == AssLine.Second ? 7.5f : 18.9f)),
            >= TheFirstBurst and < TheTowersAreDone => Aside(MySide * (state.Lines[play.Seat] == AssLine.Second ? 18.9f : 7.5f)),
            _ => Aside(Loose),
        };
    }

    private Vector2 Loose => play.Seat switch
    {
        MainTank => new(0f, -6f),
        MeleeDpsA => new(0f, 5f),
        RegenHealer => new(-4f, 8f),
        _ => new(4f, 8f),
    };

    private Vector2 Quarter => new(play.Seat is MainTank or RegenHealer ? -1f : 1f, play.Seat is MainTank or MeleeDpsA ? -1f : 1f);

    private float Ring => AssGladiatorState.RingReaches(state.Ring);

    private Vector2 Diagonal(float away) => Vector2.Normalize(Quarter) * away;

    private static readonly Vector2 InTheSouthEast = new(2.5f, 2.5f);

    // Beside the crossing of the lines the two mirages stop on, short of it for their first cleave and past it for the second.
    private Vector2 ByTheCorner(int wave, bool beyond)
    {
        var (west, east) = (AssGladiatorState.RunsPast(state.Specters[wave].West), AssGladiatorState.RunsPast(state.Specters[wave].East));
        var south = AssGladiatorState.FromTheNorth(wave) ? 1f : -1f;
        return new Vector2(west - east, south * (west + east + (beyond ? 3.2f : -3.2f)));
    }

    private Vector2 InTheLine(ScenarioProbe p)
    {
        var from = Flat(state.Gladiator!.Position);
        if (play.Seat == RegenHealer) return play.PassionBearing is { } bearing ? from + Bearing(bearing) * 10f : from + new Vector2(0f, 10f);
        var to = Flat(p.Member(RegenHealer)!.Position) - from;
        return from + (to.Length() < 1f ? new Vector2(0f, 1f) : Vector2.Normalize(to)) * (play.Seat switch { MainTank => 3f, MeleeDpsA => 5.5f, _ => 8f });
    }

    private Vector2 AfterTheRing(float seen)
    {
        if (state.Curses[play.Seat] != AssCurse.Puddle) return Diagonal(Ring - 1.7f);
        if (!state.SpreadsFirst) return Diagonal(Ring - 5.2f);
        return Diagonal(seen > TheSecondCurse ? Ring + 5f : Ring - 1.7f);
    }

    private Vector2 MyDoubleCell
    {
        get
        {
            var cells = new[] { new Vector2(-1f, -1f), new(1f, -1f), new(-1f, 1f), new(1f, 1f) }.Select(state.Accursed.DoubleCell).ToList();
            return state.Fates[play.Seat] switch
            {
                AssFate.GildedTwice => cells.Single(cell => state.Accursed.FlamesOver(cell).All(flame => flame == AssFlame.Silver)),
                AssFate.SilveredTwice => cells.Single(cell => state.Accursed.FlamesOver(cell).All(flame => flame == AssFlame.Gold)),
                _ => Mixed(cells.Where(cell => state.Accursed.FlamesOver(cell).Distinct().Count() == 2).ToList()),
            };
        }
    }

    private Vector2 Mixed(List<Vector2> two)
    {
        if (play.MixedCell is { } second) return two[second ? 1 : 0];
        var partner = state.Fates.Single(held => held.Value == AssFate.OneOfEach && held.Key != play.Seat).Key;
        var own = two.FindIndex(cell => Vector2.Dot(cell, Quarter) > 0f && MathF.Sign(cell.X) == Quarter.X && MathF.Sign(cell.Y) == Quarter.Y);
        return own >= 0 ? two[own] : two[TakesTheOther(partner, two) ? 0 : 1];
    }

    private static bool TakesTheOther(PartyRole partner, List<Vector2> two)
    {
        var quarter = new Vector2(partner is MainTank or RegenHealer ? -1f : 1f, partner is MainTank or MeleeDpsA ? -1f : 1f);
        return MathF.Sign(two[1].X) == quarter.X && MathF.Sign(two[1].Y) == quarter.Y;
    }

    // The corner the circles reach last, the tank's and the melee's to the north of the middle.
    private Vector2 LastCorner
    {
        get
        {
            var north = play.Seat is MainTank or MeleeDpsA;
            var corner = state.FirstCircles == AssAxis.NorthSouth ? new Vector2(-1f, -1f) : new Vector2(1f, -1f);
            return north ? corner : -corner;
        }
    }

    // Its line's axis is the first towers' for the Seconds, who soak them, and the other for the Firsts.
    private Vector2 MySide
    {
        get
        {
            var northSouth = state.FirstTowers == AssAxis.NorthSouth == (state.Lines[play.Seat] == AssLine.Second);
            var partner = state.Lines.Single(held => held.Value == state.Lines[play.Seat] && held.Key != play.Seat).Key;
            var mine = northSouth ? Quarter.Y : Quarter.X;
            var its = northSouth ? partner is MainTank or MeleeDpsA ? -1f : 1f : partner is MainTank or RegenHealer ? -1f : 1f;
            if (mine == its && play.Seat > partner) mine = -mine;
            if (play.FarSide is { } far) mine = far ? 1f : -1f;
            return northSouth ? new Vector2(0f, mine) : new Vector2(mine, 0f);
        }
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f) return;
        var speed = play.Pace == AssHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot) => play.Aside == 0f ? spot : spot + Bearing(play.AsideBearing) * play.Aside;

    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
