using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;

namespace AnoMech.Tests;

// Brute Justice and Cruise Chaser played with no strat, so its rules can be tested apart from one: the scenario runs
// with a strat index past its list, which seats all eight and moves nobody, and this puts every seat, by teleport,
// where the fight asks, a frame after each cue. A test then moves one seat into a mistake. Spots are the arena's (x
// east, z south), bearings clockwise from north. Times are each part's own; C puts one on the run's clock.
//
//   Chakrams (t = K + 2; pinned by default: chakrams north and south, both aimed at the main tank; the Nisi on the
//   supports, MT blue, OT orange, H1 green, H2 purple; the water on H2, the lightning on R1; the water moves to R2)
//     0.05  everyone in the middle as Limit Cut leaves them. 0.6 the main tank on (7.9, 0) and the off tank on
//           (-7.5, 0): each boss walks onto the centre once he has taken his tank, at 5.0.
//     1.95  Cruise Chaser warps in; 2.0 J Kick shows Brute Justice, who holds still to 5.1.
//     5.0   both turn targetable and take their tanks. 6.1 the clock, 3.9 y out: MT north, M1 north-east, H2 east, R2
//           south-east, OT south, R1 south-west, H1 west, M2 north-west.
//     10.2  Whirlwind (Cruise Chaser held to 17.3); 13.2 Judgment Nisi (Brute Justice held to 19.3), the four Nisi on
//           the supports at 18.0, 36 s each; 20.3 Link-up (held to 25.4): at 24.1 the water and the lightning, 29 s
//           each, and the two chakrams, 21.5 y out, their lanes laid through the main tank's clock spot.
//     26.2  Eye of the Chakram; every seat to the wall, 17.5 y out (MT 50, M1 62, M2 74, H2 90, R2 130, OT 230, R1 243,
//           H1 270 with the chakrams north and south). 29.3 Optical Sight (Cruise Chaser held to 41.5): 31.3 each
//           seat's spot is read for a Hawk Blaster. 31.9 the lanes are decided, and 32.0 everyone back on the clock.
//     35.4  Photon; 36.2 the blasts are decided at the wall; 38.76 Photon's eight hits, harmless.
//     39.0  each damage dealer half a yalm from its partner, the support counter-clockwise of it on the clock: M1-MT,
//           M2-H1, R1-OT, R2-H2, so the Nisi pass. 39.5 the split: the main tank at the north wall (0, -15.9), the off
//           tank 5.5 y due south of Cruise Chaser, the water's healer on D (-13.8, 0) with the other healer 4.3 y north
//           of it and each ranged without the lightning 4.3 y south (R1) or south-east (R2), the lightning on the 18 y
//           circle 5 y from the main tank on the side away from everyone else, each melee without it 5.3 y from where
//           Brute Justice will rest.
//     45.6  Spin Crusher, along Cruise Chaser's facing, south; 45.7 the off tank to his east side, 4 y out.
//     53.2  the water and the lightning go off; 53.3 the water's two but its carrier 9 y out on their own bearings;
//           54.2 the tornado rises where the water's carrier stood at 53.7; 54.25 the carrier 9 y out at 80.
//     55.5  the part's timeline ends, with Missile Command not played; the run reports its result a second later.
//
//   Super Jump
//     0.05  both bosses where the Gavel line-up leaves them: Brute Justice on (-5.1, -4.3) turned to the main tank's
//           spot, Cruise Chaser on (-8.1, -0.4) turned east; every seat on the line-up.
//     0.5   Brute Justice takes the main tank, Cruise Chaser the off tank. 0.6 both tanks stacked at the west wall,
//           the main tank on (-16.8, -4.5) and the off tank 0.63 y outward of it, the other five south-east of the
//           bosses, R1 alone at the east wall on (18, 0). Each boss walks after its tank: Brute Justice to 7.9 y from
//           it, Cruise Chaser to 7.5 y.
//     2.0   Photon: Cruise Chaser's bar, which goes out at 5.0. 5.36 its hits on both tanks. He holds still to 8.1.
//     9.0   Double Rocket Punch at the main tank. 12.7 its bar ends and it is decided round the main tank. 13.0 it goes
//           out; Brute Justice holds still to 15.1.
//     16.0  Super Jump's bar: Brute Justice keeps his spot and facing from here. 16.1 the five past the ray's reach.
//     19.6  the bar ends: R1, the farthest, is picked. 20.3 he lands on it. 20.4 R1 6.6 y north along the wall.
//     22.6  Apocalyptic Ray toward the main tank; its hits at 23.2, 24.3, 25.4, 26.5 and 27.6, each killing 0.18 s on.
//     28.3  both fall.
internal sealed class TeaP2BjccStage
{
    // A strat index past the scenario's list.
    public const int NoStrat = int.MaxValue;

    public TeaP2BjccPart First { get; init; } = SuperJump;
    public TeaP2BjccPart Last { get; init; } = SuperJump;

    // The player's seat stays on the stage until then though it is a human from the start, pressing its own buttons.
    // Null: it follows the stage until a test first takes it over.
    public float? HumanUntil { get; init; }

    public bool GodMode { get; init; }

    public bool UserActionsEnabled { get; init; }

    public Action<Configuration>? Configure { get; init; }

    public int? Seed { get; init; }

    // The Chakrams part's pins.
    public TeaP2ChakramAxis Axis { get; init; } = TeaP2ChakramAxis.NorthSouth;
    public IReadOnlyList<IReadOnlyList<PartyRole>> Aims { get; init; } = [Order(MainTank), Order(MainTank)];
    public IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> Nisi { get; init; } =
        [(MainTank, TeaP2NisiColour.Alpha), (OffTank, TeaP2NisiColour.Beta), (RegenHealer, TeaP2NisiColour.Delta), (ShieldHealer, TeaP2NisiColour.Gamma)];
    public PartyRole Water { get; init; } = ShieldHealer;
    public PartyRole Lightning { get; init; } = PhysRangedDps;
    public IReadOnlyList<PartyRole> WaterMovesTo { get; init; } = Order(CasterDps);

    // Seats the stage does not bring to their partner for the pass.
    public IReadOnlyList<PartyRole> NoPassBy { get; init; } = [];

    public static readonly Vector3 BruteJusticeAtTheLineUp = new(-5.1f, 0f, -4.3f);
    public static readonly Vector3 CruiseChaserAtTheLineUp = new(-8.1f, 0f, -0.4f);

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> LineUp = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(-9.5f, -0.8f), [OffTank] = new(-0.6f, -0.4f), [RegenHealer] = new(-6.3f, 0.3f), [ShieldHealer] = new(-3.4f, 0.6f),
        [MeleeDpsA] = new(-0.6f, 0.7f), [MeleeDpsB] = new(-3.6f, -0.4f), [PhysRangedDps] = new(-6.4f, -0.7f), [CasterDps] = new(-9.6f, 0.5f),
    };

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> ForThePunch = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(-16.8f, -4.5f), [OffTank] = new(-17.4f, -4.7f), [RegenHealer] = new(-10.0f, 5.1f), [ShieldHealer] = new(-9.9f, 2.3f),
        [MeleeDpsA] = new(-7.3f, 0.3f), [MeleeDpsB] = new(-8.3f, 1.1f), [PhysRangedDps] = new(18.0f, 0f), [CasterDps] = new(-7.7f, 4.3f),
    };

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> PastTheRay = new Dictionary<PartyRole, Vector2>
    {
        [RegenHealer] = new(-16.5f, 3.8f), [ShieldHealer] = new(-15.5f, 1.9f), [MeleeDpsA] = new(-13.6f, 0.8f), [MeleeDpsB] = new(-14.7f, -0.8f),
        [CasterDps] = new(-14.0f, 3.9f),
    };

    public static readonly Vector2 BesideTheLanding = new(17.1f, -6.5f);

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> AsLimitCutLeavesThem = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(-3.5f, -0.5f), [OffTank] = new(3.3f, 0.1f), [RegenHealer] = new(0.1f, 0.4f), [ShieldHealer] = new(-0.9f, 3.0f),
        [MeleeDpsA] = new(-1.3f, -0.2f), [MeleeDpsB] = new(1.3f, -1.2f), [PhysRangedDps] = new(-2.1f, 1.4f), [CasterDps] = new(2.3f, 1.6f),
    };

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> AcrossTheMiddle = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(7.9f, 0f), [OffTank] = new(-7.5f, 0f),
    };

    public static readonly IReadOnlyDictionary<PartyRole, float> ClockBearing = new Dictionary<PartyRole, float>
    {
        [MainTank] = 0f, [MeleeDpsA] = 45f, [ShieldHealer] = 90f, [CasterDps] = 135f, [OffTank] = 180f, [PhysRangedDps] = 225f,
        [RegenHealer] = 270f, [MeleeDpsB] = 315f,
    };

    public const float ClockRadius = 3.9f;
    public const float WallRadius = 17.5f;

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> Clock = PerRole.All.ToDictionary(seat => seat, seat => Off(Vector2.Zero, ClockRadius, ClockBearing[seat]));

    // Each seat's bearing at the wall, by the chakrams' axis.
    public static IReadOnlyDictionary<PartyRole, float> WallBearing(TeaP2ChakramAxis axis)
    {
        var bearings = axis switch
        {
            TeaP2ChakramAxis.NorthSouth => new[] { 50f, 62f, 74f, 90f, 130f, 230f, 243f, 270f },
            TeaP2ChakramAxis.NortheastSouthwest => new[] { 343f, 355f, 331f, 95f, 135f, 175f, 275f, 287f },
            TeaP2ChakramAxis.EastWest => new[] { 0f, 12f, 348f, 140f, 152f, 180f, 220f, 320f },
            _ => new[] { 17f, 29f, 5f, 85f, 185f, 197f, 225f, 265f },
        };
        PartyRole[] seats = [MainTank, MeleeDpsA, MeleeDpsB, ShieldHealer, CasterDps, OffTank, PhysRangedDps, RegenHealer];
        return seats.Zip(bearings).ToDictionary(pair => pair.First, pair => pair.Second);
    }

    public static IReadOnlyDictionary<PartyRole, Vector2> Wall(TeaP2ChakramAxis axis)
        => WallBearing(axis).ToDictionary(pair => pair.Key, pair => Off(Vector2.Zero, WallRadius, pair.Value));

    // Each damage dealer's pass partner, the support counter-clockwise of it on the clock.
    public static readonly IReadOnlyDictionary<PartyRole, PartyRole> PassPartner = new Dictionary<PartyRole, PartyRole>
    {
        [MeleeDpsA] = MainTank, [MeleeDpsB] = RegenHealer, [PhysRangedDps] = OffTank, [CasterDps] = ShieldHealer,
    };

    public static readonly Vector2 D = new(-13.8f, 0f);
    public static readonly Vector2 NorthWall = new(0f, -15.9f);

    // A part's time on the run's clock.
    public float C(TeaP2BjccPart part, float time) => time + new TeaP2BjccParts(First, Last).Start(part);

    public void Pin(TeaP2BjccStateOverrides overrides)
    {
        overrides.Parts = (First, Last);
        overrides.Chakrams = Axis;
        overrides.ChakramAims = Aims;
        overrides.FirstNisi = Nisi;
        overrides.FirstWater = Water;
        overrides.FirstLightning = Lightning;
        overrides.FirstWaterMovesTo = WaterMovesTo;
    }

    // `seat` first, then everyone else in seat order.
    public static IReadOnlyList<PartyRole> Order(PartyRole seat) => PerRole.All.OrderBy(role => role != seat).ToList();

    // Ends as a scenario run does: once its timeline has ended or both bosses have fallen, at `stopAt`, or 5 s after the
    // first death; with `runOn`, only at `stopAt`.
    public ScenarioRun Run(PartyRole player, float? stopAt = null, Action<ScenarioProbe>? probe = null, bool runOn = false, params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaP2BjccScenario), NoStrat, Seed ?? Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            RunUntilStopped = runOn,
            GodMode = GodMode,
            UserActionsEnabled = UserActionsEnabled,
            Configure = Configure,
            WriteArtifactsOnFailure = false,
            Overrides = o => Pin((TeaP2BjccStateOverrides)o),
            Takeovers = HumanUntil is null ? takeovers : takeovers.Prepend(new Takeover(0f, null)).ToList(),
            Probe = p =>
            {
                Follow(p);
                probe?.Invoke(p);
            },
        });

    public static TeaP2BjccScenario Scenario(ScenarioProbe p) => (TeaP2BjccScenario)p.Game.ActiveScenario!;

    public static TeaP2BruteJusticeAndCruiseChaser Fight(ScenarioProbe p) => Scenario(p).Fight!;

    // The zone's pooled helpers still busy with a cast: its bar, its release or its lock.
    public static int HelpersBusy(ScenarioProbe p) => p.World.Children.OfType<SimEnemy>()
        .Count(enemy => enemy.IsActive && enemy.BNpcBaseId == TeaReplayData.DutyInitData.HelperPool.BNpcBaseId && enemy.AnimationLock);

    // Called every frame, puts every seat the stage still moves where the cues just crossed ask.
    public void Follow(ScenarioProbe p)
    {
        foreach (var (at, spots) in Cues())
            if (p.Crossed(at)) Put(p, at, spots(p));
        if (p.Crossed(C(SuperJump, 0.05f)) && new TeaP2BjccParts(First, Last).Plays(SuperJump))
        {
            var fight = Fight(p);
            var mainTanksSpot = LineUp[MainTank];
            fight.Stand(TeaP2Boss.BruteJustice, new Placement(BruteJusticeAtTheLineUp, 0f).Face(new Vector3(mainTanksSpot.X, 0f, mainTanksSpot.Y)));
            fight.Stand(TeaP2Boss.CruiseChaser, new Placement(CruiseChaserAtTheLineUp, MathF.PI / 2f));
        }
    }

    internal IEnumerable<(float At, Func<ScenarioProbe, IReadOnlyDictionary<PartyRole, Vector2>> Spots)> Cues()
    {
        var parts = new TeaP2BjccParts(First, Last);
        if (parts.Plays(Chakrams))
            foreach (var cue in ChakramsCues())
                yield return (C(Chakrams, cue.At), cue.Spots);
        if (parts.Plays(SuperJump))
            foreach (var cue in SuperJumpCues())
                yield return (C(SuperJump, cue.At), _ => cue.Spots);
    }

    private IEnumerable<(float At, Func<ScenarioProbe, IReadOnlyDictionary<PartyRole, Vector2>> Spots)> ChakramsCues()
    {
        yield return (0.05f, _ => AsLimitCutLeavesThem);
        yield return (0.6f, _ => AcrossTheMiddle);
        yield return (6.1f, _ => Clock);
        yield return (26.2f, _ => Wall(Axis));
        yield return (32.0f, _ => Clock);
        yield return (39.0f, _ => ThePass());
        yield return (39.5f, TheSplit);
        yield return (45.7f, TheOffTankBesideCruiseChaser);
        yield return (53.3f, OutOfTheWater);
        yield return (54.25f, TheWatersCarrierOut);
    }

    private static IEnumerable<(float At, IReadOnlyDictionary<PartyRole, Vector2> Spots)> SuperJumpCues()
    {
        yield return (0.05f, LineUp);
        yield return (0.6f, ForThePunch);
        yield return (16.1f, PastTheRay);
        yield return (20.4f, new Dictionary<PartyRole, Vector2> { [PhysRangedDps] = BesideTheLanding });
    }

    // Each damage dealer half a yalm from its partner's clock spot, toward its own.
    private IReadOnlyDictionary<PartyRole, Vector2> ThePass()
        => PassPartner.Where(pair => !NoPassBy.Contains(pair.Key))
            .ToDictionary(pair => pair.Key, pair => Clock[pair.Value] + 0.5f * Vector2.Normalize(Clock[pair.Key] - Clock[pair.Value]));

    private IReadOnlyDictionary<PartyRole, Vector2> TheSplit(ScenarioProbe p)
    {
        var fight = Fight(p);
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = NorthWall,
            [OffTank] = Flat(fight.CruiseChaser.Position()) + new Vector2(0f, 5.5f),
        };
        var water = Water;
        var otherHealer = water == RegenHealer ? ShieldHealer : RegenHealer;
        spots[water] = D;
        spots[otherHealer] = Off(D, 4.3f, 0f);
        foreach (var (ranged, bearing) in new[] { (PhysRangedDps, 180f), (CasterDps, 130f) })
            if (ranged != Lightning) spots[ranged] = Off(D, 4.3f, bearing);
        var bruteJustice = WhereBruteJusticeWillRest(Flat(fight.BruteJustice.Position()));
        var (m1, m2) = (Off(bruteJustice, 5.3f, 135f), Off(bruteJustice, 5.3f, 225f));
        if (FromTheMainTanksWalk(m2) < 3.5f) (m1, m2) = (Off(bruteJustice, 5.3f, 150f), Off(bruteJustice, 5.3f, 90f));
        if (Lightning != MeleeDpsA) spots[MeleeDpsA] = m1;
        if (Lightning != MeleeDpsB) spots[MeleeDpsB] = m2;
        var east = new Vector2(4.79f, -17.35f);
        var west = new Vector2(-4.79f, -17.35f);
        float Clearance(Vector2 spot) => spots.Where(pair => pair.Key != MainTank).Min(pair => Vector2.Distance(pair.Value, spot));
        spots[Lightning] = Clearance(east) >= Clearance(west) ? east : west;
        return spots;
    }

    // Where Brute Justice stops once the main tank has gone to the north wall: where he stands, if that is within 8.9 y
    // of it, else 7.9 y short of it.
    private static Vector2 WhereBruteJusticeWillRest(Vector2 stands)
    {
        var apart = Vector2.Distance(stands, NorthWall);
        return apart <= 8.9f ? stands : NorthWall + 7.9f * Vector2.Normalize(stands - NorthWall);
    }

    private static float FromTheMainTanksWalk(Vector2 spot)
    {
        var (from, to) = (Clock[MainTank], NorthWall);
        var along = Math.Clamp(Vector2.Dot(spot - from, to - from) / (to - from).LengthSquared(), 0f, 1f);
        return Vector2.Distance(spot, from + along * (to - from));
    }

    // 4 y from Cruise Chaser, 80 degrees counter-clockwise of his facing.
    private static IReadOnlyDictionary<PartyRole, Vector2> TheOffTankBesideCruiseChaser(ScenarioProbe p)
    {
        var cruiseChaser = Fight(p).CruiseChaser.Enemy!;
        var facing = 180f - cruiseChaser.Rotation * 180f / MathF.PI;
        return new Dictionary<PartyRole, Vector2> { [OffTank] = Off(Flat(cruiseChaser.Position), 4f, facing - 80f) };
    }

    // The water's members but its carrier 9 y out from where it went off, each along the bearing of its own stack spot.
    private IReadOnlyDictionary<PartyRole, Vector2> OutOfTheWater(ScenarioProbe p)
    {
        var wentOff = Fight(p).Compressed.WaterLastWentOffAt is { } at ? Flat(at) : D;
        var otherHealer = Water == RegenHealer ? ShieldHealer : RegenHealer;
        var spots = new Dictionary<PartyRole, Vector2> { [otherHealer] = Off(wentOff, 9f, 0f) };
        foreach (var (ranged, bearing) in new[] { (PhysRangedDps, 180f), (CasterDps, 130f) })
            if (ranged != Lightning) spots[ranged] = Off(wentOff, 9f, bearing);
        return spots;
    }

    private IReadOnlyDictionary<PartyRole, Vector2> TheWatersCarrierOut(ScenarioProbe p)
    {
        var wentOff = Fight(p).Compressed.WaterLastWentOffAt is { } at ? Flat(at) : D;
        return new Dictionary<PartyRole, Vector2> { [Water] = Off(wentOff, 9f, 80f) };
    }

    // `distance` from `from` on compass bearing `degrees`.
    public static Vector2 Off(Vector2 from, float distance, float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return from + distance * new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    public static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private void Put(ScenarioProbe p, float cue, IReadOnlyDictionary<PartyRole, Vector2> spots)
    {
        foreach (var (role, spot) in spots)
        {
            if (p.Member(role) is not { } member || !member.IsAlive() || !FollowsTheStage(p, member, cue)) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private bool FollowsTheStage(ScenarioProbe p, SimCharacter member, float cue)
    {
        if (!ReferenceEquals(member, p.World.Party.Player)) return true;
        return HumanUntil is { } until ? cue < until : p.World.Party.IsBotDriven(member);
    }
}
