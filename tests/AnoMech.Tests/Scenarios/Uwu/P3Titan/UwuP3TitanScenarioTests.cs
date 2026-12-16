using System;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.Uwu.P3Titan;
using NUnit.Framework;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Pinned so: Ifrit fell north-west of west, his light at (-9.24, -3.83). Titan lands in the middle (Geocrush 5.27),
// the main tank takes the busters on C (0, 7). He jumps east to (14, 0) (Geocrush 35.40), so the jump frame is the
// world's: bombs at (-11, 11), (-11, -11), (-5, 5), (-5, -5) and (-12, -5) bury at 41.17 and burst at 46.48 (the sixth,
// (-12, 5), at 54.53); Upheaval goes off at 43.95. Gaols on the off tank, M2 and R2 (jailed at 51.26), their Granite
// Impact at 71.1. He jumps north for the second time (Geocrush 89.72) and the floor shrinks to 12 y at 91.04; H1's gaol
// is at the middle, Titan 2.6 y from it and his Landslide aimed at it goes off at 106.77. The merry-go-round's first
// bomb drops north-east (3, -3): it buries at 129.21 and bursts at 134.53. He falls at 175 and drops his light where he
// stands (-1.81, -4.98) at 177.02.
public class UwuP3TitanScenarioTests
{
    private static readonly Vector2 IfritsLight = new(-9.24f, -3.83f);
    private static readonly Vector2 TitansLight = new(-1.81f, -4.98f);

    private static NegativeRun<UwuP3TitanScenario> Titan(PartyRole player, Action<UwuP3TitanStateOverrides>? tweak = null)
        => Negative<UwuP3TitanScenario>(player)
            .Overrides<UwuP3TitanStateOverrides>(o =>
            {
                o.FirstJump = UwuP3Cardinal.East;
                o.SecondJump = UwuP3Cardinal.North;
                o.HealerGaol = UwuP3Healer.H1;
                o.IfritFellPin = 0;
                o.SafeSidePin = 1;
                o.GaolTargetsPin = [OffTank, MeleeDpsB, CasterDps];
                o.FirstMerryGoRoundBombPin = 0;
                tweak?.Invoke(o);
            });

    // Ifrit's arena and track until 2.23 s after Earthen Fury hits, as in the user's pulls; then Titan's.
    [Test]
    public void TheArenaAndTrackStayIfritsUntilEarthenFuryHasHit()
        => UwuArenaTurns.AssertTurn(typeof(UwuP3TitanScenario),
            opensOn: (UwuZone.IfritsWeather, UwuZone.IfritsTrack),
            turnsTo: (UwuZone.TitansWeather, UwuZone.TitansTrack),
            at: 13.22f, stopAt: 20f);

    [Test]
    public void TheOtherRangedTakingIfritsLightFails()
        => Titan(PhysRangedDps)
            .TeleportAt(6.0f, to: IfritsLight)
            .ShouldFail();

    [Test]
    public void StandingAwayFromTheWallDiesToTheLandingGeocrush()
        => Titan(MeleeDpsA)
            .TeleportAt(3.0f, to: new(0f, 7f))
            .ShouldKill(ActionId.GeocrushLanding, MeleeDpsA);

    // The landing kills all but those right on the wall, as the user's logs show: 16.5 y out of 19.4 is too close.
    [Test]
    public void StandingJustInsideTheWallDiesToTheLandingGeocrush()
        => Titan(MeleeDpsA)
            .TeleportAt(3.0f, to: new(0f, -16.5f))
            .ShouldKill(ActionId.GeocrushLanding, MeleeDpsA);

    [Test]
    public void StandingBesideTheMainTankDiesToRockBuster()
        => Titan(MeleeDpsA)
            .TeleportAt(18.5f, to: new(1f, 6.5f))
            .ShouldKill(ActionId.RockBuster, MeleeDpsA);

    [Test]
    public void StayingOnYourWeightOfTheLandDies()
        => Titan(MeleeDpsA, o => o.WeightTargetsPin = [[MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps]])
            .FreezeAt(24.5f)
            .ShouldKill(ActionId.WeightOfTheLand, MeleeDpsA)
            .ShouldKillNoOneElse();

    [Test]
    public void StayingInTheMiddleDiesToTheJumpGeocrush()
        => Titan(RegenHealer)
            .TeleportAt(33.5f, to: Vector2.Zero)
            .ShouldKill(ActionId.GeocrushJump, RegenHealer);

    // 21 y from where he lands, 7 y past the middle, still dies: the jump kills inside 22 y.
    [Test]
    public void StoppingShortPastTheMiddleDiesToTheJumpGeocrush()
        => Titan(RegenHealer)
            .TeleportAt(33.5f, to: new(-7f, 0f))
            .ShouldKill(ActionId.GeocrushJump, RegenHealer);

    [TestCase(-11f, 11f, 40.5f)]
    [TestCase(-5f, -5f, 40.5f)]
    [TestCase(-12f, 5f, 48.9f)]
    public void StandingOnABombDiesToBury(float x, float z, float at)
        => Titan(RegenHealer)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(ActionId.Bury, RegenHealer);

    // After Upheaval's knockback has landed.
    [TestCase(-11f, -11f, 45.8f)]
    [TestCase(-5f, 5f, 45.8f)]
    public void StandingOnABombDiesToBurst(float x, float z, float at)
        => Titan(RegenHealer)
            .TeleportAt(at, to: new(x, z))
            .ShouldKill(ActionId.Burst, RegenHealer);

    [Test]
    public void UpheavalFromTheWrongSideThrowsYouIntoABurst()
        => Titan(RegenHealer)
            .TeleportAt(43.5f, to: new(10.2f, -0.6f))
            .ShouldKill(ActionId.Burst, RegenHealer);

    [Test]
    public void PrisonerOutOfTheChainWipesToGraniteImpact()
        => Titan(OffTank)
            .TeleportAt(50.8f, to: new(5.4f, 8f))
            .ShouldKill(ActionId.GraniteImpactLong, PerRole.All);

    [Test]
    public void StandingOffTheSecondShrunkenFloorFalls()
        => Titan(RegenHealer)
            .TeleportAt(91.5f, to: new(0f, 12.8f))
            .ShouldKill(TheEnvironment, RegenHealer);

    [Test]
    public void StandingInTheLandslideAimedAtTheHealersGaolFalls()
        => Titan(MeleeDpsA)
            .TeleportAt(105.5f, to: new(0f, 6f))
            .ShouldKill(TheEnvironment, MeleeDpsA);

    [Test]
    public void StandingOnTheFirstMerryGoRoundBombDiesToBury()
        => Titan(CasterDps)
            .TeleportAt(128.6f, to: new(3f, -3f))
            .ShouldKill(ActionId.Bury, CasterDps);

    [Test]
    public void StandingBesideTheFirstMerryGoRoundBombDiesToBurst()
        => Titan(CasterDps)
            .TeleportAt(133.8f, to: new(5.5f, -5.5f))
            .ShouldKill(ActionId.Burst, CasterDps);

    [Test]
    public void TheOtherMeleeTakingTitansLightFails()
        => Titan(MeleeDpsB)
            .TeleportAt(176.0f, to: TitansLight)
            .ShouldFail();

    [Test]
    public void NobodyTakingTitansLightFails()
        => Titan(MeleeDpsA)
            .TeleportAt(176.5f, to: new(0f, 10f))
            .ShouldFail();
}
