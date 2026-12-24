using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Amr.Shishio;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// How a scripted human plays its seat against Shishio beside the strat of index `Strat` (EU 0, NA 1): its pace, how late it
// reacts to what it sees, how far off its spots it stands, toward `AsideBearing`, and whether it takes the farther of two
// towers or corners.
internal sealed record AmrShishioHumanPlay(PartyRole Seat, AssHumanPace Pace, float Late, int Strat = 0, float Aside = 0f, float AsideBearing = 0f, bool TakesTheFarther = false);

// It plays the party finder strat from what a player sees: the arms the thralls raise, its own debuffs, the ghosts where they
// are, and each line and cloud only once it shows.
internal sealed class AmrShishioHuman
{
    private const float WalkSpeed = 6f, SprintSpeed = 7.8f, SprintsWalksOf = 8f;

    private readonly AmrShishioHumanPlay play;
    private AmrShishioState state = null!;
    private PhaseClock clock = null!;
    private float lastTick;

    private AmrShishioHuman(AmrShishioHumanPlay play) => this.play = play;

    public static ScenarioRun Play(AmrShishioHumanPlay play, int seed, Action<AmrShishioStateOverrides>? pin = null, float? stopAt = null, Action<ScenarioProbe>? watch = null)
        => ScenarioRun.Execute(typeof(AmrShishioScenario), play.Strat, seed, new ScenarioRunOptions
        {
            PlayerRole = play.Seat,
            StopAt = stopAt,
            Overrides = o => pin?.Invoke((AmrShishioStateOverrides)o),
            Takeovers = [new Takeover(0f, null)],
            Probe = new AmrShishioHuman(play).Tick + watch,
        });

    private void Tick(ScenarioProbe p)
    {
        var delta = p.Time - lastTick;
        lastTick = p.Time;
        if (p.Member(play.Seat) is not { } me || !me.IsAlive()) return;
        if (state is null)
        {
            state = ((AmrShishioScenario)p.Game.ActiveScenario!).LastState!;
            clock = new PhaseClock(p.World.Events, state.StartsAt);
        }
        if (delta <= 0f || me.MovementLocked) return;
        Walk(me, Goal(p, me), delta);
    }

    private Vector2 Him => state.Shishio!.Position.Flat();

    private Vector2 Goal(ScenarioProbe p, SimCharacter me)
    {
        var seen = clock.Now - play.Late;
        var at = me.Position.Flat();
        if (seen < 0.3f && state.StartsAt == 0f) return at;
        return seen switch
        {
            < 26.2f => Aside(Loose),
            < 43.2f => PastTheClouds(at, state.FirstClouds),
            < 55.9f => AroundHim,
            < 64.1f => Aside(0.4f * Quarter),
            < 77.4f => Aside(BesideHisWay),
            < 97.2f => Aside(Loose),
            < 107.4f => Aside(InTheSafeSquare(state.Thralls[0])),
            < 114.4f => Aside(InTheSafeSquare(state.Thralls[1])),
            < 135.4f => Aside(Loose),
            < 154.6f => PastTheLines(at, state.FirstLines),
            < 163.8f => Aside(Loose),
            < 169.4f => Aside(RoundHim(near: state.SecondVortex == AmrVortex.InThenOut)),
            < 173.4f => Aside(RoundHim(near: state.SecondVortex == AmrVortex.OutThenIn)),
            < 190.8f => Aside(Loose),
            _ when clock.Now is > 190.8f and < 212.4f => PastTheGhosts(p, at),
            < 219.7f => Loose,
            < 230.9f => AroundHim,
            < 247.8f => Aside(Loose),
            < 264.5f => PastTheClouds(at, state.LastClouds),
            < 286.0f => Aside(Loose),
            < 309.4f => PastTheLines(at, state.LastLines),
            < 315.4f => Aside(Loose),
            < 321.0f => Aside(RoundHim(near: state.LastVortex == AmrVortex.InThenOut)),
            < 325.0f => Aside(RoundHim(near: state.LastVortex == AmrVortex.OutThenIn)),
            _ => Aside(Loose),
        };
    }

    private Vector2 Loose => play.Seat switch
    {
        MainTank => new(0f, -5f),
        MeleeDpsA => new(2f, 4f),
        RegenHealer => new(-4f, 5f),
        _ => new(4f, 5f),
    };

    private Vector2 Quarter => new(play.Seat is MainTank or RegenHealer ? -2f : 2f, play.Seat is MainTank or MeleeDpsA ? -2f : 2f);

    // The tank north of him, everyone else beside him: out of the line in front and of the quarter behind.
    private Vector2 AroundHim
    {
        get
        {
            if (play.Seat == MainTank) return Aside(new(0f, -8f));
            var ahead = new Vector2(MathF.Sin(state.Shishio!.Rotation), MathF.Cos(state.Shishio.Rotation));
            var right = new Vector2(-ahead.Y, ahead.X);
            return Him + right * (play.Seat == RegenHealer ? -9.5f : 9.5f) - ahead * 1.5f;
        }
    }

    // On the side he does not turn to, north or south of the rings he runs through third.
    private Vector2 BesideHisWay
    {
        get
        {
            var third = state.NoblePursuit[2];
            return new(-MathF.Sign(third.From.X) * 9f, MathF.Abs(third.To.X - third.From.X) < 1f ? -4.5f : 5f);
        }
    }

    // ---- the thralls and the Wails

    private static bool Swiped(AmrThrall thrall, Vector2 spot)
    {
        var (sin, cos) = MathF.SinCos(thrall.Stands.Rotation);
        var right = new Vector2(-cos, sin);
        return Vector2.Dot(spot - thrall.Stands.Position.Flat(), right) * (thrall.RightArm ? 1f : -1f) > -0.5f;
    }

    private static float WayOut(AmrThrallSet set)
        => Enumerable.Range(0, 8).Select(way => way * 45f).Single(way => set.Thralls.All(thrall => !Swiped(thrall, Bearing(way) * 8f)));

    // The debuffs' timers say which goes off first.
    private static bool SpreadsNow(AmrWailing wailing, bool first) => (wailing.Order == AmrWail.SpreadFirst) == first;

    private Vector2 InTheSafeSquare(AmrThrallSet set)
    {
        var way = WayOut(set);
        if (!SpreadsNow(state.FirstWail, first: set == state.Thralls[0])) return Bearing(way + (DpsStack ? 1f : -1f) * (play.Strat == 0 ? 35f : -35f)) * 10.7f;
        return (play.Strat, play.Seat) switch
        {
            (_, MainTank) => Bearing(way) * 3.5f,
            (0, MeleeDpsA) or (1, RegenHealer) => Bearing(way + 37f) * 10.7f,
            (0, PhysRangedDps) or (1, MeleeDpsA) => Bearing(way - 37f) * 10.7f,
            _ => Bearing(way) * 15f,
        };
    }

    private bool DpsStack => play.Seat is MeleeDpsA or PhysRangedDps;

    private Vector2 RoundHim(bool near)
    {
        var last = clock.Now > 300f;
        var spreads = SpreadsNow(last ? state.LastWail : state.SecondWail, first: clock.Now - play.Late < (last ? 321.0f : 169.4f));
        var way = (spreads, play.Strat, play.Seat) switch
        {
            (true, 0, MainTank) => 45f,
            (true, 0, MeleeDpsA) => 225f,
            (true, 0, PhysRangedDps) => 135f,
            (true, 0, _) => 315f,
            (true, _, MainTank) => 0f,
            (true, _, MeleeDpsA) => 90f,
            (true, _, PhysRangedDps) => 180f,
            (true, _, _) => 270f,
            (false, 0, _) => DpsStack ? 180f : 0f,
            _ => DpsStack ? 135f : 315f,
        };
        return Bearing(way) * (near ? 6.3f : 17.5f);
    }

    // ---- the clouds and their lines

    private const float RedLineShowsFor = 7.7f;
    private WalkPlan? way;
    private object? of;
    private int shown;

    private Vector2 PastTheClouds(Vector2 at, AmrRevel revel)
    {
        var lines = revel.Lines.Where((_, line) => clock.Now - play.Late >= revel.FirstLineAt + line * AmrRevel.LinesApart - RedLineShowsFor).ToList();
        if (lines.Count == 0) return Aside(Loose);
        if (of != revel || shown != lines.Count)
        {
            var reach = AmrShishioConstants.Geometry.LevinReaches[revel.Breaths];
            way = PlanPast(
            [
                .. lines.Select((bearing, line) => Danger.Lane(revel.FirstLineAt + line * AmrRevel.LinesApart, new Placement(Vector3.Zero, MathF.PI - bearing * MathF.PI / 180f), 14f)),
                .. revel.Blasts.Select(blast => Danger.Circle(revel.FirstLineAt + blast.At, blast.Stands, reach)),
            ]);
            (of, shown) = (revel, lines.Count);
        }
        return way!.Toward(at, clock.Now);
    }

    private Vector2 PastTheLines(Vector2 at, AmrCrossfire crossfire)
    {
        var aims = state.Aims.Where(aim => aim.At > clock.Now && clock.Now - play.Late >= aim.At + 0.3f - crossfire.BarLasts).ToList();
        var newest = state.Aims.Count(aim => clock.Now - play.Late >= aim.At + 0.3f - crossfire.BarLasts);
        if (aims.Count == 0) return at;
        if (of != crossfire || shown != newest)
        {
            way = PlanPast(aims.Select(aim => Danger.Lane(aim.At, aim.From, aim.Wide)).ToList());
            (of, shown) = (crossfire, newest);
        }
        return way!.Toward(at, clock.Now);
    }

    private WalkPlan PlanPast(List<Danger> dangers) => new(dangers, new CircleArena(20f), 20f, clock.Now,
        wish: spot => MathF.Abs(spot.Length() - 8f) * 0.3f, rather: spot => MathF.Max(0f, spot.Length() - 12f));

    // ---- the ghosts, and then a tower or a corner

    private const float FirstReisho = 195.89f, ReishosApart = 2.05f, LastReisho = FirstReisho + 7 * ReishosApart, SoulsGoOff = 211.7f;

    private static readonly Vector2[] Waypoints =
    [
        Vector2.Zero, .. Enumerable.Range(0, 12).Select(way => Bearing(way * 30f) * 16f), .. Enumerable.Range(0, 8).Select(way => Bearing(way * 45f) * 9f),
        new(16f, 16f), new(16f, -16f), new(-16f, 16f), new(-16f, -16f),
    ];

    private sealed record Leg(Vector2 Me, Vector2 Ghost, float Costs, Vector2[] Way);

    private sealed record Another(Vector2 Player, Vector2 Ghost);

    private const float LooksAgainAfter = 0.2f, WalksOnFor = 0.6f, WorthANewWay = 25f;
    private float plannedAt = float.NegativeInfinity;
    private Vector2 goes;
    private Vector2? ends;
    private readonly Dictionary<float, Vector2> legs = [];
    private readonly Dictionary<PartyRole, Vector2> stood = [];

    // Where to walk between each two of the Reishos to come. It keeps to its way for as long as that stays clear, taking
    // everyone else for walking on a little.
    private Vector2 PastTheGhosts(ScenarioProbe p, Vector2 at)
    {
        var lasted = clock.Now - plannedAt;
        if (lasted < LooksAgainAfter) return goes;
        plannedAt = clock.Now;
        if (ends is null && clock.Now - play.Late > 197.4f)
        {
            ends = WhereItEnds(at);
            legs.Clear();
        }
        if (state.Ghosts.GetValueOrDefault(play.Seat) is not { } mine || clock.Now > LastReisho) return goes = ends ?? at;
        var others = new List<Another>();
        foreach (var role in PartySeats.Light.Roles.Where(role => role != play.Seat))
        {
            if (p.Member(role) is not { } member || !member.IsAlive() || state.Ghosts.GetValueOrDefault(role) is not { } ghost) continue;
            var spot = member.Position.Flat();
            var pace = stood.TryGetValue(role, out var before) && lasted < 1f ? (spot - before) / lasted : Vector2.Zero;
            stood[role] = spot;
            others.Add(new(spot + pace * WalksOnFor, ghost.Position.Flat()));
        }
        var falls = Enumerable.Range(0, 8).Select(reisho => FirstReisho + reisho * ReishosApart).Where(time => time > clock.Now).ToList();
        var start = new Leg(at, mine.Position.Flat(), 0f, []);
        if (falls.All(legs.ContainsKey) && falls.Aggregate((start, clock.Now), (gone, time) => (Next(gone.start, legs[time], gone.Now, time), time)).start.Costs < WorthANewWay) return goes = legs[falls[0]];
        List<Leg> ways = [start];
        var now = clock.Now;
        foreach (var time in falls)
        {
            var from = now;
            ways = ways.SelectMany(way => Waypoints.Append(way.Me).Select(to => Next(way, to, from, time))).OrderBy(way => way.Costs)
                .DistinctBy(way => (MathF.Round(way.Me.X / 2f), MathF.Round(way.Me.Y / 2f), MathF.Round(way.Ghost.X / 2f), MathF.Round(way.Ghost.Y / 2f))).Take(30).ToList();
            now = time;
        }
        foreach (var (time, to) in falls.Zip(ways[0].Way)) legs[time] = to;
        return goes = legs[falls[0]];

        Leg Next(Leg leg, Vector2 to, float from, float until)
        {
            var (me, ghost) = (leg.Me, leg.Ghost);
            for (var time = from; time < until - 0.001f; time += 0.41f)
            {
                var lasts = MathF.Min(0.41f, until - time);
                me = Toward(me, to, WalkSpeed * lasts);
                if (time + lasts > FirstReisho) ghost = Toward(ghost, me, 2f * lasts);
            }
            var walked = 2f * MathF.Max(0f, until - MathF.Max(FirstReisho, clock.Now));
            var costs = leg.Costs + Vector2.Distance(leg.Me, me) * 0.05f + Near(me, ghost);
            foreach (var other in others) costs += Near(me, Toward(other.Ghost, other.Player, walked)) + Near(other.Player, ghost);
            if (ends is { } end)
            {
                if (until > LastReisho - 2.5f * ReishosApart) costs += 0.3f * Vector2.Distance(me, end);
                if (Vector2.Distance(me, end) - (SoulsGoOff - until) * WalkSpeed is > -1.5f and var late) costs += 2000f + 100f * late;
            }
            return new(me, ghost, costs, [.. leg.Way, to]);
        }
    }

    private static float Near(Vector2 player, Vector2 ghost) => Vector2.Distance(player, ghost) switch
    {
        < 6.4f and var far => 1000f - 50f * far,
        < 9f and var far => 20f * (9f - far),
        _ => 0f,
    };

    private Vector2 WhereItEnds(Vector2 at)
    {
        IEnumerable<Vector2> spots = state.Souls[play.Seat] == AmrSouls.Tower ? state.Towers
            : new Vector2[] { new(17.5f, 17.5f), new(17.5f, -17.5f), new(-17.5f, 17.5f), new(-17.5f, -17.5f) }.Where(corner => state.Towers.All(tower => Vector2.Distance(tower, corner) > 16.5f));
        var nearest = spots.OrderBy(spot => Vector2.Distance(spot, at)).ToList();
        return play.TakesTheFarther ? nearest[1] : nearest[0];
    }

    // ---- walking

    private static Vector2 Toward(Vector2 from, Vector2 to, float far)
    {
        var left = Vector2.Distance(from, to);
        return left <= far ? to : from + (to - from) * (far / left);
    }

    private void Walk(SimCharacter me, Vector2 to, float delta)
    {
        var at = me.Position.Flat();
        var far = Vector2.Distance(at, to);
        ((FakeLocalPlayerInput)Natives.PlayerInput).MovementInputActive = far >= 0.01f;
        if (far < 0.01f) return;
        var speed = play.Pace == AssHumanPace.Sprinting && far >= SprintsWalksOf ? SprintSpeed : WalkSpeed;
        me.SetPosition(new Placement(Toward(at, to, speed * delta).OnTheFloor(), MathF.Atan2(to.X - at.X, to.Y - at.Y)));
    }

    private Vector2 Aside(Vector2 spot) => play.Aside == 0f ? spot : spot + Bearing(play.AsideBearing) * play.Aside;

    private static Vector2 Bearing(float degrees)
    {
        var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180f);
        return new(sin, -cos);
    }
}
