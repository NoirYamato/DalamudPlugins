using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;

namespace AnoMech.Tests;

// The fight as the rule tests play it, with no strat: the scenario runs with a strat index past its list, which seats all
// eight and moves nobody, and this puts every seat, by teleport, where the fight asks, a frame after each cue; under
// Ordained Motion it walks them instead, and holds a human's movement key. A test then moves one seat into a mistake.
// Spots are the arena's (x east, z south). Times are each part's own; C puts one on the run's clock. Each part's plan
// fills in its own cues as it is built.
//
// The timeline, on the run's clock r = P + 2.0, P the fight's clock from Perfect Alexander turning targetable:
//   r 0.0   he stands in the middle facing north, untargetable and off the enemy list; Enigma Codex on every living seat
//
//   The Final Word (t = P + 2.0; pinned by default: MT the light beacon, OT, H1 and H2 its followers, M1 the dark
//   beacon, M2, R1 and R2 its followers; Motion first; the spread first; MT and OT marked for the stack)
//     0.05  everyone on the uptime layout.
//     2.0   he turns targetable, joins the enemy list and takes the main tank.
//     12.1  The Final Word, 4 s; 16.9 its four statuses, 10 s each. 17.3 the light beacon at the north wall (0, -17.9),
//           the dark beacon inside C (0, 12.9), the six followers on (0, 9.6), 3.3 y north of it.
//     19.29 the first order, 4 s, resolving at 23.27: under Motion each seat walks 4.2 y west (MT, H2, M1, R2) or east
//           (OT, H1, M2, R1) from 22.97, and is back on its spot at 23.67. A beacon that falls takes the followers of its
//           colour with it then.
//     26.85 the hidden Ordained statuses, 5 s, each dark follower's distance from its beacon read; 27.85 the push, 20 y
//           over 4 s at one speed, each follower toward (0, -10.4): a light follower that comes within a yalm of its
//           beacon dies then; a dark follower read too far is struck at 31.57.
//     30.46 the second order, resolving at 34.42: under Motion each seat walks 4.2 y south of where it stands from 34.12.
//     34.72 everyone on the wait, (0, -7.0).
//     41.6  the first Optical Sight's markers and bar; 41.9 everyone on its spread spot, or on its stack spot with the
//           flex; 46.7 its Reprobation, leaving Magic Vulnerability Up on whoever it hits. 47.77 the second's markers
//           and bar, 48.07 its spots, 52.87 its Reprobation.
//     53.07 everyone on the uptime layout; 58.02 his ability on his own spot; 58.84 the part's timeline ends, with Alpha
//           not played, and the run reports a second later.
//
//   Alpha (t = P - 56.84; pinned by default: MT, OT and H1 nothing, H2, M1 and M2 the Aggravated Assaults, R1 the
//   defamation, R2 the Shared Sentence; Motion both times; the north-north-west clone safe)
//     0.05  everyone on the uptime layout; in a later start he takes the main tank at 0.5.
//     2.0   Fate Projection alpha, 5 s; 6.12 the projections spawned hidden, 8.12 tethered and shown on their players, the
//           five Plaints marked; 8.08 the arena's slots, 8.12 his model state and 8.17 the four clones. 10.14 Fate
//           Calibration alpha, 22 s; 15.23 to 26.42 what each shows; 30.45 the clones warp out and 32.24 in again; 33.22
//           the slots and 33.27 his model state back; 33.37, 33.76 and 35.43 the projections leave.
//     29.4  everyone on its alpha spot opposite the safe clone: the Assaults 18 y out 8.5 degrees right of the point
//           opposite it, the Shared Sentence and the nothings 8.5 degrees left, the defamation 17.2 y out toward it.
//     35.19 he turns untargetable and warps out; 39.25 the first order: under Motion each seat walks 4.2 y toward the
//           middle from 38.95, and is back on its spot at 39.75. 42.28 the defamation, 42.82 the Shared Sentence, 43.36 the
//           Assaults, each one's deaths shown 0.7 s later.
//     43.36 the second order and the first cross, 43.90 and 44.43 the other two: under Motion the clumps trade spots from
//           43.06 and the defamation walks 4.2 y toward the middle.
//     44.8  everyone on the uptime layout; 48.46 the clones warp out; 49.35 he turns targetable and warps in, on the main
//           tank.
//     54.63 Ordained Capital Punishment, 3 s; 54.93 the off tank 2 y east of the main tank, to share its hits at 60.76,
//           61.83 and 62.9; 61.83 Ordained Punishment, 5 s, at his target; 63.2 the off tank back on its uptime spot; 64.3
//           it Provokes him, taking hold at 64.68; 66.53 Punishment decided. 74.14 his ability on his own spot.
//     74.96 the part's timeline ends, with Beta not played, and the run reports a second later.
//
//   Beta (t = P - 131.8; pinned by default: in slot order from MT, the light long, dark long, light short, dark short,
//   light Shared Sentence, dark nothing, light beacon and dark beacon, so MT and OT hold Restraining Order, H1 and H2 House
//   Arrest, M1 the Shared Sentence, M2 nothing, R1 the light beacon and R2 the dark one; the spread; the north-north-west
//   clone stays, and the east-north-east one, which leaps onto the dark nothing, casts Radiant Sacrament)
//     0.05  everyone on the uptime layout; in a later start he takes the off tank at 0.5 and the clones stand hidden.
//     2.0   Fate Projection beta, 5 s; 8.08 the slots, 8.12 the projections on their players and his model state, 8.17 the
//           clones shown; 10.13 Fate Calibration beta, 35 s; 20.16 the futures between projections and their colours;
//           22.40 to 36.32 what each shows; 32.87 to 42.93 the projections leave; 41.33 the clones warp out, 45.13 stand
//           back on their bearings and 45.26 warp in; 46.25 the slots and 46.29 his model state back.
//     24.85 everyone on its spot before the march (the plan's table A).
//     48.22 he turns untargetable and warps out. 50.19 the march is ordained, and House Arrest and Restraining Order go on
//           their pairs, tethered; 51.19 the push, 20 y over 4 s, each follower toward or away from its beacon; a dark
//           follower read too far is struck at 54.91; 55.19 the push ends.
//     55.44 everyone where the march left it, the dark nothing, the dark long and the dark beacon on their walls to bait.
//     57.21 the futures off; 57.30 the Plaints, each one's deaths shown 0.7 s later; 58.29 the J Jumps on the baiters, their deaths shown 1.18 s later.
//     58.64 everyone on its spread spot, or the light four and the dark four on their stacks; 62.31 Optical Sight's
//           visual; 64.41 the Reprobations.
//     64.66 everyone on the Radiant point, a yalm in from where the Radiant jumper landed; 69.31 Radiant Sacrament.
//     69.86 everyone on the uptime layout; 73.32 the clones warp out; 74.31 he turns targetable and warps in, on the off
//           tank. 75.0 the part's timeline ends, with Judgment not played, and the run reports a second later.
internal sealed class TeaP4PerfectAlexanderStage
{
    // A strat index no scenario has, so a run plays no strat.
    public const int NoStrat = int.MaxValue;

    public TeaP4PerfectAlexanderPart First { get; init; } = FinalWord;
    public TeaP4PerfectAlexanderPart Last { get; init; } = FinalWord;

    // The player's seat stays on the stage until then though it is a human from the start, holding its own movement key
    // under Motion. Null: it follows the stage, driven as a bot, until a test first takes it over.
    public float? HumanUntil { get; init; }

    public bool GodMode { get; init; }

    // "Resolve your own actions", and the plugin configuration as the run starts ("Require tank mitigation" among it).
    public bool UserActionsEnabled { get; init; }
    public Action<Configuration>? Configure { get; init; }

    public int? Seed { get; init; }

    // The Final Word part's pins.
    public IReadOnlyList<TeaP4MarchRole> Dealing { get; init; } = Rotation(0);
    public TeaP4Order FirstOrder { get; init; } = TeaP4Order.Motion;
    public TeaP4OpticalSightKind FirstOpticalSight { get; init; } = TeaP4OpticalSightKind.Spread;
    public (PartyRole First, PartyRole Second) StackMarked { get; init; } = (MainTank, OffTank);

    public TeaP4Order SecondOrder => FirstOrder == TeaP4Order.Motion ? TeaP4Order.Stillness : TeaP4Order.Motion;

    // Alpha's pins: the seats in the dealing's slot order (three nothings, three Assaults, the defamation, the Shared
    // Sentence), both orders, the safe clone, and whether the crosses are drawn ahead.
    public IReadOnlyList<PartyRole> AlphaDealing { get; init; } = AlphaRotation(0);
    public TeaP4Order AlphaFirst { get; init; } = TeaP4Order.Motion;
    public TeaP4Order AlphaSecond { get; init; } = TeaP4Order.Motion;
    public TeaP4SafeClone SafeClone { get; init; } = TeaP4SafeClone.NorthNorthWest;
    public bool CrossOmens { get; init; }

    // Beta's pins: the seats in its dealing's slot order (light long, dark long, light short, dark short, light Shared
    // Sentence, dark nothing, light beacon, dark beacon), spread or stack, and the north clone and the Radiant jumper by
    // bearing.
    public IReadOnlyList<PartyRole> BetaDealing { get; init; } = AlphaRotation(0);
    public TeaP4OpticalSightKind BetaOpticalSight { get; init; } = TeaP4OpticalSightKind.Spread;
    public float NorthClone { get; init; } = 337.5f;
    public float RadiantJumper { get; init; } = 67.5f;

    // The Judgment part's: each Almighty Judgment's first wave (pinned by default to P, then R) and Grace's targets.
    public IReadOnlyList<int> FirstWaves { get; init; } = [0, 1];
    public IReadOnlyList<PartyRole> GraceTargets { get; init; } = [PhysRangedDps, RegenHealer];

    public IReadOnlyDictionary<PartyRole, TeaP4BetaRole> BetaRoles
        => BetaDealing.Select((seat, slot) => (seat, slot)).ToDictionary(pair => pair.seat, pair => TeaP4PerfectAlexanderState.BetaRoleOfSlot(pair.slot));

    public PartyRole BetaSeat(TeaP4BetaRole role) => BetaRoles.Single(pair => pair.Value == role).Key;

    public static IReadOnlyList<PartyRole> AlphaRotation(int rotation) => PerRole.All.Skip(rotation).Concat(PerRole.All.Take(rotation)).ToList();

    public TeaP4AlphaRole AlphaRoleOf(PartyRole seat) => TeaP4PerfectAlexanderState.AlphaRoleOfSlot(AlphaDealing.ToList().IndexOf(seat));

    public PartyRole AlphaSeat(TeaP4AlphaRole role, int nth = 0) => AlphaDealing.Where(seat => AlphaRoleOf(seat) == role).Skip(nth).First();

    // The light beacon, its three followers, the dark beacon and its three, dealt round the seats in order from MT
    // `rotation` seats on.
    public static IReadOnlyList<TeaP4MarchRole> Rotation(int rotation)
        => PerRole.All.Skip(rotation).Concat(PerRole.All.Take(rotation))
            .Select((seat, slot) => new TeaP4MarchRole(seat, slot < 4 ? TeaP4Colour.Light : TeaP4Colour.Dark, slot % 4 == 0))
            .ToList();

    public TeaP4MarchRole RoleOf(PartyRole seat) => Dealing.Single(role => role.Seat == seat);

    public PartyRole Seat(TeaP4Colour colour, bool beacon, int nth = 0)
        => Dealing.Where(role => role.Colour == colour && role.Beacon == beacon).Skip(nth).First().Seat;

    // -- The spots --

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> UptimeLayout = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(-0.2f, -10.3f), [OffTank] = new(8.2f, -1.2f), [RegenHealer] = new(0.6f, 3.9f), [ShieldHealer] = new(2.1f, 7.8f),
        [MeleeDpsA] = new(-3.1f, 3.1f), [MeleeDpsB] = new(3.8f, 3.1f), [PhysRangedDps] = new(5.6f, 5.6f), [CasterDps] = new(-3.4f, 7.1f),
    };

    public static readonly Vector2 LightBeaconsSpot = new(0f, -17.9f);
    public static readonly Vector2 DarkBeaconsSpot = new(0f, 12.9f);
    public static readonly Vector2 TheKnot = new(0f, 9.6f);
    public static readonly Vector2 WhereTheMarchEnds = new(0f, -10.4f);
    public static readonly Vector2 TheWait = new(0f, -7.0f);
    public const float MotionsStep = 4.2f;
    public const float WalkSpeed = 6.5f;

    public static readonly IReadOnlyList<PartyRole> NorthGroup = [MainTank, ShieldHealer, MeleeDpsA, CasterDps];
    public static readonly IReadOnlyList<PartyRole> SouthEastGroup = [OffTank, RegenHealer, MeleeDpsB, PhysRangedDps];

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> StackSpots = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(0.21f, -9.51f), [ShieldHealer] = new(1.27f, -8.60f), [MeleeDpsA] = new(-0.56f, -6.69f), [CasterDps] = new(1.62f, -6.13f),
        [OffTank] = new(3.24f, 5.99f), [RegenHealer] = new(5.07f, 3.59f), [MeleeDpsB] = new(3.10f, 4.16f), [PhysRangedDps] = new(5.85f, 5.78f),
    };

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> SpreadSpots = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(0.21f, -9.51f), [OffTank] = new(4.37f, 11.28f), [RegenHealer] = new(10.78f, -1.06f), [ShieldHealer] = new(1.76f, 0.07f),
        [MeleeDpsA] = new(-8.39f, 1.69f), [MeleeDpsB] = new(-4.44f, 8.39f), [PhysRangedDps] = new(12.90f, 5.71f), [CasterDps] = new(-7.26f, -6.69f),
    };

    public Vector2 FinalWordSpot(PartyRole seat) => RoleOf(seat) switch
    {
        { Beacon: true, Colour: TeaP4Colour.Light } => LightBeaconsSpot,
        { Beacon: true } => DarkBeaconsSpot,
        _ => TheKnot,
    };

    public IReadOnlyDictionary<PartyRole, Vector2> OnTheFinalWordSpots() => PerRole.All.ToDictionary(seat => seat, FinalWordSpot);

    public IReadOnlyDictionary<PartyRole, Vector2> SteppedAsideForMotion()
        => PerRole.All.ToDictionary(seat => seat, seat => FinalWordSpot(seat) + new Vector2(NorthGroup.Contains(seat) ? -MotionsStep : MotionsStep, 0f));

    public static IReadOnlyDictionary<PartyRole, Vector2> OnTheWait() => PerRole.All.ToDictionary(seat => seat, _ => TheWait);

    public static IReadOnlyDictionary<PartyRole, Vector2> OnTheSpreads() => SpreadSpots;

    // Each group stacks on its own spots. With both marked in one group, a marked flexer (M1 north, R1 south-east) trades
    // with the other flexer, and with neither flexer marked, the marked seat later in seat order trades with the other
    // group's flexer.
    public static IReadOnlyDictionary<PartyRole, Vector2> OnTheStacks(PartyRole first, PartyRole second)
    {
        var spots = StackSpots.ToDictionary(pair => pair.Key, pair => pair.Value);
        var group = NorthGroup.Contains(first) ? NorthGroup : SouthEastGroup;
        if (!group.Contains(second)) return spots;
        var flexer = group == NorthGroup ? MeleeDpsA : PhysRangedDps;
        var otherFlexer = group == NorthGroup ? PhysRangedDps : MeleeDpsA;
        var trades = first == flexer || second == flexer ? flexer : (PartyRole)Math.Max((int)first, (int)second);
        (spots[trades], spots[otherFlexer]) = (spots[otherFlexer], spots[trades]);
        return spots;
    }

    public static IReadOnlyDictionary<PartyRole, Vector2> OnTheUptimeLayout() => UptimeLayout;

    public const float AlphaClumpRadius = 18f;
    public const float AlphaClumpSide = 8.5f;
    public const float DefamationRadius = 17.2f;
    public static readonly Vector2 OffTanksShareSpot = new(1.8f, -10.3f);

    public float SafeCloneBearing => SafeClone == TeaP4SafeClone.NorthNorthWest ? 337.5f : 22.5f;

    // Bearings clockwise from north, x east and z south.
    public static Vector2 OnBearing(float radius, float bearing)
        => new(radius * MathF.Sin(bearing * MathF.PI / 180f), -radius * MathF.Cos(bearing * MathF.PI / 180f));

    public Vector2 AssaultsSpot => OnBearing(AlphaClumpRadius, SafeCloneBearing + 180f - AlphaClumpSide);
    public Vector2 SharedSentencesSpot => OnBearing(AlphaClumpRadius, SafeCloneBearing + 180f + AlphaClumpSide);
    public Vector2 DefamationsSpot => OnBearing(DefamationRadius, SafeCloneBearing);

    public Vector2 AlphaSpot(PartyRole seat) => AlphaRoleOf(seat) switch
    {
        TeaP4AlphaRole.AggravatedAssault => AssaultsSpot,
        TeaP4AlphaRole.Defamation => DefamationsSpot,
        _ => SharedSentencesSpot,
    };

    public IReadOnlyDictionary<PartyRole, Vector2> OnTheAlphaSpots() => PerRole.All.ToDictionary(seat => seat, AlphaSpot);

    private static IReadOnlyDictionary<PartyRole, Vector2> InTowardTheMiddle(ScenarioProbe p, IEnumerable<PartyRole> seats)
        => seats.Where(seat => p.Member(seat) is not null).ToDictionary(seat => seat, seat =>
        {
            var at = Flat(p.Member(seat)!.Position);
            return at - MotionsStep * Vector2.Normalize(at);
        });

    // Under the second Motion: the Assaults to the other clump's spot and back, the defamation 4.2 y in.
    private IReadOnlyDictionary<PartyRole, Vector2> TheClumpsTrade(ScenarioProbe p)
    {
        var spots = InTowardTheMiddle(p, [AlphaSeat(TeaP4AlphaRole.Defamation)]).ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var seat in PerRole.All.Where(seat => AlphaRoleOf(seat) != TeaP4AlphaRole.Defamation))
            spots[seat] = AlphaRoleOf(seat) == TeaP4AlphaRole.AggravatedAssault ? SharedSentencesSpot : AssaultsSpot;
        return spots;
    }

    // Beta's: where the march leaves a follower that stood on its spot before it, 20 y toward its beacon if light and away
    // from it if dark; a beacon stays.
    public static Vector2 WhereTheBetaMarchLeaves(TeaP4BetaRole role)
    {
        var spot = TeaP4PerfectAlexanderPlan.BetaSpotOf(role);
        if (role is TeaP4BetaRole.LightBeacon or TeaP4BetaRole.DarkBeacon) return spot;
        var beacon = TeaP4PerfectAlexanderPlan.BetaSpotOf(role.IsLight() ? TeaP4BetaRole.LightBeacon : TeaP4BetaRole.DarkBeacon);
        return spot + TeaP4Constants.P4Geometry.MarchLength * Vector2.Normalize(role.IsLight() ? beacon - spot : spot - beacon);
    }

    public IReadOnlyDictionary<PartyRole, Vector2> BeforeTheBetaMarch()
        => BetaRoles.ToDictionary(pair => pair.Key, pair => TeaP4PerfectAlexanderPlan.BetaSpotOf(pair.Value));

    public IReadOnlyDictionary<PartyRole, Vector2> AfterTheBetaMarch()
        => BetaRoles.ToDictionary(pair => pair.Key,
            pair => TeaP4PerfectAlexanderPlan.BetaBaits.TryGetValue(pair.Value, out var bait) ? bait : WhereTheBetaMarchLeaves(pair.Value));

    public IReadOnlyDictionary<PartyRole, Vector2> OnBetasReprobation()
        => BetaRoles.Keys.ToDictionary(seat => seat, seat => TeaP4PerfectAlexanderPlan.BetaSpotOf(seat, BetaRoles, BetaOpticalSight));

    // The side a jumper's Radiant Sacrament goes off on, read back from the State's one mapping.
    public static TeaP4RadiantSide RadiantSideOf(float jumper, float northClone)
    {
        foreach (var side in Enum.GetValues<TeaP4RadiantSide>())
            if (TeaP4PerfectAlexanderState.RadiantJumperOn(side, northClone) == jumper) return side;
        throw new ArgumentOutOfRangeException(nameof(jumper), jumper, "not one of the three clones that leap");
    }

    public const float RadiantPointIn = 1f;
    public const float RadiantPointAtMost = 16.5f;

    // A yalm in from where the Radiant jumper landed, toward the middle, and no farther out than 16.5 y.
    public Vector2 RadiantPoint(ScenarioProbe p)
    {
        var landed = Flat(Fight(p).Clones.LandedAt(RadiantJumper)!.Value);
        return MathF.Min(landed.Length() - RadiantPointIn, RadiantPointAtMost) * Vector2.Normalize(landed);
    }

    // -- The run --

    // A part's time on the run's clock.
    public float C(TeaP4PerfectAlexanderPart part, float time) => time + new TeaP4PerfectAlexanderParts(First, Last).Start(part);

    public void Pin(TeaP4PerfectAlexanderStateOverrides overrides)
    {
        overrides.Parts = (First, Last);
        overrides.FinalWordDeal = Dealing;
        overrides.FirstOrder = FirstOrder;
        overrides.FirstOpticalSight = FirstOpticalSight;
        overrides.StackMarked = StackMarked;
        overrides.AlphaOrderPin = AlphaDealing;
        overrides.AlphaFirst = AlphaFirst;
        overrides.AlphaSecond = AlphaSecond;
        overrides.AlphaSafeClone = SafeClone;
        overrides.CrossOmens = CrossOmens;
        overrides.BetaOrderPin = BetaDealing;
        overrides.BetaOpticalSight = BetaOpticalSight;
        overrides.BetaNorthClone = NorthClone;
        overrides.BetaRadiantJumper = RadiantJumper;
        overrides.FirstWaves = FirstWaves;
        overrides.GraceTargets = GraceTargets;
    }

    // Ends as a scenario run does: once its timeline has ended, at `stopAt`, or 5 s after the first death; with `runOn`,
    // only at `stopAt`.
    public ScenarioRun Run(PartyRole player, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool runOn = false, params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaP4PerfectAlexanderScenario), NoStrat, Seed ?? Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            RunUntilStopped = runOn,
            GodMode = GodMode,
            UserActionsEnabled = UserActionsEnabled,
            Configure = Configure,
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((TeaP4PerfectAlexanderStateOverrides)o),
            Takeovers = HumanUntil is null ? takeovers : takeovers.Prepend(new Takeover(0f, null)).ToList(),
            Probe = p =>
            {
                Follow(p);
                probe?.Invoke(p);
            },
        });

    public static TeaP4PerfectAlexanderScenario Scenario(ScenarioProbe p) => (TeaP4PerfectAlexanderScenario)p.Game.ActiveScenario!;

    public static TeaP4PerfectAlexander Fight(ScenarioProbe p) => Scenario(p).Fight!;

    // The zone's pooled helpers still busy with a cast: its bar, its release or its lock.
    public static int HelpersBusy(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>()
        .Count(enemy => enemy.IsActive && enemy.BNpcBaseId == TeaReplayData.DutyInitData.HelperPool.BNpcBaseId && enemy.AnimationLock);

    // Called every frame, puts every seat the stage still moves where the cues just crossed ask.
    public void Follow(ScenarioProbe p)
    {
        foreach (var (at, spots, walk) in Cues())
            if (p.Crossed(at)) Put(p, at, spots(p), walk);
        foreach (var (from, until) in KeysHeld())
        {
            if (p.Crossed(from) && HumanFollows(p, from)) Key(true);
            if (p.Crossed(until) && HumanFollows(p, from)) Key(false);
        }
        if (new TeaP4PerfectAlexanderParts(First, Last).Plays(Alpha) && p.Crossed(C(Alpha, OffTankProvokes))
            && p.Member(OffTank) is { } offTank && FollowsTheStage(p, offTank, C(Alpha, OffTankProvokes)) && Fight(p).Alexander.Enemy is { } alexander)
            Scenario(p).Presses!.Provoke(offTank, alexander);
    }

    // Alpha's: the off tank Provokes him off the main tank after the first busters.
    public const float OffTankProvokes = 64.3f;

    internal IEnumerable<(float At, Func<ScenarioProbe, IReadOnlyDictionary<PartyRole, Vector2>> Spots, bool Walk)> Cues()
    {
        var parts = new TeaP4PerfectAlexanderParts(First, Last);
        if (parts.Plays(FinalWord))
            foreach (var cue in FinalWordCues())
                yield return (C(FinalWord, cue.At), cue.Spots, cue.Walk);
        if (parts.Plays(Alpha))
            foreach (var cue in AlphaCues())
                yield return (C(Alpha, cue.At), cue.Spots, cue.Walk);
        if (parts.Plays(Beta))
            foreach (var cue in BetaCues())
                yield return (C(Beta, cue.At), cue.Spots, cue.Walk);
    }

    private IEnumerable<(float At, Func<ScenarioProbe, IReadOnlyDictionary<PartyRole, Vector2>> Spots, bool Walk)> BetaCues()
    {
        yield return (0.05f, _ => OnTheUptimeLayout(), false);
        yield return (24.85f, _ => BeforeTheBetaMarch(), false);
        yield return (55.44f, _ => AfterTheBetaMarch(), false);
        yield return (58.64f, _ => OnBetasReprobation(), false);
        yield return (64.66f, p => PerRole.All.ToDictionary(seat => seat, _ => RadiantPoint(p)), false);
        yield return (69.86f, _ => OnTheUptimeLayout(), false);
    }

    private IEnumerable<(float At, Func<ScenarioProbe, IReadOnlyDictionary<PartyRole, Vector2>> Spots, bool Walk)> AlphaCues()
    {
        yield return (0.05f, _ => OnTheUptimeLayout(), false);
        yield return (29.4f, _ => OnTheAlphaSpots(), false);
        if (AlphaFirst == TeaP4Order.Motion)
        {
            yield return (38.95f, p => InTowardTheMiddle(p, PerRole.All), true);
            yield return (39.75f, _ => OnTheAlphaSpots(), false);
        }
        if (AlphaSecond == TeaP4Order.Motion) yield return (43.06f, TheClumpsTrade, true);
        yield return (44.8f, _ => OnTheUptimeLayout(), false);
        yield return (54.93f, _ => new Dictionary<PartyRole, Vector2> { [OffTank] = OffTanksShareSpot }, false);
        yield return (63.2f, _ => new Dictionary<PartyRole, Vector2> { [OffTank] = UptimeLayout[OffTank] }, false);
    }

    private IEnumerable<(float At, Func<ScenarioProbe, IReadOnlyDictionary<PartyRole, Vector2>> Spots, bool Walk)> FinalWordCues()
    {
        yield return (0.05f, _ => OnTheUptimeLayout(), false);
        yield return (17.3f, _ => OnTheFinalWordSpots(), false);
        if (FirstOrder == TeaP4Order.Motion)
        {
            yield return (22.97f, _ => SteppedAsideForMotion(), true);
            yield return (23.67f, _ => OnTheFinalWordSpots(), false);
        }
        if (SecondOrder == TeaP4Order.Motion) yield return (34.12f, SouthOfWhereEachStands, true);
        yield return (34.72f, _ => OnTheWait(), false);
        yield return (41.9f, p => OnTheOpticalSight(p, FirstOpticalSight), false);
        yield return (48.07f, p => OnTheOpticalSight(p, FirstOpticalSight == TeaP4OpticalSightKind.Spread ? TeaP4OpticalSightKind.Stack : TeaP4OpticalSightKind.Spread), false);
        yield return (53.07f, _ => OnTheUptimeLayout(), false);
    }

    // A human's movement key under each Motion, from 0.5 s before its walk until past its resolve.
    private IEnumerable<(float From, float Until)> KeysHeld()
    {
        var parts = new TeaP4PerfectAlexanderParts(First, Last);
        if (parts.Plays(FinalWord))
        {
            if (FirstOrder == TeaP4Order.Motion) yield return (C(FinalWord, 22.47f), C(FinalWord, 23.57f));
            if (SecondOrder == TeaP4Order.Motion) yield return (C(FinalWord, 33.62f), C(FinalWord, 34.72f));
        }
        if (parts.Plays(Alpha))
        {
            if (AlphaFirst == TeaP4Order.Motion) yield return (C(Alpha, 38.45f), C(Alpha, 39.55f));
            if (AlphaSecond == TeaP4Order.Motion) yield return (C(Alpha, 42.56f), C(Alpha, 43.66f));
        }
    }

    private static IReadOnlyDictionary<PartyRole, Vector2> SouthOfWhereEachStands(ScenarioProbe p)
        => PerRole.All.Where(seat => p.Member(seat) is not null).ToDictionary(seat => seat, seat => Flat(p.Member(seat)!.Position) + new Vector2(0f, MotionsStep));

    private static IReadOnlyDictionary<PartyRole, Vector2> OnTheOpticalSight(ScenarioProbe p, TeaP4OpticalSightKind kind)
        => kind == TeaP4OpticalSightKind.Spread || Fight(p).OpticalSight.StackMarked is not { } marked
            ? OnTheSpreads()
            : OnTheStacks(marked.First, marked.Second);

    public static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static void Key(bool held) => ((FakeLocalPlayerInput)Natives.PlayerInput).MovementInputActive = held;

    private void Put(ScenarioProbe p, float cue, IReadOnlyDictionary<PartyRole, Vector2> spots, bool walk)
    {
        foreach (var (role, spot) in spots)
        {
            if (p.Member(role) is not { } member || !member.IsAlive() || !FollowsTheStage(p, member, cue)) continue;
            member.StopMoving();
            var at = new Vector3(spot.X, 0f, spot.Y);
            if (walk && (!ReferenceEquals(member, p.World.Party.Player) || p.World.Party.IsBotDriven(member))) member.MoveTo(at, WalkSpeed);
            else if (!walk) member.SetPosition(new Placement(at, 0f).Face(Vector3.Zero));
        }
    }

    private bool FollowsTheStage(ScenarioProbe p, SimCharacter member, float cue)
    {
        if (!ReferenceEquals(member, p.World.Party.Player)) return true;
        return HumanUntil is { } until ? cue < until : p.World.Party.IsBotDriven(member);
    }

    private bool HumanFollows(ScenarioProbe p, float cue)
        => HumanUntil is { } until && cue < until && p.World.Party.Player is { } player && !p.World.Party.IsBotDriven(player);
}
