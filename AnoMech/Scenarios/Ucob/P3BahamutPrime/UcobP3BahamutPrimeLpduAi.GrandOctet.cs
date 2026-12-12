using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.P3BahamutPrime.UcobP3BahamutPrimeScenario;

namespace AnoMech.Scenarios.Ucob.P3BahamutPrime;

public sealed partial class UcobP3BahamutPrimeLpduAi
{
    private const float OctetGathers = 6.5f;
    private const float LeavesTheMiddleForTheRun = 12.45f;
    private const float RunsFrom = 16.37f;
    private const float RunPassesItsMark = 18.6f;
    private const float RunRing = 18f;
    private const float RunStartsPastBahamut = 20f;
    private const float RunTurnsPerSecond = 19.5f;
    private const float RunLeads = 0.25f;
    private const float BreaksForTheTowers = 31.6f;
    private const float TakesTheOctetTowers = 33.7f;
    private const float PressesOctetLimitBreak3 = 35.5f;
    private const float BaitsTwintania = 36f;
    private const float BackFromTheBait = 39.7f;
    private const float StacksBeside = 1f;
    private const float StepsOffOctetTwisters = 43.6f;
    private const float StandsBesideTheirPartner = 0.8f;
    private const float StaysOffBahamutsLine = 1.5f;
    private const float BaitsFrom = 14f;
    private const float BaitsAtMost = 20f;
    private const float BaitStep = 5f;
    private const float BaitLineMissesTheTowers = 6.5f;
    private const float StepsOutOffTheTwisters = 3.5f;

    private Vector2 Octet(PartyRole seat, float now)
    {
        if (now < GO + LeavesTheMiddleForTheRun) return Middle + Stacked(seat);
        if (now < GO + BreaksForTheTowers) return OnTheRun(now) + Stacked(seat);
        if (now < GO + TakesTheOctetTowers) return OffBahamutsLine(OctetTowerSpot(seat));
        if (now >= GO + StepsOffOctetTwisters)
        {
            var spot = OctetTowerSpot(seat);
            return Clear(spot + StepsOutOffTheTwisters * Vector2.Normalize(spot), now);
        }
        if (seat == state.OctetDiveOf(UcobP3OctetDive.Twintania) && now >= GO + BaitsTwintania && now < GO + BackFromTheBait)
            return TwintaniaBait(seat);
        if (now >= GO + BackFromTheBait && now < OctetStackAt + LeavesTheFireball && MeetsForTheStack(seat) is { } meet)
            return meet;
        return OctetTowerSpot(seat);
    }

    private Vector2 Stacked(PartyRole seat) => StackedAround * Dir(PerRole.All.ToList().IndexOf(seat) * 45f);

    private Vector2 OnTheRun(float now)
    {
        var turn = state.OctetTurn;
        var at = MathF.Max(now + RunLeads, GO + RunsFrom);
        var bearing = 45f * state.OctetSpotOf(UcobP3Flier.Bahamut) + 180f + RunStartsPastBahamut * turn
                      + turn * RunTurnsPerSecond * (at - GO - RunPassesItsMark);
        return RunRing * Dir(bearing);
    }

    private Vector2 OffBahamutsLine(Vector2 want)
    {
        if (state.Bahamut is not { } him) return want;
        var line = (Flat(him.Position), Dir(BearingOf(him.Rotation)), MegaflareDiveHalfWidth);
        if (!OnTheLine(want, line, StaysOffBahamutsLine + StackedAround)) return want;
        Vector2? best = null;
        for (var ring = 1; ring <= SearchRings && best is null; ring++)
            for (var step = 0; step < SearchDirections; step++)
            {
                var spot = want + ring * SearchStep * Dir(step * 360f / SearchDirections);
                if (spot.Length() > WallKeepsOff || OnTheLine(spot, line, StaysOffBahamutsLine + StackedAround)) continue;
                if (best is null || Vector2.Distance(spot, want) < Vector2.Distance(best.Value, want)) best = spot;
            }
        return best ?? want;
    }

    private Vector2 OctetTowerSpot(PartyRole seat)
    {
        var spot = UcobSeats.SpotOf(seat);
        var towers = state.OctetTowers.Select(tower => 45f * (int)tower).OrderBy(bearing => bearing).ToList();
        var bearing = towers[(spot.Number() - 1) % towers.Count];
        return OctetTowerRadius * Dir(bearing) + StandsBesideTheirPartner * Dir(bearing + (spot.IsLeft() ? -90f : 90f));
    }

    private Vector2? MeetsForTheStack(PartyRole seat)
    {
        var partner = OctetPartner(seat);
        if (seat != state.OctetStackOn && partner != state.OctetStackOn) return null;
        if (Member(seat) is not { } me || Member(partner) is not { } them || !them.IsAlive()) return null;
        var baiter = state.OctetDiveOf(UcobP3OctetDive.Twintania);
        if (seat != baiter && partner != baiter) return null;
        var between = (Flat(me.Position) + Flat(them.Position)) / 2f;
        return between + StacksBeside / 2f * Vector2.Normalize(Flat(me.Position) - between + new Vector2(0.01f, 0f));
    }

    private static PartyRole OctetPartner(PartyRole seat)
    {
        var spot = UcobSeats.SpotOf(seat);
        return PerRole.All.First(other => other != seat && UcobSeats.SpotOf(other).Number() == spot.Number());
    }

    private Vector2 TwintaniaBait(PartyRole seat)
    {
        var tower = OctetTowerSpot(seat);
        if (state.Twintania is not { } her) return tower;
        var from = Flat(her.Position);
        var towers = state.OctetTowers.Select(compass => OctetTowerRadius * Dir(45f * (int)compass)).ToList();
        Vector2? best = null;
        for (var ring = BaitsFrom; ring <= BaitsAtMost; ring += 1f)
            for (var bearing = 0f; bearing < 360f; bearing += BaitStep)
            {
                var spot = ring * Dir(bearing);
                var along = spot - from;
                if (along.Length() < 1f) continue;
                var line = (from, Vector2.Normalize(along), TwistingDiveHalfWidth);
                if (towers.Any(centre => OnTheLine(centre, line, BaitLineMissesTheTowers - TwistingDiveHalfWidth))) continue;
                if (best is null || Vector2.Distance(spot, tower) < Vector2.Distance(best.Value, tower)) best = spot;
            }
        return best ?? tower;
    }

    private void OctetLimitBreak3()
    {
        if (state.OctetTankLimitBreak3 && world.Party.Get(PartyRole.MainTank) is { } tank) TankPresses.LimitBreak3(world.Party, tank);
    }
}
