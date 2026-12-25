using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P2Bjcc;
using FFXIVClientStructs.FFXIV.Client.Game;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.TeaP2Constants;
using Fight = AnoMech.Scenarios.Tea.TeaP2BruteJusticeAndCruiseChaser;
using Stage = AnoMech.Tests.TeaP2BjccStage;

namespace AnoMech.Tests;

// The Super Jump part's rules, played with no strat (TeaP2BjccStage, whose header has the timeline): everyone is put
// where the fight asks, and a test moves one seat into one mistake. What the piece decides itself (the punch, the
// landing) kills at once; a ray hit kills 0.18 s after it.
public class TeaP2BjccScenarioTests
{
    private static readonly Stage TheStage = new();

    private static readonly Vector2 Landing = Stage.ForThePunch[PhysRangedDps];

    [Test]
    public void EveryoneWhereTheFightAsksSurvivesAndTheRunEndsOnceBothHaveFallen()
    {
        var run = TheStage.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(30.1f, 31.1f), "the run ends by itself, a second after both have faded out");
    }

    // -- Photon --

    // The off tank steps 7.4 y north of Cruise Chaser at 3.0, inside his reach, while his bar runs. It goes out at 5.0,
    // and he keeps his facing 3.1 s more, to 8.1.
    [Test]
    public void PhotonIsCruiseChasersBarThenAHarmlessHitFromAHelperOnEachTank()
    {
        var watch = new Watch();
        float before = 0f, during = 0f, held = 0f, after = 0f;
        Vector3 cruiseChaser = default;
        var run = TheStage.Run(MainTank, stopAt: 8.6f, probe: p =>
        {
            watch.See(p);
            var chaser = Stage.Fight(p).CruiseChaser.Enemy!;
            if (p.Crossed(1.9f)) (before, cruiseChaser) = (chaser.Rotation, chaser.Position);
            if (p.Crossed(3f)) Put(p, OffTank, cruiseChaser.X, cruiseChaser.Z - 7.4f);
            if (p.Crossed(4.9f)) during = chaser.Rotation;
            if (p.Crossed(8f)) held = chaser.Rotation;
            if (p.Crossed(8.4f)) after = chaser.Rotation;
        });

        Assert.That(run.Passed, run.ToString);
        var helpers = watch.Spawned(P2BNpcBaseId.Helper);
        var chaserActor = watch.Spawned(P2BNpcBaseId.CruiseChaser).Single();
        Assert.Multiple(() =>
        {
            Assert.That(watch.Sent("cast", P2ActionId.Photon).Select(s => (s.At, s.Actor)), Is.EqualTo(new[] { (2.0f, chaserActor) }).Using<(float, string)>(TimeAndActor));
            Assert.That(watch.Sent("ability", P2ActionId.Photon).Select(s => s.At), Is.EqualTo(new[] { 5.0f }).Within(0.05f));
            var hits = watch.Sent("ability", P2ActionId.PhotonHit);
            Assert.That(hits.Select(h => h.At), Is.EqualTo(new[] { 5.36f, 5.36f }).Within(0.05f));
            Assert.That(hits.Select(h => h.Hits.Single()), Is.EquivalentTo(new[] { MainTank, OffTank }));
            Assert.That(hits.Select(h => h.Actor), Is.All.AnyOf(helpers.ToArray()), "from helpers");
            Assert.That(hits.Select(h => h.Position), Is.All.EqualTo(Flat(cruiseChaser)).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.05f), "on Cruise Chaser");
            Assert.That(Turn(during, before), Is.Zero.Within(0.01f), "he keeps his facing through his bar");
            Assert.That(Turn(held, before), Is.Zero.Within(0.01f), "and through his hold after it");
            Assert.That(Turn(after, MathF.PI), Is.Zero.Within(0.05f), "then turns to his tank, north of him");
        });
    }

    // -- Double Rocket Punch --

    // The off tank steps east of the main tank at 9.5, toward the middle.
    [TestCase(3.1f, true)]
    [TestCase(2.9f, false)]
    public void ThePunchNeedsBothTanksWithinThreeYalmsOfItsTarget(float offTankFromTheMainTank, bool kills)
    {
        var mainTank = Stage.ForThePunch[MainTank];
        var run = TheStage.Run(OffTank, takeovers: new Takeover(9.5f, mainTank + new Vector2(offTankFromTheMainTank, 0f)));

        if (kills) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MainTank, P2ActionId.DoubleRocketPunch, 12.7f, Fight.PunchTakenAlone);
        else Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void ADamageDealerInThePunchWithBothTanksDiesAlone()
    {
        var run = TheStage.Run(MeleeDpsA, takeovers: new Takeover(9.5f, Stage.ForThePunch[MainTank] + new Vector2(1.5f, 1.5f)));

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.DoubleRocketPunch, 12.7f, Fight.NonTankInThePunch);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // The off tank leaves at 9.5 and M1 takes its place: two share it, and only the damage dealer dies.
    [Test]
    public void ADamageDealerInTheOffTanksPlaceDiesAndTheMainTankLives()
    {
        var run = TheStage.Run(MeleeDpsA, takeovers: new Takeover(9.5f, Stage.ForThePunch[MainTank] + new Vector2(1f, 1f)), probe: p =>
        {
            if (p.Crossed(9.5f)) Put(p, OffTank, -10f, -12f);
        });

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.DoubleRocketPunch, 12.7f, Fight.NonTankInThePunch);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // Both tanks step 5 y east at 11.0, inside the bar; or the main tank alone does.
    [TestCase(true)]
    [TestCase(false)]
    public void ThePunchIsDecidedWhereItsTargetStandsAsTheBarEnds(bool offTankFollows)
    {
        var run = TheStage.Run(MainTank, takeovers: new Takeover(11f, Stage.ForThePunch[MainTank] + new Vector2(5f, 0f)), probe: p =>
        {
            if (offTankFollows && p.Crossed(11f)) Put(p, OffTank, Stage.ForThePunch[OffTank].X + 5f, Stage.ForThePunch[OffTank].Y);
        });

        if (offTankFollows) Assert.That(run.Passed, run.ToString);
        else TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MainTank, P2ActionId.DoubleRocketPunch, 12.7f, Fight.PunchTakenAlone);
    }

    // Brute Justice is given the off tank before the bar, at 8.0, or inside it, at 10.0, and the off tank steps 5 y east
    // of the main tank half a second later: whoever was his target as the bar started takes the punch alone.
    [TestCase(8f, OffTank)]
    [TestCase(10f, MainTank)]
    public void ThePunchGoesToWhoeverIsHisTargetAsTheBarStarts(float givenTheOffTankAt, PartyRole takesItAlone)
    {
        var run = TheStage.Run(MainTank, probe: p =>
        {
            if (p.Crossed(givenTheOffTankAt)) Stage.Fight(p).BruteJustice.SetTarget(p.Member(OffTank)!);
            if (p.Crossed(givenTheOffTankAt + 0.5f)) Put(p, OffTank, Stage.ForThePunch[MainTank].X + 5f, Stage.ForThePunch[MainTank].Y);
        });

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, takesItAlone, P2ActionId.DoubleRocketPunch, 12.7f, Fight.PunchTakenAlone);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // The main tank steps back past the rim at 11.0, inside the bar, and dies there; the off tank stays on its spot,
    // 2.2 y from it. Decided round where the main tank fell, the punch would find the off tank alone in it: it goes out
    // at 13.0 and shows its hit on the off tank, which lives.
    [Test]
    public void ThePunchDecidesNothingOnceItsTargetHasDied()
    {
        var watch = new Watch();
        var run = TheStage.Run(MainTank, stopAt: 14f, takeovers: new Takeover(11f, new Vector2(-19.5f, -5.2f)), probe: watch.See);

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MainTank, SimCharacterDeathExtensions.Environment, 11f, TeaZone.WentPastTheRim);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
        var punch = watch.Sent("ability", P2ActionId.DoubleRocketPunch).Single();
        Assert.That(punch.At, Is.EqualTo(13f).Within(0.05f), "it goes out");
        Assert.That(punch.Hits, Does.Contain(OffTank), "showing its hit on the off tank");
    }

    // -- Super Jump --

    // With H1 put farther from him than R1 at 19.0, he lands on H1.
    [TestCase(false)]
    [TestCase(true)]
    public void HeLandsOnTheSeatFarthestFromHimAsTheBarEnds(bool regenHealerFarther)
    {
        var farther = new Vector2(10f, 16f);
        var watch = new Watch();
        PartyRole? picked = null, landedOn = null;
        Vector3? landedAt = null;
        Vector3 bruteJustice = default;
        var run = TheStage.Run(MainTank, stopAt: 21f, probe: p =>
        {
            watch.See(p);
            var fight = Stage.Fight(p);
            if (regenHealerFarther && p.Crossed(19f)) Put(p, RegenHealer, farther.X, farther.Y);
            if (p.Crossed(19.7f)) picked = Seat(fight.SuperJumpsTarget);
            if (!p.Crossed(20.35f)) return;
            (landedOn, landedAt, bruteJustice) = (Seat(fight.SuperJumpsTarget), fight.BruteJusticeLandedOn, fight.BruteJustice.Position());
        });

        Assert.That(run.Passed, run.ToString);
        var spot = regenHealerFarther ? farther : Landing;
        Assert.Multiple(() =>
        {
            Assert.That(picked, Is.EqualTo(regenHealerFarther ? RegenHealer : PhysRangedDps), "picked as the bar ends");
            Assert.That(landedOn, Is.EqualTo(picked));
            Assert.That(Vector2.Distance(Flat(landedAt!.Value), spot), Is.LessThan(0.01f), $"landed on {landedAt}");
            Assert.That(Vector2.Distance(Flat(bruteJustice), spot), Is.LessThan(0.01f), $"and stands there: {bruteJustice}");
            var landing = watch.Sent("ability", P2ActionId.SuperJumpLanding).Single();
            Assert.That(landing.At, Is.EqualTo(20.3f).Within(0.05f));
            Assert.That(landing.Hits, Is.EqualTo(new[] { picked!.Value }), "the one landed on, unharmed");
        });
    }

    // H1 is put on (11, 16) at 19.8, after the pick, a yalm farther from him than R1: he still lands on R1, the seat he
    // picked, where it stands, turned to it and not to H1.
    [Test]
    public void HeLandsOnTheSeatHePickedThoughAnotherIsFartherAsHeLands()
    {
        var fartherAfterThePick = new Vector2(11f, 16f);
        var watch = new Watch();
        PartyRole? picked = null, landedOn = null;
        var fartherBy = float.NaN;
        float aheadOfTheLeap = 0f;
        Vector3 stood = default;
        var run = TheStage.Run(MainTank, stopAt: 21f, probe: p =>
        {
            watch.See(p);
            var fight = Stage.Fight(p);
            if (p.Crossed(19.7f)) picked = Seat(fight.SuperJumpsTarget);
            if (p.Crossed(19.8f)) Put(p, RegenHealer, fartherAfterThePick.X, fartherAfterThePick.Y);
            if (p.Crossed(20.25f))
            {
                (aheadOfTheLeap, stood) = (fight.BruteJustice.Enemy!.Rotation, fight.BruteJustice.Position());
                var from = Flat(stood);
                fartherBy = Vector2.Distance(Flat(p.Member(RegenHealer)!.Position), from) - Vector2.Distance(Flat(p.Member(PhysRangedDps)!.Position), from);
            }
            if (p.Crossed(20.35f)) landedOn = Seat(fight.SuperJumpsTarget);
        });

        Assert.That(run.Passed, run.ToString);
        var landing = watch.Sent("ability", P2ActionId.SuperJumpLanding).Single();
        Assert.Multiple(() =>
        {
            Assert.That(picked, Is.EqualTo(PhysRangedDps), "picked as the bar ends");
            Assert.That(fartherBy, Is.GreaterThan(1f), "H1 farther from him than R1 as he lands");
            Assert.That(landedOn, Is.EqualTo(PhysRangedDps));
            Assert.That(landing.At, Is.EqualTo(20.3f).Within(0.05f));
            Assert.That(landing.Hits, Is.EqualTo(new[] { PhysRangedDps }));
            Assert.That(Turn(aheadOfTheLeap, Facing(Flat(stood), Landing)), Is.Zero.Within(0.01f), "turned to R1 0.1 s ahead");
            Assert.That(Turn(landing.Rotation, Facing(Flat(stood), Landing)), Is.Zero.Within(0.01f), "and leaps toward it");
        });
    }

    // R1 steps 3 y north at 19.8, after the pick.
    [Test]
    public void HeLandsWhereHisTargetStandsAsHeLands()
    {
        Vector3? landedAt = null;
        var run = TheStage.Run(PhysRangedDps, stopAt: 21f, takeovers: new Takeover(19.8f, Landing + new Vector2(0f, -3f)), probe: p =>
        {
            if (p.Crossed(20.35f)) landedAt = Stage.Fight(p).BruteJusticeLandedOn;
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(Vector2.Distance(Flat(landedAt!.Value), Landing + new Vector2(0f, -3f)), Is.LessThan(0.01f), $"landed on {landedAt}");
    }

    // M2 steps in toward R1's spot at 20.0.
    [TestCase(9.9f, true)]
    [TestCase(10.1f, false)]
    public void EveryoneElseWithinTenYalmsOfTheLandingDies(float fromTheLanding, bool kills)
    {
        var run = TheStage.Run(MeleeDpsB, stopAt: 21f, takeovers: new Takeover(20f, Landing - new Vector2(fromTheLanding, 0f)));

        if (kills)
        {
            TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsB, P2ActionId.SuperJumpLanding, 20.3f, Fight.StoodWhereHeLanded);
            Assert.That(run.Deaths, Has.Count.EqualTo(1), "the one landed on is unharmed");
        }
        else Assert.That(run.Passed, run.ToString);
    }

    // H2, a human, presses Arm's Length at 18.3 and steps in 8 y west of R1 at 19.8, after the pick: its anti-knockback is
    // up as he lands, but the landing stands in for the fight's throw by a distance nobody gives, and kills it all the
    // same.
    [Test]
    public void AnAntiKnockbackDoesNotTakeAHumanThroughTheLanding()
    {
        var antiKnockbackUp = false;
        var run = new Stage { HumanUntil = 60f }.Run(ShieldHealer, takeovers: new Takeover(19.8f, Landing - new Vector2(8f, 0f)), probe: p =>
        {
            if (p.Crossed(18.3f))
                p.Fake.UserActions.Act(new PlayerAction(PlayerActionStep.Resolved, ActionType.Action, TeaP1Constants.P1PlayerActionId.ArmsLength,
                    (ulong)p.World.Party.Player!.GameObjectId));
            if (p.Crossed(20.0f)) antiKnockbackUp = Stage.Scenario(p).Presses!.AntiKnockbackUp(p.Member(ShieldHealer)!);
        });

        Assert.That(antiKnockbackUp, Is.True, "Arm's Length up as he lands");
        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, ShieldHealer, P2ActionId.SuperJumpLanding, 20.3f, Fight.StoodWhereHeLanded);
        Assert.That(run.Deaths, Has.Count.EqualTo(1), run.ToString);
    }

    // R1 walks past the rim at 19.8, after the pick. H1 is the farthest of the living as he lands, and everyone else
    // stands within 10 y of it.
    [Test]
    public void ATargetDeadBeforeHeLandsGivesWayToTheFarthestLiving()
    {
        PartyRole? landedOn = null;
        Vector3? landedAt = null;
        var run = TheStage.Run(PhysRangedDps, stopAt: 21f, takeovers: new Takeover(19.8f, new Vector2(21f, 0f)), probe: p =>
        {
            if (!p.Crossed(20.35f)) return;
            landedOn = Seat(Stage.Fight(p).SuperJumpsTarget);
            landedAt = Stage.Fight(p).BruteJusticeLandedOn;
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(landedOn, Is.EqualTo(RegenHealer));
            Assert.That(Vector2.Distance(Flat(landedAt!.Value), Stage.PastTheRay[RegenHealer]), Is.LessThan(0.01f));
            Assert.That(run.Deaths[0].Role, Is.EqualTo(PhysRangedDps), run.ToString);
            Assert.That(run.Deaths[0].Cause, Does.Contain(TeaZone.WentPastTheRim));
            var landing = run.Deaths.Skip(1).ToList();
            Assert.That(landing.Select(d => d.Role), Is.EquivalentTo(PerRole.All.Except([PhysRangedDps, RegenHealer])), run.ToString);
            Assert.That(landing.Select(d => d.Time), Is.All.EqualTo(20.3f).Within(0.05f));
            Assert.That(landing.Select(d => d.Cause), Is.All.Contain(Fight.StoodWhereHeLanded));
        });
    }

    // The tanks walk off north at 21.0, then south at 25.0, out of the ray's reach.
    [Test]
    public void OnceLandedHeStaysThereUntilBothFallWhateverTheMainTankDoes()
    {
        var bruteJustice = new List<Vector3>();
        var run = TheStage.Run(MainTank, probe: p =>
        {
            if (p.Crossed(21f))
            {
                Put(p, MainTank, -12f, -14f);
                Put(p, OffTank, -12.6f, -14.2f);
            }
            if (p.Crossed(25f))
            {
                Put(p, MainTank, -14f, 10f);
                Put(p, OffTank, -14.6f, 10.2f);
            }
            foreach (var at in new[] { 20.5f, 22.0f, 24.0f, 26.0f, 28.2f })
                if (p.Crossed(at)) bruteJustice.Add(Stage.Fight(p).BruteJustice.Position());
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(bruteJustice.Select(Flat), Is.All.EqualTo(Landing).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.01f), string.Join(", ", bruteJustice));
    }

    // He faces the main tank, west, through the bar; the leap goes out from where he stood, turned to the landing.
    [Test]
    public void HeIsTurnedTowardTheLandingBeforeHeLeaps()
    {
        var watch = new Watch();
        float atTheBar = 0f, aheadOfTheLeap = 0f;
        Vector3 stood = default;
        var run = TheStage.Run(MainTank, stopAt: 21f, probe: p =>
        {
            watch.See(p);
            var bruteJustice = Stage.Fight(p).BruteJustice.Enemy!;
            if (p.Crossed(19.9f)) (atTheBar, stood) = (bruteJustice.Rotation, bruteJustice.Position);
            if (p.Crossed(20.25f)) aheadOfTheLeap = bruteJustice.Rotation;
        });

        Assert.That(run.Passed, run.ToString);
        var toTheLanding = Facing(Flat(stood), Landing);
        var leap = watch.Sent("ability", P2ActionId.SuperJumpLanding).Single();
        Assert.Multiple(() =>
        {
            Assert.That(Turn(atTheBar, Facing(Flat(stood), Stage.ForThePunch[MainTank])), Is.Zero.Within(0.05f), "through the bar he faces his tank");
            Assert.That(Turn(aheadOfTheLeap, toTheLanding), Is.Zero.Within(0.01f), "turned 0.1 s ahead");
            Assert.That(Turn(leap.Rotation, toTheLanding), Is.Zero.Within(0.01f), "the leap carries the turn");
            Assert.That(Vector2.Distance(leap.Position, Flat(stood)), Is.LessThan(0.05f), "from where he stood");
        });
    }

    // -- Apocalyptic Ray --

    // The main tank walks off north at 23.0, after the ray has started. He faces down his leap, east, until he is turned
    // 0.1 s before the start to the farthest, the off tank at the west wall, 0.2 degrees off the main tank's bearing.
    [Test]
    public void TheRayStartsTowardTheFarthestAndKeepsThatDirectionThroughItsFiveHits()
    {
        var watch = new Watch();
        Placement? firesFrom = null;
        float afterTheLeap = 0f, aheadOfTheRay = 0f;
        var run = TheStage.Run(MainTank, takeovers: new Takeover(23f, new Vector2(-10f, -15f)), probe: p =>
        {
            watch.See(p);
            if (p.Crossed(22.45f)) afterTheLeap = Stage.Fight(p).BruteJustice.Enemy!.Rotation;
            if (p.Crossed(22.55f)) aheadOfTheRay = Stage.Fight(p).BruteJustice.Enemy!.Rotation;
            if (p.Crossed(22.7f)) firesFrom = Stage.Fight(p).RayFiresFrom;
        });

        Assert.That(run.Passed, run.ToString);
        var atTheFarthest = Facing(Landing, Stage.ForThePunch[OffTank]);
        var start = watch.Sent("ability", P2ActionId.ApocalypticRay).Single();
        var hits = watch.Sent("ability", P2ActionId.ApocalypticRayHit);
        Assert.Multiple(() =>
        {
            Assert.That(MathF.Abs(Turn(afterTheLeap, atTheFarthest)), Is.GreaterThan(1f), "facing down his leap until then");
            Assert.That(Turn(aheadOfTheRay, atTheFarthest), Is.Zero.Within(0.01f), "turned 0.1 s ahead");
            Assert.That(start.At, Is.EqualTo(22.6f).Within(0.05f));
            Assert.That(Turn(start.Rotation, atTheFarthest), Is.Zero.Within(0.01f));
            Assert.That(Turn(firesFrom!.Value.Rotation, atTheFarthest), Is.Zero.Within(0.01f));
            Assert.That(Vector2.Distance(firesFrom.Value.Position2, Landing), Is.LessThan(0.01f));
            Assert.That(hits.Select(h => h.At), Is.EqualTo(new[] { 23.22f, 24.29f, 25.36f, 26.43f, 27.5f }).Within(0.05f));
            Assert.That(hits.Select(h => Turn(h.Rotation, atTheFarthest)), Is.All.EqualTo(0f).Within(0.01f), "one direction for all five");
            Assert.That(hits.Select(h => h.Position), Is.All.EqualTo(Landing).Using<Vector2>((a, b) => Vector2.Distance(a, b) < 0.05f));
        });
    }

    // From 21.0 the main tank, his target, stands on (5, -15), 49 degrees north of the line due west and 19.8 y from
    // where he landed, and the off tank due west on (-17.6, 0.2), 35.6 y off and the farthest: the ray goes at the off
    // tank, out of its reach, and the main tank is outside its edge. Nobody dies.
    [Test]
    public void TheRayGoesAtTheFarthestAndNotAtHisTarget()
    {
        var watch = new Watch();
        PartyRole? target = null;
        var run = TheStage.Run(MeleeDpsA, probe: p =>
        {
            watch.See(p);
            if (p.Crossed(21f))
            {
                Put(p, MainTank, 5f, -15f);
                Put(p, OffTank, -17.6f, 0.2f);
            }
            if (p.Crossed(22.55f)) target = Seat(Stage.Fight(p).BruteJustice.Target);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(target, Is.EqualTo(MainTank), "his target as the ray starts");
            Assert.That(Turn(watch.Sent("ability", P2ActionId.ApocalypticRay).Single().Rotation, Facing(Landing, new Vector2(-17.6f, 0.2f))), Is.Zero.Within(0.01f));
        });
    }

    // The tanks stand due west of where he landed from 21.0, so the ray goes west; M1 steps into it at 22.0.
    [TestCase(25.4f, 0f, true)]
    [TestCase(25.6f, 0f, false)]
    [TestCase(15f, 44f, true)]
    [TestCase(15f, 46f, false)]
    public void TheRayIsAQuarterCircleTwentyFivePointFiveYalmsDeep(float fromHim, float offItsLine, bool kills)
    {
        var radians = offItsLine * MathF.PI / 180f;
        var spot = Landing + fromHim * new Vector2(-MathF.Cos(radians), MathF.Sin(radians));
        var run = TheStage.Run(MeleeDpsA, takeovers: new Takeover(22f, spot), probe: TanksDueWestOfTheLanding);

        if (kills) TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.ApocalypticRayHit, 23.4f, TeaP2Actions.CaughtInTheRay);
        else Assert.That(run.Passed, run.ToString);
    }

    // M1 steps into the middle at 24.5, after the second hit, 18 y down the ray.
    [Test]
    public void ASeatThatWalksInAfterTheSecondHitDiesOfTheThird()
    {
        var run = TheStage.Run(MeleeDpsA, takeovers: new Takeover(24.5f, Vector2.Zero));

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.ApocalypticRayHit, 25.54f, TeaP2Actions.CaughtInTheRay);
    }

    [Test]
    public void ASeatOnHisCentreIsInTheRay()
    {
        var run = TheStage.Run(MeleeDpsA, takeovers: new Takeover(22f, Landing));

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.ApocalypticRayHit, 23.4f, TeaP2Actions.CaughtInTheRay);
    }

    // The main tank walks past the rim at 21.0: his target dead, he fires at the farthest all the same, the off tank at
    // the west wall, and not the way he faces, down his leap.
    [Test]
    public void WithHisTargetDeadTheRayStillGoesAtTheFarthest()
    {
        var watch = new Watch();
        var run = TheStage.Run(MainTank, takeovers: new Takeover(21f, new Vector2(-21f, 0f)), probe: watch.See);

        Assert.That(run.Deaths.Select(d => d.Role), Is.EqualTo(new[] { MainTank }), run.ToString);
        var leap = watch.Sent("ability", P2ActionId.SuperJumpLanding).Single();
        var hits = watch.Sent("ability", P2ActionId.ApocalypticRayHit);
        Assert.That(hits, Is.Not.Empty);
        Assert.That(hits.Select(h => Turn(h.Rotation, Facing(Landing, Stage.ForThePunch[OffTank]))), Is.All.EqualTo(0f).Within(0.01f));
        Assert.That(MathF.Abs(Turn(leap.Rotation, Facing(Landing, Stage.ForThePunch[OffTank]))), Is.GreaterThan(1f), "not down his leap");
    }

    // M1 stands in it, 18 y down it, from 22.0 to the end.
    [Test]
    public void GodmodeHearsOfASeatInTheRayOnceForEachHit()
    {
        IReadOnlyList<string> chat = [];
        var run = new Stage { GodMode = true }.Run(MeleeDpsA, takeovers: new Takeover(22f, Vector2.Zero), probe: p => chat = p.Chat.ToList());

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(chat.Count(line => line.Contains(TeaP2Actions.CaughtInTheRay)), Is.EqualTo(5), () => string.Join(Environment.NewLine, chat));
    }

    // -- The end --

    // Neither dies in the fight: brought down, each turns untargetable, leaves the enemy list and fades out, gone 1.3 s
    // later.
    [Test]
    public void BothFallAtTwentyEightPointThreeAndLeaveWithoutDying()
    {
        var seen = new List<(bool Fallen, Boss BruteJustice, Boss CruiseChaser)>();
        var run = TheStage.Run(MainTank, probe: p =>
        {
            var fight = Stage.Fight(p);
            foreach (var at in new[] { 28.2f, 28.4f, 29.7f })
                if (p.Crossed(at)) seen.Add((fight.Fallen, Boss.Of(fight.BruteJustice.Enemy!), Boss.Of(fight.CruiseChaser.Enemy!)));
        });

        Assert.That(run.Passed, run.ToString);
        var standing = new Boss(Dead: false, Targetable: true, Listed: true, There: true);
        var leaving = standing with { Targetable = false, Listed = false };
        var gone = leaving with { There = false };
        Assert.That(seen, Is.EqualTo(new[] { (false, standing, standing), (true, leaving, leaving), (true, gone, gone) }));
    }

    private sealed record Boss(bool Dead, bool Targetable, bool Listed, bool There)
    {
        public static Boss Of(SimEnemy enemy) => new(enemy.Dead, enemy.Targetable, enemy.InEnemyList, enemy.IsActive);
    }

    // M1 steps into the ray at 27.0, after its fourth hit, for its fifth alone, at 27.5.
    [Test]
    public void ASeatTheFifthHitCatchesDiesOfIt()
    {
        var run = TheStage.Run(MeleeDpsA, takeovers: new Takeover(27.0f, Vector2.Zero));

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, P2ActionId.ApocalypticRayHit, 27.68f, TeaP2Actions.CaughtInTheRay);
    }

    // Brute Justice fires the ray at the farthest, M1, 19 y south of him, the others 18 y north and nearer. Its first hit
    // goes out at 2.62 and both fall at 2.7: the death it dealt still comes, at 2.8.
    [Test]
    public void ADeathARayHitDealtBeforeTheFallStillComesAfterIt()
    {
        var run = TeaP2BjccTankTests.Bosses((world, fight) =>
        {
            world.Events.Add(1f, () => TimelineRun.Place(world, MeleeDpsA, 0f, 19f));
            fight.ApocalypticRay(2f);
            fight.BothFall(2.7f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Sent("ability", P2ActionId.ApocalypticRayHit).Select(hit => hit.Time), Is.EqualTo(new[] { 2.62f }).Within(TimelineRun.FrameLate));
        Assert.That(run.Deaths.Select(death => (death.Role, death.ActionId)), Is.EqualTo(new[] { (MeleeDpsA, (uint?)P2ActionId.ApocalypticRayHit) }), run.ToString);
        Assert.That(run.Deaths[0].Time, Is.EqualTo(2.8f).Within(0.05f), run.ToString);
    }

    // The ray starts at 2.0, at the party 18 y north, and both fall at 4.0: its hits at 2.62 and 3.69 go out, the three
    // after the fall do not.
    [Test]
    public void NoRayHitGoesOutOnceBothHaveFallen()
    {
        var run = TeaP2BjccTankTests.Bosses((_, fight) =>
        {
            fight.ApocalypticRay(2f);
            fight.BothFall(4f);
        });

        Assert.That(run.Failure, Is.Null, run.ToString);
        Assert.That(run.Sent("ability", P2ActionId.ApocalypticRayHit).Select(hit => hit.Time), Is.EqualTo(new[] { 2.62f, 3.69f }).Within(TimelineRun.FrameLate));
    }

    // -- The rim, the start, the scenario --

    [Test]
    public void GoingPastTheRimKills()
    {
        var run = TheStage.Run(MeleeDpsA, takeovers: new Takeover(3f, new Vector2(0f, 20.5f)));

        TeaP1LimitCutScenarioTests.AssertFirstDeath(run, MeleeDpsA, SimCharacterDeathExtensions.Environment, 3f, TeaZone.WentPastTheRim);
    }

    [Test]
    public void AStartAtSuperJumpHasBothBossesSeenTargetableAndListedAndOnTheirTanksFromHalfASecond()
    {
        var watch = new Watch();
        var states = new List<(bool BruteJusticeUp, bool CruiseChaserUp, PartyRole? BruteJusticesTarget, PartyRole? CruiseChasersTarget)>();
        var helpers = -1;
        var run = TheStage.Run(MainTank, stopAt: 1.2f, probe: p =>
        {
            watch.See(p);
            var fight = Stage.Fight(p);
            foreach (var at in new[] { 0.3f, 1f })
                if (p.Crossed(at))
                    states.Add((Shown(fight.BruteJustice.Enemy), Shown(fight.CruiseChaser.Enemy), Seat(fight.BruteJustice.Target), Seat(fight.CruiseChaser.Target)));
            if (p.Crossed(0.3f)) helpers = p.World.Children.OfType<SimEnemy>().Count(enemy => enemy.IsActive && enemy.BNpcBaseId == P2BNpcBaseId.Helper);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.Multiple(() =>
        {
            Assert.That(states, Is.EqualTo(new[] { (true, true, (PartyRole?)null, (PartyRole?)null), (true, true, MainTank, OffTank) }));
            Assert.That(watch.Targets(P2BNpcBaseId.BruteJustice), Is.EqualTo(new[] { (0.5f, MainTank) }).Using<(float, PartyRole)>(TimeAndSeat), "Brute Justice shows whom he is on");
            Assert.That(watch.Targets(P2BNpcBaseId.CruiseChaser), Is.EqualTo(new[] { (0.5f, OffTank) }).Using<(float, PartyRole)>(TimeAndSeat), "Cruise Chaser shows whom he is on");
            Assert.That(helpers, Is.EqualTo(TeaReplayData.DutyInitData.HelperPool.Count), "the zone's own, and no more");
        });
    }

    // The zone sets every arena slot as a run starts, slot 7 as the pull has it; J Kick changes that one, and a start after
    // it changes it at once, in the same frame.
    [Test]
    public void AStartAtSuperJumpFindsTheArenaAsJKickLeftIt()
    {
        var watch = new Watch();
        var run = TheStage.Run(MainTank, stopAt: 1f, probe: watch.See);

        Assert.That(run.Passed, run.ToString);
        var zones = TeaConstants.ArenaStates.Select((state, i) => ((byte)(i + 1), ((uint)state << 16) | state));
        Assert.That(watch.MapEffects().Select(effect => (effect.Slot, effect.Flags)),
            Is.EqualTo(zones.Append((P2MapEffect.JKickSlot, P2MapEffect.JKick))));
        Assert.That(watch.MapEffects().Select(effect => effect.At), Is.All.EqualTo(0f).Within(0.001f));
    }

    [Test]
    public void ItIsAPartyOnlyScenarioInTheP2PhaseAfterLivingLiquid()
    {
        IScenario scenario = new TeaP2BjccScenario();
        var catalog = ScenarioCatalog.Create().Scenarios.Select(s => s.FullName()).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(scenario.DisplayName(), Is.EqualTo("P2 BJCC"), "the menu's label");
            Assert.That(scenario.FullName(), Is.EqualTo("The Epic of Alexander — P2 BJCC"));
            Assert.That(scenario.Phase, Is.SameAs(TeaZone.P2));
            Assert.That((scenario.Phase.Bgm, scenario.Phase.Weather), Is.EqualTo(((ushort)723, (byte?)105)));
            Assert.That(scenario.Phase.Zone, Is.SameAs(TeaZone.Instance));
            Assert.That(scenario.SupportsSolo, Is.False);
            Assert.That(scenario.SupportsMultiplayer, Is.False);
            Assert.That(scenario.HasPerPlayerSettings, Is.True);
            Assert.That(scenario.AiStrats.Select(strat => (strat.Name, strat.Group)), Is.EqualTo(new[] { ("[LPDU] Light PF", "EU") }));
            Assert.That(scenario.SettingsConflicts, Is.Empty);
            Assert.That(catalog.IndexOf("The Epic of Alexander — P2 BJCC"), Is.EqualTo(catalog.IndexOf("The Epic of Alexander — P1 Living Liquid") + 1));
            Assert.That(TeaP2BjccParts.Whole, Is.EqualTo(new TeaP2BjccParts(TeaP2BjccPart.Chakrams, TeaP2BjccPart.SuperJump)), "a run from J Kick to the fall");
        });
    }

    // -- Support --

    // The tanks due west of the landing from 21.0, after it, so the ray that starts at 22.6 goes due west.
    private static void TanksDueWestOfTheLanding(ScenarioProbe p)
    {
        if (!p.Crossed(21f)) return;
        Put(p, MainTank, -17f, 0f);
        Put(p, OffTank, -17.6f, 0.2f);
    }

    internal static void Put(ScenarioProbe p, PartyRole role, float x, float z)
    {
        var member = p.Member(role)!;
        member.StopMoving();
        member.SetPosition(new Vector3(x, 0f, z));
    }

    private static bool Shown(SimEnemy? boss)
        => boss is { IsActive: true, Targetable: true, InEnemyList: true } && boss.SpawnConfig.Visibility == SpawnVisibility.Visible;

    internal static PartyRole? Seat(SimCharacter? member) => (member as ISimPartyMember)?.Role;

    // The signed turn from `to` to `rotation`, in radians.
    internal static float Turn(float rotation, float to) => TeaP1LivingLiquidScenarioTests.Turn(rotation, to);

    // The rotation of someone at `from` looking at `at`, in Placement's convention.
    internal static float Facing(Vector2 from, Vector2 at) => TeaP1LivingLiquidScenarioTests.Facing(from, at);

    internal static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static bool TimeAndActor((float At, string Actor) a, (float At, string Actor) b) => MathF.Abs(a.At - b.At) < 0.05f && a.Actor == b.Actor;

    private static bool TimeAndSeat((float At, PartyRole Seat) a, (float At, PartyRole Seat) b) => MathF.Abs(a.At - b.At) < 0.05f && a.Seat == b.Seat;

    // One cast or ActionEffect the run sent: when, by which actor, from which scenario-local spot facing where, and (an
    // ActionEffect) the seats it hit.
    internal sealed record Sent(float At, string Actor, uint ActionId, Vector2 Position, float Rotation, IReadOnlyList<PartyRole> Hits);

    // Reads what a run sent to the fakes, once it has ended.
    internal sealed class Watch
    {
        private FakeGame? fake;
        private Dictionary<string, PartyRole> seats = [];

        public void See(ScenarioProbe p)
        {
            fake ??= p.Fake;
            if (seats.Count == 0) seats = PerRole.All.ToDictionary(role => p.Member(role)!.EntityId.ToString("X8"), role => role);
        }

        // "cast" rows are bars starting, "ability" rows ActionEffects; in time order.
        public IReadOnlyList<Sent> Sent(string kind, params uint[] actionIds)
        {
            var origin = TeaZone.Instance.Origin;
            return fake!.Timeline.Rows
                .Where(row => row["kind"] == kind && actionIds.Any(id => row["id"] == id.ToString()))
                .Select(row => new Sent(Float(row["t"]), row["actor"], uint.Parse(row["id"]),
                    new Vector2(Float(row["x"]) - origin.X, Float(row["z"]) - origin.Z), Float(row["rot"]),
                    row.GetValueOrDefault("targets", "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(seats.ContainsKey).Select(id => seats[id]).ToList()))
                .ToList();
        }

        // When each target of `actionId` was shown its damage.
        public IReadOnlyList<float> DamageShown(uint actionId)
            => fake!.Timeline.Rows.Where(row => row["kind"] == "impact" && row["id"] == actionId.ToString()).Select(row => Float(row["t"])).ToList();

        public IReadOnlyList<(float At, uint Line)> Spoken()
            => fake!.Timeline.Rows.Where(row => row["kind"] == "battle_talk").Select(row => (Float(row["t"]), uint.Parse(row["id"]))).ToList();

        public IReadOnlyList<string> Spawned(uint bnpcBaseId)
            => fake!.Timeline.Rows.Where(row => row["kind"] == "spawn" && row["id"] == bnpcBaseId.ToString()).Select(row => row["actor"]).ToList();

        // The boss the one actor of `bnpcBaseId` was spawned as a part of, and as which of its parts.
        public (string Boss, int Slot) PartOf(uint bnpcBaseId)
        {
            var spawn = fake!.Timeline.Rows.Single(row => row["kind"] == "spawn" && row["id"] == bnpcBaseId.ToString());
            var slot = spawn["detail"].Split(' ').SingleOrDefault(field => field.StartsWith("part_slot=", StringComparison.Ordinal))?["part_slot=".Length..];
            return (spawn.GetValueOrDefault("target", ""), slot is null ? -1 : int.Parse(slot));
        }

        // Each arena slot set one by one, in order.
        public IReadOnlyList<(float At, byte Slot, uint Flags)> MapEffects()
            => fake!.Timeline.Rows.Where(row => row["kind"] == "map_effect")
                .Select(row => (Float(row["t"]), byte.Parse(row["id"]),
                    Convert.ToUInt32(row["detail"].Split(' ').Single(field => field.StartsWith("flags=", StringComparison.Ordinal))["flags=".Length..], 16)))
                .ToList();

        // Each target the first actor of `bnpcBaseId` was shown turning to, and when.
        public IReadOnlyList<(float At, PartyRole Target)> Targets(uint bnpcBaseId)
        {
            var actor = Spawned(bnpcBaseId).First();
            return fake!.Timeline.Rows
                .Where(row => row["kind"] == "ac_target" && row["actor"] == actor && row["id"] == "0x32")
                .Select(row => (Float(row["t"]), seats[row["target"]]))
                .ToList();
        }

        // When `actor` was sent an ActorControl of `category`, with its first argument.
        public IReadOnlyList<(float At, string Argument)> ActorControls(string actor, uint category)
            => fake!.Timeline.Rows
                .Where(row => row["kind"] is "ac" or "ac_self" && row["actor"] == actor && row["id"] == $"0x{category:X}")
                .Select(row => (Float(row["t"]), row["p"].Split(',')[0]))
                .ToList();

        // When `actor` was sent an ActorControl of `category`, with its first two arguments.
        public IReadOnlyList<(float At, uint First, uint Second)> ActorControlPairs(string actor, uint category)
            => fake!.Timeline.Rows
                .Where(row => row["kind"] is "ac" or "ac_self" && row["actor"] == actor && row["id"] == $"0x{category:X}")
                .Select(row => (Float(row["t"]), Argument(row["p"], 0), Argument(row["p"], 1)))
                .ToList();

        private static uint Argument(string arguments, int index)
            => arguments.Split(',') is var each && index < each.Length && each[index].Length > 0 ? Convert.ToUInt32(each[index], 16) : 0;

        // The name a pooled helper was last shown under and the actor it was last linked to, as of `at`: what the
        // client shows for a cast of its then.
        public (uint Name, uint Owner) ShownFor(string actor, float at)
        {
            uint Last(uint category) => ActorControls(actor, category).Where(row => row.At <= at + 0.001f).Select(row => Convert.ToUInt32(row.Argument, 16)).LastOrDefault();
            return (Last(0x62), Last(0x1A1));
        }

        // An actor's entity id, as the timeline names it.
        public static uint EntityId(string actor) => Convert.ToUInt32(actor, 16);

        // When `seat` gained `statusId`, and for how long.
        public IReadOnlyList<(float At, float Seconds)> Gained(PartyRole seat, ushort statusId)
        {
            var actor = seats.Single(pair => pair.Value == seat).Key;
            return fake!.Timeline.Rows
                .Where(row => row["kind"] == "status_gain" && row["actor"] == actor && row["id"] == statusId.ToString())
                .Select(row => (Float(row["t"]), Float(row["detail"].Split(' ')[0]["dur=".Length..])))
                .ToList();
        }

        // Each bar of `actionId` as it started, by which actor, and how long the client shows it.
        public IReadOnlyList<(float At, string Actor, float Bar)> Bars(uint actionId)
            => fake!.Timeline.Rows
                .Where(row => row["kind"] == "cast" && row["id"] == actionId.ToString())
                .Select(row => (Float(row["t"]), row["actor"], Float(row["detail"].Split(' ')[0]["cast=".Length..].TrimEnd('s'))))
                .ToList();

        public PartyRole SeatOf(string actor) => seats[actor];

        public string ActorOf(PartyRole seat) => seats.Single(pair => pair.Value == seat).Key;

        // How many event objects of `eobjId` were spawned.
        public int EventObjects(uint eobjId) => fake!.Timeline.Rows.Count(row => row["kind"] == "eobj_spawn" && row["id"] == eobjId.ToString());

        // When and where each event object of `eobjId` was spawned, in order.
        public IReadOnlyList<(float At, Vector2 Position)> EventObjectsSpawned(uint eobjId) => Placed("eobj_spawn", eobjId);

        // When and where each actor of `bnpcBaseId` was spawned, in order.
        public IReadOnlyList<(float At, Vector2 Position)> SpawnedAt(uint bnpcBaseId) => Placed("spawn", bnpcBaseId);

        private IReadOnlyList<(float At, Vector2 Position)> Placed(string kind, uint id)
        {
            var origin = TeaZone.Instance.Origin;
            return fake!.Timeline.Rows.Where(row => row["kind"] == kind && row["id"] == id.ToString())
                .Select(row => (Float(row["t"]), new Vector2(Float(row["x"]) - origin.X, Float(row["z"]) - origin.Z)))
                .ToList();
        }

        // When `actor` first joined the enemy list the client shows; NaN if never.
        public float EnemyListed(string actor)
            => fake!.Timeline.Rows.Where(row => row["kind"] == "enemy_list" && row["actor"] == actor && row["id"] == "1")
                .Select(row => Float(row["t"])).DefaultIfEmpty(float.NaN).First();

        private static float Float(string value) => float.Parse(value, CultureInfo.InvariantCulture);
    }
}
