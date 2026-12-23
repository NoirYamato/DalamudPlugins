using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

public sealed partial class DsrP2KingThordanLpduAi
{
    private const float SidesOut = 12f;
    private const float WallSpotOut = 20f;
    private const float FirstBladeSpot = 12f;
    private const float SecondBladeSpot = 33f;

    private Vector2? humanWas;
    private (PartyRole Seat, bool Away)? humanStays;

    private void ForgetSanctity()
    {
        humanWas = null;
        humanStays = null;
    }

    private void FirstHalfOfSanctity()
    {
        clock.Add(88.90f, () => Everyone(role => InTheMiddle[role], 0.2f));
        clock.Add(102.60f, () => Everyone(role => Polar(Axis(DsrLpdu.InGroupOne(role)), SidesOut), 0.3f));
        Look(103.90f, 110.00f, 0.3f, TakeTheSides);
        foreach (var at in new[] { 110.40f, 110.90f, 111.25f }) clock.Add(at, LookAwayFromBoth);
        clock.Add(TheSphereInFrontBurstsEarly ? 114.55f : 115.70f,
            () => Everyone(role => Polar(Axis(GoesAway(role)) + SecondBladeSpot * state.BladesTurn, WallSpotOut), 0.15f));
    }

    private bool TheSphereInFrontBurstsEarly
        => (state.Zephirin is DsrP2Corner.Northeast or DsrP2Corner.Southwest) == (state.Blades == DsrP2Turn.CounterClockwise);

    private float Axis(bool away) => state.ZephirinAt + (away ? 180f : 0f);

    private void TakeTheSides()
    {
        if (clock.Now is > 105.7f and < 107.8f && world.Party.FirstHuman is { } human)
        {
            var stands = At(world.Party.Living(human));
            if (humanWas is { } was && Vector2.Distance(was, stands) < 0.4f && stands.Length() > 8f)
                humanStays = (human, Vector2.Dot(stands, Polar(Axis(true), 1f)) > 0f);
            humanWas = stands;
        }
        Everyone(role => Polar(Axis(GoesAway(role)) + FirstBladeSpot * state.BladesTurn, WallSpotOut), 0.15f);
    }

    private bool HasASword(PartyRole role) => role == state.FirstSword || role == state.SecondSword;

    private bool OnTheWrongSide(PartyRole role)
        => role == state.FirstSword ? !DsrLpdu.InGroupOne(role) : role == state.SecondSword && DsrLpdu.InGroupOne(role);

    private bool GoesAway(PartyRole role)
    {
        var partner = DsrLpdu.RolePartner(role);
        var planned = DsrLpdu.InGroupOne(role) != (OnTheWrongSide(role) || OnTheWrongSide(partner));
        var follows = !HasASword(role) && world.Party.IsBotDriven(role) && humanStays is { } human && human.Seat == partner && human.Away == planned;
        return planned != follows;
    }

    private void LookAwayFromBoth()
    {
        foreach (var role in PerRole.All)
        {
            if (!world.Party.IsBotDriven(role) || world.Party.Living(role) is not { } member) continue;
            var thordan = Vector2.Normalize(Polar(state.GazeAt, P2Geometry.GazeOut) - At(member));
            var eye = Vector2.Normalize(Polar(state.EyeAt, P2Geometry.EyeOut) - At(member));
            var between = thordan + eye;
            var away = between.Length() < 0.05f ? new Vector2(-thordan.Y, thordan.X) : -between;
            member.TurnTo(MathF.Atan2(away.X, away.Y));
        }
    }
}
