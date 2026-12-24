using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amr.Moko;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// How a scripted human plays its seat against Moko: by which of the two strats, its pace, how late it reacts to what it sees and
// how far off its spots it stands, toward `AsideBearing`, where a mechanic leaves room for it.
internal sealed record AmrMokoHumanPlay(int Strat, PartyRole Seat, AssHumanPace Pace, float Late, float Aside = 0f, float AsideBearing = 0f);

// It plays its party finder strat from what a player sees: the blades over his head and the shadows', the lines on the floor, the
// claws and the archers. What is safe it works out for itself, from the shapes as the game draws them.
internal sealed class AmrMokoHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;
    private const int Eu = 0;

    private readonly AmrMokoHumanPlay play;
    private AmrMokoState state = null!;
    private PhaseClock clock = null!;
    private ScenarioProbe probe = null!;
    private float lastTick;
    private readonly Dictionary<string, Vector2> decided = [];

    private AmrMokoHuman(AmrMokoHumanPlay play) => this.play = play;

    // `until` stops the run there, on its own clock.
    public static ScenarioRun Play(AmrMokoHumanPlay play, int seed, Action<AmrMokoStateOverrides>? pin = null, float? until = null)
        => ScenarioRun.Execute(typeof(AmrMokoScenario), play.Strat, seed, new ScenarioRunOptions
        {
            StopAt = until,
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((AmrMokoStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            Probe = new AmrMokoHuman(play).Tick,
        });

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        probe = p;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((AmrMokoScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked) return;
        var (spot, looks) = Goal(Flat(me.Position));
        Walk(me, spot, looks, delta);
    }

    private readonly record struct Aim(Vector2 Spot, float? Looks = null)
    {
        public static implicit operator Aim(Vector2 spot) => new(spot);
    }

    private Placement Him => state.Moko!.Placement();

    private Vector2 Where(PartyRole role) => probe.Member(role) is { } member ? Flat(member.Position) : Vector2.Zero;

    private bool IsASupport => play.Seat is MainTank or RegenHealer;

    private Vector2 Quarter => new(play.Seat is MainTank or RegenHealer ? -1f : 1f, play.Seat is MainTank or MeleeDpsA ? -1f : 1f);

    private Aim Goal(Vector2 at)
    {
        var seen = clock.Now - play.Late;
        if (seen < 0.3f && state.StartsAt == 0f) return at;
        return seen switch
        {
            >= 24f and < 42.5f => BehindTheBlades(0, at, 35.7f, 38.8f),
            >= 44.5f and < 62.6f => BehindTheBlades(1, at, 56f, 59.1f),
            >= 62.6f and < 71.8f => OutOfTheSlice,
            >= 78f and < 101f => EitherSide,
            >= 101f and < 113f => FirstCorner(at, seen),
            >= 113f and < 121f => Debuff(state.FirstDebuff == AmrDebuff.Flame ? AmrDebuff.Pyre : AmrDebuff.Flame, Across(state.FirstCorner)),
            >= 147.6f and < 161.4f => AtTheShadows(state.Twins[0], at, seen, edgeShows: 149.4f, jump: 155.57f),
            >= 168.2f and < 182.2f => AtTheShadows(state.Twins[1], at, seen, edgeShows: 170.05f, jump: 176.40f),
            >= 198.7f and < 204.2f => Aside(Vector2.Normalize(Quarter) * 3.4f),
            >= 204.2f and < 213.9f => EitherSide,
            >= 213.9f and < 239.5f => BetweenTheWaves(at, seen),
            >= 239.5f and < 247.4f => BehindTheBlades(2, at, 240.7f, 243.8f),
            >= 268.6f and < 295.3f => AtTheSoldiers(seen),
            >= 296.4f and < 315f => BehindTheBlades(3, at, 308.1f, 311.2f),
            >= 315f and < 331.7f => OutOfTheSlice,
            _ => Loose,
        };
    }

    private Vector2 Loose => Aside(play.Seat switch
    {
        MainTank => new(0f, -6.3f),
        MeleeDpsA => new(2f, 5f),
        RegenHealer => new(-4f, 8f),
        _ => new(4f, 9f),
    });

    private Vector2 OutOfTheSlice => Flat(Him.Position) + play.Seat switch
    {
        MainTank => new(0f, -6.2f),
        MeleeDpsA => new(1.5f, 6f),
        RegenHealer => new(-3f, 7f),
        _ => new(3f, 8f),
    };

    private Vector2 EitherSide => Aside(new Vector2(IsASupport ? -12f : 12f, Quarter.Y));

    // ---- his cuts

    // Whether a spot is in the three quarters round a blade's side of the way its swinger faces.
    private static bool Cuts(Vector2 at, Vector2 from, float faces, AmrBlade blade, float reach = 60f)
    {
        var toIt = at - from;
        if (toIt.Length() > reach) return false;
        var side = faces - (int)blade * MathF.PI / 2f;
        return MathF.Cos(MathF.Atan2(toIt.X, toIt.Y) - side) > -MathF.Sqrt(0.5f);
    }

    // The first cut after a jump comes later the farther he or the shadows have to turn, so it goes by what it sees.
    private bool SawTheFirstCut(float seen) => seen >= state.FirstCutLandsAt + 0.1f;

    private static bool Lands(Vector2 at, Vector2 from, float faces, AmrCut cut)
        => Cuts(at, from, faces, cut.Blade) || Vector2.Distance(at, from) <= 6f == (cut.Form == AmrForm.Orange);

    // Each cut's spot as the one before has gone off, by the blades it saw over his head: the clear one nearest to it that leaves a
    // yalm and a quarter all round.
    private Vector2 BehindTheBlades(int triple, Vector2 at, float firstOff, float secondOff)
    {
        var seen = clock.Now - play.Late;
        var cuts = state.Triples[triple];
        var him = Flat(Him.Position);
        var on = seen < firstOff ? 0 : seen < secondOff ? 1 : 2;
        // He turns for the next cut a little after it is due to be walked to.
        var faced = StartedFacing(triple);
        for (var i = 0; i < on; i++) faced -= (int)cuts[i].Blade * MathF.PI / 2f;
        return Once($"cut {triple} {on}", () => Nearest(at, him, 11f, 1.25f, spot => !Lands(spot, him, faced, cuts[on])));
    }

    private readonly float?[] startedFacing = new float?[4];

    private float StartedFacing(int triple) => startedFacing[triple] ??= Him.Rotation;

    // It makes up its mind where to stand once for each thing it dodges.
    private Vector2 Once(string dodge, Func<Vector2> spot) => decided.TryGetValue(dodge, out var there) ? there : decided[dodge] = spot();

    // The clear spot nearest to where it wants to be, with clear floor for `room` all round it, or as much as there is.
    private Vector2 Nearest(Vector2 wish, Vector2 round, float reach, float room, Func<Vector2, bool> clear)
    {
        for (var least = room; least > 0.15f; least -= 0.2f)
        {
            Vector2? best = null;
            for (var x = -reach; x <= reach; x += 0.5f)
            for (var z = -reach; z <= reach; z += 0.5f)
            {
                var spot = round + new Vector2(x, z);
                if (MathF.Max(MathF.Abs(spot.X), MathF.Abs(spot.Y)) > 19.6f) continue;
                if (best is { } sofar && Vector2.Distance(sofar, wish) <= Vector2.Distance(spot, wish)) continue;
                if (!clear(spot) || !AllRound(spot, least, clear)) continue;
                best = spot;
            }
            if (best is { } found) return found;
        }
        return wish;
    }

    private static bool AllRound(Vector2 spot, float room, Func<Vector2, bool> clear)
    {
        for (var way = 0; way < 8; way++)
            if (!clear(spot + Bearing(45f * way) * room)) return false;
        return true;
    }

    // ---- Scarlet

    private static AmrCorner Across(AmrCorner corner) => corner switch
    {
        AmrCorner.NorthWest => AmrCorner.SouthWest,
        AmrCorner.SouthWest => AmrCorner.NorthWest,
        AmrCorner.NorthEast => AmrCorner.SouthEast,
        _ => AmrCorner.NorthEast,
    };

    private static Vector2 Toward(AmrCorner corner) => Bearing(corner switch
    {
        AmrCorner.NorthEast => 45f, AmrCorner.SouthEast => 135f, AmrCorner.SouthWest => 225f, _ => 315f,
    });

    private static bool ClearOfTheLines(Vector2 at, AmrCorner corner)
        => Vector2.Dot(at, Toward(corner)) > 15f && (corner is AmrCorner.NorthWest or AmrCorner.NorthEast ? at.Y < -5f : at.Y > 5f);

    private bool IsTheTethered => state.FleetingAt == play.Seat;

    private Aim FirstCorner(Vector2 at, float seen)
    {
        var way = Toward(state.FirstCorner);
        if (seen < 109.13f)
        {
            if (!IsTheTethered) return Aside(way * 17.3f, atMost: 0.6f);
            // The quarter his blade leaves is toward the middle.
            var looks = Rotation(way) + (int)state.FleetingBlade * MathF.PI / 2f;
            return new Aim(way * 24.3f, looks);
        }
        if (!SawTheFirstCut(seen))
        {
            var (him, faces) = (Flat(Him.Position), Him.Rotation);
            if (Vector2.Dot(him, way) < 10f) return at;
            return Once("Fleeting", () => Nearest(Debuff(state.FirstDebuff, state.FirstCorner), way * 18f, 7f, 1.2f,
                spot => !Cuts(spot, him, faces, state.FleetingBlade) && ClearOfTheLines(spot, state.FirstCorner)));
        }
        return Debuff(state.FirstDebuff, state.FirstCorner);
    }

    // Two and two for the Pyres, supports on the side of the east or the west wall; and all apart for the Flames.
    private Vector2 Debuff(AmrDebuff debuff, AmrCorner corner)
    {
        var way = Toward(corner);
        var alongTheSideWall = new Vector2(way.X, -way.Y);
        if (debuff == AmrDebuff.Pyre) return way * 19.3f + alongTheSideWall * (IsASupport ? 3.9f : -3.9f);
        if (IsTheTethered) return way * 24.3f;
        var halfIsWhole = IsASupport != state.FleetingAt is MainTank or RegenHealer;
        if (halfIsWhole && play.Seat is MainTank or MeleeDpsA) return way * 16.9f;
        return way * 18f + alongTheSideWall * (IsASupport ? 5.6f : -5.6f);
    }

    // ---- the shadows

    private bool IsTethered(AmrTwins twins, PartyRole role) => twins.Shadows.Any(twin => twin.On == role);

    private Vector2 MyWall(AmrTwins twins)
    {
        var first = play.Strat == Eu ? FirstWallInEurope(twins) : FirstWallInAmerica(twins);
        return (twins.Claws == AmrClaws.EastAndWest ? new Vector2(0f, -1f) : new Vector2(-1f, 0f)) * (first ? 1f : -1f);
    }

    // Supports the northern or western one, DPS the other; tank and melee trade when both supports or both DPS are tethered.
    private bool FirstWallInEurope(AmrTwins twins)
    {
        var alike = IsTethered(twins, MainTank) == IsTethered(twins, RegenHealer);
        return alike && play.Seat is MainTank or MeleeDpsA ? !IsASupport : IsASupport;
    }

    // With the tethered one of its half; and with both of a half tethered, tank with ranged and healer with melee. The western
    // shadow's player goes west, and north where that is no wall to go to.
    private bool FirstWallInAmerica(AmrTwins twins)
    {
        var mine = play.Seat;
        if (!IsTethered(twins, mine))
        {
            var ownHalf = mine switch { MainTank => RegenHealer, RegenHealer => MainTank, MeleeDpsA => PhysRangedDps, _ => MeleeDpsA };
            var otherHalf = mine switch { MainTank => PhysRangedDps, RegenHealer => MeleeDpsA, MeleeDpsA => RegenHealer, _ => MainTank };
            mine = IsTethered(twins, ownHalf) ? ownHalf : otherHalf;
        }
        return twins.Shadows.Single(twin => twin.On == mine).Stands.X < 0f;
    }

    private static bool ClawsReach(Vector2 at, AmrClaws claws)
    {
        var claw = claws == AmrClaws.EastAndWest ? new Vector2(25f, 0f) : new Vector2(0f, 25f);
        return Vector2.Distance(at, claw) <= 27f || Vector2.Distance(at, -claw) <= 27f;
    }

    private Aim AtTheShadows(AmrTwins twins, Vector2 at, float seen, float edgeShows, float jump)
    {
        var wall = MyWall(twins);
        var tethered = IsTethered(twins, play.Seat);
        if (seen < edgeShows) return Aside(wall * 16f, atMost: 0.5f);
        if (seen < jump)
        {
            var spot = (twins.Edge, tethered) switch
            {
                (AmrEdge.Near, false) => 12.1f,
                (AmrEdge.Near, true) => 18.9f,
                (AmrEdge.Far, false) => 19.2f,
                _ => 12.6f,
            };
            return new Aim(wall * spot, tethered ? Rotation(twins.Edge == AmrEdge.Near ? wall : -wall) : null);
        }

        var mine = twins.Shadows.Select(twin => (Twin: twin, Shadow: state.Shadows.GetValueOrDefault(twin.On)))
            .Where(one => one.Shadow is not null).OrderByDescending(one => Vector2.Dot(Flat(one.Shadow!.Position), wall)).FirstOrDefault();
        if (mine.Shadow is not { } shadow || Vector2.Dot(Flat(shadow.Position), wall) < 9f) return at;
        var (from, faces) = (Flat(shadow.Position), shadow.Rotation);
        // Whoever is bound has seen the second blade long since, and walks the moment it can.
        var first = !SawTheFirstCut(tethered ? seen : clock.Now);
        var blade = first ? AmrBlade.Front : mine.Twin.SecondBlade;
        var room = first ? 1.2f : 0.9f;
        return Once($"shadow {jump} {first}", () => Nearest(first ? at : from, from, 6f, room, spot => !Cuts(spot, from, faces, blade, 23f) && !ClawsReach(spot, twins.Claws)));
    }

    // ---- Azure

    private const float Second = 1f, Stride = 1.5f;
    private static readonly float[] Glow = [213.90f, 216.92f, 219.89f, 222.93f];
    private static readonly float[] WavesAfter = [1.43f, 3.47f, 5.48f, 7.49f, 9.49f];
    private List<Vector2>? walks;
    private float plannedAt;

    private static float FromTheLine(Vector2 at, AmrLine line) => line switch
    {
        AmrLine.NorthRow => MathF.Abs(at.Y + 10f),
        AmrLine.SouthRow => MathF.Abs(at.Y - 10f),
        AmrLine.Falling => MathF.Abs(at.X - at.Y) / MathF.Sqrt(2f),
        _ => MathF.Abs(at.X + at.Y) / MathF.Sqrt(2f),
    };

    // It knows of the lines it has seen glow, and works out every half second where it can stand for the next six.
    private Vector2 BetweenTheWaves(Vector2 at, float seen)
    {
        if (walks is null || clock.Now - plannedAt >= Second / 2f)
        {
            plannedAt = clock.Now;
            walks = Plan(at, seen);
        }
        var ahead = Math.Min((int)((clock.Now - plannedAt) / (Second / 4f)) + 1, walks.Count - 1);
        return walks[ahead];
    }

    private List<Vector2> Plan(Vector2 at, float seen)
    {
        var known = Enumerable.Range(0, Glow.Length).Where(i => seen >= Glow[i]).ToList();
        var hits = known.SelectMany(i => WavesAfter.Select((after, wave) => (At: Glow[i] + 6.98f + after, Line: state.Upwells[i], From: (wave + 1) * 5f, To: (wave + 2) * 5f))
            .Prepend((At: Glow[i] + 6.7f, Line: state.Upwells[i], From: -1f, To: 5f))).ToList();
        const int steps = 24, half = 12;
        var spots = new List<Vector2>();
        for (var x = -half; x <= half; x++)
        for (var z = -half; z <= half; z++) spots.Add(at + new Vector2(x, z) * Stride);
        var home = clock.Now > 231f ? Nearest(Vector2.Zero, Vector2.Zero, 9f, 1.25f, spot => !Lands(spot, Vector2.Zero, MathF.PI, state.Triples[2][0])) : Vector2.Zero;
        var cost = new float[spots.Count];
        Array.Fill(cost, float.PositiveInfinity);
        cost[spots.FindIndex(spot => spot == at)] = 0f;
        var came = new int[steps + 1, spots.Count];
        const int wide = 2 * half + 1;
        for (var step = 1; step <= steps; step++)
        {
            var now = clock.Now + step * Second / 4f;
            var due = hits.Where(hit => MathF.Abs(hit.At - now) <= Second / 4f).ToList();
            var next = new float[spots.Count];
            Array.Fill(next, float.PositiveInfinity);
            for (var i = 0; i < spots.Count; i++)
            {
                if (float.IsPositiveInfinity(cost[i])) continue;
                for (var dx = -1; dx <= 1; dx++)
                for (var dz = -1; dz <= 1; dz++)
                {
                    var (x, z) = (i / wide + dx, i % wide + dz);
                    if (dx != 0 && dz != 0 || x < 0 || z < 0 || x >= wide || z >= wide) continue;
                    var j = x * wide + z;
                    if (MathF.Max(MathF.Abs(spots[j].X), MathF.Abs(spots[j].Y)) > 19f) continue;
                    var walked = cost[i] + (dx == 0 && dz == 0 ? 0f : 0.05f) + Vector2.Distance(spots[j], home) * 0.003f
                        + due.Sum(hit => Danger(FromTheLine(spots[j], hit.Line), hit.From, hit.To));
                    if (walked >= next[j]) continue;
                    next[j] = walked;
                    came[step, j] = i;
                }
            }
            cost = next;
        }
        var ends = Enumerable.Range(0, spots.Count).MinBy(i => cost[i] + Vector2.Distance(spots[i], home) * 0.05f);
        var path = new List<Vector2>();
        for (var step = steps; step >= 0; step--)
        {
            path.Add(spots[ends]);
            ends = came[step, ends];
        }
        path.Reverse();
        return path;
    }

    private static float Danger(float away, float from, float to)
    {
        var outside = MathF.Max(from - away, away - to);
        return outside <= 0.25f ? 100f : outside < 1f ? 1f - outside : 0f;
    }

    // ---- Soldiers of Death

    private bool ArrowsLand(Vector2 at) => state.Archers.Any(archer => Vector2.Distance(at, archer.Shoots) <= (archer.Form == AmrForm.Blue ? 20f : 10f));

    private Vector2 MyWallAtTheSoldiers
    {
        get
        {
            var clear = new[] { new Vector2(0f, -1f), new(1f, 0f), new(0f, 1f), new(-1f, 0f) }.Where(wall => !ArrowsLand(wall * 18.9f)).ToList();
            var northOrSouth = clear.Single(wall => wall.X == 0f);
            var eastOrWest = clear.Single(wall => wall.Y == 0f);
            var blue = state.Archers.Single(archer => archer.Form == AmrForm.Blue);
            var supports = play.Strat == Eu || MathF.Abs(blue.Stands.X) > 20f ? northOrSouth : eastOrWest;
            return IsASupport ? supports : supports == northOrSouth ? eastOrWest : northOrSouth;
        }
    }

    // Beside each other with their backs to each other, so that each other's shadow has cut behind it; then both between the two, and
    // in from the wall as the second blades leave the middle of the floor clear.
    private Aim AtTheSoldiers(float seen)
    {
        var wall = MyWallAtTheSoldiers;
        if (seen < 282f) return Aside(wall * 16.5f, atMost: 0.5f);
        var toTheRight = new Vector2(-wall.Y, wall.X);
        var away = state.Soldiers.Single(twin => twin.On == play.Seat).SecondBlade == AmrBlade.Right ? -toTheRight : toTheRight;
        if (seen < 288.03f) return new Aim(wall * 19.1f + away * 4.5f, Rotation(away));
        return !SawTheFirstCut(seen) ? wall * 18.8f + away * 0.3f : wall * 12.6f + away * 0.4f;
    }

    // ---- walking

    private void Walk(SimCharacter me, Vector2 to, float? looks, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f)
        {
            if (looks is { } turned && MathF.Cos(me.Rotation - turned) < 0.9999f) me.SetPosition(new Placement(me.Position, turned));
            return;
        }
        var speed = play.Pace == AssHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), Rotation(to - at)));
    }

    private Vector2 Aside(Vector2 spot, float atMost = 1f) => play.Aside == 0f ? spot : spot + Bearing(play.AsideBearing) * MathF.Min(play.Aside, atMost);

    private static float Rotation(Vector2 way) => MathF.Atan2(way.X, way.Y);

    // Clockwise from the north.
    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
