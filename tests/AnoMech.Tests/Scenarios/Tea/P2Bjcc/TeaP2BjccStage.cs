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

// P2 BJCC played with no strat, so its rules can be tested apart from one: the scenario runs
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
//     0.6   the off tank and R1 on their baits at the south wall, (-4.5, 16.9) and (3.2, 17.3); the other five on their
//           waits by the two stacks' centres, (-3.3, -4.0) and (6.9, -3.8): H1 on (-5.00, -0.92) and M2 on (-4.09, -5.22) by
//           the left one, H2 on (9.80, -5.85), R2 on (7.12, -1.76) and M1 on (3.52, -5.29) by the right one.
//     2.0   Missile Command (Brute Justice held to 8.1); 2.39 the tornado's first check, then 0.76 s after each tether,
//           and with nobody in its reach whoever comes in, at once.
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
//           (-2.9, 3.3) and R1 or R2 on B + (1.6, 3.9), M1 on (-0.56, -3.95) and M2 on (-2.11, -2.04), each moved straight
//           away from where the ice landed to 10.85 y when nearer.
//     18.0  the ice grows; 20.2 a mine left would go off; 22.9 the part's timeline ends, with Verdict not played.
//
//   Verdict (t = K - 76.4; pinned by default, beside the earlier parts' pins: the first Nisi on the supports; the second
//   water on R2 and the lightning on the main tank; the Final Judgments the split strat board's, MT blue, OT green, H1
//   purple, H2 orange, M1 green, M2 orange, R1 purple, R2 blue; the second water moves to H1, the third to R1)
//     0.05  a start here: Brute Justice where the ice leaves him, on (-2.75, -9.65) with the main tank's, and Cruise Chaser
//           on (0.5, 10.5) facing the off tank; the Gelid Gaol on D and the grown ice 8.8 y from D on the ice tank's side,
//           to fade at 0.92; each support its own first colour back from the second pass; the water on R2 and the
//           lightning on the main tank to run out at 4.52, the first water's Resistance Down on H2 and the first
//           lightning's on R1 to 6.42; everyone where Missile Command leaves them: MT a yalm in from where it held Brute
//           Justice, on (-0.21, -14.87), OT (8.0, 11.1), H2 beside the main tank, R2 on B (12.8, -8.6) with H1 and R1
//           beside it, M1 (-0.51, -3.93) and M2 (-1.74, -1.77), their ends moved clear of the ice.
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
//     46.69 Propeller Wind: as its bar ends at 52.39 Cruise Chaser stands 2.2 y from the gaol's centre, inside it, and
//           sees nobody; the gaol and the tornado fade at 55.79. 49.81 Gavel: its bar ends at 54.51, and at 56.86 every
//           Nisi goes.
//     60.1  the part's timeline ends, with Super Jump not played; the run reports its result a second later.
//
//   Super Jump
//     0.05  both bosses where the Gavel line-up leaves them: Brute Justice on (-4.4, -3.9) turned to the main tank's
//           spot, Cruise Chaser on (-8.1, 0) turned to the off tank's; every seat on the line-up, as the Verdict part
//           leaves it on the board's roll.
//     0.5   Brute Justice takes the main tank, Cruise Chaser the off tank. 0.6 both tanks stacked at the west wall,
//           the main tank on (-16.8, -4.5) and the off tank 0.63 y outward of it, the other five south-east of the
//           bosses, R1 alone at the east wall on (18, 0). Each boss walks after its tank: Brute Justice to 7.9 y from
//           it, Cruise Chaser to 7.5 y.
//     2.0   Photon: Cruise Chaser's bar, which goes out at 5.0. 5.36 its hits on both tanks. He holds still to 8.1.
//     9.0   Double Rocket Punch at the main tank. 12.7 its bar ends and it is decided round the main tank. 13.0 it goes
//           out; Brute Justice holds still to 15.1.
//     16.0  Super Jump's bar: Brute Justice keeps his spot and facing from here. 16.1 the five past the ray's reach.
//     19.6  the bar ends: R1, the farthest, is picked. 20.3 he lands on it. 20.4 R1 6.6 y north along the wall.
//     22.6  Apocalyptic Ray toward the farthest, the off tank; its hits at 23.22, 24.29, 25.36, 26.43 and 27.5, each
//           killing 0.18 s on.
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
    public static readonly Vector2 RegenHealersWait = new(-5.00f, -0.92f);
    public static readonly Vector2 ShieldHealersWait = new(9.80f, -5.85f);
    public static readonly Vector2 CastersWait = new(7.12f, -1.76f);
    public static readonly Vector2 MeleeOnesWaitByTheStacks = new(3.52f, -5.29f);
    public static readonly Vector2 MeleeTwosWaitByTheStacks = new(-4.09f, -5.22f);
    public static readonly Vector2 LeftCentre = new(-3.3f, -4.0f);
    public static readonly Vector2 RightCentre = new(6.9f, -3.8f);
    public const float StackRadius = 3.2f;
    public const float LeftFlexerOut = 2.89f, RightFlexerOut = 2.8f;
    public static readonly Vector2 LeftHealer = Off(LeftCentre, StackRadius, 218f);
    public static readonly Vector2 LeftInner = Off(LeftCentre, LeftFlexerOut, 86f);
    public static readonly Vector2 LeftPartner = Off(LeftCentre, StackRadius, 150f);
    public static readonly Vector2 RightHealer = Off(RightCentre, StackRadius, 42f);
    public static readonly Vector2 RightInner = Off(RightCentre, RightFlexerOut, 237f);
    public static readonly Vector2 RightPartner = Off(RightCentre, StackRadius, 110f);
    public static readonly Vector2 PhysicalRangedsWait = new(11.0f, 4.5f);
    public static readonly Vector2 MeleeOnesWait = new(3.9f, -10.3f);
    public static readonly Vector2 OffTanksPassSpot = new(8.0f, 11.1f);
    public const float IceDropFromTheTornado = 8.8f;
    public static readonly Vector2 B = new(12.8f, -8.6f);
    public static readonly Vector2 WestSlot = B + new Vector2(-2.9f, 3.3f);
    public static readonly Vector2 EastSlot = B + new Vector2(1.6f, 3.9f);

    // Where an iced main tank comes back to at the north wall, a yalm in from where it held Brute Justice.
    public static readonly Vector2 NorthWallAfterTheIce = new(-0.21f, -14.87f);

    public static Vector2 MainTanksSpotOnceTheIceIsDown(PartyRole iceOn) => iceOn == MainTank ? NorthWallAfterTheIce : NorthWall;

    // Each melee's end spot as drawn, moved straight away from where the ice landed to 10.85 y when nearer: the grown
    // ice's 10, the 0.55 y a bot keeps round a puddle and its 0.3 y jitter.
    public static readonly Vector2 MeleeOnesEnd = new(-0.56f, -3.95f);
    public static readonly Vector2 MeleeTwosEnd = new(-2.11f, -2.04f);
    public const float TheMeleeKeepFromTheIce = 10.85f;

    public static Vector2 ClearOfTheIce(Vector2 spot, Vector2? ice)
        => ice is { } landed && Vector2.Distance(spot, landed) < TheMeleeKeepFromTheIce ? landed + Vector2.Normalize(spot - landed) * TheMeleeKeepFromTheIce : spot;

    public static Vector2 MeleeOnesEndClearOf(Vector2? ice) => ClearOfTheIce(MeleeOnesEnd, ice);

    public static Vector2 MeleeTwosEndClearOf(Vector2? ice) => ClearOfTheIce(MeleeTwosEnd, ice);

    // The first water's healer for the second lightning: 4.3 y east of the main tank, or west of it where that lies within
    // 9 y of B or past r 18; pulled in to r 18.
    public static Vector2 BesideTheMainTank(Vector2 mainTank)
    {
        var east = mainTank + new Vector2(4.3f, 0f);
        var spot = Vector2.Distance(east, B) < 9f || east.Length() > 18f ? mainTank - new Vector2(4.3f, 0f) : east;
        return spot.Length() > 18f ? spot / spot.Length() * 18f : spot;
    }

    // Where the ice lands with the tornado on D: 8.8 y from it, on 22 for the main tank and 173 for the off tank.
    public static Vector2 IceDropOffD(PartyRole iceOn) => Off(D, IceDropFromTheTornado, iceOn == MainTank ? 22f : 173f);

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

    // Where the ice landed, once it has.
    public static Vector2? Ice(ScenarioProbe p) => Fight(p).Ice.LandedOn is { } ice ? Flat(ice) : null;

    // The Verdict part's pins, and the seats the stage does not bring to their partner for the third pass or the line-up.
    public IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> Verdict { get; init; } = TheBoardsVerdict;
    public IReadOnlyList<PartyRole> SecondWaterMovesTo { get; init; } = Order(RegenHealer);
    public IReadOnlyList<PartyRole> ThirdWaterMovesTo { get; init; } = Order(PhysRangedDps);
    public IReadOnlyList<PartyRole> NoThirdPassBy { get; init; } = [];
    public IReadOnlyList<PartyRole> NoJoinBy { get; init; } = [];

    // Where a start at Verdict stands Brute Justice: unless a test says otherwise, where the ice leaves him, on
    // (-2.75, -9.65) once the main tank has taken it and where the first water left him once the off tank has.
    public Vector2? BruteJusticeAtTheStart { get; init; }

    public Vector2 BruteJusticeAsTheVerdictStarts => BruteJusticeAtTheStart ?? (IceOn == MainTank ? BruteJusticeAtVerdict : AtTheFirstWater[Axis].BruteJustice);

    // Seats a start at Verdict gives no colour back, as if an earlier part had lost it.
    public IReadOnlyList<PartyRole> NoColourAtTheStartFor { get; init; } = [];

    // A start at Verdict with no Gelid Gaol standing.
    public bool NoGaolAtTheStart { get; init; }

    // The stage stands Cruise Chaser where the off tank's drag leaves him (1.5) and where its park does (34.4); a test
    // that plays either walk itself turns that stand off.
    public bool StandsCruiseChaserAfterTheDrag { get; init; } = true;
    public bool StandsCruiseChaserInThePark { get; init; } = true;

    public static readonly IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> TheBoardsVerdict =
    [
        (MainTank, TeaP2NisiColour.Alpha), (OffTank, TeaP2NisiColour.Delta), (RegenHealer, TeaP2NisiColour.Gamma), (ShieldHealer, TeaP2NisiColour.Beta),
        (MeleeDpsA, TeaP2NisiColour.Delta), (MeleeDpsB, TeaP2NisiColour.Beta), (PhysRangedDps, TeaP2NisiColour.Gamma), (CasterDps, TeaP2NisiColour.Alpha),
    ];

    // Where a run of the Verdict part on the split strat board's roll leaves both bosses and the party for the Super Jump
    // part: every carrier on its colour's place, each partner half a yalm north or south of it, Cruise Chaser 7.5 y west of
    // the off tank and Brute Justice where the main tank's walk beside the line-up left him.
    public static readonly Vector3 BruteJusticeAtTheLineUp = new(-4.4f, 0f, -3.9f);
    public static readonly Vector3 CruiseChaserAtTheLineUp = new(-8.1f, 0f, 0f);

    public static readonly IReadOnlyDictionary<PartyRole, Vector2> LineUp = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(-9.5f, 0.5f), [OffTank] = new(-0.6f, -0.5f), [RegenHealer] = new(-6.4f, -0.5f), [ShieldHealer] = new(-3.5f, 0.5f),
        [MeleeDpsA] = new(-0.6f, 0f), [MeleeDpsB] = new(-3.5f, 0f), [PhysRangedDps] = new(-6.4f, 0f), [CasterDps] = new(-9.5f, 0f),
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
        if (First == MissileCommand && p.Crossed(C(MissileCommand, 0.05f))) WhereTheFirstWaterLeftTheFight(p);
        if (p.Crossed(C(SuperJump, 0.05f)) && new TeaP2BjccParts(First, Last).Plays(SuperJump))
        {
            var fight = Fight(p);
            fight.Stand(TeaP2Boss.BruteJustice, new Placement(BruteJusticeAtTheLineUp, 0f).Face(OnTheFloor(LineUp[MainTank])));
            fight.Stand(TeaP2Boss.CruiseChaser, new Placement(CruiseChaserAtTheLineUp, 0f).Face(OnTheFloor(LineUp[OffTank])));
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
        if (IceOn == MainTank) yield return (15.4f, p => Beside(MeleeDpsA, NorthWallAfterTheIce, MeleeOnesEndClearOf(Ice(p))));
        if (!NoMines)
        {
            yield return (15.6f, _ => new Dictionary<PartyRole, Vector2> { [OffTank] = OffTanksPassSpot });
            yield return (16.0f, _ => Beside(PhysRangedDps, OffTanksPassSpot, PhysicalRangedsWait));
        }
        yield return (16.5f, TheSecondWaterAndLightning);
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

    // The baiters at the south wall and everyone else of the stacks on its spot by them until the markers, as drawn.
    private static IReadOnlyDictionary<PartyRole, Vector2> TheBaitsAndTheStacks() => new Dictionary<PartyRole, Vector2>
    {
        [OffTank] = OffTanksBait, [PhysRangedDps] = PhysicalRangedsBait, [RegenHealer] = RegenHealersWait, [ShieldHealer] = ShieldHealersWait,
        [CasterDps] = CastersWait, [MeleeDpsA] = MeleeOnesWaitByTheStacks, [MeleeDpsB] = MeleeTwosWaitByTheStacks,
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
            [MainTank] = MainTanksSpotOnceTheIceIsDown(IceOn), [OffTank] = OffTanksMine(p) + new Vector2(-OffTanksWaitWestOfItsMine, 0f), [PhysRangedDps] = PhysicalRangedsWait,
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

    // The first water's healer beside the main tank for the lightning, the second water's carrier on B with the two others
    // of it on its slots by side, the other healer west and R1 east, R2 on whichever its carrier leaves, and each melee on
    // its end spot clear of the ice.
    private IReadOnlyDictionary<PartyRole, Vector2> TheSecondWaterAndLightning(ScenarioProbe p) => new Dictionary<PartyRole, Vector2>
    {
        [Water] = BesideTheMainTank(MainTanksSpotOnceTheIceIsDown(IceOn)), [MeleeDpsA] = MeleeOnesEndClearOf(Ice(p)), [MeleeDpsB] = MeleeTwosEndClearOf(Ice(p)),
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

    // -- The Verdict part --

    public static readonly Vector2 BruteJusticeAtVerdict = new(-2.75f, -9.65f);
    public static readonly Vector2 CruiseChaserAtVerdict = new(0.5f, 10.5f);
    public static readonly Vector2 CruiseChaserDraggedTo = new(-8.3f, 7.1f);
    public const float CruiseChaserFacesAfterTheDrag = 54f;
    public static readonly Vector2 CruiseChaserParked = new(-16f, 0f);
    public static readonly Vector2 TheOffTanksPark = new(-17.19f, -6.91f);

    // Where Missile Command leaves the tanks and the melee, by the ice tank: the melee clear of the ice on its drop off D.
    public static IReadOnlyDictionary<PartyRole, Vector2> AsMissileCommandLeavesThem(PartyRole iceOn) => new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = MainTanksSpotOnceTheIceIsDown(iceOn), [OffTank] = OffTanksPassSpot,
        [MeleeDpsA] = MeleeOnesEndClearOf(IceDropOffD(iceOn)), [MeleeDpsB] = MeleeTwosEndClearOf(IceDropOffD(iceOn)),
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
    public IReadOnlyList<PartyRole> TheSecondWatersTrio => [OtherHealer, PhysRangedDps, CasterDps];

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
        yield return (5.6f, _ => TheSecondWaterLeaves());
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
        var spots = AsMissileCommandLeavesThem(IceOn).ToDictionary(pair => pair.Key, pair => pair.Value);
        spots[Water] = BesideTheMainTank(spots[MainTank]);
        var slots = new Dictionary<PartyRole, Vector2> { [OtherHealer] = B + new Vector2(-2.9f, 3.3f), [PhysRangedDps] = B + new Vector2(1.6f, 3.9f) };
        var carrier = SecondWater;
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
        fight.Stand(TeaP2Boss.BruteJustice, new Placement(OnTheFloor(BruteJusticeAsTheVerdictStarts), 0f).Face(OnTheFloor(MainTanksSpotOnceTheIceIsDown(IceOn))));
        fight.Stand(TeaP2Boss.CruiseChaser, new Placement(OnTheFloor(CruiseChaserAtVerdict), 0f).Face(OnTheFloor(OffTanksPassSpot)));
        if (!NoGaolAtTheStart) fight.Gaol.Stand(OnTheFloor(D));
        fight.Ice.LayTheGrown(OnTheFloor(IceDrop(p, IceOn)), 0.92f - now);
        var partners = PassPartner.SelectMany(pair => new[] { (pair.Key, pair.Value), (pair.Value, pair.Key) }).ToDictionary(pair => pair.Item1, pair => pair.Item2);
        foreach (var (seat, colour) in Nisi.Where(nisi => !NoColourAtTheStartFor.Contains(nisi.Seat)))
        {
            var secondsLeft = (seat, partners[seat]) switch
            {
                (MainTank, _) or (_, MainTank) => IceOn == MainTank ? 29.9f : 28.25f,
                (OffTank, _) or (_, OffTank) => 29.45f,
                _ => 26.75f,
            };
            fight.Nisi.Give(p.Member(seat)!, colour, secondsLeft - now);
        }
        fight.Compressed.Land(TeaP2Element.Water, p.Member(SecondWater)!, 4.52f - now);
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
        spots.Remove(SecondWater);
        return spots;
    }

    private IReadOnlyDictionary<PartyRole, Vector2> TheSecondWaterLeaves()
    {
        var carrier = SecondWater;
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
        return new Dictionary<PartyRole, Vector2> { [OffTank] = Flat(cruiseChaser.MoveForward(4.85f).MoveRight(0.3f).Position) };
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
    public PartyRole ThirdWatersCarrier => SecondWaterMovesTo.First(seat => TheSecondWatersTrio.Contains(seat) && seat != SecondWater);

    // Who carries what into the third stacks, by the pins, as the fight plays them with everyone where it asks.
    public TeaP2BjccThirdStacks ThirdStacks => new(Water, SecondWater, ThirdWatersCarrier);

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
