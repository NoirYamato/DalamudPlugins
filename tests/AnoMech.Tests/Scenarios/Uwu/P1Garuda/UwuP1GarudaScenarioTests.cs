using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Uwu.P1Garuda;
using NUnit.Framework;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// The LPDU strat's spots: Garuda pulled on A facing north (0, -7), the main tank north of her (0, -11), the off tank
// south (0, -3.6) and the party at (0, -1). Her song lands on the off tank at 10.7 and its three Great Whirlwinds go off
// there (16.5, 22.7, 28.8). She stands on C (0, 7) facing the main tank east of her (4.5, 7), the party behind her to
// the west (-4, 7.5), the off tank on D with the Spiny Plume. The bubble rises where the Spiny falls (38.7), near D.
// From 63.5 the party stands just south of the middle (0, 2) and the main tank north (0, -3.5); the sisters sing at
// 99.6 with the party on 3; the off tank takes the east tether on B and R2 the west one on D (125.0); woken, the party
// leaves Wicked Wheel (147.6 to 150.3) and stacks behind her (0, 4) for the Tornado (152.6) and the Downburst (154.8).
public class UwuP1GarudaScenarioTests
{
    private static NegativeRun<UwuP1GarudaScenario> Garuda(PartyRole player, Action<UwuP1GarudaStateOverrides>? tweak = null)
        => Negative<UwuP1GarudaScenario>(player)
            .Overrides<UwuP1GarudaStateOverrides>(o =>
            {
                o.Sisters = UwuP1SisterPair.NorthSouth;
                tweak?.Invoke(o);
            });

    private static IReadOnlyList<IReadOnlyList<PartyRole>> EveryRainOn(params PartyRole[] baits)
        => Enumerable.Range(0, UwuP1GarudaState.FeatherRains).Select(_ => (IReadOnlyList<PartyRole>)baits).ToList();

    [Test]
    public void StandingInFrontOfTheOpeningSlipstreamDies()
        => Garuda(MeleeDpsA)
            .TeleportAt(7.0f, to: new(0f, -10f))
            .ShouldKill(ActionId.Slipstream, MeleeDpsA);

    [Test]
    public void AMistralSongNoTankInterceptsKillsItsFirstHit()
        => Garuda(OffTank)
            .TeleportAt(9.5f, to: new(-8f, -3f))
            .ShouldKillSomeone(ActionId.MistralSongBoss);

    [TestCase(15.5f)]
    [TestCase(21.5f)]
    [TestCase(27.5f)]
    public void StandingWhereTheSongLandedAsAGreatWhirlwindGoesOffDies(float at)
        => Garuda(MeleeDpsA)
            .TeleportAt(at, to: new(1f, -3f))
            .ShouldKill(ActionId.GreatWhirlwind, MeleeDpsA);

    [Test]
    public void StandingBesideTheMainTankAsDownburstGoesOffDies()
        => Garuda(MeleeDpsA)
            .TeleportAt(26.0f, to: new(3.5f, 7f))
            .ShouldKill(ActionId.Downburst, MeleeDpsA);

    [Test]
    public void StandingStillOnAFeatherRainDies()
        => Garuda(MeleeDpsA, o => o.FeatherRainBaitsPin = EveryRainOn(MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer))
            .FreezeAt(34.0f)
            .ShouldKill(ActionId.FeatherRain, MeleeDpsA);

    [Test]
    public void ThreeThermalLowTakenIntoTheBubbleWipe()
        => Garuda(MeleeDpsA)
            .At(57.6f, p => p.Member(MeleeDpsA)!.AddStatus(StatusId.ThermalLow))
            .ShouldKill(ActionId.SuperCyclone3, PerRole.All);

    [Test]
    public void BothMeleeCleansingTogetherWipeOnTheSecondSuperCyclone()
        => Garuda(MeleeDpsB)
            .TeleportAt(58.3f, to: new(-12f, 0f))
            .ShouldKillSomeone(ActionId.SuperCyclone2);

    [Test]
    public void AMesohighOnAPlayerWithoutThermalLowKillsThem()
        => Garuda(CasterDps)
            .At(124.0f, p => p.Member(CasterDps)!.RemoveStatus(StatusId.ThermalLow))
            .ShouldKill(ActionId.Mesohigh, CasterDps);

    [Test]
    public void AMeleeThatNeverCleansesLeavesGarudaUnwokenAndFails()
        => Garuda(MeleeDpsA, o =>
            {
                o.CleansesFirst = UwuP1Melee.M1;
                o.FeatherRainBaitsPin = EveryRainOn(MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer);
            })
            .TeleportAt(57.9f, to: new(-7.5f, -7.5f))
            .ShouldFail();

    [Test]
    public void LeavingTheEyeBeforeItGoesOffDies()
        => Garuda(MeleeDpsA)
            .TeleportAt(98.0f, to: new(-14f, 4f))
            .ShouldKill(ActionId.EyeOfTheStorm, MeleeDpsA);

    [Test]
    public void StandingInWickedWheelDies()
        => Garuda(MeleeDpsA)
            .TeleportAt(97.5f, to: new(-3f, 3f))
            .ShouldKill(ActionId.WickedWheelAwaken, MeleeDpsA);

    [Test]
    public void AMainTankThatLeavesItsSisterUnmetLetsTheSongKill()
        => Garuda(MainTank)
            .TeleportAt(95.0f, to: new(-6f, -6f))
            .ShouldKillSomeone(ActionId.MistralSongSuparnaChirada);

    [Test]
    public void StayingInsideTheWokenWickedWheelDies()
        => Garuda(MeleeDpsA)
            .TeleportAt(149.0f, to: new(0f, 4f))
            .ShouldKill(ActionId.WickedWheelAwaken, MeleeDpsA);

    [Test]
    public void StayingOutsideForWickedTornadoDies()
        => Garuda(MeleeDpsA)
            .TeleportAt(151.0f, to: new(0f, 12f))
            .ShouldKill(ActionId.WickedTornado, MeleeDpsA);

    [Test]
    public void TakingTheWokenDownburstAloneKillsTheMainTank()
        => Garuda(MainTank)
            .TeleportAt(151.5f, to: new(0f, -4f))
            .ShouldKill(ActionId.Downburst, MainTank);

    [Test]
    public void TheOtherHealerTakingGarudasLightFails()
        => Garuda(ShieldHealer)
            .TeleportAt(168.6f, to: new(0f, 0f))
            .ShouldFail();

    [Test]
    public void NobodyTakingGarudasLightFails()
        => Garuda(RegenHealer)
            .TeleportAt(168.0f, to: new(0f, 8f))
            .ShouldFail();

    [Test]
    public void EndingWithoutItsThermalLowFails()
        => Garuda(PhysRangedDps)
            .At(170.0f, p => p.Member(PhysRangedDps)!.RemoveStatus(StatusId.ThermalLow))
            .ShouldFail();
}
