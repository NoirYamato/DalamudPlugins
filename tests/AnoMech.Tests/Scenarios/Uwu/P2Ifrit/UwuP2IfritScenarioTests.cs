using System;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.Uwu.P2Ifrit;
using NUnit.Framework;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Pinned so: Ifrit dashes from the north; the nails' close pair stands north and north-east, so relative north is 22.5
// and the front 45, and the nails die at 135, 270, 45 and 0. H1 takes the first and third Searing Winds (relative south
// 202.5 at the nails, then 135), H2 the second (315). The Flaming Crushes mark M1, then M2. The party stands on A (0, -7)
// and the off tank on C (0, 7) for the Incinerates; R1 baits the Eruptions at the nails from 155, 111.7, 68.3 and 25 at
// 15 y; at the woken dashes the party starts on the fourth Ifrit's line, north (0, -16), and steps into the first's at
// 126.3.
public class UwuP2IfritScenarioTests
{
    private static NegativeRun<UwuP2IfritScenario> Ifrit(PartyRole player, Action<UwuP2IfritStateOverrides>? tweak = null)
        => Negative<UwuP2IfritScenario>(player)
            .Overrides<UwuP2IfritStateOverrides>(o =>
            {
                o.OpeningDash = UwuP2Cardinal.North;
                o.Nails = UwuP2Nails.NorthAndNorthEast;
                o.FirstSearingWind = UwuP2Healer.H1;
                o.SecondSearingWindPin = UwuP2Healer.H2;
                o.BlueDash = 0;
                o.FlamingCrushTargetsPin = [MeleeDpsA, MeleeDpsB];
                tweak?.Invoke(o);
            });

    // Garuda's arena and track until 2.45 s after Hellfire hits, as in the user's pulls; then Ifrit's.
    [Test]
    public void TheArenaAndTrackStayGarudasUntilHisFirstHellfireHasHit()
        => UwuArenaTurns.AssertTurn(typeof(UwuP2IfritScenario),
            opensOn: (UwuZone.GarudasWeather, UwuZone.GarudasTrack),
            turnsTo: (UwuZone.IfritsWeather, UwuZone.IfritsTrack),
            at: 17.82f, stopAt: 25f);

    [Test]
    public void StandingOnTheOpeningDashsLineDies()
        => Ifrit(MeleeDpsA)
            .TeleportAt(6.0f, to: new(2f, -12f))
            .ShouldKill(ActionId.CrimsonCyclone, MeleeDpsA);

    [Test]
    public void StandingOnARadiantPlumeDies()
        => Ifrit(MeleeDpsA)
            .TeleportAt(6.0f, to: new(-11f, -11f))
            .ShouldKill(ActionId.RadiantPlumePuddle, MeleeDpsA);

    [Test]
    public void StandingBesideTheOffTankAsIncinerateGoesOffDies()
        => Ifrit(MeleeDpsA)
            .TeleportAt(25.0f, to: new(0f, 4f))
            .ShouldKill(ActionId.Incinerate, MeleeDpsA);

    [Test]
    public void StandingNearTheSearingWindHolderAsItPulsesDies()
        => Ifrit(MeleeDpsA)
            .TeleportAt(52.0f, to: new(-5.74f, 13.86f))
            .ShouldKill(ActionId.SearingWind, MeleeDpsA)
            .ShouldKillNoOneElse();

    [Test]
    public void StandingInAnEruptionDies()
        => Ifrit(MeleeDpsA)
            .TeleportAt(53.3f, to: new(13.94f, 5.55f))
            .ShouldKill(ActionId.EruptionPuddle, MeleeDpsA);

    [Test]
    public void ANailThatDiesWithoutTwoStacksLeavesIfritAsleepAndFails()
        => Ifrit(MeleeDpsA)
            .At(69.0f, p => ((UwuP2IfritScenario)p.Game.ActiveScenario!).State!.NailStacks[3] = 1)
            .ShouldFail();

    [Test]
    public void LeavingTheFirstFlamingCrushLeavesItShortAndKillsEveryoneInIt()
        => Ifrit(MeleeDpsB)
            .TeleportAt(113.5f, to: new(-3.54f, 3.54f))
            .ShouldKill(ActionId.FlamingCrush, MainTank, OffTank, MeleeDpsA, PhysRangedDps, CasterDps);

    [Test]
    public void StandingOnACardinalDashsLineDies()
        => Ifrit(MeleeDpsA)
            .TeleportAt(98.0f, to: new(0f, 12f))
            .ShouldKill(ActionId.CrimsonCyclone, MeleeDpsA);

    [Test]
    public void StayingInFrontOfTheFourthIfritDies()
        => Ifrit(MeleeDpsA, o => o.BlueDash = 1)
            .FreezeAt(126.0f)
            .ShouldKill(ActionId.CrimsonCyclone, MeleeDpsA)
            .ShouldKillNoOneElse();

    [Test]
    public void StandingOnTheBlueIfritsCrossDies()
        => Ifrit(MeleeDpsA)
            .TeleportAt(127.0f, to: new(0f, -12f))
            .ShouldKill(ActionId.CrimsonCycloneAwaken, MeleeDpsA);
}
