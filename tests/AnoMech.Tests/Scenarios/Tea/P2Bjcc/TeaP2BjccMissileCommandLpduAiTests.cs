using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Roll = AnoMech.Tests.TeaP2BjccMissileCommandLpduMarginTests.Roll;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Missile Command part's spots, written from LPDU's split strat rather than from the strat's code (x east, z south;
// bearings clockwise from north), from a start at Missile Command, bots alone but where a case seats a human. A start
// here puts everyone where the first water left them: the main tank on (0, -15.9), the off tank 4 y from
// Cruise Chaser on his 100, the first water's healer 9 y from D on 80, the other healer on 0, R1 on 180 and R2 on 130,
// those of them the first lightning missed, its damage dealer at the north wall 5 y beside the main tank (east for M1 or
// R2 after north-east / south-west or east / west chakrams), each other melee off Brute Justice's rest; a human R1 with
// the lightning 13.8 y on its way from there to its bait. At 0.1 the off tank and R1 bait the missiles at the south wall,
// (-4.5, 16.9) and (3.2, 17.3); the others wait by the stacks until the markers, H1 on (-5.0, -0.92), H2 on
// (9.8, -5.85), R2 on (7.12, -1.76), M1 on (3.52, -5.29) and M2 on (-4.09, -5.22). At 6.2 each baiter steps 6.5 y north
// of its own missile. At 8.2 each stack forms round its marked player (TeaP2BjccStage.Stacks, round (-3.3, -4.0) and
// (6.9, -3.8), 3.2 y out but for the flexers' 2.89 and 2.8), the ice tank takes the ice 8.8 y from the tornado, the
// main tank on its 22 and the off tank on its 173, and the off tank without it waits 6.5 y west of its own mine. From
// 13.3 the main tank brings its ice back to (-0.21, -14.87), a yalm in from the north wall, R1 waits on (11.0, 4.5)
// until both mines have gone off and M1 on (3.9, -10.3) for an iced main tank until it has stood still; the off tank
// sets off both mines, its own first, from 5.5 y out of each once nobody else stands within 8.5 y of it, but its own
// straight from its drop when it has the ice, and ends on (8.0, 11.1); each damage dealer meets its support again, and
// each pair that carries one colour goes to its spot for the second water and lightning: the first water's healer 4.3 y
// east of the main tank (west where that lies within 9 y of B or past r 18), the water's carrier on B with the other
// healer on its west slot, R1 on its east slot and R2 on the one left, M1 on (-0.56, -3.95) and M2 on (-2.11, -2.04),
// each moved straight away from where the ice landed to 10.85 y when nearer.
public class TeaP2BjccMissileCommandLpduAiTests
{
    // A bot's 0.15 y jitter, or its 0.3 y, and the frame's step the debug-driven player's seat can stop short by.
    private const float Tight = 0.3f;
    private const float Loose = 0.45f;
    // An exact spot, but for the frame's step the debug-driven player's seat can stop short by.
    private const float ExactBut = 0.17f;

    private static readonly (PartyRole First, PartyRole Second)[] Pairs =
        [(MeleeDpsA, MeleeDpsB), (MeleeDpsA, PhysRangedDps), (MeleeDpsA, CasterDps), (MeleeDpsB, PhysRangedDps), (MeleeDpsB, CasterDps), (PhysRangedDps, CasterDps)];

    // The six pairs with both ice tanks on north-south chakrams' rest, and each pair on the other three axes with the ice
    // by turns, the rest of the roll changing from one to the next.
    private static IEnumerable<TestCaseData> TheRolls()
    {
        var i = 0;
        foreach (var axis in Enum.GetValues<TeaP2ChakramAxis>())
        foreach (var pair in Pairs)
        foreach (var iceOn in axis == TeaP2ChakramAxis.NorthSouth ? new[] { MainTank, OffTank } : [i % 2 == 0 ? MainTank : OffTank])
        {
            var roll = new Roll(axis, i % 3 != 0, iceOn, pair, i % 2 == 0 ? ShieldHealer : RegenHealer, TeaP2BjccPlan.DamageDealers[i % 4], PerRole.All[(5 * i + 2) % 8]);
            yield return new TestCaseData(roll, PerRole.All[i % 8]).SetName($"{{m}}({roll}, player {PerRole.All[i % 8]})");
            i++;
        }
    }

    private static ScenarioRun Play(Roll roll, PartyRole player, Action<ScenarioProbe> probe, bool humanFromTheStart = false, float? stopAt = null,
        params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            Takeovers = takeovers,
            Overrides = o =>
            {
                roll.Stage.Pin((TeaP2BjccStateOverrides)o);
                if (humanFromTheStart) DebugBotControl.Enabled = false;
            },
            Probe = probe,
        });

    private static ContactTraffic Traffic(ScenarioProbe p) => ((TeaP2BjccLpduAi)Stage.Scenario(p).AiStrats[LpduStrat]).Traffic!;

    private static Vector2 Mine(ScenarioProbe p, PartyRole baiter) => baiter == OffTank ? Stage.OffTanksMine(p) : Stage.PhysicalRangedsMine(p);

    // -- The start --

    private static IEnumerable<TestCaseData> EachAxisWithEachLightning()
        => from axis in Enum.GetValues<TeaP2ChakramAxis>()
           from lightning in TeaP2BjccPlan.DamageDealers
           select new TestCaseData(axis, lightning).SetName($"{{m}}({axis}, lightning {lightning})");

    // Read at 0.05, before anyone moves: every seat on its spot exactly, facing the middle; both bosses on their rest for
    // the axis, Brute Justice turned to the main tank's spot and Cruise Chaser to the off tank's; the tornado on D, first
    // checking at 2.39; each first-pass copy on the group the first Nisi missed, 19.7 s left; the water on the first seat of
    // its order the first water hit but the first water's healer, the lightning on the main tank, each 29 s from 0.67 s
    // after the go-off 2.3 s before the start; each Resistance Down on its last carrier, 31 s from 0.625 s after it.
    [TestCaseSource(nameof(EachAxisWithEachLightning))]
    public void AStartAtMissileCommandPutsEveryoneWhereTheFirstWaterLeftThem(TeaP2ChakramAxis axis, PartyRole lightning)
    {
        var roll = new Roll(axis, lightning is MeleeDpsA or PhysRangedDps, MainTank, (MeleeDpsB, CasterDps), lightning is MeleeDpsA or CasterDps ? RegenHealer : ShieldHealer,
            lightning, PerRole.All[(int)lightning]);
        TeaP2BjccSnapshot? read = null;
        TeaP2BjccState? state = null;
        var faces = new Dictionary<PartyRole, float>();
        var run = Play(roll, OffTank, p =>
        {
            if (!p.Crossed(0.05f)) return;
            read = TeaP2BjccSnapshot.Of(p);
            state = Stage.Scenario(p).State;
            foreach (var seat in PerRole.All) faces[seat] = p.Member(seat)!.Rotation;
        });

        Assert.That(run.Passed, run.ToString);
        var s = read!;
        var at = Stage.AtTheFirstWater[axis];
        var firstWater = roll.Water;
        var other = firstWater == RegenHealer ? ShieldHealer : RegenHealer;
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = Stage.NorthWall, [OffTank] = Off(at.CruiseChaser, 4f, 100f), [firstWater] = Off(Stage.D, 9f, 80f), [other] = Off(Stage.D, 9f, 0f),
            [PhysRangedDps] = Off(Stage.D, 9f, 180f), [CasterDps] = Off(Stage.D, 9f, 130f), [MeleeDpsA] = at.M1, [MeleeDpsB] = at.M2,
        };
        var east = axis is TeaP2ChakramAxis.NortheastSouthwest or TeaP2ChakramAxis.EastWest && lightning is MeleeDpsA or CasterDps;
        spots[lightning] = new Vector2(east ? 4.79f : -4.79f, -17.35f);
        var inTheWater = new[] { RegenHealer, ShieldHealer, PhysRangedDps, CasterDps }.Where(seat => seat != lightning).ToList();
        var carrier = state!.FirstWaterMovesTo.First(seat => inTheWater.Contains(seat) && seat != firstWater);
        var group = roll.NisiOnSupports ? TeaP2BjccState.Supports : TeaP2BjccState.DamageDealers;
        var colours = roll.Stage.Nisi.ToDictionary(nisi => nisi.Seat, nisi => nisi.Colour);
        Assert.Multiple(() =>
        {
            foreach (var (seat, spot) in spots)
            {
                Assert.That(Vector2.Distance(s.Seats[seat], spot), Is.LessThan(0.02f), $"{seat} on {s.Seats[seat]}, not {spot}");
                Assert.That(MathF.Abs(Degrees(BearingOf(faces[seat]), Bearing(spot, Vector2.Zero))), Is.LessThan(1f), $"{seat} facing the middle");
            }
            Assert.That(Vector2.Distance(s.BruteJustice.At, at.BruteJustice), Is.LessThan(0.02f), "Brute Justice on his rest");
            Assert.That(Vector2.Distance(s.CruiseChaser.At, at.CruiseChaser), Is.LessThan(0.02f), "Cruise Chaser on his rest");
            Assert.That(MathF.Abs(Degrees(BearingOf(s.BruteJustice.Facing), Bearing(at.BruteJustice, Stage.NorthWall))), Is.LessThan(1f), "Brute Justice turned to the main tank");
            Assert.That(MathF.Abs(Degrees(BearingOf(s.CruiseChaser.Facing), Bearing(at.CruiseChaser, spots[OffTank]))), Is.LessThan(1f), "Cruise Chaser turned to the off tank");
            Assert.That(s.Tornadoes.Select(tornado => tornado.Centre), Is.EqualTo(new[] { Stage.D }).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f), "the tornado on D");
            Assert.That(s.Tornadoes[0].NextCheckIn, Is.EqualTo(2.39f - 0.05f).Within(0.02f), "its first check at 2.39");
            foreach (var seat in PerRole.All)
            {
                if (group.Contains(seat)) Assert.That(s.Nisi.ContainsKey(seat), Is.False, $"{seat}, of the group the first Nisi landed on, holds none");
                else
                {
                    Assert.That(s.Nisi.TryGetValue(seat, out var nisi) ? nisi.Colour : (TeaP2NisiColour?)null, Is.EqualTo(colours[TeaP2BjccPlan.PassPartner(seat)]), $"{seat}'s copy");
                    Assert.That(nisi.SecondsLeft, Is.EqualTo(19.7f - 0.05f).Within(0.02f), $"{seat}'s copy's seconds");
                }
            }
            Assert.That(s.Compressed[TeaP2Element.Water].Seat, Is.EqualTo(carrier), "the water's carrier");
            Assert.That(s.Compressed[TeaP2Element.Lightning].Seat, Is.EqualTo(MainTank), "the lightning on the main tank");
            Assert.That(s.Compressed.Values.Select(each => each.SecondsLeft), Is.All.EqualTo(29f + 0.67f - 2.3f - 0.05f).Within(0.02f), "the compressed debuffs' seconds");
            Assert.That(s.ResistanceDown[TeaP2Element.Water].Seat, Is.EqualTo(firstWater));
            Assert.That(s.ResistanceDown[TeaP2Element.Lightning].Seat, Is.EqualTo(lightning));
            Assert.That(s.ResistanceDown.Values.Select(each => each.SecondsLeft), Is.All.EqualTo(31f + 0.625f - 2.3f - 0.05f).Within(0.02f), "the Resistance Downs' seconds");
        });
    }

    // A human R1 with the first lightning, a human from the first frame, starts 13.8 y on its way from its spot at the
    // north wall to its bait at the south wall, facing its bait: 2.8 y and more from every other seat. A bot R1 starts at
    // the wall.
    [TestCase(true)]
    [TestCase(false)]
    public void AStartAtMissileCommandPutsAHumanLightningR1OnItsWayToItsBait(bool human)
    {
        var roll = new Roll(TeaP2ChakramAxis.EastWest, true, MainTank, (MeleeDpsB, CasterDps), ShieldHealer, PhysRangedDps, CasterDps);
        Vector2 stands = default;
        var faces = 0f;
        var nearest = float.MaxValue;
        var run = Play(roll, PhysRangedDps, p =>
        {
            if (!p.Crossed(0.05f)) return;
            stands = Flat(p.Member(PhysRangedDps)!.Position);
            faces = p.Member(PhysRangedDps)!.Rotation;
            nearest = PerRole.All.Where(seat => seat != PhysRangedDps).Min(seat => Vector2.Distance(Flat(p.Member(seat)!.Position), stands));
        }, humanFromTheStart: human, stopAt: 0.2f);

        Assert.That(run.Failure, Is.Null, run.ToString);
        var wall = new Vector2(-4.79f, -17.35f);
        var onItsWay = wall + Vector2.Normalize(Stage.PhysicalRangedsBait - wall) * 13.8f;
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(stands, human ? onItsWay : wall), Is.LessThan(0.02f), $"R1 on {stands}");
            if (!human) return;
            Assert.That(MathF.Abs(Degrees(BearingOf(faces), Bearing(stands, Stage.PhysicalRangedsBait))), Is.LessThan(1f), "facing its bait");
            Assert.That(nearest, Is.GreaterThanOrEqualTo(2.75f), "from every other seat");
        });
    }

    // -- The spots --

    [TestCaseSource(nameof(TheRolls))]
    public void StandsOnItsSpotsAsEachCueIsRead(Roll roll, PartyRole player)
    {
        var problems = new List<string>();
        var missiles = new Dictionary<PartyRole, Vector2>();
        var mines = new Dictionary<PartyRole, Vector2>();
        var tornado = Stage.D;
        Vector2? bruteJusticeAtTheStart = null;
        var mainTankStillSince = float.NaN;
        var meleeOneReachedItsWaitAt = float.NaN;
        var meleeOneLeftItsWaitAt = float.NaN;
        var sharedBy = new Dictionary<PartyRole, float>();
        var offTankHeld = new Dictionary<Vector2, (float Reached, float WentOff, float Out)>();
        IReadOnlyList<TeaP2NisiPass> passes = [];
        IReadOnlyList<TrafficMove> moves = [];
        var run = Play(roll, player, p =>
        {
            var fight = Stage.Fight(p);
            void Expect(PartyRole seat, Vector2 spot, float within, string cue)
            {
                if (p.Member(seat) is not { } member || !member.IsAlive()) return;
                var off = Vector2.Distance(Flat(member.Position), spot);
                if (off > within) problems.Add($"{seat} {F(off)} y off its spot {spot} at {cue}");
            }

            if (p.Crossed(0.05f)) bruteJusticeAtTheStart = Flat(fight.BruteJustice.Position());
            if (p.Crossed(5.8f))
            {
                Expect(OffTank, Stage.OffTanksBait, Tight, "5.8");
                Expect(PhysRangedDps, Stage.PhysicalRangedsBait, Tight, "5.8");
            }
            if (p.Crossed(7.8f))
            {
                var waiting = new Dictionary<PartyRole, Vector2>
                {
                    [RegenHealer] = Stage.RegenHealersWait, [ShieldHealer] = Stage.ShieldHealersWait, [CasterDps] = Stage.CastersWait, [MainTank] = Stage.NorthWall,
                    [MeleeDpsA] = Stage.MeleeOnesWaitByTheStacks, [MeleeDpsB] = Stage.MeleeTwosWaitByTheStacks,
                };
                foreach (var (seat, spot) in waiting) Expect(seat, spot, Tight, "7.8");
            }
            if (p.Crossed(6.17f))
                foreach (var baiter in new[] { OffTank, PhysRangedDps })
                    missiles[baiter] = fight.EarthMissileSpots.Select(Flat).MinBy(spot => Vector2.Distance(spot, Flat(p.Member(baiter)!.Position)));
            if (p.Crossed(7.7f))
                foreach (var (baiter, missile) in missiles) Expect(baiter, missile + new Vector2(0f, -Stage.StepNorth), ExactBut, "7.7, 6.5 y north of its missile");
            if (p.Crossed(8.18f))
            {
                tornado = Stage.Tornado(p);
                foreach (var baiter in new[] { OffTank, PhysRangedDps }) mines[baiter] = Mine(p, baiter);
            }
            if (p.Crossed(13.0f))
            {
                foreach (var (seat, spot) in Stage.Stacks(roll.Pair)) Expect(seat, spot, Tight, "13.0, its stack spot");
                var iceTank = roll.IceOn;
                Expect(iceTank, Off(tornado, 8.8f, iceTank == MainTank ? 22f : 173f), ExactBut, "13.0, its ice drop");
                if (iceTank != OffTank) Expect(OffTank, mines[OffTank] + new Vector2(-Stage.OffTanksWaitWestOfItsMine, 0f), Tight, "13.0, west of its mine");
            }
            if (p.Time >= 13.3f && roll.IceOn == MainTank && p.Member(MainTank) is { } mainTank)
            {
                if (float.IsNaN(mainTankStillSince) && Vector2.Distance(Flat(mainTank.Position), Stage.NorthWallAfterTheIce) <= Tight) mainTankStillSince = p.Time;
                var onItsWait = Vector2.Distance(Flat(p.Member(MeleeDpsA)!.Position), new Vector2(3.9f, -10.3f)) <= Loose;
                if (p.Crossed(15.0f)) Expect(MeleeDpsA, new Vector2(3.9f, -10.3f), Loose, "15.0, waiting for the iced main tank");
                if (onItsWait && float.IsNaN(meleeOneReachedItsWaitAt)) meleeOneReachedItsWaitAt = p.Time;
                if (float.IsNaN(meleeOneLeftItsWaitAt) && !float.IsNaN(meleeOneReachedItsWaitAt) && !onItsWait)
                {
                    meleeOneLeftItsWaitAt = p.Time;
                    if (float.IsNaN(mainTankStillSince) || p.Time - mainTankStillSince < 0.5f - 0.1f)
                        problems.Add($"M1 left its wait at {F(p.Time)} before the main tank had stood still 0.5 s at the wall");
                }
            }
            foreach (var mine in fight.Mines.Laid)
            {
                var at = Flat(mine.At);
                var offTank = Flat(p.Member(OffTank)!.Position);
                var (reached, wentOff, out_) = offTankHeld.GetValueOrDefault(at, (float.NaN, float.NaN, float.NaN));
                if (float.IsNaN(reached) && Vector2.Distance(offTank, at) <= 5.6f) reached = p.Time;
                if (float.IsNaN(wentOff) && mine.WentOffAt is { } went) (wentOff, out_) = (went, Vector2.Distance(offTank, at));
                offTankHeld[at] = (reached, wentOff, out_);
            }
            foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
                if (!sharedBy.ContainsKey(damageDealer) && fight.Nisi.Held(p.Member(damageDealer)!) is { } colour
                    && fight.Nisi.Held(p.Member(TeaP2BjccPlan.PassPartner(damageDealer))!) == colour)
                    sharedBy[damageDealer] = p.Time;
            if (p.Crossed(15.55f) && (fight.Tornadoes.Single() is not { Frozen: true } || fight.Gaol.StandsOn is null)) problems.Add("the tornado not frozen by 15.55");
            if (p.Crossed(16.55f) && !fight.Tornadoes.Single().Gone) problems.Add("the tornado still standing at 16.55");
            if (fight.Tornadoes.Any(each => each.Tethered is not null)) problems.Add($"a tornado tether at {F(p.Time)}");
            if (p.Crossed(22.8f)) TheEndSpots(p, fight, roll, bruteJusticeAtTheStart!.Value, problems);
            if (p.Crossed(22.85f))
            {
                passes = fight.Nisi.Passes.ToList();
                moves = Traffic(p).Moves.ToList();
            }
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(problems, Is.Empty);
            Assert.That(sharedBy.Keys, Is.EquivalentTo(TeaP2BjccPlan.DamageDealers), "each pair carries one colour");
            Assert.That(sharedBy.Values, Is.All.LessThanOrEqualTo(17.3f), "by 17.3");
            Assert.That(passes.Select(pass => (Seat(pass.From), Seat(pass.To))), Is.EquivalentTo(TeaP2BjccPlan.DamageDealers.Select(damageDealer => roll.NisiOnSupports
                ? ((PartyRole?)damageDealer, (PartyRole?)TeaP2BjccPlan.PassPartner(damageDealer))
                : (TeaP2BjccPlan.PassPartner(damageDealer), damageDealer))), "the four copies of the pairs");
            Assert.That(passes.Select(pass => pass.At), Has.All.GreaterThan(13.2f));
            Assert.That(offTankHeld.Values.Select(mine => mine.WentOff - mine.Reached), Is.All.InRange(0f, 0.4f), "into each mine within a look of reaching its hold point");
            Assert.That(offTankHeld.Values.Select(mine => mine.Out), Is.All.InRange(4.75f, 5f), "each going off with the off tank 5 y out, read a frame or two on");
            if (roll.IceOn == OffTank)
                Assert.That(offTankHeld.Values.Min(mine => mine.WentOff), Is.InRange(13.6f, 14.0f), "its own straight from its drop as the ice lands, before the puddle");
            Assert.That(moves.Where(move => move.Kind is TrafficMoveKind.StepAside or TrafficMoveKind.StepBack), Is.Empty, "no step aside with bots alone");
        });
    }

    // At 22.8: every seat on its spot for the second water and lightning; Brute Justice 7.9 y short of where an iced main
    // tank dropped the ice, or on his rest, within his set-off of the main tank either way; Cruise Chaser at rest east,
    // within his set-off of the off tank on its spot.
    private static void TheEndSpots(ScenarioProbe p, TeaP2BruteJusticeAndCruiseChaser fight, Roll roll, Vector2 bruteJusticeAtTheStart, List<string> problems)
    {
        void Expect(PartyRole seat, Vector2 spot, float within)
        {
            var off = Vector2.Distance(Flat(p.Member(seat)!.Position), spot);
            if (off > within) problems.Add($"{seat} {F(off)} y off its spot {spot} at 22.8");
        }
        var mainTank = Flat(p.Member(MainTank)!.Position);
        var firstWater = roll.Water;
        var other = firstWater == RegenHealer ? ShieldHealer : RegenHealer;
        var carrier = Seat(fight.Compressed.Carrier(TeaP2Element.Water))!.Value;
        Expect(MainTank, Stage.MainTanksSpotOnceTheIceIsDown(roll.IceOn), Tight);
        Expect(OffTank, Stage.OffTanksPassSpot, Tight);
        Expect(firstWater, Stage.BesideTheMainTank(mainTank), Loose);
        Expect(carrier, Stage.B, Loose);
        if (other != carrier) Expect(other, Stage.WestSlot, Loose);
        if (carrier != PhysRangedDps) Expect(PhysRangedDps, Stage.EastSlot, Loose);
        if (carrier != CasterDps) Expect(CasterDps, carrier == other ? Stage.WestSlot : Stage.EastSlot, Loose);
        Expect(MeleeDpsA, Stage.MeleeOnesEndClearOf(Stage.Ice(p)), Loose);
        Expect(MeleeDpsB, Stage.MeleeTwosEndClearOf(Stage.Ice(p)), Loose);

        var bruteJustice = Flat(fight.BruteJustice.Position());
        if (roll.IceOn == MainTank)
        {
            var drop = Flat(fight.Ice.LandedOn!.Value);
            if (MathF.Abs(Vector2.Distance(bruteJustice, drop) - 7.9f) > 0.6f) problems.Add($"Brute Justice {F(Vector2.Distance(bruteJustice, drop))} y from the ice drop");
        }
        else if (Vector2.Distance(bruteJustice, bruteJusticeAtTheStart) > 0.05f) problems.Add($"Brute Justice moved to {bruteJustice} with the off tank's ice");
        if (Vector2.Distance(bruteJustice, mainTank) > 8.9f + 0.1f) problems.Add($"Brute Justice {F(Vector2.Distance(bruteJustice, mainTank))} y from the main tank");
        var cruiseChaser = Flat(fight.CruiseChaser.Position());
        var offTank = Flat(p.Member(OffTank)!.Position);
        if (Vector2.Distance(cruiseChaser, offTank) is var apart and (< 7.5f - 0.6f or > 8.5f + 0.1f)) problems.Add($"Cruise Chaser {F(apart)} y from the off tank");
        if (cruiseChaser.X > offTank.X) problems.Add($"Cruise Chaser on {cruiseChaser}, east of the off tank");
    }

    // -- Beside a human --

    // The human marked player stands 2 y off its stack's centre from 8.3: its stack's two bots take their spots round
    // where it stands, and the stack holds three. Held 3 y off, past the 2.5 y they follow it to, they keep their own.
    [TestCase(2f, true)]
    [TestCase(3f, false)]
    public void AStacksBotsCentreOnAHumanMarkedPlayerWithinTwoAndAHalfYalmsOfItsCentre(float off, bool followed)
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, true, OffTank, (MeleeDpsB, CasterDps), ShieldHealer, MeleeDpsA, RegenHealer);
        var human = Stage.RightCentre + new Vector2(off, 0f);
        var stood = new Dictionary<PartyRole, Vector2>();
        var run = Play(roll, CasterDps, p =>
        {
            if (!p.Crossed(12.9f)) return;
            foreach (var seat in new[] { ShieldHealer, PhysRangedDps }) stood[seat] = Flat(p.Member(seat)!.Position);
        }, takeovers: new Takeover(8.3f, human));

        Assert.That(run.Failure, Is.Null, run.ToString);
        var centre = followed ? human : Stage.RightCentre;
        Assert.Multiple(() =>
        {
            foreach (var (seat, at) in stood)
                Assert.That(Vector2.Distance(at, Stage.Stacks(roll.Pair)[seat] - Stage.RightCentre + centre), Is.LessThan(Tight), $"{seat} on {at}");
            if (followed) Assert.That(run.Deaths, Is.Empty, run.ToString);
        });
    }

    // The human marked R2 stands 2.2 y from the right stack's centre toward the left from 8.3, 5.1 y from the left stack's
    // inner spot, where M1 is on its way from its wait, and a yalm aside from 10.1: M1's bot steps out to 5.5 y from it on
    // the line through its own spot both times, the second time not through where it stepped to.
    [Test]
    public void ABotSteppedOutOfAHumanMarkedPlayersCircleStepsOutAgainFromItsOwnSpotAsThatPlayerMoves()
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, true, OffTank, (MeleeDpsB, CasterDps), ShieldHealer, MeleeDpsA, RegenHealer);
        var toward = Vector2.Normalize(Stage.LeftCentre - Stage.RightCentre);
        var first = Stage.RightCentre + toward * 2.2f;
        var then = first + new Vector2(toward.Y, -toward.X);
        Vector2? own = null;
        var sent = new List<TrafficMove>();
        var run = Play(roll, CasterDps, p =>
        {
            if (p.Crossed(8.9f)) own = Traffic(p).Destination(MeleeDpsA);
            if (p.Crossed(12.9f)) sent.AddRange(Traffic(p).Moves.Where(move => move.Seat == MeleeDpsA && move.Kind == TrafficMoveKind.Order && move.At > 8.45f));
        }, takeovers: [new Takeover(8.3f, first), new Takeover(10.1f, then)]);

        Assert.That(run.Passed, run.ToString);
        var orders = string.Join("; ", sent.Select(move => $"{F(move.At)} to {move.Via[^1]}"));
        var steps = new[] { (sent.LastOrDefault(move => move.At < 10.1f), first), (sent.LastOrDefault(move => move.At > 10.1f), then) };
        Assert.Multiple(() =>
        {
            foreach (var (move, from) in steps)
                Assert.That(move is { } step ? Vector2.Distance(step.Via[^1], from + Vector2.Normalize(own!.Value - from) * 5.5f) : float.NaN, Is.LessThan(0.01f),
                    $"stepping out of {from}: {orders}");
        });
    }

    // A human main tank stands 4 y east along the north wall from 15.0, where the first water's healer's east spot lies
    // within 9 y of B: the healer's bot stands 4.3 y west of it. Standing 3 y west, east of it.
    [TestCase(4f, -4.3f)]
    [TestCase(-3f, 4.3f)]
    public void TheFirstWatersHealerStandsBesideAHumanMainTankOnTheSideAwayFromB(float along, float beside)
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, false, OffTank, (MeleeDpsB, CasterDps), RegenHealer, MeleeDpsB, ShieldHealer);
        var mainTank = Stage.NorthWall + new Vector2(along, 0f);
        Vector2 healer = default;
        var run = Play(roll, MainTank, p =>
        {
            if (p.Crossed(22.8f)) healer = Flat(p.Member(RegenHealer)!.Position);
        }, takeovers: new Takeover(15f, mainTank));

        Assert.That(run.Passed, run.ToString);
        Assert.That(Vector2.Distance(healer, mainTank + new Vector2(beside, 0f)), Is.LessThan(Tight), $"the healer on {healer}");
    }

    // A human main tank with the ice stays on its drop until 15.0, then stands at the north wall 4 y west of A, or 4 y
    // east: M1's bot waits on (3.9, -10.3) until it has stood still 0.5 s there, then passes with it where it stands; the
    // first water's healer stands beside it by the rule; nobody dies.
    [TestCase(-4f)]
    [TestCase(4f)]
    public void MeleeOneWaitsForAHumanMainTankBackWithTheIceThenPassesWhereItStands(float along)
    {
        var roll = new Roll(TeaP2ChakramAxis.EastWest, true, MainTank, (MeleeDpsB, CasterDps), ShieldHealer, PhysRangedDps, RegenHealer);
        var mainTank = Stage.NorthWall + new Vector2(along, 0f);
        const float backAt = 15f;
        var (reachedAt, leftAt, sharedAt) = (float.NaN, float.NaN, float.NaN);
        Vector2 healer = default;
        var run = Play(roll, MainTank, p =>
        {
            var fight = Stage.Fight(p);
            var onItsWait = Vector2.Distance(Flat(p.Member(MeleeDpsA)!.Position), Stage.MeleeOnesWait) <= Loose;
            if (float.IsNaN(reachedAt) && p.Time > 13.3f && onItsWait) reachedAt = p.Time;
            if (!float.IsNaN(reachedAt) && float.IsNaN(leftAt) && !onItsWait) leftAt = p.Time;
            if (float.IsNaN(sharedAt) && fight.Nisi.Held(p.Member(MeleeDpsA)!) is { } colour && fight.Nisi.Held(p.Member(MainTank)!) == colour) sharedAt = p.Time;
            if (p.Crossed(22.8f)) healer = Flat(p.Member(ShieldHealer)!.Position);
        }, takeovers: [new Takeover(13.25f, null), new Takeover(backAt, mainTank)]);

        Assert.That(run.Passed, run.ToString);
        var beside = Stage.BesideTheMainTank(mainTank);
        Assert.Multiple(() =>
        {
            Assert.That(reachedAt, Is.LessThan(backAt), "M1 on its wait while the main tank is still on its drop");
            Assert.That(leftAt, Is.GreaterThanOrEqualTo(backAt + 0.5f - 0.25f), "and off it only once the main tank has stood still 0.5 s at the wall, read at a look");
            Assert.That(sharedAt, Is.LessThan(17.8f), "and passes with it");
            Assert.That(Vector2.Distance(healer, beside), Is.LessThan(Tight), $"the healer on {healer}");
        });
    }

    // A human R1 stands 6 y north of the off tank's mine from 13.2, within 8.5 y of it, and goes to its wait at 15.0:
    // the off tank's bot holds 5.5 y out of the mine until it has gone, then walks in; nobody dies.
    [Test]
    public void TheOffTanksBotHoldsOutOfAMineWhileAHumanStandsNearItAndWalksInOnceItHasGone()
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, true, MainTank, (MeleeDpsB, CasterDps), ShieldHealer, MeleeDpsA, RegenHealer);
        var heldUntil = float.NaN;
        var wentOffAt = float.NaN;
        var run = Play(roll, PhysRangedDps, p =>
        {
            var fight = Stage.Fight(p);
            if (fight.Mines.Laid.Count == 0) return;
            var own = fight.Mines.Laid.MinBy(mine => Vector2.Distance(Flat(mine.At), Stage.OffTanksBait))!;
            var offTank = Flat(p.Member(OffTank)!.Position);
            if (own.WentOffAt is null && MathF.Abs(Vector2.Distance(offTank, Flat(own.At)) - 5.5f) < 0.1f) heldUntil = p.Time;
            if (float.IsNaN(wentOffAt) && own.WentOffAt is { } went) wentOffAt = went;
        }, takeovers: [new Takeover(13.2f, Stage.OffTanksBait + new Vector2(0f, -Stage.StepNorth - 6f)), new Takeover(15f, Stage.PhysicalRangedsWait)]);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(heldUntil, Is.GreaterThan(14.9f), "the off tank held at its hold point while R1 stood near the mine");
            Assert.That(wentOffAt, Is.InRange(15f, 15.6f), "and walked in once R1 had gone");
        });
    }

    // With the off tank's ice and a human R1 standing 8.2 y north of the off tank's own mine from 13.2: the bot walks
    // straight from its drop into that mine as Enumeration goes off and sets it off about 3.4 y out, before the small ice
    // settles; R1, past the blast's 8 y, lives, and R1's mine follows by the rule.
    [Test]
    public void WithItsIceTheOffTanksBotSetsOffItsOwnMineOnItsWayOutWithoutALook()
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, true, OffTank, (MeleeDpsB, CasterDps), ShieldHealer, MeleeDpsA, RegenHealer);
        var wentOff = new List<float>();
        var run = Play(roll, PhysRangedDps, p =>
        {
            foreach (var mine in Stage.Fight(p).Mines.Laid)
                if (mine.WentOffAt is { } went && !wentOff.Contains(went)) wentOff.Add(went);
        }, takeovers: new Takeover(13.2f, Stage.OffTanksBait + new Vector2(0f, -Stage.StepNorth - 8.2f)));

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(wentOff, Has.Count.EqualTo(2));
            Assert.That(wentOff.Min(), Is.InRange(13.6f, 14.0f), "its own on its way out of the drop");
            Assert.That(wentOff.Max(), Is.LessThan(17.5f), "R1's by its deadline");
        });
    }

    // A human off tank sets off both mines 2 s later than the bot would, then takes its spot for the pass: R1's bot leaves
    // its wait once the second has gone off and passes with it by about 18.3.
    [Test]
    public void ThePhysicalRangedsBotWaitsForBothMinesUnderAHumanOffTankThatIsLate()
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, true, MainTank, (MeleeDpsB, CasterDps), ShieldHealer, MeleeDpsA, RegenHealer);
        var leftItsWaitAt = float.NaN;
        var secondWentOffAt = float.NaN;
        var sharedAt = float.NaN;
        var run = Play(roll, OffTank, p =>
        {
            var fight = Stage.Fight(p);
            if (float.IsNaN(leftItsWaitAt) && p.Time > 13.3f && fight.Mines.Laid.Count == 2
                && Vector2.Distance(Flat(p.Member(PhysRangedDps)!.Position), Stage.PhysicalRangedsWait) > Loose && p.Time > 15f)
                leftItsWaitAt = p.Time;
            if (float.IsNaN(secondWentOffAt) && fight.Mines.Laid.Count == 2 && !fight.Mines.AnyLive) secondWentOffAt = p.Time;
            if (float.IsNaN(sharedAt) && fight.Nisi.Held(p.Member(PhysRangedDps)!) is { } colour && fight.Nisi.Held(p.Member(OffTank)!) == colour) sharedAt = p.Time;
        }, takeovers:
        [
            new Takeover(8.3f, Stage.OffTanksBait + new Vector2(-Stage.OffTanksWaitWestOfItsMine, -Stage.StepNorth)),
            new Takeover(15.6f, Stage.OffTanksBait + new Vector2(0f, -Stage.StepNorth)),
            new Takeover(16.85f, Stage.PhysicalRangedsBait + new Vector2(0f, -Stage.StepNorth)),
            new Takeover(17.3f, Stage.OffTanksPassSpot),
        ]);

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(secondWentOffAt, Is.InRange(16.8f, 17.0f), "both gone by the human's second step");
            Assert.That(leftItsWaitAt, Is.GreaterThanOrEqualTo(secondWentOffAt), "R1 left its wait only once both had gone off");
            Assert.That(sharedAt, Is.LessThan(18.6f), "and passed");
        });
    }

    // A human off tank that stays on its wait: R1's bot never leaves its own; the off tank's colour is held by nobody from
    // 19.7, which kills nobody; the mines left go off at 20.2 and kill everyone.
    [Test]
    public void ThePhysicalRangedsBotNeverLeavesItsWaitWhileAHumanOffTankLeavesTheMines()
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, true, MainTank, (MeleeDpsB, CasterDps), ShieldHealer, MeleeDpsA, RegenHealer);
        var r1At201 = default(Vector2);
        var holdersAt20 = -1;
        var run = Play(roll, OffTank, p =>
        {
            var fight = Stage.Fight(p);
            if (p.Crossed(20.0f)) holdersAt20 = fight.Nisi.Holders(roll.Stage.Nisi.Single(nisi => nisi.Seat == OffTank).Colour).Count;
            if (p.Crossed(20.1f)) r1At201 = Flat(p.Member(PhysRangedDps)!.Position);
        }, takeovers: new Takeover(8.3f, Stage.OffTanksBait + new Vector2(-Stage.OffTanksWaitWestOfItsMine, -Stage.StepNorth)));

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths, Has.Count.EqualTo(8), run.ToString);
            Assert.That(run.Deaths.Select(death => (death.Cause.Contains(TeaP2Mines.AMineWasLeft), MathF.Round(death.Time, 1))), Is.All.EqualTo((true, 20.2f)), run.ToString);
            Assert.That(holdersAt20, Is.Zero, "the off tank's colour held by nobody");
            Assert.That(Vector2.Distance(r1At201, Stage.PhysicalRangedsWait), Is.LessThan(Loose), $"R1 on {r1At201}");
        });
    }

    // A human R1 that has passed stands 1.5 y from the water's west slot from 17.0, the other healer's, standing there: once
    // it has stood still a second the healer's bot takes the east slot.
    [Test]
    public void ABotWhoseWaterSlotAHumanStandsOnTakesTheOther()
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, true, MainTank, (MeleeDpsB, CasterDps), RegenHealer, MeleeDpsA, CasterDps);
        Vector2 healer = default;
        var run = Play(roll, PhysRangedDps, p =>
        {
            if (p.Crossed(22.8f)) healer = Flat(p.Member(ShieldHealer)!.Position);
        }, takeovers: new Takeover(17f, Stage.WestSlot + new Vector2(0f, 1.5f)));

        Assert.That(run.Passed, run.ToString);
        Assert.That(Vector2.Distance(healer, Stage.EastSlot), Is.LessThan(Loose), $"the other healer on {healer}");
    }
}
