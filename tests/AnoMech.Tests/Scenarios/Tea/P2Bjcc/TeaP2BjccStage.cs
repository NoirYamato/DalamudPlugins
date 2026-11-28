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
//   Missile Command (t = K - 53.5; pinned by default, beside the Chakrams part's pins: the ice on the main tank, the
//   Enumeration markers on M2 and R2)
//     0.05  a start here: both bosses where the first water left them for the axis, the tornado on D as one that rose
//           1.3 s ago, each first-pass copy with 19.7 s left, the second water on its carrier and the lightning on the
//           main tank with 27.4 s, each Resistance Down with 29.3 s; every seat where the first water left it, its
//           carrier 9 y from D on 80, the other healer on 0, each ranged in it on 180 or 130, the lightning's damage
//           dealer at the north wall and the main tank on (0, -15.9). A run from the Chakrams part goes on as it left.
//     0.6   the off tank and R1 on their baits at the south wall, (-4.5, 16.9) and (3.2, 17.3); H1, M2 and M1 west of the
//           middle and H2 and R2 north-east of it, by the two stacks' centres, (-3.3, -4.0) and (6.9, -3.8).
//     2.0   Missile Command (Brute Justice held to 7.1); 2.39 the tornado's first check, then every 0.76 s.
//     6.16  the two Earth Missiles under the two farthest from Brute Justice, the baiters; 6.25 each 6.5 y north of its
//           own. 8.08 the markers; 8.17 the two minefields under the baiters again; 8.25 each stack round its marked
//           player, the off tank 6.5 y west of its mine and an ice tank on its drop, 8.8 y from the tornado, north-north-
//           east of it for the main tank and south for the off tank. 8.86 the missiles decided, 9.16 they land, 10.06
//           their sludge; 10.87 the minefields decided, 11.17 they land and leave their mines.
//     13.2  Enumeration and the Ice Missile; 13.3 the ice tank back, each damage dealer half a yalm from its partner
//           but M1 beside an iced main tank, at 15.4, and R1, which waits on (11.0, 4.5). 13.6 the off tank on its own
//           mine, 14.6 on R1's, each going off; 15.6 on (8.0, 11.1); 16.0 R1 half a yalm from it. 14.0 the small ice;
//           15.5 its gaol on the tornado, which leaves at 16.5.
//     16.5  every seat but the tanks on its spot for the second water and lightning: the first water's healer 4.3 y
//           east of the main tank, the second water's carrier on B (12.8, -8.6) with the other healer or R2 on B +
//           (-2.9, 3.3) and R1 or R2 on B + (1.6, 3.9), M1 on (1.6, -4.6) and M2 on (-2.0, 1.5).
//     18.0  the ice grows; 20.2 a mine left would go off; 22.9 the part's timeline ends, with Verdict not played.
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

    // Missile Command's pins, and whether the off tank leaves the mines alone.
    public PartyRole IceOn { get; init; } = MainTank;
    public (PartyRole First, PartyRole Second) Enumeration { get; init; } = (MeleeDpsB, CasterDps);
    public bool NoMines { get; init; }

    // -- Missile Command's spots --
    public static readonly Vector2 OffTanksBait = new(-4.5f, 16.9f);
    public static readonly Vector2 PhysicalRangedsBait = new(3.2f, 17.3f);
    public const float StepNorth = 6.5f;
    public const float OffTanksWaitWestOfItsMine = 6.5f;
    public static readonly Vector2 LeftCentre = new(-3.3f, -4.0f);
    public static readonly Vector2 RightCentre = new(6.9f, -3.8f);
    public const float StackRadius = 3.2f;
    public static readonly Vector2 LeftHealer = Off(LeftCentre, StackRadius, 218f);
    public static readonly Vector2 LeftInner = Off(LeftCentre, StackRadius, 86f);
    public static readonly Vector2 LeftPartner = Off(LeftCentre, StackRadius, 150f);
    public static readonly Vector2 RightHealer = Off(RightCentre, StackRadius, 42f);
    public static readonly Vector2 RightInner = Off(RightCentre, StackRadius, 237f);
    public static readonly Vector2 RightPartner = Off(RightCentre, StackRadius, 110f);
    public static readonly Vector2 PhysicalRangedsWait = new(11.0f, 4.5f);
    public static readonly Vector2 MeleeOnesWait = new(3.9f, -10.3f);
    public static readonly Vector2 OffTanksPassSpot = new(8.0f, 11.1f);
    public const float IceDropFromTheTornado = 8.8f;
    public static readonly Vector2 B = new(12.8f, -8.6f);
    public static readonly Vector2 WestSlot = B + new Vector2(-2.9f, 3.3f);
    public static readonly Vector2 EastSlot = B + new Vector2(1.6f, 3.9f);
    public static readonly Vector2 MeleeOnesEnd = new(1.6f, -4.6f);
    public static readonly Vector2 MeleeTwosEnd = new(-2.0f, 1.5f);
    public static readonly Vector2 BesideTheMainTank = new(4.3f, -15.9f);

    // By the chakrams' axis, where both bosses rest as the first water goes off, and each melee without the lightning
    // off Brute Justice's rest.
    public static readonly IReadOnlyDictionary<TeaP2ChakramAxis, (Vector2 BruteJustice, Vector2 CruiseChaser, Vector2 M1, Vector2 M2)> AtTheFirstWater =
        new Dictionary<TeaP2ChakramAxis, (Vector2, Vector2, Vector2, Vector2)>
        {
            [TeaP2ChakramAxis.NorthSouth] = (new(4.4f, -9.3f), new(-7.3f, 6.9f), new(7.4f, -5.0f), new(10.0f, -9.6f)),
            [TeaP2ChakramAxis.NortheastSouthwest] = (new(-2.6f, -9.2f), new(0.8f, 10.0f), new(1.2f, -5.4f), new(-6.3f, -5.4f)),
            [TeaP2ChakramAxis.EastWest] = (new(0f, -9.6f), new(0f, 10.0f), new(3.8f, -5.8f), new(-3.8f, -5.8f)),
            [TeaP2ChakramAxis.SoutheastNorthwest] = (new(2.6f, -9.2f), new(-2.7f, 9.6f), new(5.3f, -4.7f), new(7.9f, -9.2f)),
        };

    // Each stack's three for the marked pair, as LPDU's split strat forms them: the marked on its centre, the healer on
    // its outer side, the flexer (M1 or R1) on its inner side, the healer's partner beside the healer when the flexer is
    // marked; M1 and R1 trade stacks when both markers fall on one stack's damage dealers.
    public static IReadOnlyDictionary<PartyRole, Vector2> Stacks((PartyRole First, PartyRole Second) marked)
    {
        var pair = new[] { marked.First, marked.Second }.OrderBy(seat => (int)seat).ToArray();
        var (m1, m2, r1, r2) = (pair[0], pair[1]) switch
        {
            (MeleeDpsA, MeleeDpsB) => (RightCentre, LeftCentre, LeftInner, RightPartner),
            (MeleeDpsA, PhysRangedDps) => (LeftCentre, LeftPartner, RightCentre, RightPartner),
            (MeleeDpsA, CasterDps) => (LeftCentre, LeftPartner, RightInner, RightCentre),
            (MeleeDpsB, PhysRangedDps) => (LeftInner, LeftCentre, RightCentre, RightPartner),
            (MeleeDpsB, CasterDps) => (LeftInner, LeftCentre, RightInner, RightCentre),
            _ => (RightInner, LeftPartner, LeftCentre, RightCentre),
        };
        return new Dictionary<PartyRole, Vector2>
        {
            [RegenHealer] = LeftHealer, [ShieldHealer] = RightHealer, [MeleeDpsA] = m1, [MeleeDpsB] = m2, [PhysRangedDps] = r1, [CasterDps] = r2,
        };
    }

    // The other healer, and the second water's carrier: the first seat of the order it moves by that the first water hit,
    // but its own carrier. The first water hit both healers and each ranged without the lightning.
    public PartyRole OtherHealer => Water == RegenHealer ? ShieldHealer : RegenHealer;

    public PartyRole SecondWater => WaterMovesTo.First(seat => InTheFirstWater.Contains(seat) && seat != Water);

    private IReadOnlyList<PartyRole> InTheFirstWater => new[] { RegenHealer, ShieldHealer, PhysRangedDps, CasterDps }.Where(seat => seat != Lightning).ToList();

    // Where the tornado stands: where a start at Missile Command raises it, or where the Chakrams part's water left it.
    public static Vector2 Tornado(ScenarioProbe p) => Fight(p).Tornadoes.FirstOrDefault() is { } tornado ? Flat(tornado.Centre) : D;

    public static Vector2 IceDrop(ScenarioProbe p, PartyRole tank) => Off(Tornado(p), IceDropFromTheTornado, tank == MainTank ? 22f : 173f);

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
        overrides.IceTank = IceOn;
        overrides.EnumerationPair = Enumeration;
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
        if (First == MissileCommand && p.Crossed(C(MissileCommand, 0.05f))) WhereTheFirstWaterLeftTheFight(p);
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
        if (parts.Plays(MissileCommand))
            foreach (var cue in MissileCommandCues())
                yield return (C(MissileCommand, cue.At), cue.Spots);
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

    private IEnumerable<(float At, Func<ScenarioProbe, IReadOnlyDictionary<PartyRole, Vector2>> Spots)> MissileCommandCues()
    {
        if (First == MissileCommand) yield return (0.05f, _ => WhereTheFirstWaterLeftEveryone());
        yield return (0.6f, _ => TheBaitsAndTheStacks());
        yield return (6.25f, TheBaitersStepNorthOutOfTheirMissiles);
        yield return (8.25f, EachStackRoundItsMarkedPlayer);
        yield return (13.3f, AfterEnumeration);
        if (!NoMines)
        {
            yield return (13.6f, p => TheOffTankOnAMine(p, itsOwn: true));
            yield return (14.6f, p => TheOffTankOnAMine(p, itsOwn: false));
        }
        if (IceOn == MainTank) yield return (15.4f, _ => Beside(MeleeDpsA, NorthWall, MeleeOnesEnd));
        if (!NoMines)
        {
            yield return (15.6f, _ => new Dictionary<PartyRole, Vector2> { [OffTank] = OffTanksPassSpot });
            yield return (16.0f, _ => Beside(PhysRangedDps, OffTanksPassSpot, PhysicalRangedsWait));
        }
        yield return (16.5f, _ => TheSecondWaterAndLightning());
    }

    private IReadOnlyDictionary<PartyRole, Vector2> WhereTheFirstWaterLeftEveryone()
    {
        var at = AtTheFirstWater[Axis];
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = NorthWall, [OffTank] = OffTanksStart(Axis), [Water] = Off(D, 9f, 80f), [OtherHealer] = Off(D, 9f, 0f),
            [PhysRangedDps] = Off(D, 9f, 180f), [CasterDps] = Off(D, 9f, 130f), [MeleeDpsA] = at.M1, [MeleeDpsB] = at.M2,
        };
        var east = Axis is TeaP2ChakramAxis.NortheastSouthwest or TeaP2ChakramAxis.EastWest && Lightning is MeleeDpsA or CasterDps;
        spots[Lightning] = new Vector2(east ? 4.8f : -4.8f, -17.4f);
        return spots;
    }

    // 4 y from Cruise Chaser on his 100, where the first water left the off tank.
    private static Vector2 OffTanksStart(TeaP2ChakramAxis axis) => Off(AtTheFirstWater[axis].CruiseChaser, 4f, 100f);

    // Both bosses as they rest, turned to their tanks, the tornado on D as one that rose 1.3 s ago, each first-pass copy
    // with 19.7 s left, the compressed with 27.4 s and the Resistance Downs with 29.3, as a start at Missile Command finds
    // them.
    private void WhereTheFirstWaterLeftTheFight(ScenarioProbe p)
    {
        var fight = Fight(p);
        var at = AtTheFirstWater[Axis];
        fight.Stand(TeaP2Boss.BruteJustice, new Placement(OnTheFloor(at.BruteJustice), 0f).Face(OnTheFloor(NorthWall)));
        fight.Stand(TeaP2Boss.CruiseChaser, new Placement(OnTheFloor(at.CruiseChaser), 0f).Face(OnTheFloor(OffTanksStart(Axis))));
        fight.TornadoRises(OnTheFloor(D), roseAt: -1.3f);
        foreach (var (seat, colour) in Nisi)
            if (p.Member(TeaP2BjccPlan.PassPartner(seat)) is { } copy) fight.Nisi.Give(copy, colour, 19.7f);
        fight.Compressed.Land(TeaP2Element.Water, p.Member(SecondWater)!, 27.4f);
        fight.Compressed.Land(TeaP2Element.Lightning, p.Member(MainTank)!, 27.4f);
        fight.Compressed.GiveResistanceDown(p.Member(Water)!, TeaP2Element.Water, 29.3f);
        fight.Compressed.GiveResistanceDown(p.Member(Lightning)!, TeaP2Element.Lightning, 29.3f);
    }

    // The baiters at the south wall, everyone else by its default stack, neither of a stack's damage dealers marked yet.
    private static IReadOnlyDictionary<PartyRole, Vector2> TheBaitsAndTheStacks() => new Dictionary<PartyRole, Vector2>
    {
        [OffTank] = OffTanksBait, [PhysRangedDps] = PhysicalRangedsBait, [RegenHealer] = LeftHealer, [ShieldHealer] = RightHealer,
        [MeleeDpsA] = LeftInner, [MeleeDpsB] = LeftPartner, [CasterDps] = RightPartner,
    };

    // Each baiter on the missile cast under it, 6.5 y north of it.
    private static IReadOnlyDictionary<PartyRole, Vector2> TheBaitersStepNorthOutOfTheirMissiles(ScenarioProbe p)
    {
        var spots = new Dictionary<PartyRole, Vector2>();
        var missiles = Fight(p).EarthMissileSpots.Select(Flat).ToList();
        if (missiles.Count == 0) return spots;
        foreach (var baiter in new[] { OffTank, PhysRangedDps })
        {
            var stands = Flat(p.Member(baiter)!.Position);
            spots[baiter] = missiles.MinBy(spot => Vector2.Distance(spot, stands)) + new Vector2(0f, -StepNorth);
        }
        return spots;
    }

    // Each stack round its marked player, R1 among them; the off tank 6.5 y west of its own mine, or an ice tank on its
    // drop.
    private IReadOnlyDictionary<PartyRole, Vector2> EachStackRoundItsMarkedPlayer(ScenarioProbe p)
    {
        var spots = Stacks(Enumeration).ToDictionary(pair => pair.Key, pair => pair.Value);
        spots[OffTank] = IceOn == OffTank ? IceDrop(p, OffTank) : OffTanksMine(p) + new Vector2(-OffTanksWaitWestOfItsMine, 0f);
        if (IceOn == MainTank) spots[MainTank] = IceDrop(p, MainTank);
        return spots;
    }

    // The ice tank back, the main tank home or the off tank 6.5 y west of its mine; each damage dealer half a yalm from
    // its partner, on its own side, but M1 beside an iced main tank, which waits for it, and R1, which waits clear of the
    // mines.
    private IReadOnlyDictionary<PartyRole, Vector2> AfterEnumeration(ScenarioProbe p)
    {
        var stacks = Stacks(Enumeration);
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = NorthWall, [OffTank] = OffTanksMine(p) + new Vector2(-OffTanksWaitWestOfItsMine, 0f), [PhysRangedDps] = PhysicalRangedsWait,
        };
        foreach (var (dealer, support) in new[] { (MeleeDpsB, RegenHealer), (CasterDps, ShieldHealer) })
            foreach (var (seat, spot) in Beside(dealer, stacks[support], stacks[dealer])) spots[seat] = spot;
        if (IceOn != MainTank)
            foreach (var (seat, spot) in Beside(MeleeDpsA, NorthWall, stacks[MeleeDpsA])) spots[seat] = spot;
        return spots;
    }

    // `dealer` half a yalm from `partner`, toward `from`, unless the stage brings it to no partner.
    private IReadOnlyDictionary<PartyRole, Vector2> Beside(PartyRole dealer, Vector2 partner, Vector2 from)
        => NoPassBy.Contains(dealer) ? new Dictionary<PartyRole, Vector2>() : new Dictionary<PartyRole, Vector2> { [dealer] = partner + 0.5f * Vector2.Normalize(from - partner) };

    // The off tank's own mine lies where it stood as the minefield was cast, the one nearest it, which the stage keeps it
    // beside; R1's, or whoever's was cast under the other, is the other one. Before the minefield, where each would lie.
    public static Vector2 OffTanksMine(ScenarioProbe p)
        => Fight(p).MinefieldSpots.Count > 0 ? Fight(p).MinefieldSpots.Select(Flat).MinBy(spot => Vector2.Distance(spot, Flat(p.Member(OffTank)!.Position)))
            : OffTanksBait + new Vector2(0f, -StepNorth);

    public static Vector2 PhysicalRangedsMine(ScenarioProbe p)
        => Fight(p).MinefieldSpots.Count > 1 ? Fight(p).MinefieldSpots.Select(Flat).MaxBy(spot => Vector2.Distance(spot, OffTanksMine(p)))
            : PhysicalRangedsBait + new Vector2(0f, -StepNorth);

    private static IReadOnlyDictionary<PartyRole, Vector2> TheOffTankOnAMine(ScenarioProbe p, bool itsOwn)
        => new Dictionary<PartyRole, Vector2> { [OffTank] = itsOwn ? OffTanksMine(p) : PhysicalRangedsMine(p) };

    // The first water's healer 4.3 y east of the main tank for the lightning, the second water's carrier on B with the
    // two others of it on its slots by side, the other healer west and R1 east, R2 on whichever its carrier leaves, and
    // each melee on its end spot.
    private IReadOnlyDictionary<PartyRole, Vector2> TheSecondWaterAndLightning() => new Dictionary<PartyRole, Vector2>
    {
        [Water] = BesideTheMainTank, [MeleeDpsA] = MeleeOnesEnd, [MeleeDpsB] = MeleeTwosEnd,
        [OtherHealer != SecondWater ? OtherHealer : CasterDps] = WestSlot,
        [PhysRangedDps != SecondWater ? PhysRangedDps : CasterDps] = EastSlot,
        [SecondWater] = B,
    };

    private static Vector3 OnTheFloor(Vector2 spot) => new(spot.X, 0f, spot.Y);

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
