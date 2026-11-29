using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Roll = AnoMech.Tests.TeaP2BjccVerdictLpduMarginTests.Roll;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Verdict part's spots, written from LPDU's split strat rather than from the strat's code (x east, z south; bearings
// clockwise from north), from a start at Verdict, bots alone but where a case seats a human. A start here puts everyone
// where Missile Command leaves them: the main tank on (-0.21, -14.87) after its ice or (0, -15.9) without it, with the
// first water's healer 4.3 y east of it, the second water's carrier on B (12.8, -8.6) with the other healer, R1 and R2
// on its two slots, M1 on (-0.56, -3.95) and M2 on (-2.11, -2.04), each moved straight away from the ice drop to 10.85 y
// when nearer, the off tank on (8.0, 11.1); Brute Justice 7.9 y short of the main tank's ice drop, or on his rest for
// the axis with the off tank's ice, and Cruise Chaser on (0.5, 10.5); the gaol on D and the grown ice on the drop. From
// 0.1 (0.95 with the off tank's ice) the off tank drags Cruise Chaser 7.5 y past (-8.39, 7.26), so he rests there, and
// turns him from 5.8 y on his 54. At 4.6 the melee go 5.11 and 8.30 y from Brute Justice on 240.3 and 233.0, the healers
// to the line (H2 (-0.49, -1.90), H1 (-0.56, 1.62)) and R1 and R2 to their waits (4.09, 5.92) and (5.85, 2.40), the
// water's carrier once its tornado has risen. At 5.6 the main tank baits Flarethrower 3 y from Brute Justice's centre
// toward the tornado, or, where he stands within 12 y of it, first drags him to 12 y from it. At 9.5 the off tank stands
// on the shield's line, exact, 4.85 y ahead of Cruise Chaser along his Limit Cut facing and 0.3 y to his right; at 13.8
// the main tank takes the line's north end (-0.56, -5.57). Once the shield is down each damage dealer passes by the
// Final Judgments, each pair then taking its third stack: the lightning's healer (-11.77, 6.69) with the off tank
// (-11.77, 11.06), the water's carrier (11.70, -9.16) with M1 (7.33, -13.18), M2
// (6.06, -7.89) and the trio's third (12.89, -4.58), the second water's carrier alone on marker 4 (7.26, 7.12), the main
// tank on (-3.10, -11.84). From 34.35 the line-up: each carrier on its colour's place (blue -9.5, purple -6.4, orange
// -3.5, green -0.6, on z 0), the water's partners 7.5 y north of their places, the main tank 0.97 y east and 1.83 y south
// of its colour's place, the off tank along the west wall to (-17.19, -6.91); each partner joins its carrier half a yalm
// from the north or the south; the off tank leaves Cruise Chaser at 46.75.
public class TeaP2BjccVerdictLpduAiTests
{
    // A bot's 0.15 y jitter, or its 0.3 y, and the frame's step the debug-driven player's seat can stop short by.
    private const float Tight = 0.3f;
    private const float Loose = 0.45f;
    private const float ExactBut = 0.02f;

    private static readonly Vector2 B = new(12.8f, -8.6f);
    private static readonly Vector2 WhereCruiseChaserIsDragged = new(-8.39f, 7.26f);
    private static readonly Vector2 CruiseChaserAtTheStart = new(0.5f, 10.5f);
    private static readonly Vector2 TheMainTanksPlaceInTheLine = new(-0.56f, -5.57f);

    private static readonly IReadOnlyDictionary<TeaP2ChakramAxis, Vector2> BruteJusticeAfterTheMainTanksIce = new Dictionary<TeaP2ChakramAxis, Vector2>
    {
        [TeaP2ChakramAxis.NorthSouth] = new(-2.76f, -9.93f), [TeaP2ChakramAxis.NortheastSouthwest] = new(-2.60f, -9.20f),
        [TeaP2ChakramAxis.EastWest] = new(-2.65f, -9.36f), [TeaP2ChakramAxis.SoutheastNorthwest] = new(-2.67f, -9.47f),
    };

    private static Vector2 BruteJusticeAtTheStart(Roll roll) => roll.IceOn == MainTank ? BruteJusticeAfterTheMainTanksIce[roll.Axis] : Stage.AtTheFirstWater[roll.Axis].BruteJustice;

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> TheLine = new Dictionary<PartyRole, Vector2>
    {
        [ShieldHealer] = new(-0.49f, -1.90f), [RegenHealer] = new(-0.56f, 1.62f),
    };

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> TheWaits = new Dictionary<PartyRole, Vector2>
    {
        [PhysRangedDps] = new(4.09f, 5.92f), [CasterDps] = new(5.85f, 2.40f),
    };

    // Both groups with each of the five spots Missile Command leaves Brute Justice on, the second water's carrier by turns.
    private static IEnumerable<TestCaseData> TheRolls()
    {
        var i = 0;
        foreach (var onSupports in new[] { true, false })
        foreach (var (iceOn, axis) in new[]
                 {
                     (MainTank, onSupports ? TeaP2ChakramAxis.NortheastSouthwest : TeaP2ChakramAxis.SoutheastNorthwest), (OffTank, TeaP2ChakramAxis.NorthSouth),
                     (OffTank, TeaP2ChakramAxis.NortheastSouthwest), (OffTank, TeaP2ChakramAxis.EastWest), (OffTank, TeaP2ChakramAxis.SoutheastNorthwest),
                 })
        for (var second = 0; second < 3; second++)
        {
            var roll = RollOf(onSupports, axis, iceOn, i % 2 == 0 ? RegenHealer : ShieldHealer, second, i / 2 % 2, i);
            yield return new TestCaseData(roll, PerRole.All[(3 * i + 1) % 8]).SetName($"{{m}}({roll}, player {PerRole.All[(3 * i + 1) % 8]})");
            i++;
        }
    }

    private static Roll RollOf(bool onSupports, TeaP2ChakramAxis axis, PartyRole iceOn, PartyRole firstWater, int second, int third, int i)
    {
        PartyRole[] trio = [firstWater == RegenHealer ? ShieldHealer : RegenHealer, PhysRangedDps, CasterDps];
        var secondWater = trio[second];
        var thirdWater = trio.Where(seat => seat != secondWater).ElementAt(third);
        var lightning = TeaP2BjccPlan.DamageDealers.Where(seat => seat != secondWater).ElementAt(i % 3);
        return new Roll(onSupports, axis, iceOn, firstWater, lightning, secondWater, thirdWater, i % 8);
    }

    private static ScenarioRun Play(Roll roll, PartyRole player, Action<ScenarioProbe> probe, float? stopAt = null, params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            Takeovers = takeovers,
            Overrides = o => roll.Stage.Pin((TeaP2BjccStateOverrides)o),
            Probe = probe,
        });

    private static Vector2 SecondSlot(Roll roll, PartyRole seat)
    {
        var (west, east) = (B + new Vector2(-2.9f, 3.3f), B + new Vector2(1.6f, 3.9f));
        if (seat == roll.OtherHealer) return west;
        if (seat == PhysRangedDps) return east;
        return roll.SecondWater == roll.OtherHealer ? west : east;
    }

    // Everyone where Missile Command leaves them, by the roll.
    private static Dictionary<PartyRole, Vector2> TheStart(Roll roll)
    {
        var spots = new Dictionary<PartyRole, Vector2>
        {
            [MainTank] = Stage.MainTanksSpotOnceTheIceIsDown(roll.IceOn), [OffTank] = Stage.OffTanksPassSpot,
            [MeleeDpsA] = Stage.MeleeOnesEndClearOf(Stage.IceDropOffD(roll.IceOn)), [MeleeDpsB] = Stage.MeleeTwosEndClearOf(Stage.IceDropOffD(roll.IceOn)),
            [roll.FirstWater] = Stage.BesideTheMainTank(Stage.MainTanksSpotOnceTheIceIsDown(roll.IceOn)), [roll.SecondWater] = B,
        };
        foreach (var seat in new[] { roll.OtherHealer, PhysRangedDps, CasterDps }.Where(seat => seat != roll.SecondWater)) spots[seat] = SecondSlot(roll, seat);
        return spots;
    }

    // -- The start --

    private static IEnumerable<TestCaseData> EachAxisWithEachIce()
        => from axis in Enum.GetValues<TeaP2ChakramAxis>()
           from ice in new[] { TeaP2BjccIceOn.MainTank, TeaP2BjccIceOn.OffTank }
           select new TestCaseData(axis, ice).SetName($"{{m}}({axis}, the ice on {ice})");

    // Read at 0.05, before anyone moves: every seat on its spot exactly, facing the middle; Brute Justice where the ice left
    // him, turned to the main tank's spot, and Cruise Chaser on (0.5, 10.5) turned to the off tank's; the gaol on D and the
    // grown ice on the drop, to fade 0.9 s into the part; each of the group the first Nisi landed on holding its own colour
    // with the seconds the strat's second pass leaves it, the other group none; the second water on its carrier and the
    // lightning on the main tank, 4.47 s left, each Resistance Down on its last carrier, 6.425 s left.
    [TestCaseSource(nameof(EachAxisWithEachIce))]
    public void AStartAtVerdictPutsEveryoneWhereTheMissilesLeftThem(TeaP2ChakramAxis axis, TeaP2BjccIceOn ice)
        => ChecksAStartAtVerdict(axis, ice == TeaP2BjccIceOn.MainTank ? MainTank : OffTank);

    [TestCase(TeaP2ChakramAxis.NorthSouth, TeaP2BjccIceOn.MainTank)]
    [TestCase(TeaP2ChakramAxis.EastWest, TeaP2BjccIceOn.OffTank)]
    public void AStartAtVerdictPutsEveryoneWhereTheMissilesLeftThemWithTheDamageDealersHoldingTheirColours(TeaP2ChakramAxis axis, TeaP2BjccIceOn ice)
        => ChecksAStartAtVerdict(axis, ice == TeaP2BjccIceOn.MainTank ? MainTank : OffTank, onSupports: false);

    private static void ChecksAStartAtVerdict(TeaP2ChakramAxis axis, PartyRole iceOn, bool onSupports = true)
    {
        var roll = RollOf(onSupports, axis, iceOn, RegenHealer, (int)axis % 3, 0, (int)axis);
        TeaP2BjccSnapshot? read = null;
        var faces = new Dictionary<PartyRole, float>();
        (bool Grown, Vector2? On) ice = default;
        Vector2? gaol = null;
        float? iceLeavesAt = null;
        var run = Play(roll, OffTank, p =>
        {
            var fight = Stage.Fight(p);
            if (p.Crossed(0.05f))
            {
                read = TeaP2BjccSnapshot.Of(p);
                foreach (var seat in PerRole.All) faces[seat] = p.Member(seat)!.Rotation;
                ice = (fight.Ice.GrownStands, fight.Ice.LandedOn is { } landed ? Flat(landed) : null);
                gaol = fight.Gaol.StandsOn is { } standsOn ? Flat(standsOn) : null;
            }
            if (iceLeavesAt is null && p.Time > 0.05f && !fight.Ice.GrownStands) iceLeavesAt = p.Time;
        }, stopAt: 1.5f);

        Assert.That(run.Failure, Is.Null, run.ToString);
        var s = read!;
        var spots = TheStart(roll);
        var bruteJustice = BruteJusticeAtTheStart(roll);
        var group = roll.GroupA;
        var colours = roll.Stage.Nisi.ToDictionary(nisi => nisi.Seat, nisi => nisi.Colour);
        var drop = Off(Stage.D, 8.8f, iceOn == MainTank ? 22f : 173f);
        Assert.Multiple(() =>
        {
            foreach (var (seat, spot) in spots)
            {
                Assert.That(Vector2.Distance(s.Seats[seat], spot), Is.LessThan(ExactBut), $"{seat} on {s.Seats[seat]}, not {spot}");
                Assert.That(MathF.Abs(Degrees(BearingOf(faces[seat]), Bearing(spot, Vector2.Zero))), Is.LessThan(1f), $"{seat} facing the middle");
            }
            Assert.That(Vector2.Distance(s.BruteJustice.At, bruteJustice), Is.LessThan(ExactBut), "Brute Justice where the ice left him");
            Assert.That(Vector2.Distance(s.CruiseChaser.At, CruiseChaserAtTheStart), Is.LessThan(ExactBut), "Cruise Chaser 7.5 y west of the off tank");
            Assert.That(MathF.Abs(Degrees(BearingOf(s.BruteJustice.Facing), Bearing(bruteJustice, Stage.MainTanksSpotOnceTheIceIsDown(iceOn)))), Is.LessThan(1f), "Brute Justice turned to the main tank");
            Assert.That(MathF.Abs(Degrees(BearingOf(s.CruiseChaser.Facing), Bearing(CruiseChaserAtTheStart, Stage.OffTanksPassSpot))), Is.LessThan(1f), "Cruise Chaser turned to the off tank");
            Assert.That(s.Tornadoes, Is.Empty, "no tornado");
            Assert.That(gaol is { } g && Vector2.Distance(g, Stage.D) < 0.01f, $"the gaol on D, not {gaol}");
            Assert.That(ice.Grown && ice.On is { } on && Vector2.Distance(on, drop) < 0.01f, $"the grown ice on {drop}, not {ice.On}");
            Assert.That(iceLeavesAt, Is.EqualTo(0.9f).Within(0.05f), "the grown ice fades 0.9 s in");
            foreach (var seat in PerRole.All)
            {
                if (!group.Contains(seat))
                {
                    Assert.That(s.Nisi.ContainsKey(seat), Is.False, $"{seat}, of the group the first Nisi did not land on, holds none");
                    continue;
                }
                var pair = new[] { seat, TeaP2BjccPlan.PassPartner(seat) };
                var secondsLeft = pair.Contains(MainTank) ? iceOn == MainTank ? 29.95f : 28.2f : pair.Contains(OffTank) ? iceOn == MainTank ? 29.3f : 29.55f : 26.75f;
                Assert.That(s.Nisi.TryGetValue(seat, out var nisi) ? nisi.Colour : (TeaP2NisiColour?)null, Is.EqualTo(colours[seat]), $"{seat}'s own colour");
                Assert.That(nisi.SecondsLeft, Is.EqualTo(secondsLeft - 0.05f).Within(0.02f), $"{seat}'s copy's seconds");
            }
            Assert.That(s.Compressed[TeaP2Element.Water].Seat, Is.EqualTo(roll.SecondWater), "the water's carrier");
            Assert.That(s.Compressed[TeaP2Element.Lightning].Seat, Is.EqualTo(MainTank), "the lightning on the main tank");
            Assert.That(s.Compressed.Values.Select(each => each.SecondsLeft), Is.All.EqualTo(29f + 0.67f - 25.2f - 0.05f).Within(0.02f), "the compressed debuffs' seconds");
            Assert.That(s.ResistanceDown[TeaP2Element.Water].Seat, Is.EqualTo(roll.FirstWater));
            Assert.That(s.ResistanceDown[TeaP2Element.Lightning].Seat, Is.EqualTo(roll.Lightning));
            Assert.That(s.ResistanceDown.Values.Select(each => each.SecondsLeft), Is.All.EqualTo(31f + 0.625f - 25.2f - 0.05f).Within(0.02f), "the Resistance Downs' seconds");
        });
    }

    // -- The spots --

    [TestCaseSource(nameof(TheRolls))]
    public void StandsOnItsSpotsAsEachCueIsRead(Roll roll, PartyRole player)
    {
        var problems = new List<string>();
        var bruteJusticeAtTheStart = BruteJusticeAtTheStart(roll);
        Vector2? tornado = null;
        Vector2? whereBruteJusticeRests = null;
        Vector2? theMainTanksStep = null;
        var stoodDown = new Dictionary<PartyRole, Vector2>();
        IReadOnlyList<TeaP2NisiPass> passes = [];
        var run = Play(roll, player, p =>
        {
            var fight = Stage.Fight(p);
            void Expect(PartyRole seat, Vector2 spot, float within, string cue)
            {
                if (p.Member(seat) is not { } member || !member.IsAlive()) return;
                var off = Vector2.Distance(Flat(member.Position), spot);
                if (off > within) problems.Add($"{seat} {F(off)} y off its spot {spot} at {cue}");
            }

            if (p.Crossed(4.5f))
                foreach (var (seat, spot) in TheStart(roll).Where(pair => pair.Key != OffTank)) Expect(seat, spot, Tight, "4.5");
            if (p.Crossed(roll.IceOn == OffTank ? 7.2f : 6.5f))
            {
                var cruiseChaser = fight.CruiseChaser.Enemy!;
                if (Vector2.Distance(Flat(cruiseChaser.Position), WhereCruiseChaserIsDragged) > 0.6f) problems.Add($"Cruise Chaser at rest on {Flat(cruiseChaser.Position)}");
                if (MathF.Abs(Degrees(BearingOf(cruiseChaser.Rotation), 54f)) > 3f) problems.Add($"Cruise Chaser facing {F(BearingOf(cruiseChaser.Rotation))}");
            }
            if (p.Crossed(5.6f) && fight.Tornadoes.LastOrDefault(each => !each.Gone) is { } risen)
            {
                tornado = Flat(risen.Centre);
                whereBruteJusticeRests = TheRestADragLeavesBruteJusticeOn(bruteJusticeAtTheStart, tornado.Value);
            }
            if (p.Crossed(9.3f) && roll.Drags && tornado is { } dragged)
            {
                var off = MathF.Abs(Vector2.Distance(Flat(fight.BruteJustice.Position()), dragged) - 12.15f);
                if (off > 0.4f) problems.Add($"Brute Justice {F(Vector2.Distance(Flat(fight.BruteJustice.Position()), dragged))} y from the tornado after the drag");
            }
            if (p.Crossed(roll.Drags ? 11.0f : 9.3f) && tornado is { } t2 && whereBruteJusticeRests is { } rest)
            {
                var bruteJustice = Flat(fight.BruteJustice.Position());
                Expect(MainTank, Off(bruteJustice, 3f, Bearing(bruteJustice, t2)), Tight, "the bait");
                var mainTank = Flat(p.Member(MainTank)!.Position);
                if (Vector2.Distance(mainTank, t2) < 9f - 0.25f) problems.Add($"the main tank {F(Vector2.Distance(mainTank, t2))} y from the tornado on its bait");
                var melee = Vector2.Distance(bruteJustice, rest) > 0.5f ? bruteJustice : rest;
                Expect(MeleeDpsA, Off(melee, 5.11f, 240.3f), Tight, "beside Brute Justice");
                Expect(MeleeDpsB, Off(melee, 8.30f, 233.0f), Tight, "beside Brute Justice");
                foreach (var (seat, spot) in TheLine) Expect(seat, spot, Tight, "the line");
                foreach (var (seat, spot) in TheWaits) Expect(seat, spot, Loose, "its wait");
            }
            if (p.Crossed(13.0f) && fight.Shield.LimitCutFacing is { } facing)
                Expect(OffTank, Flat(facing.MoveForward(4.85f).MoveRight(0.3f).Position), Tight, "the line's south end, on the shield's line");
            if (p.Crossed(13.05f) && !ReferenceEquals(fight.FlarethrowerPick, p.Member(MainTank))) problems.Add($"Flarethrower picked {Seat(fight.FlarethrowerPick)}");
            if (p.Crossed(13.75f) && fight.Tornadoes.LastOrDefault() is { Frozen: false }) problems.Add("the tornado not burnt by 13.75");
            if (p.Crossed(15.0f) && fight.Tornadoes.Any(each => !each.Gone)) problems.Add("the tornado still standing at 15.0");
            if (p.Crossed(19.7f) && !fight.Shield.Broke) problems.Add("the shield not broken at 19.7");
            if (p.Crossed(23.0f))
            {
                foreach (var seat in PerRole.All.Where(seat => !roll.GroupA.Contains(seat)))
                    if (fight.Nisi.Held(p.Member(seat)!) != roll.JudgedOf(seat)) problems.Add($"{seat} without its judged {roll.JudgedOf(seat)} at 23.0");
                passes = fight.Nisi.Passes.Where(pass => pass.At > 19.66f).ToList();
            }
            if (p.Crossed(34.0f)) TheThirdStacks(roll, Expect);
            if (p.Crossed(34.23f)) TheThirdStacksHold(p, fight, problems);
            if (p.Crossed(34.4f)) theMainTanksStep = Stage.PlaceOf(roll.JudgedOf(MainTank)) + new Vector2(0.97f, 1.83f);
            if (p.Crossed(40.0f) && theMainTanksStep is { } step)
            {
                var mainTank = Flat(p.Member(MainTank)!.Position);
                var place = Stage.PlaceOf(roll.JudgedOf(MainTank));
                if (FromItsWayOntoItsPlace(mainTank, step, place) > Loose) problems.Add($"the main tank on {mainTank}, off its way from beside its place onto it, at 40.0");
                var bruteJustice = fight.BruteJustice.Enemy!;
                var fromTheMainTank = Vector2.Distance(Flat(bruteJustice.Position), mainTank);
                if (bruteJustice.MoveDestination is not null || fromTheMainTank > 8.9f + 0.1f || bruteJustice.Position.Z > -0.5f)
                    problems.Add($"Brute Justice on {Flat(bruteJustice.Position)}, {F(fromTheMainTank)} y from the main tank, not at rest north of the line-up at 40.0");
            }
            if (p.Crossed(45.0f)) TheLineUpAndThePark(p, fight, roll, Expect, problems);
            if (p.Crossed(49.3f)) TheOffTankOnTheLineUp(p, fight, roll, Expect, problems);
            if (p.Crossed(57.15f))
                foreach (var seat in PerRole.All) stoodDown[seat] = Flat(p.Member(seat)!.Position);
            if (p.Crossed(59.25f))
            {
                foreach (var seat in PerRole.All)
                {
                    if (Vector2.Distance(stoodDown[seat], Flat(p.Member(seat)!.Position)) > 0.05f) problems.Add($"{seat} moved after the planner stood down");
                    if (fight.Nisi.Held(p.Member(seat)!) is { } colour) problems.Add($"{seat} still holds {colour} at 59.25");
                }
                if (fight.Compressed.Carrier(TeaP2Element.Water) is not null || fight.Compressed.Carrier(TeaP2Element.Lightning) is not null) problems.Add("a compressed debuff left at 59.25");
            }
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(problems, Is.Empty);
            Assert.That(passes.Select(pass => (Seat(pass.From), Seat(pass.To), pass.Colour)), Is.EquivalentTo(TheThirdPass(roll)), "the third pass's four copies");
        });
    }

    // How far the main tank stands off its way from its spot beside its colour's place onto that place, as a carrier
    // straight onto it, as a partner by the lane 2.5 y south of it onto half a yalm south of it.
    private static float FromItsWayOntoItsPlace(Vector2 at, Vector2 beside, Vector2 place)
    {
        static float FromTheLeg(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var along = Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0f, 1f);
            return Vector2.Distance(p, a + along * ab);
        }
        var lane = place + new Vector2(0f, 2.5f);
        return MathF.Min(FromTheLeg(at, beside, place), MathF.Min(FromTheLeg(at, beside, lane), FromTheLeg(at, lane, place + new Vector2(0f, 0.5f))));
    }

    // Where a main tank's drag leaves Brute Justice: within 12 y of the tornado he is walked to 12 y from it and the main
    // tank's 0.15 y jitter past that, or 1.3 y farther than he stood, inside r 18.5; else where he stands.
    private static Vector2 TheRestADragLeavesBruteJusticeOn(Vector2 bruteJustice, Vector2 tornado)
    {
        var apart = Vector2.Distance(bruteJustice, tornado);
        if (apart >= 12f) return bruteJustice;
        var away = Vector2.Normalize(bruteJustice - tornado);
        var dragPoint = tornado + away * MathF.Max(apart + 9.2f, 20.05f);
        if (dragPoint.Length() > 18.5f) dragPoint *= 18.5f / dragPoint.Length();
        return dragPoint + Vector2.Normalize(bruteJustice - dragPoint) * 7.9f;
    }

    // Each damage dealer and the support of its colour: with the Nisi on the supports the support gives the damage dealer
    // the colour it is judged, with them on the damage dealers the damage dealer gives the support judged its colour.
    private static IEnumerable<(PartyRole?, PartyRole?, TeaP2NisiColour)> TheThirdPass(Roll roll)
    {
        var first = roll.Stage.Nisi.ToDictionary(nisi => nisi.Seat, nisi => nisi.Colour);
        foreach (var damageDealer in TeaP2BjccPlan.DamageDealers)
        {
            if (roll.NisiOnSupports)
            {
                var colour = roll.JudgedOf(damageDealer);
                yield return (TeaP2BjccState.Supports.First(support => first[support] == colour), damageDealer, colour);
            }
            else
            {
                var colour = first[damageDealer];
                yield return (damageDealer, TeaP2BjccState.Supports.First(support => roll.JudgedOf(support) == colour), colour);
            }
        }
    }

    private static void TheThirdStacks(Roll roll, Action<PartyRole, Vector2, float, string> expect)
    {
        expect(roll.FirstWater, new Vector2(-11.77f, 6.69f), Tight, "34.0, the third lightning");
        expect(OffTank, new Vector2(-11.77f, 11.06f), Tight, "34.0, the third lightning");
        expect(roll.ThirdWater, new Vector2(11.70f, -9.16f), Loose, "34.0, the third water");
        expect(MeleeDpsA, new Vector2(7.33f, -13.18f), Loose, "34.0, the third water");
        expect(MeleeDpsB, new Vector2(6.06f, -7.89f), Loose, "34.0, the third water");
        expect(roll.Fourth, new Vector2(12.89f, -4.58f), Loose, "34.0, the third water");
        expect(roll.SecondWater, new Vector2(7.26f, 7.12f), Loose, "34.0, marker 4");
        expect(MainTank, new Vector2(-3.10f, -11.84f), Loose, "34.0, out of both");
    }

    private static void TheThirdStacksHold(ScenarioProbe p, TeaP2BruteJusticeAndCruiseChaser fight, List<string> problems)
    {
        if (fight.Compressed.Carrier(TeaP2Element.Water) is not { } water || fight.Compressed.Carrier(TeaP2Element.Lightning) is not { } lightning)
        {
            problems.Add("no carrier at 34.23");
            return;
        }
        int In(SimCharacter carrier) => PerRole.All.Count(seat => p.Member(seat).IsAlive() && Vector2.Distance(Flat(p.Member(seat)!.Position), Flat(carrier.Position)) <= 8f);
        if (In(water) != 4) problems.Add($"{In(water)} in the third water");
        if (In(lightning) != 2) problems.Add($"{In(lightning)} in the third lightning");
    }

    // At 45.0: Cruise Chaser at rest 1.5 to 2.7 y west of the gaol's centre; every carrier but the off tank on its place,
    // every partner but the off tank's pair half a yalm north or south of its carrier's.
    private static void TheLineUpAndThePark(ScenarioProbe p, TeaP2BruteJusticeAndCruiseChaser fight, Roll roll, Action<PartyRole, Vector2, float, string> expect,
        List<string> problems)
    {
        var cruiseChaser = Flat(fight.CruiseChaser.Position());
        var fromTheGaol = Vector2.Distance(cruiseChaser, Stage.D);
        var bearing = (Bearing(Vector2.Zero, cruiseChaser) + 360f) % 360f;
        if (fromTheGaol is < 1.5f or > 2.7f || cruiseChaser.X > Stage.D.X || cruiseChaser.Length() is < 15.5f or > 16.5f || bearing is < 265f or > 273f)
            problems.Add($"Cruise Chaser parked on {cruiseChaser}, {F(fromTheGaol)} y from the gaol's centre, on {F(bearing)}");
        var offTanksPair = PerRole.All.First(seat => seat != OffTank && roll.JudgedOf(seat) == roll.JudgedOf(OffTank));
        foreach (var seat in PerRole.All.Where(seat => seat != OffTank && seat != offTanksPair))
        {
            var place = Stage.PlaceOf(roll.JudgedOf(seat));
            if (!roll.GroupA.Contains(seat))
            {
                expect(seat, place, Tight, "45.0, its place");
                continue;
            }
            if (p.Member(seat) is not { } member) continue;
            var at = Flat(member.Position);
            if (MathF.Abs(at.X - place.X) > Tight || MathF.Abs(MathF.Abs(at.Y) - 0.5f) > Tight) problems.Add($"{seat} on {at}, not half a yalm off {place} at 45.0");
        }
    }

    // At 49.3: the off tank on its place, or half a yalm off its carrier's; a carrier off tank's partner holding its colour.
    private static void TheOffTankOnTheLineUp(ScenarioProbe p, TeaP2BruteJusticeAndCruiseChaser fight, Roll roll, Action<PartyRole, Vector2, float, string> expect,
        List<string> problems)
    {
        var place = Stage.PlaceOf(roll.JudgedOf(OffTank));
        var offTank = Flat(p.Member(OffTank)!.Position);
        if (!roll.GroupA.Contains(OffTank))
        {
            expect(OffTank, place, Loose, "49.3, its place");
            var partner = PerRole.All.First(seat => seat != OffTank && roll.JudgedOf(seat) == roll.JudgedOf(OffTank));
            if (fight.Nisi.Held(p.Member(partner)!) != roll.JudgedOf(OffTank)) problems.Add($"the off tank's partner {partner} without its colour at 49.3");
        }
        else if (MathF.Abs(offTank.X - place.X) > Loose || MathF.Abs(MathF.Abs(offTank.Y) - 0.5f) > Loose)
            problems.Add($"the off tank on {offTank}, not half a yalm off {place} at 49.3");
    }

    // -- Beside a human --

    // A human main tank baiting farther out than the bots, 4.5 or 6.3 y from Brute Justice's centre toward the tornado from
    // 9.5: the melee bots step out to stand 1.5 y farther than it, M2 3.19 y beyond M1 on its own bearing, by 12.6, and the
    // main tank is still Flarethrower's pick.
    [TestCase(4.5f)]
    [TestCase(6.3f)]
    public void TheMeleeBotsKeepFartherFromBruteJusticeThanAHumanMainTank(float out_)
    {
        var roll = RollOf(true, TeaP2ChakramAxis.NorthSouth, MainTank, RegenHealer, 1, 0, 0);
        var bruteJustice = BruteJusticeAtTheStart(roll);
        var mainTank = Off(bruteJustice, out_, Bearing(bruteJustice, B));
        var (meleeOne, meleeTwo) = (Vector2.Zero, Vector2.Zero);
        SimCharacter? pick = null;
        var run = Play(roll, MainTank, p =>
        {
            if (p.Crossed(12.6f)) (meleeOne, meleeTwo) = (Flat(p.Member(MeleeDpsA)!.Position), Flat(p.Member(MeleeDpsB)!.Position));
            if (p.Crossed(13.05f)) pick = Stage.Fight(p).FlarethrowerPick;
        }, stopAt: 13.5f, new Takeover(9.5f, mainTank));

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(meleeOne, bruteJustice), Is.GreaterThanOrEqualTo(out_ + 1.5f - Tight), "M1 1.5 y past the main tank");
            Assert.That(Vector2.Distance(meleeTwo, bruteJustice) - Vector2.Distance(meleeOne, bruteJustice), Is.EqualTo(3.19f).Within(Tight), "M2 the toolbox's gap beyond M1");
            Assert.That(Vector2.Distance(meleeOne, meleeTwo), Is.GreaterThanOrEqualTo(3.3f - Tight), "M1 and M2 apart");
            Assert.That(Seat(pick), Is.EqualTo(MainTank), "the pick");
        });
    }

    private static IEnumerable<TestCaseData> AHumanSecondWaterOnEachBruteJusticeSpot()
    {
        var i = 0;
        foreach (var (iceOn, axis) in new[]
                 {
                     (MainTank, TeaP2ChakramAxis.EastWest), (OffTank, TeaP2ChakramAxis.NorthSouth), (OffTank, TeaP2ChakramAxis.NortheastSouthwest),
                     (OffTank, TeaP2ChakramAxis.EastWest), (OffTank, TeaP2ChakramAxis.SoutheastNorthwest),
                 })
        foreach (var sprints in new[] { false, true })
        {
            var roll = RollOf(i % 2 == 0, axis, iceOn, i / 2 % 2 == 0 ? RegenHealer : ShieldHealer, i % 3, 0, i);
            yield return new TestCaseData(roll, sprints).SetName($"{{m}}({roll}, {(sprints ? "sprinting" : "walking")})");
            i++;
        }
    }

    // A human second water's carrier leaves B as the water goes off, walking or sprinting for its place in the line or its
    // wait: the tornado rises where it stands half a second on, 3 or 3.9 y off B, and the bot main tank's bait, decided off
    // that tornado, stands 9 y or more from it and is reached by 11.0.
    [TestCaseSource(nameof(AHumanSecondWaterOnEachBruteJusticeSpot))]
    public void TheBotMainTanksBaitKeepsFromTheTornadoAHumanSecondWaterRaisesOffB(Roll roll, bool sprints)
    {
        var human = roll.SecondWater;
        var itsSpot = TheLine.TryGetValue(human, out var line) ? line : TheWaits[human];
        var risesOn = B + Vector2.Normalize(itsSpot - B) * (sprints ? 3.9f : 3f);
        Vector2? tornado = null;
        Vector2 mainTank = default, bruteJustice = default;
        var run = Play(roll, human, p =>
        {
            if (p.Crossed(5.6f) && Stage.Fight(p).Tornadoes.LastOrDefault(each => !each.Gone) is { } risen) tornado = Flat(risen.Centre);
            if (p.Crossed(11.0f)) (mainTank, bruteJustice) = (Flat(p.Member(MainTank)!.Position), Flat(Stage.Fight(p).BruteJustice.Position()));
        }, stopAt: 13.5f, new Takeover(4.6f, risesOn), new Takeover(5.6f, itsSpot));

        Assert.That(run.Passed, run.ToString);
        Assert.That(tornado, Is.Not.Null, "the tornado rose");
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(tornado!.Value, risesOn), Is.LessThan(0.1f), "where the human stood");
            Assert.That(Vector2.Distance(mainTank, tornado.Value), Is.GreaterThanOrEqualTo(9f - Tight), "the bait from the tornado");
            Assert.That(Vector2.Distance(mainTank, Off(bruteJustice, 3f, Bearing(bruteJustice, tornado.Value))), Is.LessThan(Tight), "on the bait by 11.0");
        });
    }

    // A human off tank that drags Cruise Chaser to the board's spot and turns him to face due north or due east breaks
    // the shield.
    [TestCase(0f)]
    [TestCase(90f)]
    public void AHumanOffTankThatTurnsCruiseChaserNorthOrEastBreaksTheShield(float facing)
    {
        var roll = RollOf(true, TeaP2ChakramAxis.EastWest, MainTank, ShieldHealer, 0, 1, 3);
        var overshoot = WhereCruiseChaserIsDragged + Vector2.Normalize(WhereCruiseChaserIsDragged - CruiseChaserAtTheStart) * 7.5f;
        var broke = false;
        var run = Play(roll, OffTank, p =>
        {
            if (p.Crossed(19.7f)) broke = Stage.Fight(p).Shield.Broke;
        }, stopAt: 20f, new Takeover(0.1f, overshoot), new Takeover(5f, Off(WhereCruiseChaserIsDragged, 5.8f, facing)));

        Assert.That(run.Passed, run.ToString);
        Assert.That(broke, Is.True, "the shield broke");
    }

    // A human support standing 2 y east of its place in the line from 15.5: the damage dealer of its colour meets it
    // there, and the two share the colour by 23.5.
    [TestCase(MainTank, true)]
    [TestCase(ShieldHealer, false)]
    [TestCase(RegenHealer, true)]
    [TestCase(OffTank, false)]
    public void ADamageDealerBotMeetsAHumanSupportOffItsPlaceInTheLine(PartyRole support, bool onSupports)
    {
        var roll = RollOf(onSupports, TeaP2ChakramAxis.EastWest, MainTank, RegenHealer, 2, 0, (int)support);
        var place = support switch
        {
            MainTank => TheMainTanksPlaceInTheLine,
            OffTank => Off(Off(WhereCruiseChaserIsDragged, 4.85f, 54f), 0.3f, 144f),
            _ => TheLine[support],
        };
        var damageDealer = TheThirdPass(roll).First(pass => pass.Item1 == support || pass.Item2 == support);
        var partner = damageDealer.Item1 == support ? damageDealer.Item2!.Value : damageDealer.Item1!.Value;
        var sharedAt = float.NaN;
        var run = Play(roll, support, p =>
        {
            var fight = Stage.Fight(p);
            if (float.IsNaN(sharedAt) && fight.Nisi.Held(p.Member(support)!) is { } colour && fight.Nisi.Held(p.Member(partner)!) == colour && p.Time > 19.66f) sharedAt = p.Time;
        }, stopAt: 24f, new Takeover(15.5f, place + new Vector2(2f, 0f)));

        Assert.That(run.Passed, run.ToString);
        Assert.That(sharedAt, Is.LessThanOrEqualTo(23.5f), $"{partner} and the human {support} share the colour");
    }

    // A human carrier standing a yalm north of its place, or a yalm along the line toward the next colour, from 35.0: its
    // partner's bot joins it where it stands, from its own side, and Gavel finds every colour.
    [TestCase(0f, -1f)]
    [TestCase(1f, 0f)]
    public void APartnerBotJoinsAHumanCarrierWhereItStands(float east, float south)
    {
        var roll = RollOf(true, TeaP2ChakramAxis.NorthSouth, MainTank, ShieldHealer, 1, 1, 5);
        var place = Stage.PlaceOf(roll.JudgedOf(MeleeDpsA));
        var stands = place + new Vector2(east, south);
        var partner = PerRole.All.First(seat => seat != MeleeDpsA && roll.JudgedOf(seat) == roll.JudgedOf(MeleeDpsA));
        Vector2 joined = default;
        var run = Play(roll, MeleeDpsA, p =>
        {
            if (p.Crossed(52.0f)) joined = Flat(p.Member(partner)!.Position);
        }, takeovers: new Takeover(35f, stands));

        Assert.That(run.Passed, run.ToString);
        Assert.That(MathF.Abs(joined.X - stands.X), Is.LessThan(Tight), $"{partner} at the human's x, on {joined}");
        Assert.That(MathF.Abs(MathF.Abs(joined.Y - stands.Y) - 0.5f), Is.LessThan(Tight), $"{partner} half a yalm north or south of the human, on {joined}");
    }

    // A human standing on another bot's spot of its own set, from the moment its own is due: the bot takes the human's own
    // spot, and nobody dies.
    [TestCase(RegenHealer, ShieldHealer, 4.6f, 8.0f)]
    [TestCase(CasterDps, PhysRangedDps, 4.6f, 9.0f)]
    [TestCase(MeleeDpsA, MeleeDpsB, 4.6f, 8.0f)]
    [TestCase(RegenHealer, MeleeDpsB, 20f, 34.0f)]
    [TestCase(OffTank, ShieldHealer, 20f, 34.0f)]
    public void ABotTakesTheHumansOwnSpotOfItsSetWhenTheHumanStandsOnItsOwn(PartyRole human, PartyRole bot, float from, float readAt)
    {
        var theFourthInTheThirdWater = (human, bot) == (RegenHealer, MeleeDpsB);
        var roll = RollOf(false, TeaP2ChakramAxis.EastWest, MainTank, ShieldHealer, human == RegenHealer ? 1 : 0, theFourthInTheThirdWater ? 1 : 0, 2);
        Assert.That(!theFourthInTheThirdWater || roll.Fourth == human, $"{human} is the third water's fourth on {roll}");
        var bruteJustice = BruteJusticeAtTheStart(roll);
        var (itsOwn, theBots) = (human, bot) switch
        {
            (RegenHealer, MeleeDpsB) => (new Vector2(12.89f, -4.58f), new Vector2(6.06f, -7.89f)),
            (RegenHealer, _) => (TheLine[RegenHealer], TheLine[ShieldHealer]),
            (CasterDps, _) => (TheWaits[CasterDps], TheWaits[PhysRangedDps]),
            (MeleeDpsA, _) => (Off(bruteJustice, 5.11f, 240.3f), Off(bruteJustice, 8.30f, 233.0f)),
            _ => (new Vector2(-11.77f, 11.06f), new Vector2(-11.77f, 6.69f)),
        };
        Vector2 botStands = default;
        var run = Play(roll, human, p =>
        {
            if (p.Crossed(readAt)) botStands = Flat(p.Member(bot)!.Position);
        }, stopAt: readAt + 0.5f, new Takeover(from, theBots));

        Assert.That(run.Passed, run.ToString);
        Assert.That(Vector2.Distance(botStands, itsOwn), Is.LessThan(Loose), $"{bot} on the human's own spot {itsOwn}, not {botStands}");
    }
}
