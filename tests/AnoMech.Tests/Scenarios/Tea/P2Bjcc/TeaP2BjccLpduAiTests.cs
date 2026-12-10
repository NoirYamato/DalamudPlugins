using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Fight = AnoMech.Scenarios.Tea.TeaP2BruteJusticeAndCruiseChaser;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The strat's spots are the ones TeaP2BjccStage puts every seat on (its header has the timeline), written from LPDU's
// split strat rather than from the strat's code (x east, z south; bearings clockwise from north). A start at Super Jump
// opens on the Gavel line-up with both bosses where it left them. At 0.5 both tanks walk to their stack at the west
// wall, the five south of the bosses and R1 alone to the east wall; at 16.5, as Super Jump's bar shows, the five walk
// west beyond the ray's reach; at 20.4 R1, once he has landed on it, steps 6.6 y from him, 75 degrees clockwise of the
// ray's line, to the living player farthest from him, or counter-clockwise when that spot lies past r 19, or toward the
// middle when both do, looking for the landing every 0.25 s until 21.4. Where the strat differs from the stage: from 9.25 to 12.5 the off tank looks every
// 0.25 s for a main tank that stands more than 0.5 y from where the stack was last taken, and sprints to 0.65 y inside
// it, toward the middle; once he has landed, an off tank that did so walks back to its spot at the west wall, unless he
// landed within 26.5 y of that spot, where the ray could reach it. With bots alone it never has to do either.
public class TeaP2BjccLpduAiTests
{
    internal const int LpduStrat = 0;

    // A bot's 0.3 y jitter, or its 0.15 y on a bait, and the frame's step the debug-driven player's seat can stop short by.
    private const float Tolerance = 0.45f;
    private const float BaitTolerance = 0.3f;

    private static readonly PartyRole[] OnABait = [MainTank, OffTank, PhysRangedDps];
    internal static readonly PartyRole[] TheFive = [RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, CasterDps];

    private static readonly Stage TheStage = new();

    internal static ScenarioRun Play(PartyRole player, int seed, Action<ScenarioProbe>? probe = null, float? stopAt = null, params Takeover[] takeovers)
        => ScenarioRun.Execute(typeof(TeaP2BjccScenario), LpduStrat, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = stopAt,
            Takeovers = takeovers,
            Overrides = o => TheStage.Pin((TeaP2BjccStateOverrides)o),
            Probe = probe,
        });

    internal static string F(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    internal enum R1Steps { Clockwise, CounterClockwise, TowardTheMiddle }

    // The strat's rule for R1's step, written out: 6.6 y from where he landed, 75 degrees clockwise of the ray's line, or
    // counter-clockwise when that spot lies past r 19, or toward the middle when both do. The ray's line runs to the
    // living player farthest from him (TheFarthestFrom), or with nobody else alive the way he faces.
    internal static (Vector2 Spot, R1Steps Way) SideSpot(Vector2 landed, float theRaysBearing)
    {
        var clockwise = Off(landed, 6.6f, theRaysBearing + 75f);
        if (clockwise.Length() <= 19f) return (clockwise, R1Steps.Clockwise);
        var counterClockwise = Off(landed, 6.6f, theRaysBearing - 75f);
        return counterClockwise.Length() <= 19f ? (counterClockwise, R1Steps.CounterClockwise) : (Off(landed, 6.6f, Bearing(landed, Vector2.Zero)), R1Steps.TowardTheMiddle);
    }

    // The bearing a rotation in Placement's convention faces.
    // Where the living player farthest from `from` stands: whom the ray goes at.
    internal static Vector2 TheFarthestFrom(ScenarioProbe p, Vector2 from)
        => PerRole.All.Select(seat => p.Member(seat)).Where(member => member is not null && member.IsAlive()).Select(member => Flat(member!.Position))
                      .OrderByDescending(at => Vector2.Distance(at, from)).First();

    internal static float BearingOf(float rotation) => Bearing(Vector2.Zero, new Vector2(MathF.Sin(rotation), MathF.Cos(rotation)));

    internal static float Bearing(Vector2 from, Vector2 to) => MathF.Atan2(to.X - from.X, from.Y - to.Y) * 180f / MathF.PI;

    internal static Vector2 Off(Vector2 from, float distance, float bearingDegrees)
    {
        var radians = bearingDegrees * MathF.PI / 180f;
        return from + distance * new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    // The signed turn from `from` to `to`, in degrees, clockwise positive.
    internal static float Degrees(float to, float from)
    {
        var turn = (to - from) % 360f;
        return turn > 180f ? turn - 360f : turn < -180f ? turn + 360f : turn;
    }

    // -- The start --

    [Test]
    public void AStartAtSuperJumpOpensOnTheGavelLineUpWithBothBossesWhereItLeftThem()
    {
        var problems = new List<string>();
        Vector3 bruteJustice = default, cruiseChaser = default;
        float bruteJusticeFaces = 0f, cruiseChaserFaces = 0f;
        var run = Play(MeleeDpsA, Random.Shared.Next(), stopAt: 0.2f, probe: p =>
        {
            if (!p.Crossed(0.1f)) return;
            foreach (var (seat, spot) in Stage.LineUp)
                if (Vector2.Distance(Flat(p.Member(seat)!.Position), spot) > 0.01f) problems.Add($"{seat} at {p.Member(seat)!.Position}, not on {spot}");
            var fight = Stage.Fight(p);
            (bruteJustice, bruteJusticeFaces) = (fight.BruteJustice.Enemy!.Position, fight.BruteJustice.Enemy!.Rotation);
            (cruiseChaser, cruiseChaserFaces) = (fight.CruiseChaser.Enemy!.Position, fight.CruiseChaser.Enemy!.Rotation);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(problems, Is.Empty);
            Assert.That(Vector3.Distance(bruteJustice, Stage.BruteJusticeAtTheLineUp), Is.LessThan(0.01f), $"Brute Justice at {bruteJustice}");
            Assert.That(Turn(bruteJusticeFaces, Facing(Flat(Stage.BruteJusticeAtTheLineUp), Stage.LineUp[MainTank])), Is.Zero.Within(0.01f), "facing the main tank's spot");
            Assert.That(Vector3.Distance(cruiseChaser, Stage.CruiseChaserAtTheLineUp), Is.LessThan(0.01f), $"Cruise Chaser at {cruiseChaser}");
            Assert.That(Turn(cruiseChaserFaces, Facing(Flat(Stage.CruiseChaserAtTheLineUp), Stage.LineUp[OffTank])), Is.Zero.Within(0.01f), "facing the off tank's spot");
        });
    }

    // -- The spots --

    // Each read once the bots have arrived: R1's walk to the east wall, the longest (24.4 y), by 4.3; the five's walk
    // west, 6.7 y at the most, by 17.7; R1's step along the rim by 21.3.
    [Test]
    public void StandsOnItsSpotsAsEachCueIsRead([Values] PartyRole player)
    {
        var seed = Random.Shared.Next();
        var context = $"player {player}, seed {seed}";
        var problems = new List<string>();
        var read = 0;
        var run = Play(player, seed, p =>
        {
            void Expect(PartyRole seat, Vector2 spot, string cue)
            {
                read++;
                var stands = Flat(p.Member(seat)!.Position);
                var off = Vector2.Distance(stands, spot);
                if (off >= (OnABait.Contains(seat) ? BaitTolerance : Tolerance)) problems.Add($"{seat} at {stands} at {cue}, {F(off)} y from its spot {spot}");
            }

            if (p.Crossed(4.5f))
                foreach (var (seat, spot) in Stage.ForThePunch) Expect(seat, spot, "4.5");
            foreach (var at in new[] { 18.5f, 22.0f })
            {
                if (!p.Crossed(at)) continue;
                foreach (var seat in PerRole.All)
                {
                    if (seat == PhysRangedDps && at > 20f) continue;
                    Expect(seat, Stage.PastTheRay.TryGetValue(seat, out var west) ? west : Stage.ForThePunch[seat], F(at));
                }
            }
            if (!p.Crossed(22.0f)) return;
            var landed = Flat(Stage.Fight(p).BruteJusticeLandedOn!.Value);
            var (side, way) = SideSpot(landed, Bearing(landed, TheFarthestFrom(p, landed)));
            if (way != R1Steps.Clockwise) problems.Add($"R1's step went {way} from {landed}");
            Expect(PhysRangedDps, side, "22.0, beside where he landed");
        });

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}{context}");
        Assert.That(problems, Is.Empty, context);
        Assert.That(read, Is.EqualTo(24), "every cue was read");
    }

    // With bots alone the main tank stands on the stack from 1.9, so the off tank's looks find nothing to follow and
    // draw no jitter: the moves are the three at 0.5, the five's at 16.5 and R1's at 20.4, nothing else. R1 steps on the
    // first look for the landing, and the later ones move nobody; nor does the off tank's way back.
    [Test]
    public void WithBotsAloneTheOffTankNeverLeavesTheStack([Values] PartyRole player)
    {
        var seed = Random.Shared.Next();
        TraceLog? trace = null;
        var run = Play(player, seed, _ => trace ??= (TraceLog)(object)Plugin.Log);

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}player {player}, seed {seed}");
        var movesAt = Moves(trace!);
        Assert.Multiple(() =>
        {
            Assert.That(movesAt.Where(move => move.At > 1f && move.At < 16f), Is.Empty, $"player {player}, seed {seed}");
            Assert.That(movesAt.Count(move => MathF.Abs(move.At - 0.5f) < 0.06f), Is.EqualTo(8));
            Assert.That(movesAt.Where(move => MathF.Abs(move.At - 16.5f) < 0.06f).Select(move => move.Seat), Is.EquivalentTo(TheFive.Select(seat => seat.ToString())));
            Assert.That(movesAt.Where(move => move.At > 17f).Select(move => (move.At, move.Seat)), Is.EqualTo(new[] { (20.4f, nameof(PhysRangedDps)) }));
        });
    }

    // The AI's moves a run logged, in order: when (to a tenth), for which seat, and whether it sprints there.
    private static List<(float At, string Seat, bool Sprints)> Moves(TraceLog trace)
        => trace.Lines
            .Select(line => (Line: line, Match: Regex.Match(line, @"\[AiManager\] Move@([\d.]+): (\w+)")))
            .Where(move => move.Match.Success)
            .Select(move => (float.Parse(move.Match.Groups[1].Value, CultureInfo.InvariantCulture), move.Match.Groups[2].Value, move.Line.Contains("y sprinting")))
            .ToList();

    // -- A human main tank --

    // The main tank holds Brute Justice 6 y north along the wall from 0.5, on the arc its spot stands on: the off tank
    // sprints to it once the punch's bar shows.
    [Test]
    public void TheOffTankComesToAHumanMainTankThatHoldsBruteJusticeElsewhereAlongTheWall()
    {
        var wall = Stage.ForThePunch[MainTank];
        var northAlongTheWall = Off(Vector2.Zero, wall.Length(), Bearing(Vector2.Zero, wall) + 6f / wall.Length() * 180f / MathF.PI);
        var apart = float.NaN;
        var run = Play(MainTank, Random.Shared.Next(), takeovers: new Takeover(0.5f, northAlongTheWall), probe: p =>
        {
            if (p.Crossed(12.7f)) apart = Vector2.Distance(Flat(p.Member(OffTank)!.Position), Flat(p.Member(MainTank)!.Position));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(apart, Is.LessThan(1.5f), $"the off tank from the main tank on {northAlongTheWall} as the punch is decided");
    }

    // The main tank stands on its spot at the wall until 11.1, inside the punch's bar, then 4 y north along the wall: the
    // look at 11.25 finds it there, and the off tank sprints the 4.2 y to its inward side before the bar ends.
    [Test]
    public void TheOffTankSprintsToAHumanMainTankThatStepsAlongTheWallDuringThePunchsBar()
    {
        var wall = Stage.ForThePunch[MainTank];
        var northAlongTheWall = Off(Vector2.Zero, wall.Length(), Bearing(Vector2.Zero, wall) + 4f / wall.Length() * 180f / MathF.PI);
        var seed = Random.Shared.Next();
        TraceLog? trace = null;
        float apart = float.NaN, offTankOut = float.NaN, mainTankOut = float.NaN;
        var run = Play(MainTank, seed, stopAt: 13f, takeovers: new Takeover(11.1f, northAlongTheWall), probe: p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (!p.Crossed(12.7f)) return;
            var (offTank, mainTank) = (Flat(p.Member(OffTank)!.Position), Flat(p.Member(MainTank)!.Position));
            (apart, offTankOut, mainTankOut) = (Vector2.Distance(offTank, mainTank), offTank.Length(), mainTank.Length());
        });

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        var offTanksMoves = Moves(trace!).Where(move => move.Seat == nameof(OffTank) && move.At > 1f).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(offTanksMoves, Has.Count.EqualTo(1), $"seed {seed}");
            Assert.That(offTanksMoves.Select(move => move.At), Is.All.InRange(11.15f, 11.35f), "the look after the step");
            Assert.That(offTanksMoves.Select(move => move.Sprints), Is.All.True, "sprinting");
            Assert.That(apart, Is.LessThan(1f), $"the off tank from the main tank on {northAlongTheWall} as the punch is decided");
            Assert.That(offTankOut, Is.LessThan(mainTankOut), "nearer the middle than the main tank");
        });
    }

    // The main tank holds Brute Justice against the rim, 19.6 y out, from 0.5: the off tank's bot comes to its inward side,
    // never past it toward the rim, and both take the punch.
    [TestCase(285f)]
    [TestCase(270f)]
    public void TheOffTankStandsInsideAHumanMainTankAgainstTheRim(float bearing)
    {
        var againstTheRim = Off(Vector2.Zero, 19.6f, bearing);
        var offTankAlive = false;
        float apart = float.NaN, offTankOut = float.NaN, mainTankOut = float.NaN;
        var run = Play(MainTank, Random.Shared.Next(), takeovers: new Takeover(0.5f, againstTheRim), probe: p =>
        {
            if (!p.Crossed(12.7f)) return;
            var (offTank, mainTank) = (p.Member(OffTank)!, Flat(p.Member(MainTank)!.Position));
            offTankAlive = offTank.IsAlive();
            apart = Vector2.Distance(Flat(offTank.Position), mainTank);
            (offTankOut, mainTankOut) = (Flat(offTank.Position).Length(), mainTank.Length());
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(offTankAlive, Is.True);
            Assert.That(apart, Is.LessThan(1f), "the off tank from the main tank as the punch is decided");
            Assert.That(offTankOut, Is.LessThan(mainTankOut), "nearer the middle than the main tank");
            Assert.That(offTankOut, Is.LessThanOrEqualTo(19.2f), "and well inside the rim");
        });
    }

    // The main tank holds Brute Justice at the north wall, 19.6 y out on bearing 3, from 0.5, and stays there: 25.9 y
    // from where he lands on R1, just past the ray's reach, which the off tank's bot, 0.65 y inside it, would not be. The
    // bot comes to it for the punch, and walks back to its spot at the west wall once he has landed, out of the ray.
    [Test]
    public void TheOffTankGoesBackToTheWestWallOnceHeHasLandedFromAHumanMainTankItFollowedAway()
    {
        var northWall = Off(Vector2.Zero, 19.6f, 3f);
        var seed = Random.Shared.Next();
        TraceLog? trace = null;
        float apart = float.NaN, offItsSpot = float.NaN;
        var run = Play(MainTank, seed, takeovers: new Takeover(0.5f, northWall), probe: p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(12.7f)) apart = Vector2.Distance(Flat(p.Member(OffTank)!.Position), Flat(p.Member(MainTank)!.Position));
            if (p.Crossed(26f)) offItsSpot = Vector2.Distance(Flat(p.Member(OffTank)!.Position), Stage.ForThePunch[OffTank]);
        });

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        var offTanksMoves = Moves(trace!).Where(move => move.Seat == nameof(OffTank) && move.At > 13f).Select(move => (move.At, move.Sprints)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(apart, Is.LessThan(1f), "the off tank from the main tank as the punch is decided");
            Assert.That(offTanksMoves, Is.EqualTo(new[] { (20.4f, false) }), $"seed {seed}: the off tank's moves after the punch, walking");
            Assert.That(offItsSpot, Is.LessThan(BaitTolerance), "back on its spot at the west wall by 26.0");
        });
    }

    // The main tank holds Brute Justice at the north-east wall, on (12, -15), from 0.5, and stays there: the off tank's bot
    // comes to it, and H1 on its west spot is the farthest from him as he picks. He lands among the five, 8.6 y from the
    // off tank's spot at the west wall, which the ray from there could reach: the bot stays with the main tank, 34 y down
    // the ray. The landing kills the four beside H1, and the ray H1, on his centre.
    [Test]
    public void TheOffTankStaysWithAHumanMainTankItFollowedWhenTheRayFromWhereHeLandedCouldReachTheWestWall()
    {
        var seed = Random.Shared.Next();
        TraceLog? trace = null;
        PartyRole? landedOn = null;
        var run = Play(MainTank, seed, takeovers: new Takeover(0.5f, new Vector2(12f, -15f)), probe: p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(20.35f)) landedOn = Seat(Stage.Fight(p).SuperJumpsTarget);
        });

        var context = $"{run}{Environment.NewLine}seed {seed}";
        Assert.That(run.Failure, Is.Null, context);
        var landing = run.Deaths.Where(death => death.Cause.Contains(Fight.StoodWhereHeLanded)).ToList();
        var ray = run.Deaths.Where(death => death.Cause.Contains(TeaP2Actions.CaughtInTheRay)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(landedOn, Is.EqualTo(RegenHealer), context);
            Assert.That(Moves(trace!).Where(move => move.Seat == nameof(OffTank) && move.At > 13f), Is.Empty, $"seed {seed}: the off tank's moves after the punch");
            Assert.That(run.Deaths, Has.Count.EqualTo(5), context);
            Assert.That(landing.Select(death => death.Role), Is.EquivalentTo(new[] { ShieldHealer, MeleeDpsA, MeleeDpsB, CasterDps }), context);
            Assert.That(landing.Select(death => death.Time), Is.All.EqualTo(20.3f).Within(0.05f), context);
            Assert.That(ray.Select(death => death.Role), Is.EqualTo(new[] { RegenHealer }), context);
            Assert.That(ray.Select(death => death.Time), Is.All.EqualTo(23.4f).Within(0.05f), context);
        });
    }

    // -- R1's step --

    // H1, a human, stands farther from Brute Justice than R1 from 19.0, 15.7 y from R1: he lands on H1, and R1 stays.
    [Test]
    public void ThePhysicalRangedStaysPutWhenHeLandsOnAnotherSeat()
    {
        var fartherThanR1 = new Vector2(12.5f, 14.7f);
        PartyRole? landedOn = null;
        Vector2 asHeLanded = default, after = default;
        var run = Play(RegenHealer, Random.Shared.Next(), stopAt: 21.5f, takeovers: new Takeover(19f, fartherThanR1), probe: p =>
        {
            if (p.Crossed(20.35f)) (landedOn, asHeLanded) = (Seat(Stage.Fight(p).SuperJumpsTarget), Flat(p.Member(PhysRangedDps)!.Position));
            if (p.Crossed(21.4f)) after = Flat(p.Member(PhysRangedDps)!.Position);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(landedOn, Is.EqualTo(RegenHealer));
            Assert.That(Vector2.Distance(after, asHeLanded), Is.LessThan(0.01f), $"R1 from {asHeLanded} to {after}");
        });
    }

    // One frame carries the run's clock 0.2 s, from about 15.98 to 16.18, as a hitch does. Super Jump's bar goes out with
    // the clock at 16.18, and the landing it schedules comes 4.3 s on, at about 20.48, after the strat's first look for it
    // at 20.4: R1 steps on the next look, and the ray misses it.
    [Test]
    public void ThePhysicalRangedStepsOnceHeHasLandedThoughALongFrameBringsTheLandingAfterTheFirstLook()
    {
        var seed = Random.Shared.Next();
        TraceLog? trace = null;
        var landedAt = float.NaN;
        var run = Play(MeleeDpsA, seed, probe: p =>
        {
            trace ??= (TraceLog)(object)Plugin.Log;
            if (p.Crossed(15.98f)) p.Fake.Frame(0.2f, p.Game.Tick);
            if (float.IsNaN(landedAt) && Stage.Fight(p).BruteJusticeLandedOn is not null) landedAt = p.Time;
        });

        Assert.That(run.Passed, () => $"{run}{Environment.NewLine}seed {seed}");
        var r1sSteps = Moves(trace!).Where(move => move.Seat == nameof(PhysRangedDps) && move.At > 17f).Select(move => move.At).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(landedAt, Is.GreaterThan(20.45f), "he landed after the first look");
            Assert.That(r1sSteps, Has.Count.EqualTo(1), $"seed {seed}: R1's moves after the five's");
            Assert.That(r1sSteps, Is.All.InRange(20.6f, 20.7f), $"seed {seed}: on the next look");
        });
    }

    // With bots alone the ray goes at the off tank, the farthest, at the west wall, and R1 steps clockwise, north along
    // the rim. A human off tank that walks to (-16.5, -10.5) as Super Jump's bar shows is then the farthest, 36.1 y from
    // where he lands against the main tank's 35.1, and turns the ray north of west: the clockwise spot would lie 19.4 y
    // out, so R1 steps the other way, back toward the middle.
    [TestCase(false, true)]
    [TestCase(true, false)]
    public void ThePhysicalRangedStepsCounterClockwiseOnlyWhenTheClockwiseSpotLiesPastTheRim(bool offTankNorthOfTheWestWall, bool clockwise)
    {
        var northOfTheWestWall = new Vector2(-16.5f, -10.5f);
        Vector2 landed = default, farthest = default, stands = default;
        var run = Play(OffTank, Random.Shared.Next(), stopAt: 22.1f,
            takeovers: offTankNorthOfTheWestWall ? [new Takeover(16.1f, northOfTheWestWall)] : [], probe: p =>
        {
            if (!p.Crossed(22.0f)) return;
            landed = Flat(Stage.Fight(p).BruteJusticeLandedOn!.Value);
            (farthest, stands) = (TheFarthestFrom(p, landed), Flat(p.Member(PhysRangedDps)!.Position));
        });

        Assert.That(run.Passed, run.ToString);
        var (side, way) = SideSpot(landed, Bearing(landed, farthest));
        Assert.Multiple(() =>
        {
            Assert.That(Vector2.Distance(farthest, northOfTheWestWall), offTankNorthOfTheWestWall ? Is.LessThan(0.01f) : Is.GreaterThan(1f), "the farthest");
            Assert.That(way, Is.EqualTo(clockwise ? R1Steps.Clockwise : R1Steps.CounterClockwise), "the rule");
            Assert.That(Degrees(Bearing(landed, stands), Bearing(landed, farthest)), Is.EqualTo(clockwise ? 75f : -75f).Within(3f), "off the ray's line");
            Assert.That(Vector2.Distance(stands, side), Is.LessThan(BaitTolerance), $"R1 on {stands}, its spot {side}");
        });
    }

    // A human main tank waits on (10, 0) from 16.1, Brute Justice held near the west wall since Super Jump's bar: he lands
    // on R1, the farthest, 8 y from it, and the landing kills it. The ray still goes at the farthest, the off tank at the
    // west wall, not the way he faces, down his leap: R1 steps clockwise as ever, and lives.
    [Test]
    public void WithItsTargetDeadTheRayStillGoesAtTheFarthestAndR1StepsClockwise()
    {
        Vector2 landed = default, stands = default, farthest = default;
        Placement? firesFrom = null;
        var run = Play(MainTank, Random.Shared.Next(), stopAt: 25f, takeovers: new Takeover(16.1f, new Vector2(10f, 0f)), probe: p =>
        {
            if (p.Crossed(22.0f))
            {
                landed = Flat(Stage.Fight(p).BruteJusticeLandedOn!.Value);
                (farthest, stands) = (TheFarthestFrom(p, landed), Flat(p.Member(PhysRangedDps)!.Position));
            }
            if (p.Crossed(22.7f)) firesFrom = Stage.Fight(p).RayFiresFrom;
        });

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MainTank, P2ActionId.SuperJumpLanding, 20.3f, Fight.StoodWhereHeLanded);
        var (side, way) = SideSpot(landed, Bearing(landed, farthest));
        Assert.Multiple(() =>
        {
            Assert.That(run.Deaths.Select(death => death.Role), Is.EqualTo(new[] { MainTank }), run.ToString);
            Assert.That(Vector2.Distance(farthest, Stage.ForThePunch[OffTank]), Is.LessThan(1f), "the off tank, the farthest");
            Assert.That(Turn(firesFrom!.Value.Rotation, Facing(landed, farthest)), Is.Zero.Within(0.01f), "the ray at it");
            Assert.That(way, Is.EqualTo(R1Steps.Clockwise), "the rule");
            Assert.That(Vector2.Distance(stands, side), Is.LessThan(BaitTolerance), $"R1 on {stands}, its spot {side}");
        });
    }
}
