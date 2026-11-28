using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.TeaP2BjccLpduAiTests;
using static AnoMech.Tests.TeaP2BjccScenarioTests;
using Fight = AnoMech.Scenarios.Tea.TeaP2BruteJusticeAndCruiseChaser;
using Human = AnoMech.Tests.TeaP2BjccHuman;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Super Jump part with the player's seat a human from the first frame (TeaP2BjccHuman has how it plays). It starts
// on the Gavel line-up, as a start there does, and walks from each cue: to its spot for Double Rocket Punch as the run
// starts, west as Super Jump's bar shows, R1 along the rim once Brute Justice has landed on it. A tank on a tank's job
// presses Rampart as the punch's bar shows.
//
// At either pace and up to half a second late, on its spots or a yalm off them toward a rule's edge, nobody may die;
// nor where a tank or R1 plays it another way the rules allow. The cases a rule of the fight kills are each their own
// test and say who dies of what; each is scripted a yalm or more inside the rule it shows.
public class TeaP2BjccSuperJumpLpduHumanTests
{
    // The part rolls nothing, so a seed is the bots' jitter. HumanSeeds asks for more, as SunnySeeds does for the soak.
    private const int UsualSeeds = 5;
    private static IEnumerable<int> Seeds => Enumerable.Range(1, TestContext.Parameters.Get("HumanSeeds", UsualSeeds)).Select(i => 17 * i);
    private static readonly float[] ReactionTimes = [0f, 0.25f, 0.5f];
    private static readonly TeaP2HumanPace[] Paces = Enum.GetValues<TeaP2HumanPace>();

    private const float PunchReach = 3f, LandingReach = 10f, RayReach = 25.5f, RayHalfAngle = 45f;
    private const float PunchDecidedAt = 12.7f, PickedAt = 19.6f, LandsAt = 20.1f;
    private static readonly float[] RayHitsAt = [23.2f, 24.3f, 25.4f, 26.5f, 27.6f];
    private static readonly float RayDamageShowsAfter = TeaP2Actions.ApocalypticRayHit.Timing.DamageDelay;

    private static string Secs(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture);

    // -- Playing the strat --

    private static IEnumerable<TestCaseData> EverySeatEitherPaceAnyReaction()
        => from seat in PerRole.All
           from pace in Paces
           from late in ReactionTimes
           from stance in Enum.GetValues<TeaP2HumanStance>()
           where stance == TeaP2HumanStance.OnItsSpot || (pace == TeaP2HumanPace.Walking && late != 0.25f)
           select new TestCaseData(seat, pace, late, stance).SetName($"{{m}}({seat}, {pace}, {Secs(late)}s late, {stance})");

    // A yalm toward a rule's edge leaves at the least: the main tank 8.7 y from H2 against the punch's 3, the off tank's
    // bot come to it; the off tank 1.8 y from the main tank against 3; the five 8.5 y from the main tank, and once west
    // 30.5 y from where he lands, 5 y past the ray's reach; R1 14.8 y farther from Brute Justice than anyone else as he
    // picks, and 21 of its 30 degrees outside the ray's edge.
    [TestCaseSource(nameof(EverySeatEitherPaceAnyReaction))]
    public void AHumanPlayingTheStratIsNeverCaught(PartyRole seat, TeaP2HumanPace pace, float late, TeaP2HumanStance stance)
    {
        var runs = new TeaP1HumanRuns();
        var tightest = new Clearances();
        foreach (var seed in Seeds)
        {
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(seat, pace, late) { Stance = stance }, seed, probe: p => tightest.Measure(p, seat));
            runs.Add($"seed {seed}", run, Faults(run, human, baits: seat == PhysRangedDps));
        }

        TestContext.Out.WriteLine($"the tightest clearances: {tightest}");
        runs.AssertNoneLostBut();
    }

    // -- A tank --

    // It holds Brute Justice 4 y north or south along the wall, on the arc its spot stands on, and the off tank's bot
    // sprints to it as the punch's bar shows.
    [Test]
    public void AHumanMainTankThatHoldsBruteJusticeAlongTheWallHasTheOffTanksBotComeToIt([Values(4f, -4f)] float alongTheWall, [ValueSource(nameof(Paces))] TeaP2HumanPace pace)
    {
        var spot = AlongTheRim(Stage.ForThePunch[MainTank], alongTheWall);
        var runs = new TeaP1HumanRuns();
        foreach (var late in ReactionTimes)
        foreach (var seed in Seeds)
        {
            var apart = float.NaN;
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(MainTank, pace, late) { HoldsBruteJusticeAt = spot }, seed, probe: p =>
            {
                if (p.Crossed(PunchDecidedAt)) apart = TanksApart(p);
            });
            var faults = Faults(run, human, baits: false).ToList();
            if (!(apart < 1.2f)) faults.Add($"the off tank stood {apart} y from the main tank on {spot} as the punch was decided");
            runs.Add($"seed {seed}, {Secs(late)}s late", run, faults);
        }

        runs.AssertNoneLostBut();
    }

    // It takes Brute Justice to the west wall and stands against the rim, 19.6 y out, as its chat line allows: the off
    // tank's bot comes to its inward side, never between it and the rim.
    [Test]
    public void AHumanMainTankAgainstTheRimHasTheOffTanksBotOnItsInwardSide([Values(285f, 270f)] float bearing, [ValueSource(nameof(Paces))] TeaP2HumanPace pace)
    {
        var againstTheRim = Off(Vector2.Zero, 19.6f, bearing);
        var runs = new TeaP1HumanRuns();
        foreach (var late in ReactionTimes)
        foreach (var seed in Seeds)
        {
            var (apart, offTankOut, mainTankOut) = (float.NaN, float.NaN, float.NaN);
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(MainTank, pace, late) { HoldsBruteJusticeAt = againstTheRim }, seed, probe: p =>
            {
                if (!p.Crossed(PunchDecidedAt)) return;
                apart = TanksApart(p);
                (offTankOut, mainTankOut) = (Flat(p.Member(OffTank)!.Position).Length(), Flat(p.Member(MainTank)!.Position).Length());
            });
            var faults = Faults(run, human, baits: false).ToList();
            if (!(apart < 1f) || !(offTankOut < mainTankOut))
                faults.Add($"the off tank stood {apart} y from the main tank, {offTankOut} y out against its {mainTankOut}, as the punch was decided");
            runs.Add($"seed {seed}, {Secs(late)}s late", run, faults);
        }

        runs.AssertNoneLostBut();
    }

    // It takes Brute Justice to the north wall instead, 19.6 y out on bearing 3, or to the south wall on bearing 177, and
    // stays there, 25.9 y from where he lands: just past the ray's reach, which the off tank's bot, 0.65 y inside it, would
    // not be. The bot comes to it for the punch, and once he has landed walks back to its own spot at the west wall, out
    // of the ray.
    [Test]
    public void AHumanMainTankThatHoldsThePunchAtTheNorthOrSouthWallHasTheOffTanksBotComeAndGoBackToTheWestWall([Values(3f, 177f)] float bearing,
        [ValueSource(nameof(Paces))] TeaP2HumanPace pace)
    {
        const float backBy = 26.5f;
        var spot = Off(Vector2.Zero, 19.6f, bearing);
        var runs = new TeaP1HumanRuns();
        foreach (var late in ReactionTimes)
        foreach (var seed in Seeds)
        {
            var (apart, offItsSpot) = (float.NaN, float.NaN);
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(MainTank, pace, late) { HoldsBruteJusticeAt = spot }, seed, probe: p =>
            {
                if (p.Crossed(PunchDecidedAt)) apart = TanksApart(p);
                if (p.Crossed(backBy)) offItsSpot = Vector2.Distance(Flat(p.Member(OffTank)!.Position), Stage.ForThePunch[OffTank]);
            });
            var faults = Faults(run, human, baits: false).ToList();
            if (!(apart < PunchReach)) faults.Add($"the off tank stood {apart} y from the main tank on {spot} as the punch was decided");
            if (!(offItsSpot < 0.3f)) faults.Add($"the off tank stood {offItsSpot} y from its spot at the west wall at {Secs(backBy)}");
            runs.Add($"seed {seed}, {Secs(late)}s late", run, faults);
        }

        runs.AssertNoneLostBut();
    }

    private static IEnumerable<TestCaseData> WallSpotsEitherPace()
    {
        var wall = Stage.ForThePunch[MainTank];
        (string Name, Vector2 Spot)[] spots =
        [
            ("its spot", wall), ("4 y north along the wall", AlongTheRim(wall, 4f)), ("4 y south along the wall", AlongTheRim(wall, -4f)),
            ("the rim at 285", Off(Vector2.Zero, 19.6f, 285f)), ("the rim at 270", Off(Vector2.Zero, 19.6f, 270f)),
        ];
        return from spot in spots
               from pace in Paces
               select new TestCaseData(spot.Spot, pace).SetName($"{{m}}({spot.Name}, {pace})");
    }

    // It waits with Brute Justice on the line-up until the punch's bar shows, and only then takes him to the west wall: to
    // its spot, 4 y along the wall either way, or against the rim. The off tank's bot follows it look by look and stands
    // on its inward side as the punch is decided, within 1.5 y: 0.65 y inside where the last look found it, which can be
    // up to 0.5 y short of where it stops, and the bot's jitter.
    [TestCaseSource(nameof(WallSpotsEitherPace))]
    public void AHumanMainTankThatLeavesTheLineUpOnlyAsThePunchsBarShowsHasTheOffTanksBotFollowIt(Vector2 spot, TeaP2HumanPace pace)
    {
        var runs = new TeaP1HumanRuns();
        var farthestApart = 0f;
        foreach (var late in ReactionTimes)
        foreach (var seed in Seeds)
        {
            var (apart, offTankOut, mainTankOut) = (float.NaN, float.NaN, float.NaN);
            var play = new TeaP2BjccHumanPlay(MainTank, pace, late) { HoldsBruteJusticeAt = spot, LeavesTheLineUpAsThePunchsBarShows = true };
            var (run, human) = Human.Play(play, seed, probe: p =>
            {
                if (!p.Crossed(PunchDecidedAt)) return;
                apart = TanksApart(p);
                (offTankOut, mainTankOut) = (Flat(p.Member(OffTank)!.Position).Length(), Flat(p.Member(MainTank)!.Position).Length());
            });
            var faults = Faults(run, human, baits: false).ToList();
            if (!(apart < 1.5f) || !(offTankOut < mainTankOut))
                faults.Add($"the off tank stood {apart} y from the main tank, {offTankOut} y out against its {mainTankOut}, as the punch was decided");
            runs.Add($"seed {seed}, {Secs(late)}s late", run, faults);
            farthestApart = MathF.Max(farthestApart, apart);
        }

        TestContext.Out.WriteLine($"the tanks stood {F(farthestApart)} y apart at the most as the punch was decided");
        runs.AssertNoneLostBut();
    }

    // It waits on the line-up until the punch's bar shows and only then sets off for the main tank, 17.3 y away: it is
    // there before the bar ends.
    [Test]
    public void AHumanOffTankThatSetsOffForTheMainTankOnlyAsThePunchsBarShowsIsThereInTime([ValueSource(nameof(Paces))] TeaP2HumanPace pace)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var late in ReactionTimes)
        foreach (var seed in Seeds)
        {
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(OffTank, pace, late) { LeavesTheLineUpAsThePunchsBarShows = true }, seed);
            runs.Add($"seed {seed}, {Secs(late)}s late", run, Faults(run, human, baits: false));
        }

        runs.AssertNoneLostBut();
    }

    public enum NotAskedForACooldown { OnAnotherJob, WithTheSettingOff, WithTheModuleOff }

    // A tank that never presses anything: the punch asks no cooldown of a tank seat's human on another job, nor with
    // "Require tank mitigation" or "Resolve your own actions" off.
    [Test]
    public void AHumanTankThatNeverPressesIsAskedNoCooldownOnAnotherJobOrWithTheSettingOrTheModuleOff([Values(MainTank, OffTank)] PartyRole seat,
        [Values] NotAskedForACooldown why)
    {
        var runs = new TeaP1HumanRuns();
        foreach (var seed in Seeds)
        {
            var play = new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0.25f)
            {
                Presses = TeaP2HumanPresses.Never,
                Job = why == NotAskedForACooldown.OnAnotherJob ? (seat == MainTank ? JobId.WhiteMage : JobId.Machinist) : null,
            };
            var (run, human) = Human.Play(play, seed, resolved: why != NotAskedForACooldown.WithTheModuleOff,
                configure: why == NotAskedForACooldown.WithTheSettingOff ? config => config.EnableTankMitigation = false : null);
            runs.Add($"seed {seed}", run, Faults(run, human, baits: false));
        }

        runs.AssertNoneLostBut();
    }

    // On its seat's own job with "Resolve your own actions" on, pressing nothing: it dies of the punch as its bar ends, at
    // 12.7, not as it goes out at 13.0. The other tank's bot lives: two share it. Dead from the bar's end, it could press
    // nothing after it; TeaP2BjccTankTests plays such a press in godmode.
    [Test]
    public void AHumanTankWithoutACooldownUpAsThePunchsBarEndsDiesOfItAlone([Values(MainTank, OffTank)] PartyRole seat)
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var (run, _) = Human.Play(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { Presses = TeaP2HumanPresses.Never }, seed, mayLose: true);
            problems.AddRange(Lost(run, (seat, Fight.PunchWithoutMitigation, PunchDecidedAt)).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // It stands 4 y from the main tank's spot, toward the middle: a yalm outside the punch.
    [Test]
    public void AHumanOffTankFourYalmsFromTheMainTankLeavesItToTakeThePunchAlone()
    {
        var problems = new List<string>();
        foreach (var late in ReactionTimes)
        foreach (var seed in Seeds)
        {
            var (run, _) = Human.Play(new TeaP2BjccHumanPlay(OffTank, TeaP2HumanPace.Walking, late) { StandsOffTheMainTankBy = 4f }, seed, mayLose: true);
            problems.AddRange(Lost(run, (MainTank, Fight.PunchTakenAlone, PunchDecidedAt)).Select(problem => $"seed {seed}, {Secs(late)}s late: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // Once the punch has landed it leaves the wall for the middle, (-4, 0): 22 y from where he lands, 8 degrees or less
    // off the ray's line whether the ray is aimed at it or at the other tank, still at the wall. It alone dies of the
    // ray's first hit; its chat line asks it to stay at the wall.
    [Test]
    public void AHumanTankThatLeavesTheWallForTheMiddleAfterThePunchDiesOfTheRayAlone([Values(MainTank, OffTank)] PartyRole seat)
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var (run, _) = Human.Play(new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f) { LeavesTheWallAfterThePunchFor = new Vector2(-4f, 0f) }, seed, mayLose: true);
            problems.AddRange(Lost(run, (seat, TeaP2Actions.CaughtInTheRay, RayHitsAt[0] + RayDamageShowsAfter)).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // Once the punch has landed it walks east to (10, 0) and waits there. Brute Justice, held near the west wall from
    // Super Jump's bar, lands on R1, the farthest, 8 y from it: the landing kills it alone. His target dead, the ray goes
    // the way he faces, down his leap, and both of R1's side spots lie past r 19: R1's bot steps toward the middle,
    // out of the ray, and lives.
    [Test]
    public void AHumanMainTankThatWaitsNearTheLandingDiesOfItAloneAndR1StepsTowardTheMiddle()
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var aside = float.NaN;
            var (run, _) = Human.Play(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { LeavesTheWallAfterThePunchFor = new Vector2(10f, 0f) }, seed,
                mayLose: true, probe: p =>
                {
                    if (!p.Crossed(22.0f)) return;
                    var fight = Stage.Fight(p);
                    var landed = Flat(fight.BruteJusticeLandedOn!.Value);
                    var (side, way) = SideSpot(landed, BearingOf(fight.BruteJustice.Enemy!.Rotation));
                    aside = way == R1Steps.TowardTheMiddle ? Vector2.Distance(Flat(p.Member(PhysRangedDps)!.Position), side) : float.PositiveInfinity;
                });
            if (!(aside < 0.3f)) problems.Add($"seed {seed}: R1 stood {aside} y from its spot toward the middle");
            problems.AddRange(Lost(run, (MainTank, Fight.StoodWhereHeLanded, LandsAt)).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // It takes Brute Justice beside the five instead of to the west wall, on (-11.4, 6.2), 1.8 y from H1's spot and
    // 4.1 y and more from the others': the off tank's bot comes to it, both tanks take the punch, and so does H1, the one
    // of the five within its 3 y.
    [Test]
    public void AHumanMainTankThatTakesThePunchBesideTheFiveHasTheOffTanksBotComeAndTheOneOfThemInItDie()
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var apart = float.NaN;
            var (run, _) = Human.Play(new TeaP2BjccHumanPlay(MainTank, TeaP2HumanPace.Walking, 0f) { HoldsBruteJusticeAt = new Vector2(-11.4f, 6.2f) }, seed,
                mayLose: true, probe: p =>
                {
                    if (p.Crossed(PunchDecidedAt)) apart = TanksApart(p);
                });
            if (!(apart < 1f)) problems.Add($"seed {seed}: the off tank stood {apart} y from the main tank as the punch was decided");
            problems.AddRange(Lost(run, (RegenHealer, Fight.NonTankInThePunch, PunchDecidedAt)).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // -- One of the five --

    // It stands 1.5 y east of the main tank's spot for the punch.
    [Test]
    public void OneOfTheFiveThatStandsOnTheTanksForThePunchDiesOfItAlone([ValueSource(typeof(TeaP2BjccLpduAiTests), nameof(TheFive))] PartyRole seat)
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var play = new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0.25f) { StandsForThePunchAt = Stage.ForThePunch[MainTank] + new Vector2(1.5f, 0f) };
            var (run, _) = Human.Play(play, seed, mayLose: true);
            problems.AddRange(Lost(run, (seat, Fight.NonTankInThePunch, PunchDecidedAt)).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // It stays on its spot for the punch until Brute Justice lands and walks west from there: it is past the ray's
    // reach before its first hit.
    [Test]
    public void OneOfTheFiveThatWalksWestOnlyOnceHeHasLandedIsPastTheRayInTime([ValueSource(typeof(TeaP2BjccLpduAiTests), nameof(TheFive))] PartyRole seat)
    {
        var runs = new TeaP1HumanRuns();
        var tightest = new Clearances();
        foreach (var late in ReactionTimes)
        foreach (var seed in Seeds)
        {
            var play = new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, late) { WalksWest = TeaP2HumanWalksWest.OnceHeHasLanded };
            var (run, human) = Human.Play(play, seed, probe: p => tightest.Measure(p, seat));
            runs.Add($"seed {seed}, {Secs(late)}s late", run, Faults(run, human, baits: false));
        }

        TestContext.Out.WriteLine($"the tightest clearances: {tightest}");
        runs.AssertNoneLostBut();
    }

    // It waits on its spot for the punch, a yalm east of it on (-6.3, 0.3), and never walks west: 24.3 y from where he
    // lands and 8 degrees off the ray's line, it alone dies of the ray's first hit.
    [Test]
    public void AHumanM1ThatNeverWalksWestFromAYalmEastOfItsSpotDiesOfTheRayAlone()
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var play = new TeaP2BjccHumanPlay(MeleeDpsA, TeaP2HumanPace.Walking, 0f)
            {
                StandsForThePunchAt = Stage.ForThePunch[MeleeDpsA] + Vector2.UnitX,
                WalksWest = TeaP2HumanWalksWest.Never,
            };
            var (run, _) = Human.Play(play, seed, mayLose: true);
            problems.AddRange(Lost(run, (MeleeDpsA, TeaP2Actions.CaughtInTheRay, RayHitsAt[0] + RayDamageShowsAfter)).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // H1's spot for the punch is 28.5 y from where he lands: one that never walks west is past the ray's reach.
    [Test]
    public void AHumanH1ThatNeverWalksWestIsPastTheRaysReach()
    {
        var runs = new TeaP1HumanRuns();
        var fromTheLanding = new List<float>();
        foreach (var seed in Seeds)
        {
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(RegenHealer, TeaP2HumanPace.Walking, 0f) { WalksWest = TeaP2HumanWalksWest.Never }, seed, probe: p =>
            {
                if (p.Crossed(RayHitsAt[0] + 0.05f)) fromTheLanding.Add(Vector2.Distance(Flat(p.Member(RegenHealer)!.Position), Flat(Stage.Fight(p).BruteJusticeLandedOn!.Value)));
            });
            runs.Add($"seed {seed}", run, Faults(run, human, baits: false));
        }

        TestContext.Out.WriteLine($"H1 from the landing: {string.Join(", ", fromTheLanding.Select(F))} y");
        runs.AssertNoneLostBut();
        Assert.That(fromTheLanding, Is.All.InRange(28.2f, 28.8f));
    }

    // H1 stands on its west spot until the ray's second hit, then walks into the middle: it is 2.7 y past the ray's
    // reach at the third and 3.8 y inside it at the fourth, which kills it alone.
    [Test]
    public void AHumanThatWalksIntoTheRayAfterItsSecondHitDiesOfALaterOneAlone()
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var (run, _) = Human.Play(new TeaP2BjccHumanPlay(RegenHealer, TeaP2HumanPace.Walking, 0f) { WalksIntoTheRayAfterItsSecondHit = true }, seed, mayLose: true);
            problems.AddRange(Lost(run, (RegenHealer, TeaP2Actions.CaughtInTheRay, RayHitsAt[3] + RayDamageShowsAfter)).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // -- R1, and whoever else baits Super Jump --

    // From its spot on the line-up, among the five: it leaves as the punch lands, or only as Super Jump's bar shows. At
    // the pick it is still the farthest from Brute Justice, by 10 y and more, so he lands on it, 16.4 y east of the middle
    // at the latest, and from there the ray reaches nobody.
    [Test]
    public void AHumanR1ThatCrossesLateIsStillTheOneHeLandsOn([Values(TeaP2HumanCrosses.AfterThePunch, TeaP2HumanCrosses.AsSuperJumpsBarShows)] TeaP2HumanCrosses crosses,
        [ValueSource(nameof(Paces))] TeaP2HumanPace pace)
    {
        var runs = new TeaP1HumanRuns();
        var tightest = new Clearances();
        var landedOn = new List<float>();
        foreach (var late in ReactionTimes)
        foreach (var seed in Seeds)
        {
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(PhysRangedDps, pace, late) { Crosses = crosses }, seed, probe: p =>
            {
                tightest.Measure(p, PhysRangedDps);
                if (p.Crossed(LandsAt + 0.05f)) landedOn.Add(Stage.Fight(p).BruteJusticeLandedOn!.Value.X);
            });
            runs.Add($"seed {seed}, {Secs(late)}s late", run, Faults(run, human, baits: true));
        }

        TestContext.Out.WriteLine($"he landed as far west as x {F(landedOn.Min())}; the tightest clearances: {tightest}");
        runs.AssertNoneLostBut();
    }

    // It baits 2 y short of the wall, or 3 y along it either way.
    [TestCase(16f, 0f)]
    [TestCase(17.75f, -2.99f)]
    [TestCase(17.75f, 2.99f)]
    public void AHumanR1ThatBaitsShortOfItsSpotOrAlongTheWallIsLandedOnThereAndClearsTheRay(float x, float z)
    {
        var runs = new TeaP1HumanRuns();
        var tightest = new Clearances();
        foreach (var late in ReactionTimes)
        foreach (var seed in Seeds)
        {
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, late) { BaitsSuperJumpAt = new Vector2(x, z) }, seed,
                probe: p => tightest.Measure(p, PhysRangedDps));
            runs.Add($"seed {seed}, {Secs(late)}s late", run, Faults(run, human, baits: true));
        }

        TestContext.Out.WriteLine($"the tightest clearances: {tightest}");
        runs.AssertNoneLostBut();
    }

    // Once he has landed on it, it steps the other way round, or as the strat does but only 5 y: still 30 degrees
    // outside the ray's edge.
    [Test]
    public void AHumanR1ThatStepsTheOtherWayOrShortIsStillOutOfTheRay([Values(TeaP2HumanSteps.CounterClockwise, TeaP2HumanSteps.FiveYalms)] TeaP2HumanSteps steps)
    {
        var runs = new TeaP1HumanRuns();
        var tightest = new Clearances();
        foreach (var late in ReactionTimes)
        foreach (var seed in Seeds)
        {
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, late) { Steps = steps }, seed,
                probe: p => tightest.Measure(p, PhysRangedDps));
            runs.Add($"seed {seed}, {Secs(late)}s late", run, Faults(run, human, baits: true));
        }

        TestContext.Out.WriteLine($"the tightest clearances: {tightest}");
        runs.AssertNoneLostBut();
    }

    // It stays where he landed on it, on his centre: it alone dies of the ray's first hit.
    [Test]
    public void AHumanR1ThatStaysWhereHeLandedDiesOfTheRayAlone()
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var (run, _) = Human.Play(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { Steps = TeaP2HumanSteps.Stays }, seed, mayLose: true);
            problems.AddRange(Lost(run, (PhysRangedDps, TeaP2Actions.CaughtInTheRay, RayHitsAt[0] + RayDamageShowsAfter)).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // It stays on its spot on the line-up. H1 on its west spot is then the farthest from Brute Justice, 11 y from him
    // against R2's 9.5: he lands on H1, and everyone within 10 y of it dies, all but R1, 11.1 y off. His target dead,
    // the ray goes the way he faces, from H1's spot away from the human: H1, on his centre, dies of its first hit.
    [Test]
    public void AHumanR1ThatNeverLeavesTheLineUpHasHimLandOnTheFarthestOfTheFiveAndLosesEveryoneElse()
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var (run, _) = Human.Play(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { Crosses = TeaP2HumanCrosses.Never }, seed, mayLose: true);
            var landing = new[] { MainTank, OffTank, ShieldHealer, MeleeDpsA, MeleeDpsB, CasterDps }.Select(seat => (seat, Fight.StoodWhereHeLanded, LandsAt));
            problems.AddRange(Lost(run, [.. landing, (RegenHealer, TeaP2Actions.CaughtInTheRay, RayHitsAt[0] + RayDamageShowsAfter)]).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // It crosses only half-way, to (4, 1), and waits there. Still the farthest from Brute Justice, by 2.9 y over H1, it
    // is landed on there and steps aside; the ray from there reaches all seven others, the nearest of its edge 21 degrees
    // inside it and the farthest of its reach 3.3 y inside it, and they die of its first hit.
    [Test]
    public void AHumanR1ThatCrossesOnlyHalfWayIsLandedOnInTheMiddleAndTheRayReachesEveryoneElse()
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var (run, human) = Human.Play(new TeaP2BjccHumanPlay(PhysRangedDps, TeaP2HumanPace.Walking, 0f) { BaitsSuperJumpAt = new Vector2(4f, 1f) }, seed, mayLose: true);
            if (human.HeLandedOnIt != true) problems.Add($"seed {seed}: Brute Justice did not land on the human");
            var everyoneElse = PerRole.All.Where(seat => seat != PhysRangedDps).Select(seat => (seat, TeaP2Actions.CaughtInTheRay, RayHitsAt[0] + RayDamageShowsAfter));
            problems.AddRange(Lost(run, [.. everyoneElse]).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // One of the five goes to the east wall with the first move, 3 y from R1's spot, 19 y out south of it, and farther
    // from Brute Justice by 1.4 y: he lands on it, and R1's bot dies there. Stepping aside as R1 would, it lives; staying,
    // it dies of the ray's first hit.
    [Test]
    public void OneOfTheFiveThatBaitsBesideR1IsLandedOnInItsPlace([ValueSource(typeof(TeaP2BjccLpduAiTests), nameof(TheFive))] PartyRole seat, [Values] bool stepsAside)
    {
        var problems = new List<string>();
        foreach (var seed in Seeds)
        {
            var play = new TeaP2BjccHumanPlay(seat, TeaP2HumanPace.Walking, 0f)
            {
                BaitsSuperJumpAt = new Vector2(18.78f, 2.9f),
                Steps = stepsAside ? TeaP2HumanSteps.AsTheStratDoes : TeaP2HumanSteps.Stays,
            };
            var (run, human) = Human.Play(play, seed, mayLose: true);
            if (human.HeLandedOnIt != true) problems.Add($"seed {seed}: Brute Justice did not land on the human");
            (PartyRole, string, float)[] deaths = stepsAside
                ? [(PhysRangedDps, Fight.StoodWhereHeLanded, LandsAt)]
                : [(PhysRangedDps, Fight.StoodWhereHeLanded, LandsAt), (seat, TeaP2Actions.CaughtInTheRay, RayHitsAt[0] + RayDamageShowsAfter)];
            problems.AddRange(Lost(run, deaths).Select(problem => $"seed {seed}: {problem}"));
        }

        Assert.That(problems, Is.Empty, () => string.Join(Environment.NewLine, problems.Take(12)));
    }

    // -- How the human looks before it crosses --

    // M2 walks to its spot from the line-up as R1's bot crosses to the east wall right past it. Keeping clear of R1, it
    // waits for where the client draws R1, 0.2 s of its walk behind it, to go by, and no step of its own takes it nearer
    // to that inside 2.5 y; keeping clear of nobody, it walks straight on past.
    [Test]
    public void AHumanKeepingClearOfAWalkingBotWaitsForWhereTheClientDrawsItToGoBy([Values] bool keepsClear)
    {
        var nearerSteps = 0;
        var lastR1 = (Vector2?)null;
        var lastM2 = (Vector2?)null;
        var lastTime = 0f;
        var arrivedAt = float.NaN;
        var play = new TeaP2BjccHumanPlay(MeleeDpsB, TeaP2HumanPace.Walking, 0f) { KeepsClearOf = keepsClear ? [PhysRangedDps] : [] };
        var (run, human) = Human.Play(play, 17, stopAt: 5f, probe: p =>
        {
            var (r1, m2) = (Flat(p.Member(PhysRangedDps)!.Position), Flat(p.Member(MeleeDpsB)!.Position));
            if (lastR1 is { } r1Before && lastM2 is { } m2Before && p.Time > lastTime && r1 != r1Before && m2 != m2Before)
            {
                var drawn = r1 - (r1 - r1Before) / (p.Time - lastTime) * 0.2f;
                var (before, after) = (Vector2.Distance(m2Before, drawn), Vector2.Distance(m2, drawn));
                if (after < 2.5f && after < before - 1e-4f) nearerSteps++;
            }
            if (float.IsNaN(arrivedAt) && Vector2.Distance(m2, Stage.ForThePunch[MeleeDpsB]) < 0.01f) arrivedAt = p.Time;
            (lastR1, lastM2, lastTime) = (r1, m2, p.Time);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(nearerSteps, keepsClear ? Is.Zero : Is.Positive, "steps that took it nearer than 2.5 y to where R1 is drawn");
            Assert.That(human.FramesItWaitedForSomeoneToPass, keepsClear ? Is.Positive : Is.Zero, "frames it waited");
            Assert.That(arrivedAt, Is.LessThan(4f), "on its spot for the punch");
        });
    }

    // -- Support --

    // What every run is held to beside its deaths: the human set off on every walk it lived to see, and Brute Justice
    // landed on it if, and only if, it baits.
    private static IEnumerable<string> Faults(ScenarioRun run, Human human, bool baits)
    {
        if (run.Deaths.All(death => death.Role != human.Seat))
            foreach (var walk in human.WalksNeverSetOffOn) yield return $"the human never set off on its walk at {walk}";
        if (human.HeLandedOnIt is { } landedOnIt && landedOnIt != baits) yield return $"Brute Justice {(landedOnIt ? "landed" : "did not land")} on the human";
    }

    // The run lost `deaths` and nobody else, each of its reason at its time.
    private static IEnumerable<string> Lost(ScenarioRun run, params (PartyRole Seat, string Because, float At)[] deaths)
    {
        if (run.Failure is not null)
        {
            yield return run.ToString();
            yield break;
        }
        if (!run.Deaths.Select(death => death.Role).Order().SequenceEqual(deaths.Select(death => death.Seat).Order()))
        {
            yield return $"not {string.Join(", ", deaths.Select(death => death.Seat))} alone died: {run}";
            yield break;
        }
        foreach (var (seat, because, at) in deaths)
        {
            var death = run.Deaths.Single(d => d.Role == seat);
            if (!death.Cause.Contains(because) || MathF.Abs(death.Time - at) > 0.1f)
                yield return $"{seat} died at {F(death.Time)}, not {F(at)}, of {death.Cause}: {run}";
        }
    }

    private static float TanksApart(ScenarioProbe p) => Vector2.Distance(Flat(p.Member(MainTank)!.Position), Flat(p.Member(OffTank)!.Position));

    // `yalms` along the circle `spot` stands on, clockwise.
    private static Vector2 AlongTheRim(Vector2 spot, float yalms) => Off(Vector2.Zero, spot.Length(), Bearing(Vector2.Zero, spot) + yalms / spot.Length() * 180f / MathF.PI);

    // How close anyone came to each rule, over every run of a case: the punch's 3 y round its target as it is decided,
    // between the tanks or off the others; R1's lead over the next farthest from Brute Justice as he picks; the landing's
    // 10 y round where he came down, off everyone else; the ray at each hit, past its reach or, within it, outside its
    // edge. The human's own are named apart from the bots'.
    private sealed class Clearances
    {
        private readonly Dictionary<string, float> tightest = [];

        public void Measure(ScenarioProbe p, PartyRole human)
        {
            var fight = Stage.Fight(p);
            var living = PerRole.All.Where(seat => p.Member(seat).IsAlive()).Select(seat => (Seat: seat, At: Flat(p.Member(seat)!.Position))).ToList();
            string Who(PartyRole seat) => seat == human ? "the human" : "a bot";

            if (p.Crossed(PunchDecidedAt) && Seat(fight.BruteJustice.Target) is { } target && living.Any(member => member.Seat == target))
            {
                var on = living.Single(member => member.Seat == target).At;
                var tanks = living.Where(member => member.Seat.IsTank()).ToList();
                if (tanks.Count == 2) Note($"inside the punch, the tanks apart ({(tanks.Any(tank => tank.Seat == human) ? "the human" : "bots")})",
                    PunchReach - Vector2.Distance(tanks[0].At, tanks[1].At));
                foreach (var (seat, at) in living.Where(member => !member.Seat.IsTank()))
                    Note($"off the punch ({Who(seat)})", Vector2.Distance(at, on) - PunchReach);
            }
            if (p.Crossed(PickedAt))
            {
                var bruteJustice = Flat(fight.BruteJustice.Position());
                var byDistance = living.OrderByDescending(member => Vector2.Distance(member.At, bruteJustice)).ToList();
                if (byDistance.Count > 1 && byDistance[0].Seat == PhysRangedDps)
                    Note("R1 farther from Brute Justice than the next", Vector2.Distance(byDistance[0].At, bruteJustice) - Vector2.Distance(byDistance[1].At, bruteJustice));
            }
            if (p.Crossed(LandsAt + 0.02f) && fight.BruteJusticeLandedOn is { } landed && Seat(fight.SuperJumpsTarget) is { } landedOn)
                foreach (var (seat, at) in living.Where(member => member.Seat != landedOn))
                    Note($"off the landing ({Who(seat)})", Vector2.Distance(at, Flat(landed)) - LandingReach);
            foreach (var hit in RayHitsAt)
            {
                if (!p.Crossed(hit + 0.02f) || fight.RayFiresFrom is not { } from) continue;
                var apex = from.Position2;
                var along = Bearing(apex, apex + new Vector2(MathF.Sin(from.Rotation), MathF.Cos(from.Rotation)));
                foreach (var (seat, at) in living)
                {
                    var reach = Vector2.Distance(at, apex);
                    if (reach > RayReach) Note($"past the ray's reach ({Who(seat)})", reach - RayReach);
                    else Note($"outside the ray's edge, degrees ({Who(seat)})", MathF.Abs(Degrees(Bearing(apex, at), along)) - RayHalfAngle);
                }
            }
        }

        private void Note(string name, float clearance) => tightest[name] = MathF.Min(tightest.GetValueOrDefault(name, float.MaxValue), clearance);

        public override string ToString() => string.Join(", ", tightest.OrderBy(t => t.Value).Select(t => $"{t.Key} {F(t.Value)}"));
    }
}
