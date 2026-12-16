using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P1Fatebreaker;
using NUnit.Framework;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.P1Fatebreaker.FruP1Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The LPDU strat's spots, on the phase's clock from the pull: the party on the spread clock 6.5 to 9.5 y out for both
// Cyclonic Breaks (baits 14.79 and 56.87, then the follow-ups 2.05 s apart), 18 y out for the first Burn Mark (40.77),
// on the safe axis' ends for Utopian Sky (Blasting Zone 49.76, Sinbound 50.55), group one at (0, -12) and group two at
// (0, 12) for the west line (65.27) and Burnout (66.97), both 6.5 y toward the small halos, then 5.5 y off the north
// line and thrown 12 y beside the small halos (Blastburn 73.31, Brightfire 75.36) where Bound of Faith's stacks go off
// (79.32). Fall of Faith's first preys stand 5.6 y north and south of him, the next 7.3 y, and its hits come at 106.48,
// 109.58, 112.08 and 114.58. The towers go off at 146.2, the second Burn Mark at 146.81.
public class FruP1FatebreakerScenarioTests
{
    private static NegativeRun<FruP1FatebreakerScenario> Fatebreaker(PartyRole player, Action<FruP1FatebreakerStateOverrides>? tweak = null)
        => Negative<FruP1FatebreakerScenario>(player)
            .Overrides<FruP1FatebreakerStateOverrides>(o =>
            {
                o.FirstCyclonicBreak = FruP1Element.Lightning;
                o.UtopianSky = FruP1Element.Lightning;
                o.SafeAxis = FruP1Axis.NorthSouth;
                o.SecondCyclonicBreak = FruP1Element.Lightning;
                o.TurnOfTheHeavens = FruP1Element.Fire;
                o.SmallHalos = FruP1Side.East;
                o.BurntStrike = FruP1Element.Lightning;
                o.Towers = FruP1Side.East;
                o.BoundOfFaithPin = [MainTank, ShieldHealer];
                o.FallOfFaithPin = [RegenHealer, ShieldHealer, MainTank, OffTank];
                o.FallOfFaithElementsPin = [FruP1Element.Fire, FruP1Element.Fire, FruP1Element.Fire, FruP1Element.Fire];
                o.TowerCountsPin = [2, 2, 2];
                tweak?.Invoke(o);
            });

    [Test]
    public void StandingStillOnItsBaitAsTheFirstFollowUpGoesOffDies()
        => Fatebreaker(MainTank)
            .FreezeAt(14.85f)
            .ShouldKill(P1ActionId.CyclonicBreakFollowUp, MainTank);

    [Test]
    public void SteppingIntoAGapForTheSecondFollowUpDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(17.5f, to: FruLpduSpot(5.5f, 9.5f))
            .ShouldKill(P1ActionId.CyclonicBreakFollowUp, MeleeDpsA);

    [Test]
    public void ASupportLeftWithoutItsPartnerForSinsmokeDies()
        => Fatebreaker(PhysRangedDps, o => o.FirstCyclonicBreak = FruP1Element.Fire)
            .TeleportAt(15.0f, to: FruLpduSpot(4.5f, 15f))
            .ShouldKill(P1ActionId.SinsmokePairs, MainTank);

    [Test]
    public void StandingBesideTheMarkedTankAsBurnMarkGoesOffDies()
        => Fatebreaker(RegenHealer)
            .TeleportAt(39.5f, to: new(1.5f, -18f))
            .ShouldKill(P1ActionId.BurnMark, RegenHealer);

    [Test]
    public void StandingOnAnAxisWithARaisedSwordDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(45.0f, to: new(16f, 0f))
            .ShouldKill(P1ActionId.BlastingZone, MeleeDpsA);

    [Test]
    public void ALightPartyOneShortOfItsSinboundFireStackDies()
        => Fatebreaker(MainTank, o => o.UtopianSky = FruP1Element.Fire)
            .TeleportAt(45.0f, to: new(0f, 18.5f))
            .ShouldKillSomeone(P1ActionId.SinboundFireIII);

    [Test]
    public void StandingStillOnItsBaitAsTheImagesFirstFollowUpGoesOffDies()
        => Fatebreaker(OffTank)
            .FreezeAt(56.95f)
            .ShouldKill(P1ActionId.CyclonicBreakFollowUp, OffTank);

    [Test]
    public void StayingInTheMiddleForTheWestBurntStrikeDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(64.0f, to: new(0f, -3f))
            .ShouldKill(P1ActionId.BurntStrikeLightning, MeleeDpsA);

    [Test]
    public void StandingInBurnoutsWiderLineDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(65.6f, to: new(6.5f, -8f))
            .ShouldKill(P1ActionId.Burnout, MeleeDpsA);

    [Test]
    public void StandingAmongTheLargeHalosDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(74.5f, to: new(-12f, -5.5f))
            .ShouldKill(P1ActionId.BrightfireLarge, MeleeDpsA);

    [Test]
    public void ALightPartyOneShortOfItsBoundOfFaithStackDies()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(77.0f, to: new(12.5f, 5.5f))
            .ShouldKillSomeone(P1ActionId.SinsmokeBoundOfFaith);

    [Test]
    public void StandingOutsideAFireFallOfFaithsConeLeavesItsStackShort()
        => Fatebreaker(MeleeDpsA)
            .TeleportAt(104.0f, to: new(6f, -3f))
            .ShouldKillSomeone(P1ActionId.Sinblaze);

    [Test]
    public void TwoInOneLightningFallOfFaithsConeDie()
        => Fatebreaker(MeleeDpsB, o => o.FallOfFaithElementsPin = [FruP1Element.Lightning, FruP1Element.Lightning, FruP1Element.Lightning, FruP1Element.Lightning])
            .TeleportAt(104.0f, to: new(2.4f, -5.6f))
            .ShouldKillSomeone(P1ActionId.BowShock);

    [Test]
    public void LeavingItsTowerShortLetsItGoOff()
        => Fatebreaker(RegenHealer)
            .TeleportAt(140.0f, to: new(-11f, 0f))
            .ShouldKillSomeone(P1ActionId.TowerTwoLightning);

    [Test]
    public void AMainTankFarFromTheOffTankLetsTheSecondBurnMarkFindAnotherPlayer()
        => Fatebreaker(MainTank)
            .TeleportAt(145.5f, to: new(-6f, -16f))
            .ShouldKillSomeone(P1ActionId.BurnMark);

    [TestCase(FruP1Element.Fire, P1BNpcBaseId.HaloOfLevin)]
    [TestCase(FruP1Element.Lightning, P1BNpcBaseId.HaloOfFlame)]
    public void TheSmallHalosAreOfTheElementTurnOfTheHeavensIsNot(FruP1Element turn, uint smallHalo)
    {
        uint[]? halosEastToWest = null;
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, 3, new ScenarioRunOptions
        {
            Overrides = o =>
            {
                var overrides = (FruP1FatebreakerStateOverrides)o;
                overrides.TurnOfTheHeavens = turn;
                overrides.SmallHalos = FruP1Side.East;
            },
            Probe = p =>
            {
                if (!p.Crossed(66f)) return;
                var halos = p.World.Children.OfType<SimEnemy>()
                    .Where(enemy => enemy.BNpcBaseId is P1BNpcBaseId.HaloOfFlame or P1BNpcBaseId.HaloOfLevin).ToList();
                halosEastToWest = halos.Where(halo => MathF.Abs(halo.Position.X) > 5f).OrderByDescending(halo => halo.Position.X)
                    .Select(halo => halo.BNpcBaseId).ToArray();
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(halosEastToWest, Is.Not.Null);
        Assert.That(halosEastToWest!.Take(3), Is.All.EqualTo(smallHalo));
        Assert.That(halosEastToWest!.Skip(3), Is.All.Not.EqualTo(smallHalo));
    }

    [Test]
    public void TheMainTankTakesTheFirstPowderMarkTrailAndTheOffTankTheSecond()
    {
        PartyRole? first = null;
        PartyRole? second = null;
        var run = ScenarioRun.Execute(typeof(FruP1FatebreakerScenario), 0, 5, new ScenarioRunOptions
        {
            Probe = p =>
            {
                if (p.Crossed(30f)) first = Marked(p);
                if (p.Crossed(140f)) second = Marked(p);
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(first, Is.EqualTo(MainTank));
        Assert.That(second, Is.EqualTo(OffTank));
    }

    private static PartyRole? Marked(ScenarioProbe p) =>
        PerRole.All.Cast<PartyRole?>().FirstOrDefault(seat => p.Member(seat!.Value)?.HasStatus(P1StatusId.PowderMarkTrail) == true);

    private static System.Numerics.Vector2 FruLpduSpot(float eighths, float ring) => AnoMech.Scenarios.Fru.FruLpdu.Direction(eighths) * ring;
}
