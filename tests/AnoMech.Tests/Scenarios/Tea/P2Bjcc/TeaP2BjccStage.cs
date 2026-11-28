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
//   Verdict (t = K - 76.4; pinned by default: Brute Justice where the main tank's ice leaves him, (-2.75, -9.65); the
//   first Nisi as the Chakrams part's, on the supports; the second water on R2 and the lightning on the main tank; the
//   Final Judgments the split strat board's, MT blue, OT green, H1 purple, H2 orange, M1 green, M2 orange, R1 purple, R2
//   blue; the second water moves to H1, the third to R1)
//     0.05  a start here: both bosses on their spots, Cruise Chaser on (0.5, 10.5) facing the off tank; each support its own
//           first colour back from the second pass; the water on R2 and the lightning on the main tank to run out at
//           4.52, the first water's Resistance Down on H2 and the first lightning's on R1 to 6.42; everyone where Missile
//           Command leaves them: MT (0, -15.9), OT (8.0, 11.1), H2 beside the main tank, R2 on B (12.8, -8.6) with H1 and
//           R1 beside it, M1 (1.6, -4.6), M2 (-2.0, 1.5).
//     1.5   Cruise Chaser stood on (-8.3, 7.1) facing 54, the off tank 5.8 y from him that way.
//     2.3   Verdict (Brute Justice held to 8.4). 4.53 the second water and lightning go off: the water moves to H1, the
//           lightning to H2. 4.65 H2 on its line spot (-0.49, -1.90) and H1 on its (-0.56, 1.62), R1 waiting on (4.09,
//           5.92), M1 and M2 west of Brute Justice; 5.53 the tornado rises on B; 5.6 R2 waiting on (5.85, 2.40); 5.65 the
//           main tank 3 y from Brute Justice toward the tornado. 7.1 the Final Judgments.
//     9.42  Limit Cut along his facing then, 54; 9.44 Flarethrower. 9.5 the off tank 4.85 y in front of Cruise Chaser.
//           13.04 Flarethrower's pick, the main tank; 13.7 its cone, which burns the tornado. 13.8 the main tank on the
//           line's north end (-0.56, -5.57). 14.62 the shield.
//     19.66 the shield breaks. 19.9 each damage dealer half a yalm from its support by the judgments, melee west of it and
//           ranged east, at its z: the third pass. 20.5 the third stacks: the lightning's healer (-11.77, 6.69) and the
//           off tank (-11.77, 11.06); the water's carrier (11.70, -9.16) with M1 (7.33, -13.18), M2 (6.06, -7.89) and the
//           second water's last member (12.89, -4.58); the second water's carrier alone on marker 4 (7.26, 7.12); the
//           main tank (-3.10, -11.84).
//     21.54 Whirlwind. 34.26 the third water and lightning go off. 34.4 the line-up: each carrier on its colour's place
//           (blue (-9.5, 0), purple (-6.4, 0), orange (-3.5, 0), green (-0.6, 0)), the third water's partners 7.5 y north
//           of their carriers' places, the main tank 0.97 y east and 1.83 y south of its colour's place, and Cruise
//           Chaser stood on (-16, 0) facing the off tank on (-17.19, -6.91); the water's carrier from 35.3. 36.0 each
//           partner half a yalm north or south of its carrier; the off tank, or its partner when it carries, at 46.8.
//     46.69 Propeller Wind. 49.81 Gavel: its bar ends at 54.51 and every Nisi goes at 57.01.
//     60.1  the part's timeline ends, with Super Jump not played; the run reports its result a second later.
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

    // The Verdict part's pins, and the seats the stage does not bring to their partner for the third pass or the line-up.
    public IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> Verdict { get; init; } = TheBoardsVerdict;
    public IReadOnlyList<PartyRole> SecondWaterMovesTo { get; init; } = Order(RegenHealer);
    public IReadOnlyList<PartyRole> ThirdWaterMovesTo { get; init; } = Order(PhysRangedDps);
    public IReadOnlyList<PartyRole> NoThirdPassBy { get; init; } = [];
    public IReadOnlyList<PartyRole> NoJoinBy { get; init; } = [];

    // Where a start at Verdict stands Brute Justice: where the main tank's ice leaves him unless a test says otherwise.
    public Vector2 BruteJusticeAtTheStart { get; init; } = BruteJusticeAtVerdict;

    // Seats a start at Verdict gives no colour back, as if an earlier part had lost it.
    public IReadOnlyList<PartyRole> NoColourAtTheStartFor { get; init; } = [];

    // The stage stands Cruise Chaser where the off tank's drag leaves him (1.5) and where its park does (34.4); a test
    // that plays either walk itself turns that stand off.
    public bool StandsCruiseChaserAfterTheDrag { get; init; } = true;
    public bool StandsCruiseChaserInThePark { get; init; } = true;

    public static readonly IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> TheBoardsVerdict =
    [
        (MainTank, TeaP2NisiColour.Alpha), (OffTank, TeaP2NisiColour.Delta), (RegenHealer, TeaP2NisiColour.Gamma), (ShieldHealer, TeaP2NisiColour.Beta),
        (MeleeDpsA, TeaP2NisiColour.Delta), (MeleeDpsB, TeaP2NisiColour.Beta), (PhysRangedDps, TeaP2NisiColour.Gamma), (CasterDps, TeaP2NisiColour.Alpha),
    ];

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
        overrides.VerdictColours = Verdict;
        overrides.SecondWaterMovesTo = SecondWaterMovesTo;
        overrides.ThirdWaterMovesTo = ThirdWaterMovesTo;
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
        if (p.Crossed(C(TeaP2BjccPart.Verdict, 0.05f)) && First == TeaP2BjccPart.Verdict) PutTheVerdictsStartInPlace(p);
        if (new TeaP2BjccParts(First, Last).Plays(TeaP2BjccPart.Verdict)) StandCruiseChaserForTheVerdict(p);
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
        if (parts.Plays(TeaP2BjccPart.Verdict))
            foreach (var cue in VerdictCues())
                yield return (C(TeaP2BjccPart.Verdict, cue.At), cue.Spots);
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

    // -- The Verdict part --

    public static readonly Vector2 B = new(12.8f, -8.6f);
    public static readonly Vector2 BruteJusticeAtVerdict = new(-2.75f, -9.65f);
    public static readonly Vector2 CruiseChaserAtVerdict = new(0.5f, 10.5f);
    public static readonly Vector2 CruiseChaserDraggedTo = new(-8.3f, 7.1f);
    public const float CruiseChaserFacesAfterTheDrag = 54f;
    public static readonly Vector2 CruiseChaserParked = new(-16f, 0f);
    public static readonly Vector2 TheOffTanksPark = new(-17.19f, -6.91f);

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> AsMissileCommandLeavesThem = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(0f, -15.9f), [OffTank] = new(8.0f, 11.1f), [MeleeDpsA] = new(1.6f, -4.6f), [MeleeDpsB] = new(-2.0f, 1.5f),
    };

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> TheLine = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(-0.56f, -5.57f), [ShieldHealer] = new(-0.49f, -1.90f), [RegenHealer] = new(-0.56f, 1.62f),
    };

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> TheRangedWaits = new Dictionary<PartyRole, Vector2>
    {
        [PhysRangedDps] = new(4.09f, 5.92f), [CasterDps] = new(5.85f, 2.40f),
    };

    public static readonly Vector2 TheThirdLightningsHealer = new(-11.77f, 6.69f);
    public static readonly Vector2 TheOffTankInTheThirdLightning = new(-11.77f, 11.06f);
    public static readonly Vector2 TheThirdWatersCarrier = new(11.70f, -9.16f);
    public static readonly IReadOnlyDictionary<PartyRole, Vector2> TheMeleeInTheThirdWater = new Dictionary<PartyRole, Vector2>
    {
        [MeleeDpsA] = new(7.33f, -13.18f), [MeleeDpsB] = new(6.06f, -7.89f),
    };
    public static readonly Vector2 TheFourthInTheThirdWater = new(12.89f, -4.58f);
    public static readonly Vector2 MarkerFour = new(7.26f, 7.12f);
    public static readonly Vector2 TheMainTankInTheThirdStacks = new(-3.10f, -11.84f);
    public static readonly Vector2 TheMainTankBesideItsPlace = new(0.97f, 1.83f);

    // Each colour's place in the Gavel line-up.
    public static Vector2 PlaceOf(TeaP2NisiColour colour) => colour switch
    {
        TeaP2NisiColour.Alpha => new(-9.5f, 0f),
        TeaP2NisiColour.Gamma => new(-6.4f, 0f),
        TeaP2NisiColour.Beta => new(-3.5f, 0f),
        _ => new(-0.6f, 0f),
    };

    // The healer that took the first water stays out of the second; the other two of the trio stack with its carrier.
    public PartyRole OtherHealer => Water == RegenHealer ? ShieldHealer : RegenHealer;

    public IReadOnlyList<PartyRole> TheSecondWatersTrio => [OtherHealer, PhysRangedDps, CasterDps];

    // Who the first water moved to, of the trio, as the Missile Command part hands it on.
    public PartyRole SecondWatersCarrier => WaterMovesTo.First(seat => TheSecondWatersTrio.Contains(seat));

    // The seats the first Nisi landed on, which hold their own colours back from the second pass.
    public IReadOnlyList<PartyRole> GroupA => Nisi.Select(nisi => nisi.Seat).ToList();

    public TeaP2NisiColour JudgedOf(PartyRole seat) => Verdict.First(judged => judged.Seat == seat).Colour;

    private IEnumerable<(float At, Func<ScenarioProbe, IReadOnlyDictionary<PartyRole, Vector2>> Spots)> VerdictCues()
    {
        yield return (0.05f, _ => TheVerdictsStart());
        yield return (1.5f, _ => new Dictionary<PartyRole, Vector2>
        {
            [OffTank] = Off(CruiseChaserDraggedTo, 5.8f, CruiseChaserFacesAfterTheDrag),
        });
        yield return (4.65f, TheSecondStacksBreakUp);
        yield return (5.6f, _ => TheSecondWatersCarrierLeaves());
        yield return (5.65f, TheMainTankBaitsFlarethrower);
        yield return (9.5f, TheOffTankStepsOntoTheLine);
        yield return (13.8f, _ => new Dictionary<PartyRole, Vector2> { [MainTank] = TheLine[MainTank] });
        yield return (19.9f, TheThirdPass);
        yield return (20.5f, TheThirdStacks);
        yield return (34.4f, TheCarriersLineUp);
        yield return (35.3f, TheThirdWatersCarrierLeaves);
        yield return (36.0f, p => ThePartnersJoin(p, offTank: false));
        yield return (46.8f, p => ThePartnersJoin(p, offTank: true));
    }

    // The water's carrier on B, the other healer and R1 each on its own slot beside it unless it carries, R2 on the slot
    // left.
    private IReadOnlyDictionary<PartyRole, Vector2> TheVerdictsStart()
    {
        var spots = AsMissileCommandLeavesThem.ToDictionary(pair => pair.Key, pair => pair.Value);
        spots[Water] = AsMissileCommandLeavesThem[MainTank] + new Vector2(4.3f, 0f);
        var slots = new Dictionary<PartyRole, Vector2> { [OtherHealer] = B + new Vector2(-2.9f, 3.3f), [PhysRangedDps] = B + new Vector2(1.6f, 3.9f) };
        var carrier = SecondWatersCarrier;
        spots[carrier] = B;
        foreach (var (seat, slot) in slots.Where(pair => pair.Key != carrier)) spots[seat] = slot;
        if (carrier != CasterDps) spots[CasterDps] = slots[carrier];
        return spots;
    }

    // A start at Verdict, through the piece's public methods, as the strat's start puts it in place.
    private void PutTheVerdictsStartInPlace(ScenarioProbe p)
    {
        var fight = Fight(p);
        var now = p.Time;
        fight.Stand(TeaP2Boss.BruteJustice, new Placement(OnTheFloor(BruteJusticeAtTheStart), 0f).Face(OnTheFloor(AsMissileCommandLeavesThem[MainTank])));
        fight.Stand(TeaP2Boss.CruiseChaser, new Placement(OnTheFloor(CruiseChaserAtVerdict), 0f).Face(OnTheFloor(AsMissileCommandLeavesThem[OffTank])));
        var partners = PassPartner.SelectMany(pair => new[] { (pair.Key, pair.Value), (pair.Value, pair.Key) }).ToDictionary(pair => pair.Item1, pair => pair.Item2);
        foreach (var (seat, colour) in Nisi.Where(nisi => !NoColourAtTheStartFor.Contains(nisi.Seat)))
        {
            var secondsLeft = (seat, partners[seat]) switch
            {
                (MainTank, _) or (_, MainTank) => 29.9f,
                (OffTank, _) or (_, OffTank) => 29.45f,
                _ => 26.75f,
            };
            fight.Nisi.Give(p.Member(seat)!, colour, secondsLeft - now);
        }
        fight.Compressed.Land(TeaP2Element.Water, p.Member(SecondWatersCarrier)!, 4.52f - now);
        fight.Compressed.Land(TeaP2Element.Lightning, p.Member(MainTank)!, 4.52f - now);
        fight.Compressed.GiveResistanceDown(p.Member(Water)!, TeaP2Element.Water, 6.42f - now);
        fight.Compressed.GiveResistanceDown(p.Member(Lightning)!, TeaP2Element.Lightning, 6.42f - now);
    }

    private void StandCruiseChaserForTheVerdict(ScenarioProbe p)
    {
        if (StandsCruiseChaserAfterTheDrag && p.Crossed(C(TeaP2BjccPart.Verdict, 1.5f)))
            Fight(p).Stand(TeaP2Boss.CruiseChaser, new Placement(OnTheFloor(CruiseChaserDraggedTo), 0f).Face(OnTheFloor(Off(CruiseChaserDraggedTo, 5.8f, CruiseChaserFacesAfterTheDrag))));
        if (StandsCruiseChaserInThePark && p.Crossed(C(TeaP2BjccPart.Verdict, 34.4f)))
            Fight(p).Stand(TeaP2Boss.CruiseChaser, new Placement(OnTheFloor(CruiseChaserParked), 0f).Face(OnTheFloor(TheOffTanksPark)));
    }

    // After the second stacks: the healers to the line, the ranged to their waits, the melee west of Brute Justice; the
    // second water's carrier waits for the tornado.
    private IReadOnlyDictionary<PartyRole, Vector2> TheSecondStacksBreakUp(ScenarioProbe p)
    {
        var bruteJustice = Flat(Fight(p).BruteJustice.Position());
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [RegenHealer] = TheLine[RegenHealer], [ShieldHealer] = TheLine[ShieldHealer],
            [PhysRangedDps] = TheRangedWaits[PhysRangedDps], [CasterDps] = TheRangedWaits[CasterDps],
            [MeleeDpsA] = Off(bruteJustice, 5.11f, 240.3f), [MeleeDpsB] = Off(bruteJustice, 8.30f, 233.0f),
        };
        spots.Remove(SecondWatersCarrier);
        return spots;
    }

    private IReadOnlyDictionary<PartyRole, Vector2> TheSecondWatersCarrierLeaves()
    {
        var carrier = SecondWatersCarrier;
        return new Dictionary<PartyRole, Vector2> { [carrier] = TheLine.TryGetValue(carrier, out var line) ? line : TheRangedWaits[carrier] };
    }

    // 3 y from Brute Justice's centre toward the tornado.
    private static IReadOnlyDictionary<PartyRole, Vector2> TheMainTankBaitsFlarethrower(ScenarioProbe p)
    {
        var fight = Fight(p);
        var bruteJustice = Flat(fight.BruteJustice.Position());
        var tornado = fight.Tornadoes.LastOrDefault(tornado => !tornado.Gone) is { } risen ? Flat(risen.Centre) : B;
        return new Dictionary<PartyRole, Vector2> { [MainTank] = bruteJustice + 3f * Vector2.Normalize(tornado - bruteJustice) };
    }

    // 4.85 y in front of Cruise Chaser, along the facing he had as Limit Cut began.
    private static IReadOnlyDictionary<PartyRole, Vector2> TheOffTankStepsOntoTheLine(ScenarioProbe p)
    {
        var cruiseChaser = Fight(p).CruiseChaser.Enemy!.Placement();
        return new Dictionary<PartyRole, Vector2> { [OffTank] = Flat(cruiseChaser.MoveForward(4.85f).Position) };
    }

    // Each damage dealer half a yalm from the support it passes with, melee west of it and ranged east, at its z.
    private IReadOnlyDictionary<PartyRole, Vector2> TheThirdPass(ScenarioProbe p)
    {
        var fight = Fight(p);
        TeaP2NisiColour? Holds(PartyRole seat) => p.Member(seat) is { } member && member.IsAlive() ? fight.Nisi.Held(member) : null;
        var spots = new Dictionary<PartyRole, Vector2>();
        foreach (var dealer in TeaP2BjccPlan.DamageDealers.Where(dealer => !NoThirdPassBy.Contains(dealer)))
        {
            if (TeaP2BjccPlan.ThirdPassPartner(dealer, Verdict, Holds) is not { } support || p.Member(support) is not { } partner) continue;
            var west = dealer is MeleeDpsA or MeleeDpsB;
            spots[dealer] = Flat(partner.Position) + new Vector2(west ? -0.5f : 0.5f, 0f);
        }
        return spots;
    }

    // The second water moves to the first of its trio its order names, other than its carrier.
    public PartyRole ThirdWatersCarrier => SecondWaterMovesTo.First(seat => TheSecondWatersTrio.Contains(seat) && seat != SecondWatersCarrier);

    // Who carries what into the third stacks, by the pins, as the fight plays them with everyone where it asks.
    public TeaP2BjccThirdStacks ThirdStacks => new(Water, SecondWatersCarrier, ThirdWatersCarrier);

    private IReadOnlyDictionary<PartyRole, Vector2> TheThirdStacks(ScenarioProbe p)
    {
        var stacks = ThirdStacks;
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = TheMainTankInTheThirdStacks, [OffTank] = TheOffTankInTheThirdLightning,
            [MeleeDpsA] = TheMeleeInTheThirdWater[MeleeDpsA], [MeleeDpsB] = TheMeleeInTheThirdWater[MeleeDpsB],
        };
        foreach (var seat in new[] { RegenHealer, ShieldHealer, PhysRangedDps, CasterDps })
            spots[seat] = seat == stacks.Lightning ? TheThirdLightningsHealer
                : seat == stacks.SecondWater ? MarkerFour
                : seat == stacks.ThirdWater ? TheThirdWatersCarrier
                : TheFourthInTheThirdWater;
        return spots;
    }

    // Each carrier on its colour's place, the third water's carrier once the tornado has risen; the third water's partners
    // 7.5 y north of their carriers' places; the main tank beside its own colour's place.
    private IReadOnlyDictionary<PartyRole, Vector2> TheCarriersLineUp(ScenarioProbe p)
    {
        var (state, stacks) = (Scenario(p).State!, ThirdStacks);
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = PlaceOf(JudgedOf(MainTank)) + TheMainTankBesideItsPlace, [OffTank] = TheOffTanksPark,
        };
        foreach (var seat in PerRole.All.Where(seat => seat is not (MainTank or OffTank) && seat != stacks.ThirdWater))
        {
            var role = TeaP2BjccPlan.LineUpRole(seat, state, stacks);
            if (role.JoinsCarrier is null) spots[seat] = PlaceOf(role.Colour);
            else if (InTheThirdWater(seat, stacks)) spots[seat] = PlaceOf(role.Colour) + new Vector2(0f, -7.5f);
        }
        return spots;
    }

    private static bool InTheThirdWater(PartyRole seat, TeaP2BjccThirdStacks stacks)
        => seat is MeleeDpsA or MeleeDpsB || seat != stacks.Lightning && seat != stacks.SecondWater && seat is RegenHealer or ShieldHealer or PhysRangedDps or CasterDps;

    private IReadOnlyDictionary<PartyRole, Vector2> TheThirdWatersCarrierLeaves(ScenarioProbe p)
    {
        var (state, stacks) = (Scenario(p).State!, ThirdStacks);
        if (stacks.ThirdWater is not { } carrier) return new Dictionary<PartyRole, Vector2>();
        var role = TeaP2BjccPlan.LineUpRole(carrier, state, stacks);
        return new Dictionary<PartyRole, Vector2> { [carrier] = PlaceOf(role.Colour) + (role.JoinsCarrier is null ? Vector2.Zero : new Vector2(0f, -7.5f)) };
    }

    // Each partner half a yalm north or south of its carrier, from its own side; the off tank's pair as the off tank
    // comes from behind the ice block, the off tank onto its own place when it carries.
    private IReadOnlyDictionary<PartyRole, Vector2> ThePartnersJoin(ScenarioProbe p, bool offTank)
    {
        var (state, stacks) = (Scenario(p).State!, ThirdStacks);
        var offTanksPair = TeaP2BjccPlan.LineUpRole(OffTank, state, stacks).JoinsCarrier
                           ?? PerRole.All.Where(seat => TeaP2BjccPlan.LineUpRole(seat, state, stacks).JoinsCarrier == OffTank).Select(seat => (PartyRole?)seat).FirstOrDefault();
        var spots = new Dictionary<PartyRole, Vector2>();
        foreach (var seat in PerRole.All)
        {
            var role = TeaP2BjccPlan.LineUpRole(seat, state, stacks);
            var withTheOffTank = seat == OffTank || seat == offTanksPair;
            if (withTheOffTank != offTank) continue;
            if (role.JoinsCarrier is null)
            {
                if (seat == OffTank || seat == MainTank) spots[seat] = PlaceOf(role.Colour);
                continue;
            }
            if (NoJoinBy.Contains(seat)) continue;
            spots[seat] = PlaceOf(role.Colour) + new Vector2(0f, role.FromTheNorth ? -0.5f : 0.5f);
        }
        return spots;
    }

    private static Vector3 OnTheFloor(Vector2 spot) => new(spot.X, 0f, spot.Y);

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
