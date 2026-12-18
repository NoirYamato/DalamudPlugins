using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Tea;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P3AlexanderPrime.TeaP3AlexanderPrimePart;
using static AnoMech.Scenarios.Tea.TeaP3Constants;
using Stage = AnoMech.Tests.TeaP3AlexanderPrimeStage;

namespace AnoMech.Tests;

// The Inception part on its own, played with no strat (TeaP3AlexanderPrimeStage, whose header has the timeline): everyone
// is put where the fight asks, and a test moves one seat into one mistake. By the stage's default pins he stands north, the
// orbs go to M1 (east), M2 (north-east), R1 (north-west) and R2 (west), the crystals to MT (inner east), OT (outer west), H1
// (outer east) and H2 (inner west); OT takes the first flame and MT the second; Restraining Order is on MT and M1, Shared
// Sentence on R1, the Assaults on M2 and R2; Sacrament comes from 22.5 degrees, so the tanks and R1 stack east-south-east
// and the rest west-north-west; the swords go at H1, H2 and M1 round Cruise Chaser in the middle, and Super Jump at the
// off tank at the east wall.
public class TeaP3AlexanderPrimeInceptionTests
{
    private static readonly Stage AtInception = new() { First = Inception, Last = Inception };

    private const float TheCrystalsDrop = 26.23f;
    private const float TheCrystalsTouchingGoOff = 27.94f;
    private const float TheOrbsLeftBurst = 32.32f;
    private static readonly float[] FlamesGoOut = [37.59f, 39.61f, 41.63f];
    private const float ThePlaintsAreJudged = 57.15f;
    private const float APlaintsDeathShowsAfter = 0.7f;
    private const float SacramentGoesOff = 57.45f;
    private static readonly float[] SwordsGoOut = [63.46f, 64.53f, 65.60f];
    private const float ASwordsDeathShowsAfter = 0.3f;
    private static readonly float[] SpearsGoOut = [84.05f, 86.15f, 88.25f];
    private const float TheTimelineEnds = 92.42f;

    // -- Nobody dead --

    [Test]
    public void AnInceptionRunPlaysThePartWithNobodyDeadAndEndsASecondAfterItsLastLine()
    {
        var run = AtInception.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(TheTimelineEnds + 0.9f, TheTimelineEnds + 1.1f), "a second after the part's end");
    }

    // Rotation r gives the orbs to the four seats from the r-th on, the Restraining Order to the main tank on even r, the
    // damage dealers' futures turned by r, and Sacrament spot r.
    [Test]
    public void EveryDealingSurvivesOnEitherSide([Range(0, 7)] int rotation, [Values] bool north)
    {
        PartyRole[] damageDealers = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        var stage = new Stage
        {
            First = Inception,
            Last = Inception,
            HeNorth = north,
            OrbHolders = Enumerable.Range(rotation, 4).Select(k => PerRole.All[k % 8]).ToList(),
            RestrainingOrderTank = rotation % 2 == 0 ? MainTank : OffTank,
            RestrainingOrderDps = damageDealers[rotation % 4],
            SharedSentence = damageDealers[(rotation + 1) % 4],
            SacramentSpot = rotation,
        };
        var run = stage.Run((PartyRole)rotation);

        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void AWholeRunGoesOnFromTheStasisIntoInceptionWithNobodyDead()
    {
        var run = new Stage { First = Stasis, Last = Inception }.Run(MainTank);

        Assert.That(run.Passed, run.ToString);
        Assert.That(run.Elapsed, Is.InRange(42.03f + TheTimelineEnds + 0.9f, 42.03f + TheTimelineEnds + 1.1f));
    }

    // -- The orbs --

    // H1, its crystal dropped, waits beside M2, on its red dot, for M2's orb.
    [Test]
    public void ASeatInAnotherSeatsPlasmasphereDiesOfIt()
    {
        var run = AtInception.Run(MainTank, takeovers: new Takeover(26.5f, TeaP3AlexanderPrimePlan.OrbHolderSpot(1) - new Vector2(2.2f, 0f), Bot: RegenHealer));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (RegenHealer, TeaP3Plasmaspheres.CaughtInAnotherPlasmasphere) }),
            run.ToString);
    }

    // M1 meets its orb as it comes in over the rim, before its first shrink.
    [Test]
    public void ANonTankThatTakesItsOrbBeforeItShrankDiesOfIt()
    {
        var run = AtInception.Run(MainTank, takeovers: new Takeover(19.0f, OnTheFirstOrbsWayIn, Bot: MeleeDpsA));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (MeleeDpsA, TeaP3Plasmaspheres.AnUnshrunkPlasmasphere) }),
            run.ToString);
        Assert.That(first[0].Time, Is.LessThan(21.18f + P3Duration.AetheroplasmDeathShowsAfter));
    }

    // The same with the off tank on that orb: before its first shrink the blast is a tank buster, and a tank lives through
    // it. (Its blast, by the rim, then overlaps a later one, which is another mistake: the run stops before it.)
    [Test]
    public void ATankThatTakesItsOrbBeforeItShrankLivesThroughIt()
    {
        var stage = new Stage { First = Inception, Last = Inception, OrbHolders = [OffTank, MeleeDpsB, PhysRangedDps, CasterDps] };
        var blastAt = float.NaN;
        var run = stage.Run(MainTank, stopAt: 23f, probe: p =>
        {
            if (float.IsNaN(blastAt) && Stage.Fight(p).Plasmaspheres.Blasts.Count > 0) blastAt = p.Time;
        }, takeovers: new Takeover(19.0f, OnTheFirstOrbsWayIn, Bot: OffTank));

        Assert.That(run.Deaths, Is.Empty, run.ToString);
        Assert.That(blastAt, Is.LessThan(21.18f), "its orb went off before its first shrink");
    }

    // 3.5 y along the first orb's way from its spawn, past the rim, to its player waiting beside him.
    private static Vector2 OnTheFirstOrbsWayIn
    {
        get
        {
            var spawn = Stage.Flat(P3Geometry.OrbSpawnsWithHimNorth[0]);
            return spawn + Vector2.Normalize(TeaP3AlexanderPrimePlan.OrbHolderBesideHim(0) - spawn) * 3.5f;
        }
    }

    // R1, once the orbs are on their way, waits 9 y from M2's red dot rather than on its own: the two blasts overlap.
    [Test]
    public void TwoBlastsWithin12YOfEachOtherKillTheTwoWhoSetThemOff()
    {
        var run = AtInception.Run(MainTank, takeovers: new Takeover(20.6f, TeaP3AlexanderPrimePlan.OrbHolderSpot(1) - new Vector2(9f, 0f), Bot: PhysRangedDps));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => death.Role), Is.EquivalentTo(new[] { MeleeDpsB, PhysRangedDps }), run.ToString);
        Assert.That(first.Select(Why), Is.All.EqualTo(TeaP3Plasmaspheres.BlastsOverlapped));
    }

    // R2 keeps away from every orb, its own never reaching it.
    [Test]
    public void AnOrbNobodySetsOffBurstsAndKillsItsPlayer()
    {
        var run = AtInception.Run(MainTank, probe: p =>
        {
            var fight = Stage.Fight(p);
            if (p.Time < 19.3f || p.Member(CasterDps) is not { } r2 || !r2.IsAlive()) return;
            var orbs = fight.Plasmaspheres.StillUp.Select(enemy => Stage.Flat(enemy.Position)).ToList();
            if (!orbs.Any(orb => Vector2.Distance(orb, Stage.Flat(r2.Position)) < 6f)) return;
            var others = PerRole.All.Where(seat => seat != CasterDps).Select(seat => Stage.Flat(p.Member(seat)!.Position)).ToList();
            var spot = Enumerable.Range(0, 24).Select(k => Stage.Flat(TeaConstants.Geometry.OnCompass(15f * k, 18f)))
                .Where(at => others.All(other => Vector2.Distance(other, at) > 8f))
                .MaxBy(at => orbs.Min(orb => Vector2.Distance(orb, at)));
            r2.StopMoving();
            r2.SetPosition(new Vector3(spot.X, 0f, spot.Y));
        });

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (CasterDps, TeaP3Plasmaspheres.LetItsPlasmasphereBurst) }),
            run.ToString);
        Assert.That(first[0].Time, Is.EqualTo(TheOrbsLeftBurst + P3Duration.BurstDeathShowsAfter).Within(0.05f));
    }

    // -- The crystals and the True Heart --

    // M1 stands 2 y from MT as MT drops its crystal.
    [Test]
    public void ASeatInAnotherSeatsDroppingCrystalDiesOfIt()
    {
        var run = AtInception.Run(MainTank, takeovers: new Takeover(25.8f, new Vector2(5.3f, 9f), Bot: MeleeDpsA));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (MeleeDpsA, TeaP3TrueHeart.CaughtInAnotherCrystal) }),
            run.ToString);
        Assert.That(first[0].Time, Is.EqualTo(TheCrystalsDrop + P3Duration.CrystalDropDeathShowsAfter).Within(0.05f));
    }

    // H2 drops its crystal 6.8 y from MT's, their zones touching: both go off on their own, out of the heart's reach, which
    // shatters only the other two and walks into him.
    [Test]
    public void TwoCrystalsWhoseZonesTouchGoOffOutOfTheHeartsReachAndItPowersHimUp()
    {
        var shattered = 0;
        var reached = false;
        var run = AtInception.Run(MainTank, probe: p =>
        {
            shattered = Stage.Fight(p).TrueHeart.Shattered;
            reached |= Stage.Fight(p).TrueHeart.ReachedHim;
        }, takeovers: new Takeover(25.0f, new Vector2(-1.5f, 7f), Bot: ShieldHealer));

        Assert.That((shattered, reached), Is.EqualTo((2, true)));
        var first = FirstDeaths(run);
        Assert.That(first.Select(Why), Is.All.EqualTo(TeaP3Inception.PoweredUpPlaint), run.ToString);
        Assert.That(first[0].Time, Is.EqualTo(ThePlaintsAreJudged + APlaintsDeathShowsAfter).Within(0.05f));
    }

    // H1 stays on its crystal as the heart's first step shatters it.
    [Test]
    public void ASeatOnACrystalAsItShattersDiesOfIt()
    {
        var run = AtInception.Run(MainTank, takeovers: new Takeover(30.5f, new Vector2(5.3f, 17.6f), Bot: RegenHealer));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (RegenHealer, TeaP3TrueHeart.ShattersAddedUp) }),
            run.ToString);
    }

    // H1 drops its crystal far east of the heart's walk: three shatter, and the heart walks into him and powers him up, so
    // his Plaints kill whoever they take: Severity the Assaults and Solidarity the Shared Sentence's three.
    [Test]
    public void AHeartShortOfFourShattersPowersHimUpAndHisPlaintsKill()
    {
        var reached = false;
        var run = AtInception.Run(MainTank, probe: p => reached |= Stage.Fight(p).TrueHeart.ReachedHim,
            takeovers: new Takeover(25.0f, new Vector2(16f, 10f), Bot: RegenHealer));

        Assert.That(reached, Is.True, "the heart reached him");
        var first = FirstDeaths(run);
        Assert.That(first.Select(death => death.Role), Is.SupersetOf(new[] { MeleeDpsB, CasterDps }), run.ToString);
        Assert.That(first.Where(death => death.Role is MeleeDpsB or CasterDps).Select(Why), Is.All.EqualTo(TeaP3Inception.PoweredUpPlaint));
        Assert.That(first[0].Time, Is.EqualTo(ThePlaintsAreJudged + APlaintsDeathShowsAfter).Within(0.05f));
    }

    // -- The Flarethrowers --

    // MT, waiting for the second flame, stands in the first's line beyond OT: burnt by it, it then takes its own, which
    // goes back over OT, still burnt too.
    [Test]
    public void ASeatTheFirstFlameBurntDiesOfItsSecondWithWhoeverItBurnsAgain()
    {
        var bruteJustice = new Vector2(-P3Geometry.InceptionRadius, 0f);
        var along = Vector2.Normalize(TeaP3AlexanderPrimePlan.FirstFlameSpot - bruteJustice);
        var behind = bruteJustice + along * 9.5f;
        var run = AtInception.Run(OffTank, takeovers: new Takeover(32.5f, behind, Bot: MainTank));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => death.Role), Is.EquivalentTo(new[] { MainTank, OffTank }), run.ToString);
        Assert.That(first.Select(Why), Is.All.EqualTo(TeaP3Inception.BurntTwice));
        Assert.That(first[0].Time, Is.EqualTo(FlamesGoOut[1] + P3Duration.FlarethrowerDeathShowsAfter).Within(0.05f));
    }

    // -- The Plaints --

    [Test]
    public void TheRestrainingOrdersPairHeldTooCloseDieAsThePlaintsAreJudged()
    {
        var stage = AtInception;
        var tanks = stage.OnTheSacramentSides()[MainTank];
        var run = stage.Run(OffTank, takeovers: new Takeover(51f, tanks + Vector2.Normalize(tanks) * -2.5f, Bot: MeleeDpsA));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => death.Role), Is.EquivalentTo(new[] { MainTank, MeleeDpsA }), run.ToString);
        Assert.That(first.Select(Why), Is.All.EqualTo(TeaPlaints.RestrainingOrderHeldTooClose));
        Assert.That(first[0].Time, Is.EqualTo(ThePlaintsAreJudged + APlaintsDeathShowsAfter).Within(0.05f));
    }

    // The off tank joins the others' side: the Shared Sentence holds two.
    [Test]
    public void ASharedSentenceOfTwoKillsBothAsThePlaintsAreJudged()
    {
        var stage = AtInception;
        var run = stage.Run(MainTank, takeovers: new Takeover(51f, stage.OnTheSacramentSides()[RegenHealer], Bot: OffTank));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => death.Role), Is.EquivalentTo(new[] { MainTank, PhysRangedDps }), run.ToString);
        Assert.That(first.Select(Why), Is.All.EqualTo(TeaPlaints.SharedSentenceTooFew));
    }

    // M2, an Assault, joins the Shared Sentence.
    [Test]
    public void AnAggravatedAssaultInTheSharedSentenceDies()
    {
        var stage = AtInception;
        var run = stage.Run(MainTank, takeovers: new Takeover(51f, stage.OnTheSacramentSides()[PhysRangedDps], Bot: MeleeDpsB));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (MeleeDpsB, TeaPlaints.AggravatedAssaultHitAgain) }), run.ToString);
    }

    // -- Sacrament --

    [Test]
    public void ASeatInSacramentsCrossDies()
    {
        var run = AtInception.Run(MainTank, takeovers: new Takeover(51f, Vector2.Zero, Bot: RegenHealer));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (RegenHealer, TeaP3Inception.CaughtInSacrament) }), run.ToString);
        Assert.That(first[0].Time, Is.EqualTo(SacramentGoesOff + P3Duration.SacramentDeathShowsAfter).Within(0.05f));
    }

    // -- The swords and Super Jump --

    // H2 stands south of H1, which takes the first sword: it is struck, not killed, and the third, at H2 as the last left,
    // takes H1 in too and kills both.
    [Test]
    public void ASeatInAnotherSeatsAlphaSwordIsStruckAndDiesOfALaterOne()
    {
        var struck = false;
        var run = AtInception.Run(MainTank, probe: p =>
        {
            if (p.Crossed(SwordsGoOut[0] + 0.1f)) struck = p.Member(ShieldHealer)!.HasStatus(P3StatusId.PhysicalVulnerabilityUp);
        }, takeovers: new Takeover(58f, new Vector2(0f, 5f), Bot: ShieldHealer));

        var first = FirstDeaths(run);
        Assert.That(struck, "H2 carries the first sword's Physical Vulnerability Up");
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EquivalentTo(new[]
        {
            (RegenHealer, TeaP3Inception.AlphaSwordOnAVulnerable), (ShieldHealer, TeaP3Inception.AlphaSwordOnAVulnerable),
        }), run.ToString);
        Assert.That(first.Select(death => death.Time), Is.All.EqualTo(SwordsGoOut[2] + ASwordsDeathShowsAfter).Within(0.05f));
    }

    // M2, struck by Severity, comes closest to Cruise Chaser, in front of H1, which its sword then strikes.
    [Test]
    public void AnAlphaSwordOnAStruckSeatKillsIt()
    {
        var run = AtInception.Run(MainTank, takeovers: new Takeover(58f, new Vector2(0f, 1.5f), Bot: MeleeDpsB));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (MeleeDpsB, TeaP3Inception.AlphaSwordOnAVulnerable) }),
            run.ToString);
        Assert.That(first[0].Time, Is.EqualTo(SwordsGoOut[0] + ASwordsDeathShowsAfter).Within(0.05f));
    }

    [Test]
    public void ASeatWithin10YOfWhereBruteJusticeLandsDies()
    {
        var run = AtInception.Run(OffTank, takeovers: new Takeover(58f, new Vector2(14f, 0f), Bot: MainTank));

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (MainTank, TeaP3Inception.StoodWhereHeLanded) }), run.ToString);
    }

    // R2, struck by Severity, stands farther from Brute Justice than the off tank, which steps in out of the landing.
    [Test]
    public void SuperJumpOnAStruckNonTankKillsIt()
    {
        var run = AtInception.Run(MainTank, takeovers:
        [
            new Takeover(58f, new Vector2(18f, -7.5f), Bot: CasterDps),
            new Takeover(58f, new Vector2(10f, 0f), Bot: OffTank),
        ]);

        var first = FirstDeaths(run);
        Assert.That(first.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (CasterDps, TeaP3Inception.NonTankUnderAStruckJump) }), run.ToString);
    }

    // -- The second Chastening Heat and its spears --

    [Test]
    public void ANonTankInTheSecondChasteningHeatDies()
    {
        var run = AtInception.Run(MainTank, takeovers: new Takeover(70f, new Vector2(1.8f, -10.3f), Bot: ShieldHealer));

        Assert.That(run.Deaths.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (ShieldHealer, TeaP3Busters.NonTankInChasteningHeat) }),
            run.ToString);
    }

    [Test]
    public void AnOffTankThatTakesTheSecondHeatWithoutItsInvulnerabilityDiesOfTheFirstSpear()
    {
        var run = new Stage { First = Inception, Last = Inception, OffTankInvulnerable = false }.Run(MainTank);

        Assert.That(run.Deaths.Select(death => (death.Role, Why(death))), Is.EqualTo(new[] { (OffTank, TeaP3Busters.DivineSpearOnAVulnerable) }),
            run.ToString);
        Assert.That(run.Deaths[0].Time, Is.EqualTo(SpearsGoOut[0] + P3Duration.DivineSpearDeathShowsAfter).Within(0.05f));
    }

    [Test]
    public void HeTakesTheOffTankForTheSecondHeatOnceItProvokes()
    {
        var targets = new List<PartyRole>();
        var run = AtInception.Run(MainTank, probe: p =>
        {
            var fight = Stage.Fight(p);
            foreach (var at in SpearsGoOut.Prepend(73.89f))
                if (p.Crossed(at) && fight.Alexander.Target is { } target) targets.Add(SeatOf(p, target));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(targets, Is.EqualTo(new[] { OffTank, OffTank, OffTank, OffTank }));
    }

    // A death's reason, as its rule words it: the run names the action, then the reason in brackets.
    private static string Why(Death death) => death.Cause[(death.Cause.IndexOf('(') + 1)..^1];

    private static List<Death> FirstDeaths(ScenarioRun run)
        => run.Deaths.Count == 0 ? [] : run.Deaths.Where(death => death.Time <= run.Deaths.Min(other => other.Time) + 0.01f).ToList();

    private static PartyRole SeatOf(ScenarioProbe p, SimCharacter member) => PerRole.All.Single(seat => ReferenceEquals(p.Member(seat), member));
}
