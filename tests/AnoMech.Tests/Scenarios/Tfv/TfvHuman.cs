using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tfv;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public enum TfvHumanPace { Walking, Sprinting }

// The spots the party finder groups agree on, or the other ones that are as common.
public enum TfvHumanSpots { AsPlanned, AsOthersDo }

// How a scripted human plays its seat in the Final Verse: its pace, how late it reacts to what it sees, how far off its spots
// it stands, toward `AsideBearing`, and whose spots it takes.
internal sealed record TfvHumanPlay(PartyRole Seat, TfvHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f, TfvHumanSpots Spots = TfvHumanSpots.AsPlanned);

// It plays the party finder strat from what a player sees, on spots and ways of its own: which arrows and swords there are, which
// boss drains first, who bears the sin and where the Flameborn are.
internal sealed class TfvHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f, OnTheBeat = 0.25f, Reaches = 22f;
    private const uint AnAttack = 97;

    private readonly TfvHumanPlay play;
    private TfvState state = null!;
    private TfvFight fight = null!;
    private ScenarioProbe probe = null!;
    private float lastTick;
    private bool hurries;

    private TfvHuman(TfvHumanPlay play) => this.play = play;

    public static ScenarioRun Play(TfvHumanPlay play, int seed, TfvPart part = TfvPart.Pull, Action<TfvStateOverrides>? pin = null, float? stopAt = null)
        => ScenarioRun.Execute(typeof(TfvScenario), 0, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            WriteArtifactsOnFailure = false,
            Overrides = o =>
            {
                pin?.Invoke((TfvStateOverrides)o);
                ((TfvStateOverrides)o).Parts = part;
            },
            StopAt = stopAt - TfvParts.FightClock(part),
            Takeovers = [new Takeover(0f, null)],
            Probe = new TfvHuman(play).Tick,
        });


    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        probe = p;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((TfvScenario)p.Game.ActiveScenario!).LastState!;
            fight = state.Fight;
        }
        Cleanses();
        hurries = false;
        if (delta <= 0f || me.MovementLocked || fight.Holds(me)) return;
        Walk(me, OnTheFloor(Goal(me)), delta);
    }

    private float doomedSince = float.PositiveInfinity;

    // A healer sees who has Doom and is rid of it about a second later.
    private void Cleanses()
    {
        if (Seat != H || All.Select(probe.Member).FirstOrDefault(member => member?.HasStatus(TfvConstants.StatusId.Doom) == true) is not { } doomed)
        {
            doomedSince = float.PositiveInfinity;
            return;
        }
        doomedSince = MathF.Min(doomedSince, fight.Now);
        if (fight.Now > doomedSince + 1f + play.Late) Presses(TfvConstants.ActionId.Esuna, doomed);
    }

    private static void Presses(uint action, SimCharacter on) =>
        ((FakeUserActions)Natives.UserActions).Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, action, (ulong)on.GameObjectId));

    // ---- what it looks at

    private const PartyRole T = MainTank, H = RegenHealer, M = MeleeDpsA, R = PhysRangedDps;

    private PartyRole Seat => play.Seat;
    private bool DoesAsOthers => play.Spots == TfvHumanSpots.AsOthersDo;
    private float Seen => fight.Now - play.Late;
    private Vector2 Me => Where(Seat);
    private Vector2 Where(PartyRole role) => probe.Member(role) is { } member ? new(member.Position.X, member.Position.Z) : Vector2.Zero;
    private TfvColour? Holds => TfvVengeance.ColourOf(probe.Member(Seat)!);
    private TfvColour Own => Seat is T or M ? TfvColour.Dark : TfvColour.Light;

    private Vector2 Spot(Vector2 tank, Vector2 healer, Vector2 melee, Vector2 ranged) => Seat switch { T => tank, H => healer, M => melee, _ => ranged };

    private Vector2 Goal(SimCharacter me) => Errand() ?? (Seen switch
    {
        < 27.5f => Aside(Spot(new(0f, -3f), new(1.4f, 1.2f), new(-1.2f, -0.6f), new(0.2f, 2.6f)), atMost: 0.6f),
        < 42.1f => ThroughTheBounds(0, 30.02f, inPairs: true),
        < 46.4f => Aside(MyTower, atMost: 0.8f),
        < 60.7f => BesideTheWall(0),
        < 67.2f => UnderTheBlade(0, 56.98f, BesideTheWall(0)),
        < 74.1f => new(0.2f, -0.4f),
        < 79.6f => MyChainSpot,
        < 93.3f => InTheLash(0, 82.8f),
        < 107f => Aside(Spot(new(-3f, -5f), new(0.4f, 1f), new(-4.6f, 1.8f), new(-7.6f, 0f)), atMost: 0.5f),
        < 121f => MyCorner,
        < 131.5f => Seat == T ? InTheGaol(0) : OutOfTheEruptions(124.44f, InTheHalves),
        < 170.5f => Seat == T ? InTheGaol(Seen < 147f ? 0 : 1) : FightsTheFonts,
        < 179.7f => Seat == T ? new(0f, -3f) : OutOfTheEruptions(172.6f, InTheHalves),
        < 190.6f => new(0.3f, -0.6f),
        < 202.6f => ThroughTheBounds(1, 190.65f, inPairs: false),
        < 214.7f => ItsPairsHalf(BesideTheWall(1)),
        < 239f => Aside(Spot(new(0f, -3f), new(0.8f, 1.9f), new(-0.5f, -1.4f), new(-0.6f, 2.4f)), atMost: 0.4f),
        < 248f => UnderTheBlade(1, 237.53f, new(DoesAsOthers ? -8f : 8f, 1.6f)),
        < 255.2f => WithTheSin(MyPair),
        < 270.3f => WithTheSin(InTheLash(1, 259.41f)),
        < 283.1f => WithTheSin(MyPair),
        < 293.9f => ThroughTheBounds(2, 282.87f, inPairs: true),
        < 297.5f => AtASprint(MyChainSpot),
        < 311f => WithTheSin(MyPair),
        < 326.6f => new(state.GriefDrainsFirst[0] ? 4.6f : 3f, state.GriefDrainsFirst[0] ? -9.4f : -6f),
        < 341f => BesideTheWall(2),
        < 355f => Aside(new(0.4f, -1.2f), atMost: 0.5f),
        < 396.3f => AmongTheFlameborn,
        < 398.4f => new(0.3f, 0.2f),
        < 407.4f => UnderTheBlade(2, 397f, new(DoesAsOthers == (state.Combos[2].HitsTheMiddle && Seat is T or R) ? 8f : -8f, 0f)),
        < 412.2f => Aside(MyTower, atMost: 0.8f),
        < 421.9f => ThroughTheBounds(3, 410.07f, inPairs: false),
        < 433.15f => InTheLash(2, 421.83f),
        < 447.9f => BesideTheWall(3),
        < 450.3f => new(0.2f, -0.4f),
        < 457.8f => MyChainSpot,
        < 470.4f => Seat == T ? InTheGaol(2) : new(0.4f, Seat == M ? 1.4f : 2.8f),
        < 479.6f => OutOfTheEruptions(474.33f, ToMyCorner),
        < 490.6f => new(1.4f, -2.4f),
        < 499.4f => new(0.2f, -0.4f),
        < 506.6f => OutOfTheEruptions(499.45f, ToMyCorner),
        < 517.3f => ThroughTheBounds(4, 505.47f, inPairs: false),
        < 527f => UnderTheBlade(3, 516.43f, new(DoesAsOthers ? -8f : 8f, 0f)),
        _ => new(0.3f, -0.8f),
    });

    // ---- pools

    // A pool of its colour, stepped into anew between two times, and out of the one it stands in first.
    private Vector2? Errand()
    {
        if (Seen is >= 107f and < 113.6f) return StepsInto(PoolBesideMyCorner, 107f);
        if (Seen is >= 160f and < 168.4f && (Seat != T || !fight.Gaol.IsShut)) return StepsInto(Seat == T ? TfvPuddle.DarkNorth : PoolBesideMyCorner, 160f);
        foreach (var (from, until, colour) in new (float, float, TfvColour)[]
                 {
                     (27.6f, 33.4f, TfvColour.Light), (67.25f, 73.8f, Own), (183.5f, 189.8f, Own), (224.6f, 231f, TfvColour.Dark), (343.4f, 350.5f, TfvColour.Light),
                     (433.2f, 437.4f, Own), (527f, 533.4f, Own),
                 })
            if (Seen >= from && Seen < until) return StepsInto(InTheMiddle(colour), from);
        if (Seen is >= 271.2f and < 278f && fight.Crime.Bearer != probe.Member(Seat)) return StepsInto(lash.Window == 2 ? TfvPuddle.DarkEast : TfvPuddle.DarkMiddle, 271.2f);
        if (Seen is >= 392.8f and < 397f && fight.Flames.Up.Count == 0) return StepsInto(TfvPuddle.LightMiddle, 392.8f);
        return Seen switch
        {
            >= 314.5f and < 327f => ForTheDrain(0, 313.97f, 314.5f),
            >= 481.7f and < 491f => ForTheDrain(1, 478.32f, 481.7f),
            _ => null,
        };
    }

    private static TfvPuddle InTheMiddle(TfvColour colour) => colour == TfvColour.Light ? TfvPuddle.LightMiddle : TfvPuddle.DarkMiddle;

    private Vector2? StepsInto(TfvPuddle pool, float from)
    {
        var since = fight.Now - from - play.Late;
        if (Holds == pool.Colour && TfvVengeance.Left(probe.Member(Seat)!) > 60f - since - 0.05f) return null;
        if (!pool.Holds(Me)) return Aside(pool.At, atMost: 0.4f);
        var out_ = Me - pool.At;
        return pool.At + (out_.Length() < 0.05f ? Vector2.UnitY : Vector2.Normalize(out_)) * (pool.Radius + 0.6f);
    }

    private const float FirstDrainAfter = 7.2f;
    private TfvColour? heldAtTheDrain;

    private Vector2? ForTheDrain(int time, float bar, float from)
    {
        var lightFirst = state.GriefDrainsFirst[time];
        var bears = fight.Crime.Bearer == probe.Member(Seat);
        if (Seen < from + 0.2f) heldAtTheDrain = bears ? TfvColour.Dark : null;
        var first = Seen < bar + FirstDrainAfter;
        var colour = heldAtTheDrain ?? (first == lightFirst ? TfvColour.Light : TfvColour.Dark);
        var pool = colour == TfvColour.Light ? TfvPuddle.LightMiddle : TfvPuddle.DarkNorth;
        // Whoever keeps the dark it has renews it, or it runs out before the next light.
        if (Holds == colour && TfvVengeance.Left(probe.Member(Seat)!) > 30f) return null;
        return pool.Holds(Me) ? pool.At + Vector2.UnitY * (pool.Radius + 0.6f) : Aside(pool.At, atMost: 0.3f);
    }

    // ---- Bounds of Sin, the walls' blasts and the Blade

    // Out through a gap the last icicle hasn't filled, or in the middle when the arrows point outward; by twos the party splits.
    // It counts the icicles, so it is no later than a quarter second, and sprints out when it would be.
    private Vector2 ThroughTheBounds(int time, float bar, bool inPairs)
    {
        hurries = play.Late > OnTheBeat || time == 2;
        var roll = state.Bounds[time];
        var gap = roll.LastGaps[0];
        var after = fight.Now - MathF.Min(play.Late, OnTheBeat) - bar;
        if (after < 7.1f) return new(0.2f, -0.3f);
        if (inPairs)
        {
            var north = MathF.Abs(gap.Y) > 0.5f;
            var toTheFirst = time == 0 ? DoesAsOthers != (north ? Seat is T or M : Seat is T or R) : north ? MyChainSpot.Y < 0f : MyChainSpot.X < 0f;
            gap = north ? new(0f, toTheFirst ? -1f : 1f) : new(toTheFirst ? -1f : 1f, 0f);
        }
        if (!roll.GetOut)
            return time switch
            {
                0 => gap * 2.4f,
                1 when after > 11.8f => BesideTheWall(1),
                _ => new(0.2f, -0.3f),
            };
        if (after < 7.5f) return gap * 3f;
        var out_ = gap * 11.6f;
        if (time == 2 && after > 8.7f && Me.Length() > 10.3f) return RoundTheRing(MyChainSpot);
        if (time == 1 && after > 9.4f && Me.Length() > 10.3f) return RoundTheRing(BesideTheWall(1));
        return out_;
    }

    private Vector2 AtASprint(Vector2 to)
    {
        hurries = true;
        return to;
    }

    // Outside the ring the walls stand on, one quarter at a time.
    private Vector2 RoundTheRing(Vector2 to)
    {
        var at = Me;
        for (var i = 0; i <= 12; i++)
            if (Vector2.Lerp(at, to, i / 12f).Length() < MathF.Min(10.3f, at.Length() - 0.05f))
            {
                var angle = MathF.Atan2(at.Y, at.X);
                var turn = MathF.IEEERemainder(MathF.Atan2(to.Y, to.X) - angle, MathF.Tau);
                var next = angle + MathF.Sign(turn) * MathF.Min(MathF.Abs(turn), 0.5f);
                return new Vector2(MathF.Cos(next), MathF.Sin(next)) * 11.8f;
            }
        return to;
    }

    // The one spot no row of blasts reaches, north or south as the first bar shows and west or east as the crystals lie.
    private Vector2 BesideTheWall(int time)
    {
        var roll = state.Blazes[time];
        var spot = new Vector2(roll.FirstRunsAlongTheRoom == roll.Mirrored ? 6f : -6f, roll.FirstRunsAlongTheRoom ? -13f : 13f);
        return spot + new Vector2(0f, MathF.Cos(play.AsideBearing * MathF.PI / 180f) * MathF.Min(play.Aside, 0.9f));
    }

    // Melee in front and ranged behind for the second Blaze's rings; the others all stay where they are.
    private Vector2 ItsPairsHalf(Vector2 safe)
    {
        if (DoesAsOthers || Seen < 211.4f) return safe;
        if (safe.Y > 0f) return Seat is T or M ? new(MathF.CopySign(3.8f, safe.X), -1.3f) : safe;
        return Seat is T or M ? safe : safe with { Y = -9.8f };
    }

    // West or east of the middle Blade or in between the two others, and out of the fire once it is down.
    private Vector2 UnderTheBlade(int time, float bar, Vector2 at)
    {
        var roll = state.Combos[time];
        var column = roll.HitsTheMiddle ? 9.1f : 3.4f;
        var spot = new Vector2(at.X < 0f ? -column : column, at.Y);
        if (roll.Adds != TfvGriefsPart.Fire) return spot;
        var fires = fight.Combos.Puddles;
        if (ranIn != time) (ranIn, ranFrom) = (time, null);
        if (Seen < bar + (roll.BladeFirst ? 8.07f : 5.06f) || fires.Count == 0) return ranFrom ?? spot;
        ranFrom ??= fires.SelectMany(from => Enumerable.Range(0, 48).Select(i => from + new Vector2(MathF.Cos(i * MathF.Tau / 48f), MathF.Sin(i * MathF.Tau / 48f)) * 7.2f))
            .Where(to => MathF.Abs(to.X) < 19f && MathF.Abs(to.Y) < 14f && fires.All(fire => Vector2.Distance(fire, to) > 6.6f)
                && (roll.HitsTheMiddle ? MathF.Abs(to.X) > 8.2f : MathF.Abs(to.X) < 4.4f) && TfvPuddle.All.All(pool => Vector2.Distance(pool.At, to) > pool.Radius + 0.5f))
            .Cast<Vector2?>().MinBy(to => Vector2.Distance(to!.Value, Me));
        return ranFrom ?? spot;
    }

    private int ranIn = -1;
    private Vector2? ranFrom;

    // ---- towers, chains and the lash

    private Vector2 MyTower
    {
        get
        {
            const float off = 7.8f;
            var (west, east) = (new Vector2(-off, off), new Vector2(off, -off));
            // The two others take whichever is nearer.
            if (DoesAsOthers && Seat is M or R) return tower ??= Vector2.Distance(Me, west) < Vector2.Distance(Me, east) ? west : east;
            return Spot(new(-off, -off), new(off, off), east, west);
        }
    }

    private Vector2? tower;

    private Vector2 MyChainSpot
    {
        get
        {
            var spot = DoesAsOthers
                ? Spot(new(-10.5f, -13.9f), new(-17.5f, -6.8f), new(17.2f, 6f), new(10.5f, 13.9f))
                : state.ChainSpots == TfvChainSpots.Uptime
                    ? Spot(new(-10.3f, -13.6f), new(-17.4f, 6.5f), new(17.4f, -6.5f), new(10.3f, 13.6f))
                    : Spot(new(-10.2f, 0.2f), new(-18f, 13f), new(8.2f, -6.6f), new(18f, -13f));
            var aside = Aside(spot, atMost: 0.4f);
            return TfvPuddle.Of(TfvColour.Light).Any(pool => pool.Holds(aside)) ? spot : aside;
        }
    }

    // The tank before the others, the healer and the ranged a little behind the melee.
    private Vector2 InTheLash(int time, float mark)
    {
        if (lash.Time != time)
        {
            var planned = time switch { 0 => 0, 1 => 2, _ => 1 };
            if (DoesAsOthers && time < 2) planned = 2 - planned;
            lash = (time, fight.Spinelash.IsBroken(planned) ? Enumerable.Range(0, 3).First(window => !fight.Spinelash.IsBroken(window)) : planned);
        }
        var x = (lash.Window - 1) * 13.6f;
        if (Seen > mark + 5.5f && state.SpinelashOn[time] != Seat) x = fight.Grief!.Position.X;
        return time == 2
            ? new(x, Spot(new(0f, DoesAsOthers ? -5.4f : -3.3f), new(0f, 1.2f), new(0f, DoesAsOthers ? -1f : -2f), new(0f, 1.6f)).Y)
            : new Vector2(x, Spot(new(0f, -4f), new(0f, 1.8f), new(0f, 0.3f), new(0f, 3f)).Y) + new Vector2(MathF.Sin(play.AsideBearing * MathF.PI / 180f) * play.Aside, 0f);
    }

    private (int Time, int Window) lash = (-1, 0);

    // ---- the gaol

    // The tank by the wall farthest from Grief, and the two damage dealers behind the fonts of either side.
    private float East => DoesAsOthers ? -1f : 1f;

    private Vector2 MyCorner => Aside(Spot(new(-17.6f * East, 13f), new(0.4f, 13.2f), new(18.8f * East, -13.2f), new(-18.8f * East, -13.2f)), atMost: 0.6f);

    private TfvPuddle PoolBesideMyCorner => Seat switch
    {
        T => DoesAsOthers ? TfvPuddle.DarkEast : TfvPuddle.DarkSouth,
        H => TfvPuddle.LightSouth,
        M => DoesAsOthers ? TfvPuddle.LightWest : TfvPuddle.LightNorth,
        _ => DoesAsOthers ? TfvPuddle.DarkNorth : TfvPuddle.DarkWest,
    };

    private Vector2 InTheGaol(int time)
    {
        if (time < 2 && fight.Gaol.Taken != probe.Member(Seat)) return new(0f, -3f);
        var bar = time switch { 0 => 123.38f, 1 => 148.49f, _ => 459.25f };
        if (Seen < bar + 7.7f) return new(0.3f, -7.9f);
        // Behind him, on the side his tail isn't raised on.
        if (Seen < bar + 10.8f) return state.Tails[time] == TfvSide.West ? new(-3.6f, -12f) : new(3.6f, -12f);
        return new(0f, -9.4f);
    }

    private IReadOnlyList<Vector2> InTheHalves => Seat switch
    {
        H => [new(4.2f, 13.2f), new(-3f, 13.2f), new(-0.6f, 6.6f), new(7f, 11f)],
        M => [new(14f * East, -4.8f), new(17.4f * East, -10.8f), new(10.4f * East, -11.2f), new(11f * East, -4.2f)],
        _ => [new(-18.6f * East, -4.8f), new(-18.6f * East, -12.2f), new(-12.4f * East, -9.4f), new(-13.6f * East, -2.4f)],
    };

    private Vector2 FightsTheFonts
    {
        get
        {
            if (Seat == H) return new(-1.2f, 12f);
            if (Seat == R) return new(-16f * East, -11.4f);
            var mine = fight.Gaol.FontsUp.Where(font => font.X * East > 0f).OrderBy(font => font.Y).Concat(fight.Gaol.FontsUp.OrderBy(font => Vector2.Distance(font, Me))).ToList();
            return mine.Count == 0 ? new(16f * East, -4.8f) : mine[0] + new Vector2(3.2f * East, 1.2f);
        }
    }

    // ---- the eruptions

    // The next spot as each circle goes down round it, and out of every one that is down.
    private Vector2 OutOfTheEruptions(float first, IReadOnlyList<Vector2> spots)
    {
        var which = Seen < first ? 0 : Math.Min(3, 1 + (int)((Seen - first) / 2f));
        var spot = spots[which];
        foreach (var one in fight.Eruptions.Burning) firstSeen.TryAdd(one, fight.Now);
        var burning = fight.Eruptions.Burning.Where(one => firstSeen[one] <= Seen).ToList();
        if (burning.All(one => Vector2.Distance(one, spot) > 6.5f)) return spot;
        return TheRoom.Where(at => burning.All(one => Vector2.Distance(one, at) > 6.6f) && (!fight.Gaol.IsShut || Vector2.Distance(at, new(0f, -8f)) > 8f))
            .DefaultIfEmpty(spot).MinBy(at => Vector2.Distance(at, spot) + 0.6f * Vector2.Distance(at, Me));
    }

    private readonly Dictionary<Vector2, float> firstSeen = [];

    private static readonly Vector2[] TheRoom = [.. from x in Enumerable.Range(-19, 39) from z in Enumerable.Range(-14, 29) select new Vector2(x, z)];

    // The next one round when others hold it.
    private IReadOnlyList<Vector2> ToMyCorner
    {
        get
        {
            var way = DoesAsOthers ? Spot(new(1f, -1f), new(-1f, 1f), new(-1f, -1f), new(1f, 1f)) : Spot(new(-1f, -1f), new(1f, 1f), new(1f, -1f), new(-1f, 1f));
            return [way * new Vector2(0.5f, 1.2f), way * new Vector2(6.6f, 5.6f), way * new Vector2(12.8f, 9.6f), way * new Vector2(13.6f, 2.4f)];
        }
    }

    // ---- Sin Bearer

    private const float NextToIt = 1.2f, OutOfItsReach = 6f;

    private Vector2 MyPair => fight.Crime.Passes == 1
        ? Spot(new(0f, -6f), new(0.6f, -5.4f), new(-0.4f, 2.2f), new(0.4f, 2.8f))
        : Spot(new(0f, -6f), new(0.4f, 2.8f), new(0.6f, -5.4f), new(-0.4f, 2.2f));

    private Vector2 WithTheSin(Vector2 otherwise)
    {
        if (fight.Crime.Bearer is not { } bearer) return otherwise;
        var left = fight.Crime.GoesOff - fight.Now;
        var bears = All.First(role => probe.Member(role) == bearer);
        var hurries = fight.Crime.Passes switch { 0 => Seen is > 248.2f and < 255f, 1 => Seen is > 271.2f and < 278f, _ => false };
        if (bears == Seat)
        {
            if (hurries && Holds == TfvColour.Dark) return TfvPuddle.LightMiddle.At;
            return Holds == TfvColour.Light ? new(3.2f, -5.8f) : otherwise;
        }
        if (left > 4.5f && !(hurries && TfvVengeance.ColourOf(bearer) == TfvColour.Light)) return otherwise;
        var at = Where(bears);
        if (TakesItFrom(bears) == Seat) return at + new Vector2(0f, NextToIt);
        return Vector2.Distance(at, otherwise) > OutOfItsReach ? otherwise : at + (at.Y < 0f ? Vector2.UnitY : -Vector2.UnitY) * (OutOfItsReach + 0.8f);
    }

    private static readonly PartyRole[] All = [T, H, M, R];

    // Tank with melee and healer with ranged first and last, tank with healer and melee with ranged in between.
    private PartyRole TakesItFrom(PartyRole bearer)
    {
        PartyRole planned = fight.Crime.Passes == 1 ? bearer switch { T => H, H => T, M => R, _ => M } : bearer switch { T => M, M => T, H => R, _ => H };
        return TfvCrime.CanBear(probe.Member(planned)!) ? planned
            : All.Where(role => role != bearer && TfvCrime.CanBear(probe.Member(role)!)).DefaultIfEmpty(planned).MinBy(role => Vector2.Distance(Where(role), Where(bearer)));
    }

    // ---- the Flameborn

    // Which it hits, from when and from where, the turns it takes it by and the pool it ends in.
    private sealed record Lead(Vector2 Home, float At, Vector2 From, Vector2[] By, TfvPuddle Into);

    private static readonly Vector2 NorthWest = new(-17f, -12f), NorthEast = new(17f, -12f), SouthWest = new(-17f, 12f), SouthEast = new(17f, 12f);

    // Past the northern pool of light, which would burst it.
    private static readonly Vector2[] FromTheNorthEast = [new(6.5f, -10.9f), new(0f, -7.6f)];

    private IReadOnlyList<Lead> MyLeads => Seat switch
    {
        // One of the two in the north, or the other once that one is taken.
        T or M => DoesAsOthers == (Seat == T) ? [TheNorthEastern(366.4f), TheNorthWestern(367.4f)] : [TheNorthWestern(366.4f), TheNorthEastern(367.4f)],
        H => [new(SouthWest, 367.3f, new(0f, 13f), [], TfvPuddle.LightSouth)],
        _ => [new(SouthEast, 365.1f, new(19f, 0f), [], TfvPuddle.LightEast), new(Vector2.Zero, 368.3f, new(18.6f, 0f), [new(13f, 0.2f), new(14.4f, 7.6f), new(10f, 11.6f)], TfvPuddle.LightSouth)],
    };

    private static Lead TheNorthWestern(float at) => new(NorthWest, at, new(4f, -8f), [new(0f, -7.6f)], TfvPuddle.LightMiddle);

    private static Lead TheNorthEastern(float at) => new(NorthEast, at, new(-4f, -8f), FromTheNorthEast, TfvPuddle.LightWest);

    private readonly Dictionary<Vector2, int> turned = [];

    private Vector2 AmongTheFlameborn
    {
        get
        {
            var me = probe.Member(Seat)!;
            if (!fight.Flames.CanBeHit) return MyLeads[0].From;
            foreach (var lead in MyLeads)
            {
                if (fight.Flames.CameUpAt(lead.Home) is not { } born) continue;
                if (born is { IsUp: true, Owner: null })
                {
                    if (Seen >= lead.At && Vector2.Distance(Me, born.At) < Reaches) Hits(born);
                    return Vector2.Distance(Me, born.At) < Reaches ? Seen < lead.At ? lead.From : Me : lead.From;
                }
                if (fight.Flames.From(lead.Home) is not { IsUp: true } flame || flame.Owner != me) continue;
                return Tows(flame, lead);
            }
            return OutOfEverysWay();
        }
    }

    private static void Hits(TfvFlame flame) => Presses(AnAttack, flame.Enemy);

    // Stands beyond wherever it is to go next, on the line from it to there, with its ring's width to spare.
    private Vector2 Tows(TfvFlame flame, Lead lead)
    {
        var by = turned.GetValueOrDefault(lead.Home);
        while (by < lead.By.Length && (Vector2.Distance(flame.At, lead.By[by]) < 0.9f || flame.Size > 1 || flame.Becomes > 1)) turned[lead.Home] = ++by;
        var next = by < lead.By.Length ? lead.By[by] : lead.Into.At;
        var way = next - flame.At;
        if (way.Length() < 0.05f) return Me;
        way = Vector2.Normalize(way);
        var far = by < lead.By.Length ? MathF.Max(Vector2.Distance(next, flame.At) + 1f, flame.RingToCome + 3f) : MathF.Max(Vector2.Distance(next, flame.At) + 2f, flame.RingToCome + 3f);
        var stand = flame.At + way * far;
        for (; far > flame.RingToCome + 1.3f && OnTheFloor(stand) != stand; far -= 0.25f) stand = flame.At + way * far;
        return RoundARing(flame, OffTheOthers(flame, stand));
    }

    // Its partner's comes to the same spot, so it steps out from between the two.
    private Vector2 OffTheOthers(TfvFlame own, Vector2 stand)
    {
        bool IsFine(Vector2 at) => fight.Flames.Up.All(flame => Vector2.Distance(at, flame.At) > flame.RingToCome + (flame == own ? 1.3f : 2.2f));
        return IsFine(stand) && IsFine(Me) ? stand : TheRoom.Where(IsFine).DefaultIfEmpty(stand).MinBy(at => Vector2.Distance(at, stand) + 0.5f * Vector2.Distance(at, Me));
    }

    private Vector2 RoundARing(TfvFlame flame, Vector2 to)
    {
        var way = to - Me;
        if (way.Length() < 0.05f) return to;
        var along = Math.Clamp(Vector2.Dot(flame.At - Me, way) / way.LengthSquared(), 0f, 1f);
        var nearest = Me + way * along;
        if (Vector2.Distance(nearest, flame.At) > flame.RingToCome + 0.8f) return to;
        var out_ = nearest - flame.At;
        if (out_.Length() < 0.05f) out_ = new(-way.Y, way.X);
        return flame.At + Vector2.Normalize(out_) * (flame.RingToCome + 2.4f);
    }

    private Vector2 OutOfEverysWay()
    {
        bool IsFine(Vector2 at) => fight.Flames.Up.All(flame => Vector2.Distance(at, flame.At) > flame.RingToCome + 2.6f && OffItsWay(flame, at) > flame.RingToCome + 1.6f)
            && TfvPuddle.Of(TfvColour.Dark).All(pool => Vector2.Distance(pool.At, at) > pool.Radius + 0.8f);
        return IsFine(Me) ? Me : TheRoom.Where(IsFine).DefaultIfEmpty(Me).MinBy(at => Vector2.Distance(at, Me));
    }

    private static float OffItsWay(TfvFlame flame, Vector2 at)
    {
        if (flame.Owner is not { } owner) return float.PositiveInfinity;
        var way = new Vector2(owner.Position.X, owner.Position.Z) - flame.At;
        if (way.LengthSquared() < 0.01f) return float.PositiveInfinity;
        way = Vector2.Normalize(way) * MathF.Min(way.Length(), 7f);
        var along = Math.Clamp(Vector2.Dot(at - flame.At, way) / way.LengthSquared(), 0f, 1f);
        return Vector2.Distance(flame.At + way * along, at);
    }

    // ---- walking

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Me;
        var far = Vector2.Distance(at, to);
        ((FakeLocalPlayerInput)Natives.PlayerInput).MovementInputActive = far >= 0.01f;
        if (far < 0.01f) return;
        var toward = RoundThePools(at, to);
        var speed = play.Pace == TfvHumanPace.Sprinting && far >= SprintsWalksOf || hurries ? SprintSpeed : WalkSpeed;
        var next = at + (toward - at) / MathF.Max(0.001f, Vector2.Distance(at, toward)) * MathF.Min(Vector2.Distance(at, toward), speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(next.X - at.X, next.Y - at.Y)));
    }

    // Beside the first pool of the colour it doesn't hold that lies in its way, on the side it passes it on.
    private Vector2 RoundThePools(Vector2 at, Vector2 to)
    {
        const float room = 0.3f;
        var way = to - at;
        var inTheWay = TfvPuddle.All.Where(pool => pool.Colour != Holds && Vector2.Distance(pool.At, to) > pool.Radius + room && Vector2.Distance(pool.At, at) > pool.Radius)
            .Select(pool => (Pool: pool, Along: Vector2.Dot(pool.At - at, way) / way.LengthSquared()))
            .Where(one => one.Along is > 0f and < 1f && Vector2.Distance(at + way * one.Along, one.Pool.At) < one.Pool.Radius + room)
            .OrderBy(one => one.Along).Select(one => one.Pool).FirstOrDefault();
        if (inTheWay is null) return to;
        var toward = inTheWay.At - at;
        var side = way.X * toward.Y - way.Y * toward.X > 0f ? -1f : 1f;
        var off = MathF.Asin(MathF.Min(1f, (inTheWay.Radius + room + 0.05f) / toward.Length())) * side;
        var angle = MathF.Atan2(toward.Y, toward.X) + off;
        return OnTheFloor(at + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * MathF.Max(1f, toward.Length()));
    }

    private Vector2 Aside(Vector2 spot, float atMost = 1f)
    {
        var bearing = play.AsideBearing * MathF.PI / 180f;
        return spot + new Vector2(MathF.Sin(bearing), -MathF.Cos(bearing)) * MathF.Min(play.Aside, atMost);
    }

    private static Vector2 OnTheFloor(Vector2 spot) => Vector2.Clamp(spot, new(-19.4f, -14.4f), new(19.4f, 14.4f));
}
