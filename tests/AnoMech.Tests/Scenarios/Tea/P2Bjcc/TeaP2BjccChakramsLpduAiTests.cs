using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Roll = AnoMech.Tests.TeaP2BjccChakramsLpduMarginTests.Roll;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Chakrams part's spots, written from LPDU's split strat rather than from the strat's code (x east, z south; bearings
// clockwise from north), on every roll the margin suite plays, bots alone. At 0.5 each tank crosses the middle, the main
// tank to (7.9, 0) and the off tank to (-7.5, 0), and at 6.0 everyone takes the clock, 3.9 y out (TeaP2BjccStage.Clock).
// At 26.2 each seat walks to the edge, 17.5 y out on its bearing for the chakrams' axis (TeaP2BjccStage.WallBearing), the
// north-south M2 through (1, 1); at 31.6 everyone walks back to the clock but the north-south M2, which comes round the
// north through (-3.5, -7.5) once the main tank and M1 are back. From 39.0 each damage dealer walks onto the support
// counter-clockwise of it, and each pair, once it carries one colour, goes to its spots: the main tank to (0, -15.9);
// the off tank 5.5 y due south of Cruise Chaser and at 45.7 to 4 y from him, 80 degrees counter-clockwise of his facing;
// the water's healer to D (-13.8, 0), the other healer 4.3 y north of it, R1 4.3 y south and R2 4.3 y south-east of it
// when neither carries the lightning; each melee 5.3 y from where Brute Justice will rest once the main tank stands at
// the north wall, at his 135 and 225, or at his 150 and 90 where M2's spot would lie within 3.5 y of the main tank's walk
// north; the lightning on the 18 y circle 5 y from the main tank, on the side whose nearest other seat is farther, or,
// within a yalm of a tie, on its own start's side (east for M1 and R2). At 53.3 the water's members but its carrier leave
// it, each 9 y from where it went off along its stack spot's bearing from D, and at 54.25 its carrier along 80.
public class TeaP2BjccChakramsLpduAiTests
{
    // A bot's 0.15 y jitter, or its 0.3 y, and the frame's step the debug-driven player's seat can stop short by.
    private const float Tight = 0.3f;
    private const float Loose = 0.45f;

    private static IEnumerable<TestCaseData> EveryRoll()
        => TeaP2BjccChakramsLpduMarginTests.Rolls().Select((roll, i) => new TestCaseData(roll, PerRole.All[i % 8]).SetName($"{{m}}({roll}, player {PerRole.All[i % 8]})"));

    private static ScenarioRun Play(Roll roll, PartyRole player, Action<ScenarioProbe> probe, params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            Takeovers = takeovers,
            Overrides = o => roll.Stage.Pin((TeaP2BjccStateOverrides)o),
            Probe = probe,
        });

    private static ContactTraffic Traffic(ScenarioProbe p) => ((TeaP2BjccLpduAi)Stage.Scenario(p).AiStrats[LpduStrat]).Traffic!;

    private static Vector2 Wall(TeaP2ChakramAxis axis, PartyRole seat) => Off(Vector2.Zero, 17.5f, Stage.WallBearing(axis)[seat]);

    // Where Brute Justice will rest once the main tank stands at the north wall: where he stands, if that is within his
    // set-off of it, else his stop short of it.
    private static Vector2 WhereBruteJusticeWillRest(Vector2 stands)
    {
        var apart = Vector2.Distance(stands, Stage.NorthWall);
        return apart <= 8.9f ? stands : Stage.NorthWall + 7.9f * Vector2.Normalize(stands - Stage.NorthWall);
    }

    private static (Vector2 M1, Vector2 M2) TheMelee(Vector2 bruteJustice)
    {
        var (m1, m2) = (Off(bruteJustice, 5.3f, 135f), Off(bruteJustice, 5.3f, 225f));
        var (from, to) = (Stage.Clock[MainTank], Stage.NorthWall);
        var along = Math.Clamp(Vector2.Dot(m2 - from, to - from) / (to - from).LengthSquared(), 0f, 1f);
        return Vector2.Distance(m2, from + along * (to - from)) < 3.5f ? (Off(bruteJustice, 5.3f, 150f), Off(bruteJustice, 5.3f, 90f)) : (m1, m2);
    }

    // Both points 5 y from the main tank on the 18 y circle, east first; one, straight out from it, when it stands more
    // than 5 y inside that circle.
    private static Vector2[] BesideTheMainTank(Vector2 mainTank)
    {
        var outward = Vector2.Normalize(mainTank);
        var r = mainTank.Length();
        if (r < 13f) return [outward * 18f];
        var along = (18f * 18f - 25f + r * r) / (2f * r);
        var aside = MathF.Sqrt(18f * 18f - along * along);
        var across = new Vector2(-outward.Y, outward.X);
        var (a, b) = (outward * along + across * aside, outward * along - across * aside);
        return a.X >= b.X ? [a, b] : [b, a];
    }

    private static Vector2 TheLightningsSpot(Vector2 mainTank, IEnumerable<Vector2> everyoneElse, bool tiesGoEast)
    {
        var sides = BesideTheMainTank(mainTank);
        if (sides.Length == 1) return sides[0];
        var others = everyoneElse.ToList();
        float Room(Vector2 spot) => others.Min(other => Vector2.Distance(spot, other));
        var (east, west) = (sides[0], sides[1]);
        return MathF.Abs(Room(east) - Room(west)) <= 1f ? tiesGoEast ? east : west : Room(east) > Room(west) ? east : west;
    }

    private static Dictionary<PartyRole, (Vector2 Spot, float Within)> TheSplit(Roll roll, Vector2 bruteJustice, Vector2 cruiseChaser)
    {
        var other = roll.Water == RegenHealer ? ShieldHealer : RegenHealer;
        var (m1, m2) = TheMelee(WhereBruteJusticeWillRest(bruteJustice));
        var spots = new Dictionary<PartyRole, (Vector2, float)>
        {
            [MainTank] = (Stage.NorthWall, Tight), [OffTank] = (cruiseChaser + new Vector2(0f, 5.5f), Tight), [roll.Water] = (Stage.D, Loose),
            [other] = (Off(Stage.D, 4.3f, 0f), Loose), [PhysRangedDps] = (Off(Stage.D, 4.3f, 180f), Loose), [CasterDps] = (Off(Stage.D, 4.3f, 130f), Loose),
            [MeleeDpsA] = (m1, Loose), [MeleeDpsB] = (m2, Loose),
        };
        spots[roll.Lightning] = (TheLightningsSpot(Stage.NorthWall, spots.Where(pair => pair.Key != roll.Lightning && pair.Key != MainTank).Select(pair => pair.Value.Item1),
            tiesGoEast: roll.Lightning is MeleeDpsA or CasterDps), Tight);
        return spots;
    }

    [TestCaseSource(nameof(EveryRoll))]
    public void StandsOnItsSpotsAsEachCueIsRead(Roll roll, PartyRole player)
    {
        var problems = new List<string>();
        Vector2 bruteJusticeAtTheSplit = default, cruiseChaserAtTheSplit = default;
        Vector3? wentOff = null;
        var sharedAt395 = new List<PartyRole>();
        IReadOnlyList<TeaP2NisiPass> passes = [];
        IReadOnlyList<TrafficMove> moves = [];
        var signs = 0;
        var run = Play(roll, player, p =>
        {
            var fight = Stage.Fight(p);
            void Expect(PartyRole seat, Vector2 spot, float within, string cue)
            {
                if (p.Member(seat) is not { } member || !member.IsAlive()) return;
                var off = Vector2.Distance(Flat(member.Position), spot);
                if (off > within) problems.Add($"{seat} {F(off)} y off its spot {spot} at {cue}");
            }

            if (p.Crossed(22f))
            {
                foreach (var seat in PerRole.All) Expect(seat, Stage.Clock[seat], Tight, "22.0");
                foreach (var boss in new[] { fight.BruteJustice, fight.CruiseChaser })
                    if (Flat(boss.Position()).Length() > 0.5f) problems.Add($"a boss {F(Flat(boss.Position()).Length())} y off the centre at 22.0");
            }
            if (p.Crossed(30.5f))
                foreach (var seat in PerRole.All) Expect(seat, Wall(roll.Axis, seat), Loose, "30.5");
            if (p.Crossed(37.5f))
                foreach (var seat in PerRole.All) Expect(seat, Stage.Clock[seat], Tight, "37.5");
            if (p.Crossed(39.4f)) (bruteJusticeAtTheSplit, cruiseChaserAtTheSplit) = (Flat(fight.BruteJustice.Position()), Flat(fight.CruiseChaser.Position()));
            if (p.Crossed(39.5f))
                foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
                    if (fight.Nisi.Held(p.Member(damageDealer)!) is { } colour && fight.Nisi.Held(p.Member(TeaP2BjccPlan.PassPartner(damageDealer))!) == colour)
                        sharedAt395.Add(damageDealer);
            if (p.Crossed(50f))
            {
                foreach (var (seat, (spot, within)) in TheSplit(roll, bruteJusticeAtTheSplit, cruiseChaserAtTheSplit).Where(pair => pair.Key != OffTank))
                    Expect(seat, spot, within, "50.0");
                var cruiseChaser = fight.CruiseChaser.Enemy!;
                Expect(OffTank, Off(Flat(cruiseChaser.Position), 4f, BearingOf(cruiseChaser.Rotation) - 80f), Tight, "50.0, beside Cruise Chaser");
            }
            if (p.Crossed(53.25f)) wentOff = fight.Compressed.WaterLastWentOffAt;
            if (p.Crossed(55.4f))
            {
                var other = roll.Water == RegenHealer ? ShieldHealer : RegenHealer;
                var exits = new List<(PartyRole, float)> { (other, 0f), (roll.Water, 80f) };
                if (roll.Lightning != PhysRangedDps) exits.Add((PhysRangedDps, 180f));
                if (roll.Lightning != CasterDps) exits.Add((CasterDps, 130f));
                var tornado = fight.Tornadoes.Single();
                if (wentOff is not { } wave || Vector2.Distance(Flat(tornado.Centre), Flat(wave)) > Loose)
                    problems.Add($"the tornado on {tornado.Centre}, the water went off on {wentOff}");
                foreach (var (seat, bearing) in exits) Expect(seat, Off(Flat(tornado.Centre), 9f, bearing), Loose, "55.4");
                passes = fight.Nisi.Passes.ToList();
                moves = Traffic(p).Moves.ToList();
                signs = p.Fake.Timeline.Rows.Count(row => row["kind"] == "ac_target" && row["id"] == "0x1F6");
            }
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(problems, Is.Empty);
            Assert.That(sharedAt395, Is.EquivalentTo(TeaP2BjccPlan.DamageDealers), "each pair carries one colour by 39.5");
            Assert.That(passes.Select(pass => (Seat(pass.From), Seat(pass.To))), Is.EquivalentTo(TeaP2BjccPlan.DamageDealers.Select(damageDealer => roll.NisiOnSupports
                ? ((PartyRole?)TeaP2BjccPlan.PassPartner(damageDealer), (PartyRole?)damageDealer)
                : (damageDealer, TeaP2BjccPlan.PassPartner(damageDealer)))), "the four copies of the pairs");
            Assert.That(passes.Select(pass => pass.At), Has.All.GreaterThan(39f));
            Assert.That(moves.Where(move => move.Kind is TrafficMoveKind.StepAside or TrafficMoveKind.StepBack), Is.Empty, "no step aside with bots alone");
            Assert.That(moves.Count(move => move.Seat == roll.Lightning && move.At > 40f), Is.Zero, "no look moves the lightning's carrier with bots alone");
            Assert.That(signs, Is.Zero, "no sign placed");
        });
    }

    // R2's bot stands 12 y out on its own wall bearing as the chakrams spawn, and the north one is aimed at it: its lane
    // runs over R2's spot at the edge, which moves round the wall, 12 degrees at a time, until it lies 4.5 y or more from
    // the lane's centre line.
    [Test]
    public void AWallSpotALaneWasLaidOverMovesRoundTheWall()
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, true, ShieldHealer, PhysRangedDps, CasterDps, MainTank);
        Vector2? goesTo = null;
        IReadOnlyList<TeaP2ChakramLane> lanes = [];
        var run = Play(roll, MainTank, p =>
        {
            if (!p.Crossed(26.3f)) return;
            goesTo = Traffic(p).Destination(CasterDps);
            lanes = Stage.Fight(p).ChakramLanes.ToList();
        }, new Takeover(23.9f, Off(Vector2.Zero, 12f, Stage.WallBearing(roll.Axis)[CasterDps]), Bot: CasterDps));

        Assert.That(run.Passed, run.ToString);
        var spot = goesTo!.Value;
        var itsOwn = Wall(roll.Axis, CasterDps);
        Assert.Multiple(() =>
        {
            Assert.That(lanes[0].Distance(new Vector3(itsOwn.X, 0f, itsOwn.Y)), Is.LessThan(4.5f), "the lane ran over its own spot");
            Assert.That(lanes.Min(lane => lane.Distance(new Vector3(spot.X, 0f, spot.Y))), Is.GreaterThanOrEqualTo(4.5f - 0.3f), $"it went to {spot} instead");
            Assert.That(spot.Length(), Is.EqualTo(17.5f).Within(0.3f), "still at the edge");
        });
    }

    private static IEnumerable<TestCaseData> EverySeatOutOnItsWayToTheEdge()
        => from axis in Enum.GetValues<TeaP2ChakramAxis>()
           from seat in PerRole.All
           from chakram in new[] { 1, 2 }
           select new TestCaseData(axis, seat, chakram).SetName($"{{m}}({axis}, {seat}, chakram {chakram} at it)");

    // The player's seat, a human from 23.9, stands 2 to 6 y out along its straight walk from its clock spot to its spot at
    // the edge as the chakrams spawn, one chakram aimed at it and the other at the next seat's clock spot, so its lane can
    // run over other seats' spots at the edge. Its own spot stays the one posted to it, and as everyone runs to the edge
    // every bot's spot lies 4.5 y or more from both lanes' centre lines and no two spots, the human's among them, lie
    // nearer than 12 degrees round the wall, each less the bots' jitter.
    [TestCaseSource(nameof(EverySeatOutOnItsWayToTheEdge))]
    public void NoSpotAtTheEdgeIsLeftInALaneOrBesideAnotherWhereverAHumanLaysALane(TeaP2ChakramAxis axis, PartyRole human, int aimedBy)
    {
        const float jitter = 0.3f;
        var apart = 2f * Stage.WallRadius * MathF.Sin(6f * MathF.PI / 180f) - 2f * jitter;
        var problems = new List<string>();
        foreach (var out_ in new[] { 2f, 3f, 4f, 5f, 6f })
        {
            var other = PerRole.All[((int)human + 1) % 8];
            var roll = new Roll(axis, true, ShieldHealer, PhysRangedDps, aimedBy == 1 ? human : other, aimedBy == 1 ? other : human);
            var itsOwn = Wall(axis, human);
            var standsAt = Stage.Clock[human] + Vector2.Normalize(itsOwn - Stage.Clock[human]) * out_;
            var spots = new Dictionary<PartyRole, Vector2>();
            IReadOnlyList<TeaP2ChakramLane> lanes = [];
            var run = ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, Random.Shared.Next(), new ScenarioRunOptions
            {
                PlayerRole = human,
                StopAt = 26.4f,
                Takeovers = [new Takeover(23.9f, standsAt)],
                Overrides = o => roll.Stage.Pin((TeaP2BjccStateOverrides)o),
                Probe = p =>
                {
                    if (!p.Crossed(26.3f)) return;
                    lanes = Stage.Fight(p).ChakramLanes.ToList();
                    foreach (var seat in PerRole.All.Where(seat => seat != human))
                        if (Traffic(p).Destination(seat) is { } spot) spots[seat] = spot;
                },
            });
            var where = $"{F(out_)} y out";
            if (run.Failure is not null) problems.Add($"{where}: {run}");
            if (spots.Count != 7 || lanes.Count != 2) problems.Add($"{where}: {spots.Count} bots' spots and {lanes.Count} lanes read");
            foreach (var (seat, spot) in spots)
            {
                var clear = lanes.Min(lane => lane.Distance(new Vector3(spot.X, 0f, spot.Y)));
                if (clear < 4.5f - jitter - 0.01f) problems.Add($"{where}: {seat}'s spot {spot} {F(clear)} y from a lane's centre line");
            }
            var atTheEdge = spots.Append(new KeyValuePair<PartyRole, Vector2>(human, itsOwn)).ToList();
            foreach (var (a, first) in atTheEdge)
            foreach (var (b, second) in atTheEdge.Where(each => each.Key > a))
                if (Vector2.Distance(first, second) < apart - 0.01f) problems.Add($"{where}: {a} and {b} {F(Vector2.Distance(first, second))} y apart at the edge");
        }
        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // With the Nisi on the damage dealers, a support's bot walks past the rim at 38.0, after the blasts: its damage dealer
    // has nobody to give its colour to, and every other support has its own damage dealer to give it one, so it keeps its
    // colour. Every other pair shares its own, and no bot walks onto another pair's partner.
    [Test]
    public void ADamageDealerWhosePartnerHasDiedTakesNoOtherPairsPartner([Values(MainTank, OffTank, RegenHealer, ShieldHealer)] PartyRole dies)
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, false, dies == RegenHealer ? ShieldHealer : RegenHealer, CasterDps, MainTank, OffTank);
        var orphan = TeaP2BjccPlan.PassPartner(dies);
        IReadOnlyList<TeaP2NisiPass> passes = [];
        TeaP2NisiColour? itsOwn = null, keeps = null;
        var run = Play(roll, orphan, p =>
        {
            var nisi = Stage.Fight(p).Nisi;
            if (p.Crossed(37f)) itsOwn = nisi.Held(p.Member(orphan)!);
            if (p.Crossed(38f)) Put(p, dies, -21f, 0f);
            if (!p.Crossed(42.5f)) return;
            passes = nisi.Passes.ToList();
            keeps = nisi.Held(p.Member(orphan)!);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { dies }), run.ToString);
            Assert.That(passes.Select(pass => (Seat(pass.From), Seat(pass.To))),
                Is.EquivalentTo(TeaP2BjccPlan.DamageDealers.Where(damageDealer => damageDealer != orphan)
                    .Select(damageDealer => ((PartyRole?)damageDealer, (PartyRole?)TeaP2BjccPlan.PassPartner(damageDealer)))), "the three other pairs' copies");
            Assert.That(keeps, Is.EqualTo(itsOwn).And.Not.Null, $"{orphan} keeps its colour");
        });
    }

    // With the Nisi on the supports, M1's bot and the off tank's walk past the rim at 38.0, after the blasts: R1, whose
    // partner is gone, goes to the support whose colour no damage dealer holds and whose own damage dealer can't take it,
    // the main tank, M1's, and takes its colour. H1 and H2 go to their own damage dealers.
    [Test]
    public void ADamageDealerWhosePartnerHasDiedWalksOntoTheSupportThatWouldOtherwiseGoWithout()
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, true, RegenHealer, CasterDps, MainTank, OffTank);
        IReadOnlyList<TeaP2NisiPass> passes = [];
        TeaP2NisiColour? theMainTanks = null, r1Holds = null;
        var run = Play(roll, ShieldHealer, p =>
        {
            var nisi = Stage.Fight(p).Nisi;
            if (p.Crossed(37f)) theMainTanks = nisi.Held(p.Member(MainTank)!);
            if (p.Crossed(38f))
            {
                Put(p, MeleeDpsA, -21f, 0f);
                Put(p, OffTank, 0f, 21f);
            }
            if (!p.Crossed(42.5f)) return;
            passes = nisi.Passes.ToList();
            r1Holds = nisi.Held(p.Member(PhysRangedDps)!);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EquivalentTo(new[] { MeleeDpsA, OffTank }), run.ToString);
            Assert.That(passes.Select(pass => (Seat(pass.From), Seat(pass.To))), Is.EquivalentTo(new (PartyRole?, PartyRole?)[]
            {
                (MainTank, PhysRangedDps), (RegenHealer, MeleeDpsB), (ShieldHealer, CasterDps),
            }), "R1's copy of the main tank's, and the two other pairs' own");
            Assert.That(r1Holds, Is.EqualTo(theMainTanks).And.Not.Null, "R1 holds the main tank's colour");
        });
    }

    // A human main tank stands on its spot at the north wall from 45.0 and steps 3 y along the wall at 50.0, toward the
    // side the lightning's bot took on north-east / south-west chakrams, R1 by its start's side within a yalm of a tie:
    // the room now favours the other side, but from 49.2 the bot keeps its own, beside the main tank, alone with it.
    [Test]
    public void TheLightningsBotKeepsItsSideOnceAWalkRoundTheMainTankWouldNoLongerEndInTime()
    {
        var roll = new Roll(TeaP2ChakramAxis.NortheastSouthwest, false, RegenHealer, PhysRangedDps, MainTank, OffTank);
        var stepsTo = Off(Vector2.Zero, 15.9f, -3f / 15.9f * 180f / MathF.PI);
        var thirds = float.MaxValue;
        Vector2 carrier = default, before = default;
        var run = Play(roll, MainTank, p =>
        {
            if (p.Crossed(49.9f)) before = Flat(p.Member(PhysRangedDps)!.Position);
            if (!p.Crossed(53.15f)) return;
            carrier = Flat(p.Member(PhysRangedDps)!.Position);
            thirds = PerRole.All.Where(seat => seat != PhysRangedDps && seat != MainTank).Min(seat => Vector2.Distance(Flat(p.Member(seat)!.Position), carrier));
        }, new Takeover(45f, Stage.NorthWall), new Takeover(50f, stepsTo));

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(before.X, Is.LessThan(0f), $"R1 took the west side, at {before}");
            Assert.That(carrier.X, Is.LessThan(stepsTo.X), $"and kept it, west of the main tank on {stepsTo}, at {carrier}");
            Assert.That(Vector2.Distance(carrier, stepsTo), Is.InRange(4.5f, 5.5f), "beside it");
            Assert.That(carrier.Length(), Is.EqualTo(18f).Within(0.3f), "at the edge");
            Assert.That(thirds, Is.GreaterThanOrEqualTo(9f), "and 9 y from every third seat");
        });
    }

    // A human main tank stands 5 y east along the north wall, or on A, from 45.0: the lightning's bot finds its side
    // beside it, alone with it in the lightning.
    [TestCase(18f, 15.9f, MeleeDpsA)]
    [TestCase(18f, 15.9f, CasterDps)]
    [TestCase(0f, 13.3f, MeleeDpsB)]
    [TestCase(0f, 13.3f, PhysRangedDps)]
    public void TheLightningsBotFindsItsSideBesideAHumanMainTankStandingElsewhere(float bearing, float radius, PartyRole lightning)
    {
        var roll = new Roll(TeaP2ChakramAxis.NorthSouth, false, RegenHealer, lightning, MainTank, OffTank);
        var mainTank = Off(Vector2.Zero, radius, bearing);
        var thirds = float.MaxValue;
        Vector2 carrier = default;
        var run = Play(roll, MainTank, p =>
        {
            if (!p.Crossed(53.15f)) return;
            carrier = Flat(p.Member(lightning)!.Position);
            thirds = PerRole.All.Where(seat => seat != lightning && seat != MainTank).Min(seat => Vector2.Distance(Flat(p.Member(seat)!.Position), carrier));
        }, new Takeover(45f, mainTank));

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(carrier, mainTank), Is.InRange(4.5f, 5.5f), $"beside the main tank on {mainTank}, at {carrier}");
            Assert.That(carrier.Length(), Is.EqualTo(18f).Within(0.3f), "at the edge");
            Assert.That(thirds, Is.GreaterThanOrEqualTo(9f), "and 9 y from every third seat");
        });
    }
}
