using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amt.Pari;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Tests;

// How a scripted human plays its seat against Pari: by which of the two strats, its pace, how late it reacts to what it sees and
// how far off its spots it stands, toward `AsideBearing`, where a mechanic leaves room for it. `TheOtherWay` has it play what other
// parties do as readily: the sides, the walls, the tiles and the turns of the strat's spots the other way round. `LeftAndRight` has it
// share the last Kindled Flame as the strats' own document lays it out, the supports to the left and the DPS to the right.
internal sealed record AmtPariHumanPlay(int Strat, PartyRole Seat, AssHumanPace Pace, float Late, bool TheOtherWay = false, float Aside = 0f, float AsideBearing = 0f,
    bool LeftAndRight = false);

// It plays its party finder strat from what a player sees: the rugs, the glowing arms and the signs over them, the carpet the ice
// went under, the circles on the floor, the letters and the tethers. What is safe it works out for itself, from the shapes as the
// game draws them.
internal sealed class AmtPariHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;
    private const int Braindead = 0;

    private readonly AmtPariHumanPlay play;
    private AmtPariState state = null!;
    private PhaseClock clock = null!;
    private ScenarioProbe probe = null!;
    private float lastTick;
    private readonly Dictionary<string, Vector2> decided = [];

    private AmtPariHuman(AmtPariHumanPlay play) => this.play = play;

    // `until` stops the run there, on its own clock.
    public static ScenarioRun Play(AmtPariHumanPlay play, int seed, Action<AmtPariStateOverrides>? pin = null, float? until = null, Action<ScenarioProbe>? look = null)
        => ScenarioRun.Execute(typeof(AmtPariScenario), play.Strat, seed, new ScenarioRunOptions
        {
            StopAt = until,
            PlayerRole = play.Seat,
            Overrides = o => pin?.Invoke((AmtPariStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            Probe = new AmtPariHuman(play).Tick + look,
        });

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        probe = p;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((AmtPariScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(Flat(me.Position)), delta);
    }

    private Vector2 Her => state.Pari is { } her ? Flat(her.Position) : Vector2.Zero;

    private Vector2 Where(PartyRole role) => probe.Member(role) is { } member ? Flat(member.Position) : Vector2.Zero;

    private bool IsASupport => play.Seat is MainTank or RegenHealer;
    private bool IsRanged => play.Seat is RegenHealer or PhysRangedDps;
    private float WhicheverSide => play.TheOtherWay ? -1f : 1f;

    private Vector2 Goal(Vector2 at)
    {
        var seen = clock.Now - play.Late;
        if (seen < 0.3f && state.StartsAt == 0f) return at;
        return seen switch
        {
            >= 22.6f and < 31.2f => Aside(new Vector2(0f, 1f)),
            >= 31.2f and < 40.6f => OffHerRides(at, seen),
            >= 40.6f and < 45.75f => AtTheEndWall,
            >= 57f and < 66.7f => InTheClearCorner(seen),
            >= 94f and < 111.9f => AtHerCuts(seen),
            >= 149.7f and < 158.8f => OnMyTile,
            >= 164f and < 187.6f => Aside(new Vector2(0f, -3f)),
            >= 187.6f and < 211.42f => PastTheStains(at, seen),
            >= 211.42f and < 223.95f => ApartFromMyPartner(seen),
            >= 230.5f and < 239.5f => Aside(MyWall * 11f),
            >= 239.5f and < 247.95f => AtTheTowers(0, seen, locks: 246.06f),
            >= 247.95f and < 254.9f => AtTheTowers(1, seen, locks: 252.97f),
            >= 259.95f and < 266.8f => WithMyFlame,
            >= 288.35f and < 303.2f => BetweenTheCrosses(seen),
            _ => Loose,
        };
    }

    // The tank holds her to the north, and everybody else stands behind her.
    private Vector2 Loose
    {
        get
        {
            if (play.Seat == MainTank) return Aside(new Vector2(0f, -6.3f));
            var behind = Her - Where(MainTank);
            behind = behind.Length() < 1f ? new Vector2(0f, 1f) : Vector2.Normalize(behind);
            var right = RightOf(behind);
            return Inside(Aside(Her + play.Seat switch
            {
                MeleeDpsA => behind * 5.5f + right * 1.5f,
                RegenHealer => behind * 8f + right * 4f,
                _ => behind * 8f - right * 4f,
            }));
        }
    }

    // It makes up its mind where to stand once for each thing it dodges.
    private Vector2 Once(string dodge, Func<Vector2> spot) => decided.TryGetValue(dodge, out var there) ? there : decided[dodge] = spot();

    // The clear spot nearest to where it wants to be, with clear floor for `room` all round it, or as much as there is.
    private static Vector2 Nearest(Vector2 wish, float room, Func<Vector2, bool> clear, float walls = 19f)
    {
        for (var least = room; least > 0.15f; least -= 0.2f)
        {
            Vector2? best = null;
            for (var x = -walls; x <= walls; x += 0.5f)
            for (var z = -walls; z <= walls; z += 0.5f)
            {
                var spot = new Vector2(x, z);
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

    // ---- Fireflight

    private const float SecondRideBurns = 38.47f;

    private Vector2[] Rug => [new(0f, -20f), new(0f, 20f), new(state.FireflightSide == AmtSide.West ? -20f : 20f, 0f), new(state.FireflightSide == AmtSide.West ? 20f : -20f, 0f)];

    // On the side of her glowing arm as she looks along the rug, between its two ends.
    private bool ARideBurns(int leg, Vector2 spot) => SideBurns(Rug[leg], Rug[leg + 1], state.FireflightArm, spot);

    private static bool SideBurns(Vector2 from, Vector2 to, AmtArm arm, Vector2 spot, bool toTheFarWall = false)
    {
        var way = Vector2.Normalize(to - from);
        var along = Vector2.Dot(spot - from, way);
        var toTheRight = Vector2.Dot(spot - from, RightOf(way));
        return along >= 0f && (toTheFarWall || along <= Vector2.Distance(from, to)) && (arm == AmtArm.Right ? toTheRight > 0f : toTheRight < 0f);
    }

    // Where none of the three burns, if there is such a spot. Else by the wall her first ride spares, behind her as she sets off on
    // the second, and over the middle once that has gone by.
    private Vector2 OffHerRides(Vector2 at, float seen)
    {
        if (seen >= SecondRideBurns + 0.05f) return Once("the last ride", () => Nearest(at, 1.5f, spot => !ARideBurns(2, spot)));
        return Once("the first two rides", () =>
        {
            var clearOfAll = Nearest(new Vector2(0f, 1f), 1.5f, ClearOfAll);
            return ClearOfAll(clearOfAll) ? clearOfAll
                : Nearest(new Vector2(state.FireflightArm == AmtArm.Right ? 18.5f : -18.5f, 3f), 1.2f, spot => !ARideBurns(0, spot) && !ARideBurns(1, spot));
        });

        bool ClearOfAll(Vector2 spot) => Enumerable.Range(0, 3).All(leg => !ARideBurns(leg, spot));
    }

    private Vector2 AtTheEndWall
    {
        get
        {
            var end = Rug[3];
            var ahead = Vector2.Normalize(-end);
            if (state.FireflightShare == AmtShare.Stack) return Aside(end + ahead * 4.9f);
            var toTheRight = RightOf(ahead) * WhicheverSide;
            return play.Seat switch
            {
                MainTank => end + ahead * 1f + toTheRight * 5.8f,
                MeleeDpsA => end + ahead * 1f - toTheRight * 5.8f,
                RegenHealer => end + ahead * 6.2f + toTheRight * 3.1f,
                _ => end + ahead * 6.2f - toTheRight * 3.1f,
            };
        }
    }

    // ---- the Wheel

    private static readonly Vector2[] Corners = [new(-1f, -1f), new(1f, -1f), new(-1f, 1f), new(1f, 1f)];

    // The corner no clone's half covers, by the way each faces and the sign over it.
    private Vector2 InTheClearCorner(float seen)
    {
        var corner = Corners.Single(corner => state.Wheel.All(clone =>
            Vector2.Dot(corner * 15f - clone.Stands, new Vector2(MathF.Sin(clone.Faces), MathF.Cos(clone.Faces))) > 0f != (clone.Cuts == AmtHalf.Front)));
        var inner = seen < 64.2f ? 13f : 11.3f;
        if (state.WheelShare == AmtShare.Stack)
        {
            var isNear = play.Seat is MainTank or MeleeDpsA != play.TheOtherWay;
            return corner * (isNear ? 12.9f : 18.3f);
        }
        // Looking in from the corner the healer has the left and the melee the right.
        const float outer = 18.8f;
        var toItsOwnSide = RightOf(-corner) * WhicheverSide * (play.Seat == MeleeDpsA ? 1f : -1f);
        return play.Seat switch
        {
            MainTank => corner * inner,
            PhysRangedDps => corner * outer,
            _ => corner * (inner + outer) / 2f + toItsOwnSide * (outer - inner) / 2f,
        };
    }

    // ---- Four Long Nights

    private static readonly float[] NightsCut = [102.58f, 105.66f, 108.73f, 111.81f];

    // The tank and then the melee bait her near ones, the healer and then the ranged the far ones, or each two the other way round.
    private bool IBait(int cut)
    {
        var second = Enumerable.Range(0, cut).Any(before => state.Baits[before] == state.Baits[cut]) != play.TheOtherWay;
        return play.Seat == (state.Baits[cut] == AmtBait.Near ? second ? MeleeDpsA : MainTank : second ? PhysRangedDps : RegenHealer);
    }

    // She faces north and south by turns, and the sign shows which half burns, before her or behind.
    private static float ClearHalf(int cut, AmtHalf burns) => cut % 2 == 0 == (burns == AmtHalf.Front) ? 1f : -1f;

    private Vector2 AtHerCuts(float seen)
    {
        var cut = NightsCut.Count(gone => seen >= gone + 0.05f);
        if (cut >= NightsCut.Length) return Loose;
        var clear = ClearHalf(cut, state.Nights[cut]);
        // Out of the strip her arm leaves along the middle, until it has gone off.
        var deep = seen < 100.25f;
        if (!IBait(cut)) return Aside(new Vector2(WhicheverSide * 5.5f, clear * (deep ? 3.4f : 2.2f)), atMost: 0.6f);
        return state.Baits[cut] == AmtBait.Near ? new Vector2(0f, clear * (deep ? 3.4f : 1.6f)) : new Vector2(WhicheverSide * 11.8f, clear * (deep ? 3.4f : 2f));
    }

    // ---- Pari's Curse

    private static readonly Vector2[] Tiles = [.. new[] { -15f, -5f, 5f, 15f }.SelectMany(x => new[] { -15f, -5f, 5f, 15f }.Select(z => new Vector2(x, z)))];

    private static bool SameLane(Vector2 bauble, Vector2 spot) => MathF.Abs(bauble.X - spot.X) < 5f || MathF.Abs(bauble.Y - spot.Y) < 5f;

    // It has kept its eyes on the carpet the ice went under. Those who burn go to a tile its cross will reach, the one who doesn't
    // or the two to the tile it won't.
    private Vector2 OnMyTile
    {
        get
        {
            var ice = state.Shuffle.Middle[2];
            var toTheClone = new Vector2(1f, -1f);
            var clear = Tiles.Where(tile => !state.Shuffle.Fires.Any(fire => SameLane(fire, tile))
                && !SideBurns(toTheClone * 19.9f, toTheClone * -19.9f, state.Shuffle.CloneArm, tile + ClearOfTheClonesWay)).ToList();
            var wet = clear.Where(tile => SameLane(ice, tile)).OrderBy(tile => TurnFrom(-ClearOfTheClonesWay, tile)).ToList();
            var sharesTheStack = state.Curses[play.Seat] is AmtCurse.Stack or AmtCurse.Beside;
            var both = state.Burning == AmtBurning.BothSolitudes;
            if (sharesTheStack ? both : !state.Burns(play.Seat))
                return Aside(OffTheClonesWay(clear.Single(tile => !SameLane(ice, tile))), atMost: 0.6f);
            PartyRole[] order = [MainTank, MeleeDpsA, PhysRangedDps, RegenHealer];
            var takesTheFirst = sharesTheStack || both && order.First(role => state.Curses[role] is AmtCurse.FirstSolitude or AmtCurse.SecondSolitude) == play.Seat;
            return Aside(OffTheClonesWay(wet[takesTheFirst != play.TheOtherWay ? 0 : 1]), atMost: 0.6f);
        }
    }

    // The clone rides from the north-eastern corner to the south-western one: what lies on the side of its arm burns.
    private Vector2 ClearOfTheClonesWay => state.Shuffle.CloneArm == AmtArm.Right ? new Vector2(1f, 1f) * 0.7f : new Vector2(-1f, -1f) * 0.7f;

    private Vector2 OffTheClonesWay(Vector2 tile) => MathF.Abs(tile.X + tile.Y) < 1f ? tile + ClearOfTheClonesWay * 2.7f : tile;

    private static float TurnFrom(Vector2 from, Vector2 to)
    {
        var turn = Clockwise(to) - Clockwise(from);
        return turn < 0f ? turn + MathF.Tau : turn;

        static float Clockwise(Vector2 way) => MathF.Atan2(way.X, -way.Y);
    }

    // ---- Spurning Flames

    // As the northern wall's middle and then the eastern way stay clear, turned to the stains as they fell.
    private Vector2 Turned(Vector2 spot) => spot * state.Stains switch
    {
        AmtStains.NorthThenEast => new Vector2(1f, 1f),
        AmtStains.NorthThenWest => new Vector2(-1f, 1f),
        AmtStains.SouthThenEast => new Vector2(1f, -1f),
        _ => new Vector2(-1f, -1f),
    };

    // It sets off as pillars are drawn under the party or as a wave of stains goes off, and goes round the corners it has to.
    private (float From, Vector2[] By)[] Way => play.Strat == Braindead
        ?
        [
            (187.6f, [new(0f, -18.3f)]), (192.66f, [new(8.5f, -9f), new(18.6f, 0f)]), (197.68f, [new(8.5f, 8.5f), new(0f, 18.3f)]),
            (202.68f, [new(-8.5f, 8.5f), new(-18.6f, 0f)]), (207.69f, [new(0f, 0f)]),
        ]
        : IsRanged
        ?
        [
            (187.6f, [new(-8f, -18f)]), (192.66f, [new(-17.5f, -13.4f)]), (195.95f, [new(-18.6f, -8.9f)]), (197.68f, [new(-9.5f, -2f)]),
            (202.68f, [new(0.4f, -6.9f)]), (207.69f, [new(8f, 5f)]),
        ]
        :
        [
            (187.6f, [new(-8f, -18f)]), (192.66f, [new(1.5f, -9f), new(4.5f, -18.5f)]), (197.68f, [new(3f, -8f)]), (199.1f, [new(-9.5f, -2f)]),
            (202.68f, [new(0.4f, -6.9f)]), (207.69f, [new(8f, 5f)]),
        ];

    private float legSince;
    private int turnedOn;

    private Vector2 PastTheStains(Vector2 at, float seen)
    {
        var (from, by) = Way.Last(leg => seen >= leg.From);
        if (from != legSince) (legSince, turnedOn) = (from, 0);
        if (turnedOn < by.Length - 1 && Vector2.Distance(at, Turned(by[turnedOn])) < 0.4f) turnedOn++;
        var to = Turned(by[turnedOn]);
        return turnedOn < by.Length - 1 ? to : Aside(to, atMost: play.Strat == Braindead ? 0.6f : 0.3f);
    }

    private Vector2 ApartFromMyPartner(float seen)
    {
        if (play.Strat == Braindead)
            return 19.2f * new Vector2(WhicheverSide, 1f) * play.Seat switch
            {
                MainTank => new Vector2(-1f, -1f),
                PhysRangedDps => new(1f, -1f),
                RegenHealer => new(-1f, 1f),
                _ => new(1f, 1f),
            };

        // Two corners and the walls' middles round the open one: supports to the left of it, looking out at it from the middle.
        var open = Turned(new Vector2(1f, 1f));
        var isLeft = IsASupport != (play.TheOtherWay || state.Chained == AmtChained.TankWithHealer && !IsRanged);
        var corner = (isLeft ? -1f : 1f) * RightOf(open);
        if (IsRanged) return corner * 19f;
        var along = (open - corner) / 2f;
        var inner = (open + corner) / 2f * 19f;
        if (seen < 215.7f) return inner + along * 1f;
        return inner - along * (state.Chained == AmtChained.TankWithMelee ? 7.4f : 1f);
    }

    // ---- Doubling

    private Vector2 MyWall => WhicheverSide * play.Seat switch
    {
        MainTank => new Vector2(0f, -1f),
        RegenHealer => new(-1f, 0f),
        MeleeDpsA => new(1f, 0f),
        _ => new(0f, 1f),
    };

    private static Vector2 Out(AmtWall wall) => wall switch { AmtWall.North => new(0f, -1f), AmtWall.East => new(1f, 0f), AmtWall.South => new(0f, 1f), _ => new Vector2(-1f, 0f) };

    // Toward its glowing arm as it looks at the middle from its wall.
    private static Vector2 ItsHand(AmtDouble clone) => RightOf(-Out(clone.Wall)) * (clone.Arm == AmtArm.Right ? 1f : -1f);

    private Vector2 AtTheTowers(int set, float seen, float locks)
    {
        if (state.CloneIsOn.Count == 0) return MyWall * 11f;
        var mine = state.CloneIsOn.Single(clone => clone.Value == play.Seat).Key;
        var moving = state.Clones.Skip(set * 2).Take(2).ToList();
        var cutsMe = moving.Contains(mine);
        var tower = Once($"tower {set}", () =>
        {
            // The two whose clones move now take the towers on those clones' hands, the others one each of what is left.
            var theirs = moving.Select(TowerOnItsHand).ToList();
            if (cutsMe) return TowerOnItsHand(mine);
            var left = state.Towers[set].Except(theirs).ToList();
            var toTheEast = (Out(mine.Wall) + ItsHand(mine)).X > 0f;
            return left.OrderBy(one => one.X > 0f == toTheEast ? 0 : 1).First();
        });
        var from = Out(mine.Wall) * 19.9f;
        if (seen < locks + 0.02f)
        {
            var aside = cutsMe ? ToTheHandOf(mine, tower - from) * 2f : Vector2.Zero;
            return Vector2.Clamp(tower + aside, new Vector2(-17.2f), new Vector2(17.2f));
        }
        var cuts = moving.Where(state.CloneGoesTo.ContainsKey).Select(clone => (From: Out(clone.Wall) * 19.9f, To: state.CloneGoesTo[clone], clone.Arm)).ToList();
        return Once($"off the cuts {set}", () => NearestInTheTower(tower, cutsMe ? tower - ToTheHandOf(mine, tower - from) * 2f : tower,
            spot => !cuts.Any(cut => SideBurns(cut.From, cut.To, cut.Arm, spot, toTheFarWall: true))));

        Vector2 TowerOnItsHand(AmtDouble clone) => state.Towers[set].Single(one => Vector2.Dot(one, Out(clone.Wall)) > 0f && Vector2.Dot(one, ItsHand(clone)) > 0f);
    }

    private static Vector2 ToTheHandOf(AmtDouble clone, Vector2 way) => RightOf(Vector2.Normalize(way)) * (clone.Arm == AmtArm.Right ? 1f : -1f);

    private static Vector2 NearestInTheTower(Vector2 tower, Vector2 wish, Func<Vector2, bool> clear)
        => Nearest(wish, 1.8f, spot => clear(spot) && Vector2.Distance(spot, tower) < 3.4f);

    // ---- Kindled Flame and Charmed Flight

    // Two and two at either end of the one tile no lit bauble burns.
    private Vector2 WithMyFlame
    {
        get
        {
            var clear = Tiles.Single(tile => MathF.Max(MathF.Abs(tile.X), MathF.Abs(tile.Y)) < 6f && !state.Kindled.Fires.Any(fire => SameLane(fire, tile)));
            if (play.LeftAndRight) return LeftOrRight(clear / 5f);
            var asEver = state.Flames.Contains(MainTank) != state.Flames.Contains(MeleeDpsA);
            var isNear = play.Seat switch { MeleeDpsA => true, PhysRangedDps => false, MainTank => asEver, _ => !asEver };
            return clear / 5f * (isNear != play.TheOtherWay ? 1.6f : 8.4f);
        }
    }

    // As the document's plan draws it: how far out toward the tile's corner, and how far to the right of that way as they look back in.
    // The tank and the melee trade when both flames are on one side.
    private Vector2 LeftOrRight(Vector2 way)
    {
        var bothOnOneSide = state.Flames.Contains(MainTank) == state.Flames.Contains(RegenHealer);
        var (deep, right) = play.Seat switch
        {
            RegenHealer => (4.2f, -2.2f),
            PhysRangedDps => (4.55f, 2.95f),
            MainTank => bothOnOneSide ? (4.5f, 1.7f) : (4.75f, -3.15f),
            _ => bothOnOneSide ? (4.75f, -3.15f) : (4.5f, 1.7f),
        };
        return way * deep + RightOf(-way) * right;
    }

    private static readonly float[] CharmedCut = [293.87f, 296.93f, 300.02f, 303.09f];

    private Vector2 BetweenTheCrosses(float seen)
    {
        var set = CharmedCut.Count(gone => seen >= gone + 0.05f);
        if (set >= CharmedCut.Length) return Loose;
        const float besideTheMiddle = 1.9f;
        var eastBurns = state.Baubles[set].Any(bauble => MathF.Abs(bauble.X - besideTheMiddle) < 5f);
        return new Vector2(eastBurns ? -besideTheMiddle : besideTheMiddle, ClearHalf(set, state.CharmedNights[set]) * (seen < 291.55f ? 3.4f : 2.3f));
    }

    // ---- walking

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = Flat(me.Position);
        var far = Vector2.Distance(at, to);
        if (far < 0.01f) return;
        var speed = play.Pace == AssHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        var next = at + (to - at) / far * MathF.Min(far, speed * delta);
        me.SetPosition(new Placement(new Vector3(next.X, 0f, next.Y), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot, float atMost = 1f) => play.Aside == 0f ? spot : spot + Bearing(play.AsideBearing) * MathF.Min(play.Aside, atMost);

    private static Vector2 Inside(Vector2 spot) => Vector2.Clamp(spot, new Vector2(-19f), new Vector2(19f));

    // Of somebody who looks that way.
    private static Vector2 RightOf(Vector2 way) => new(-way.Y, way.X);

    // Clockwise from the north.
    private static Vector2 Bearing(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);
}
