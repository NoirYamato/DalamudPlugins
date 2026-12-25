using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

public sealed partial class TfvPartyFinderAi
{
    private const float ComesUpWithin = 4.5f, KeepsClearOfASin = 6.5f, CloseEnoughToPass = 2.5f, BesideAPool = 0.6f;
    private const float FirstPassIsForcedFrom = 248.2f, SecondPassIsForcedFrom = 271.2f, NaturalPassIsLateAfter = 283f;
    private static readonly Vector2 BesideTheLight = new(3.2f, -6.1f), InFront = new(0f, -5.6f), Behind = new(0f, 2.6f);

    private void Crime()
    {
        EveryoneKeeps(180f, TfvScenario.OwnColour);
        walker.Go(179.8f, Together(new(0f, -1f)));
        EveryoneTakes(OwnPoolInTheMiddle, 183.5f, 189.8f);
        WaitsInTheMiddle(190.7f);
        var safe = state.Blazes[1].Safe;
        OneExitForAll(1, bar: 190.65f, then: safe, by: 202.45f);
        walker.Go(211.3f, role => InPairsBeside(safe, role));
        walker.Go(211.4f, role => FollowsTheHumansRing(role, InPairsBeside(safe, role)));

        walker.Go(214.8f, Spots(tank: new(0f, -2.6f), healer: new(0.4f, 1.6f), melee: new(-0.4f, -1.9f), ranged: new(-0.3f, 2.2f)));
        EveryoneKeeps(224.4f, _ => TfvColour.Dark);
        EveryoneTakes(_ => TfvPuddle.DarkMiddle, 224.6f, 231f);
        Combo(1, bar: 237.53f, from: 239f, new(8f, 0.8f));

        walker.Go(248.1f, InPairs);
        foreach (var role in PartySeats.Light.Roles) walker.Takes(role, () => ForcesThePass(role) ? TfvPuddle.LightMiddle : null, FirstPassIsForcedFrom, 255f);
        walker.Go(248.2f, PassesTheSin);
        SharesTheLash(1, mark: 259.41f, window: 2, from: 255.2f);
        walker.Go(255.3f, PassesTheSin);

        walker.Go(270.1f, role => (CameFromTheEastWindow ? new Vector2(7.5f, 1f) : new Vector2(-1f, 0.6f)) + Beside(role));
        EveryoneTakes(role => ForcesThePass(role) ? TfvPuddle.LightMiddle : CameFromTheEastWindow ? TfvPuddle.DarkEast : TfvPuddle.DarkMiddle, SecondPassIsForcedFrom, 278f);
        walker.Go(270.2f, PassesTheSin);
        walker.Go(274.6f, InPairs);
        walker.Go(274.7f, PassesTheSin);
    }

    private bool CameFromTheEastWindow => lane is not { Time: 1, Window: 0 or 1 };

    private readonly Dictionary<PartyRole, Vector2> turnedTo = [];

    private void BoundsWithChains()
    {
        const float bar = 282.87f;
        var roll = state.Bounds[2];
        WaitsInTheMiddle(283.2f);
        walker.Go(283.3f, PassesTheSin);
        walker.Go(bar + FreeToWalkAfter, role => ExitOf(roll, bar, role, Northern, Western) * InsideTheGap + Beside(role) * 0.7f);
        walker.Go(bar + 7.5f, role => ExitOf(roll, bar, role, Northern, Western) * PastTheGap + Beside(role) * 0.7f, sprints: true);
        walker.Go(bar + 8.3f, role =>
        {
            if (ChainSpot(role, 1, (one, chainSpot) => FromTheExit(roll, one, chainSpot)) is not { } spot) return null;
            var next = FromTheExit(roll, role, spot);
            if (fight.Now > bar + IciclesAreDownAfter) return next;
            if (OutrunsTheIcicles(roll, bar, At(role), next) && !GoesRoundAPool(role, next)) turnedTo[role] = next;
            return turnedTo.TryGetValue(role, out var going) ? going : null;
        }, sprints: true);
        walker.Go(297.4f, InPairs);
        walker.Go(299f, PassesTheSin);
        walker.Go(305.9f, role => FollowsTheHumansRing(role, role is T or M ? InFront : Behind));

        DrainsTheFirst(bar: 313.97f, 0, from: 314.47f);
        walker.Go(326.5f, Together(state.Blazes[2].Safe));
        walker.Go(340.9f, Together(new(0f, -1.4f)));
        EveryoneKeeps(341f, _ => TfvColour.Light);
        EveryoneTakes(_ => TfvPuddle.LightMiddle, 343.4f, 350.5f);

        bool Northern(PartyRole role) => state.ChainSpots == TfvChainSpots.Uptime ? role is T or M : role is M or R;
        static bool Western(PartyRole role) => role is T or H;
    }

    private Vector2 FromTheExit(TfvBoundsRoll roll, PartyRole role, Vector2 spot)
    {
        if (MathF.Abs(roll.LastGaps[0].Y) < 0.5f) return spot;
        var at = At(role);
        if (MathF.Abs(spot.X) > 16f && MathF.Abs(spot.Y) < 7f)
            return MathF.Abs(at.X) < 5f ? new(MathF.Sign(spot.X) * 7f, MathF.Sign(at.Y) * 12f) : MathF.Abs(at.X) < 14f ? new(MathF.Sign(spot.X) * 14.5f, MathF.Sign(spot.Y) * 8.5f) : spot;
        if (MathF.Abs(spot.Y) > 3f || MathF.Abs(at.X) > 7.9f) return spot;
        return new(MathF.Sign(spot.X) * 8.6f, MathF.Sign(at.Y) * 8.6f);
    }

    private Vector2? InPairs(PartyRole role)
    {
        var passes = fight.Crime.Passes;
        var withTheTank = role == T || role == TheOtherOf(T, passes);
        return (withTheTank ? InFront : Behind) + Beside(role);
    }

    private static Vector2 InPairsBeside(Vector2 safe, PartyRole role) => Beside(role) + (role is T or M, safe.Y > 0f) switch
    {
        (true, true) => new(MathF.Sign(safe.X) * 3.8f, -1.3f),
        (false, false) => safe with { Y = -10f },
        _ => safe,
    };

    private static PartyRole TheOtherOf(PartyRole role, int passes) => passes == 1
        ? role switch { T => H, H => T, M => R, _ => M }
        : role switch { T => M, M => T, H => R, _ => H };

    private PartyRole? BearsTheSin => fight.Living.Where(seat => seat.Member == fight.Crime.Bearer).Select(seat => (PartyRole?)seat.Role).FirstOrDefault();

    private PartyRole? TakesTheSinFrom(PartyRole bearer)
    {
        var planned = TheOtherOf(bearer, fight.Crime.Passes);
        return fight.Living.Where(seat => TfvCrime.CanBear(seat.Member)).OrderBy(seat => seat.Role != planned)
            .ThenBy(seat => Vector2.Distance(seat.Member.Position.Flat(), At(bearer))).Select(seat => (PartyRole?)seat.Role).FirstOrDefault();
    }

    private bool ForcesThePass(PartyRole role) =>
        BearsTheSin == role && TakesTheSinFrom(role) is not null && fight.Crime.Passes switch
        {
            0 => fight.Now >= FirstPassIsForcedFrom,
            1 => fight.Now >= SecondPassIsForcedFrom && (fight.Crime.GoesOff > NaturalPassIsLateAfter || IsLight(role)),
            _ => false,
        };

    private bool IsLight(PartyRole role) => fight.World.Party.Living(role) is { } member && TfvVengeance.ColourOf(member) == TfvColour.Light;

    private Vector2? PassesTheSin(PartyRole role)
    {
        if (BearsTheSin is not { } bearer || TakesTheSinFrom(bearer) is not { } taker) return null;
        var forced = ForcesThePass(bearer);
        if (!forced && fight.Crime.GoesOff > fight.Now + ComesUpWithin) return null;
        var withTheHuman = Human == bearer || Human == taker;
        var there = withTheHuman ? At(Human!.Value) : PlaceToPass(bearer, taker, forced);
        if (role == bearer || role == taker)
            return !withTheHuman ? there + new Vector2(0f, role == bearer ? -0.4f : 0.4f)
                : Vector2.Distance(At(role), there) < CloseEnoughToPass && BesideThePools(At(role)) == At(role) ? At(role) : BesideThePools(there + new Vector2(0f, 0.7f));
        return ClearOf(there, (there.Y < -1.5f ? Behind : InFront) + Beside(role), role);
    }

    private static Vector2 BesideThePools(Vector2 spot)
    {
        foreach (var pool in TfvPuddle.All.Where(pool => Vector2.Distance(pool.At, spot) < pool.Radius + BesideAPool))
            return pool.At + (spot == pool.At ? Vector2.UnitY : Vector2.Normalize(spot - pool.At)) * (pool.Radius + BesideAPool);
        return spot;
    }

    private Vector2 PlaceToPass(PartyRole bearer, PartyRole taker, bool forced)
    {
        var planned = forced ? BesideTheLight : bearer == T || taker == T ? InFront : Behind;
        if (WhereTheHumanIs is not { } at || Vector2.Distance(at, planned) > KeepsClearOfASin - 1f) return planned;
        return ClearOf(at, planned.Y < 0f ? Behind : InFront, bearer);
    }

    private Vector2 ClearOf(Vector2 sin, Vector2 want, PartyRole role)
    {
        if (Vector2.Distance(sin, want) >= KeepsClearOfASin) return want;
        return Enumerable.Range(0, 24).Select(i => sin + new Vector2(MathF.Cos(i * MathF.Tau / 24f), MathF.Sin(i * MathF.Tau / 24f)) * (KeepsClearOfASin + 0.3f))
            .Where(spot => MathF.Abs(spot.X) < Geometry.EastWall - 1f && MathF.Abs(spot.Y) < Geometry.SouthWall - 1f && LeavesTheOtherColour(role, spot))
            .DefaultIfEmpty(want).MinBy(spot => Vector2.Distance(spot, want));
    }

    private Vector2? FollowsTheHumansRing(PartyRole role, Vector2 planned)
    {
        if (Human is not { } human || WhereTheHumanIs is not { } at || role == human) return null;
        var partner = TheOtherOf(human, 0);
        if (role != partner) return null;
        return Vector2.Distance(at, planned) < 1.6f ? null : at + Beside(role);
    }

    private void DrainsTheFirst(float bar, int time, float from)
    {
        var griefFirst = state.GriefDrainsFirst[time];
        TfvColour ForTheFirst(PartyRole role) => BearsTheSin == role ? TfvColour.Dark : griefFirst ? TfvColour.Light : TfvColour.Dark;
        var bearer = (PartyRole?)null;
        bool Bears(PartyRole role) => role == (bearer ??= BearsTheSin);
        TfvPuddle ForThe(TfvColour colour) => colour == TfvColour.Light ? TfvPuddle.LightMiddle : TfvPuddle.DarkNorth;
        var (first, second) = (bar + TfvDrain.FirstGoesOffAfter, bar + TfvDrain.SecondGoesOffAfter);

        EveryoneKeeps(from - 0.1f, role => Bears(role) ? TfvColour.Dark : ForTheFirst(role));
        EveryoneTakes(role => ForThe(Bears(role) ? TfvColour.Dark : ForTheFirst(role)), from, first - 0.5f);
        walker.Go(from, Together(griefFirst ? new(4.2f, -9.8f) : new(3.5f, -5.8f)));
        EveryoneKeeps(first + 0.25f, role => Bears(role) || griefFirst ? TfvColour.Dark : TfvColour.Light);
        EveryoneTakes(role => Bears(role) ? null : ForThe(griefFirst ? TfvColour.Dark : TfvColour.Light), first + 0.25f, second - 0.3f);
    }
}
