using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

public sealed partial class AmtDaryaPartyFinderAi
{
    private const float HasSetOff = 1.2f;
    private const float StandsInACamp = 4f;
    private const float StaysAheadOfAHuman = 2.5f, StandsByAHuman = 0.9f, HasToCatchUp = 3f;
    private const float IsBesideAHuman = 0.3f, IsByAHuman = 1.5f;
    private const float IsOnThatRingsSide = 5f, HasSetOffForThatRing = 1.5f;
    private const float WaitsForAHumanUntil = 297.5f;

    private bool tanksCampIsEast;
    private float? humanWaitsAt;
    private Func<IAiMove>? goesOnTo;
    private float? humanSetsOffFrom, humansRing;

    private void SeaShackles()
    {
        moves.Move(278.5f, () => AiMove.Light(tank: new(0f, -4.5f), healer: new(0f, 4.5f), melee: new(-1.8f, 1.5f), ranged: new(1.8f, 1.5f)));
        clock.Add(283.2f, () => humanWaitsAt = HumansSpot?.X);
        clock.Every(0.1f, 283.3f, 285.0f, SetOffWithAHuman);
        clock.Every(0.2f, 283.5f, 311.0f, StayWithAHuman);
        clock.Add(284.2f, () =>
        {
            if (humanWaitsAt is null) GoToTheirCamps();
        });
        clock.Every(0.3f, 285.1f, 287.2f, () =>
        {
            TakeTheCampAHumanLeaves();
            GoToTheirCamps();
        });

        moves.Move(290.0f, () => ButForFarShoreWithAHuman(WaitsBetweenTheRings && !HasToGoRound ? HalfwayRound() : InTheirCamps(new(-9f, 0f), new(9f, 0f))), CloseTogether);
        moves.Move(291.4f, () => WaitsBetweenTheRings && !HasToGoRound ? ButForFarShoreWithAHuman(InTheirCamps(new(0f, -9.3f), new(0f, 9.3f))) : Nowhere, CloseTogether);
        clock.Every(0.1f, 295.2f, 301.0f, SeeWhichRingAHumanTakes);
        GoOn(295.6f, () => TowardTheRings(WaitsBetweenTheRings ? new(-9.5f, 0f) : new(-6.5f, -4f)));
        clock.Add(WaitsForAHumanUntil, () => looks.Send(GoesOn()));
        clock.Add(297.6f, () =>
        {
            goesOnTo = () => TowardTheRings(new(-6.5f, -4f));
            looks.Send(GoesOn());
        });
        GoOn(299.46f, () => TowardTheRings(new(-7.5f, 2.5f)));
        GoOn(301.46f, () => TowardTheRings(new(-10f, 9.5f)));
        GoOn(303.46f, () => TowardTheRings(new(-15.6f, 15.8f)));
        GoOn(306.21f, () => TowardTheRings(new(-15.2f, -11f)));
    }

    private void GoOn(float at, Func<IAiMove> spots)
    {
        clock.Add(at, () => goesOnTo = spots);
        moves.Move(at, GoesOn, CloseTogether);
    }

    private static IAiMove Nowhere => AiMove.BySeat(_ => (Vector2?)null);

    private IAiMove GoesOn() => WaitsForAHuman || goesOnTo is null ? Nowhere : ButForFarShoreWithAHuman(goesOnTo());

    private int QuartersFromTheSolidSouth => (int)state.FirstBubbles;

    private bool HasToGoRound => QuartersFromTheSolidSouth % 2 == 1;

    private bool WaitsBetweenTheRings => HasToGoRound || FarShoreWithAHuman is not null;

    private bool WaitsForAHuman => world.Party.FirstHuman is not null && humansRing is null && clock.Now < WaitsForAHumanUntil - 0.01f;

    private IAiMove HalfwayRound() => InTheirCamps(new(-7.2f, -7.2f), new(7.2f, 7.2f));

    private void GoToTheirCamps() => looks.Send(ButForFarShoreWithAHuman(InTheirCamps(new(-7f, 0f), new(7f, 0f))));

    private void SeeWhichRingAHumanTakes()
    {
        if (HumansSpot is not { } at) return;
        var toTheEastRing = Vector2.Dot(at, Turned(new(1f, 0f), QuartersFromTheSolidSouth));
        humanSetsOffFrom ??= toTheEastRing;
        var went = toTheEastRing - humanSetsOffFrom.Value;
        float? takes = MathF.Abs(toTheEastRing) > IsOnThatRingsSide ? MathF.Sign(toTheEastRing)
            : humansRing is null && MathF.Abs(went) > HasSetOffForThatRing ? MathF.Sign(went) : null;
        if (takes is null || takes == humansRing) return;
        humansRing = takes;
        looks.Send(GoesOn());
    }

    private void SetOffWithAHuman()
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } at || humanWaitsAt is not { } waited || MathF.Abs(at.X - waited) < HasSetOff) return;
        tanksCampIsEast = at.X > waited == TanksCamp.Contains(human);
        GoToTheirCamps();
    }

    private void TakeTheCampAHumanLeaves()
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } at || MathF.Abs(at.X) < StandsInACamp) return;
        tanksCampIsEast = at.X > 0f == TanksCamp.Contains(human);
    }

    private IReadOnlyList<PartyRole> TanksCamp
    {
        get
        {
            var tanks = state.Shackles.Single(pair => pair.Has(PartyRole.MainTank));
            var others = state.Shackles.Single(pair => pair != tanks);
            return (tanks.Shackle, others.Shackle) switch
            {
                (AmtDaryaShackle.FarShore, AmtDaryaShackle.FarShore) => tanks.Both,
                (AmtDaryaShackle.NearShore, AmtDaryaShackle.NearShore) =>
                    [PartyRole.MainTank, tanks.Marked == PartyRole.MainTank ? others.Other : others.Marked],
                (AmtDaryaShackle.FarShore, _) => [.. tanks.Both, others.Other],
                _ => tanks.Marked == PartyRole.MainTank ? [PartyRole.MainTank] : [PartyRole.MainTank, .. others.Both],
            };
        }
    }

    private PartyRole? FarShoreWithAHuman
    {
        get
        {
            if (world.Party.FirstHuman is not { } human) return null;
            var pair = state.Shackles.Single(pair => pair.Has(human));
            return pair.Shackle == AmtDaryaShackle.NearShore ? null : pair.Marked == human ? pair.Other : pair.Marked;
        }
    }

    private IAiMove ButForFarShoreWithAHuman(IAiMove spots)
    {
        var partner = FarShoreWithAHuman;
        return AiMove.BySeat(role => role == partner ? null : spots[(int)role]);
    }

    private void StayWithAHuman()
    {
        if (FarShoreWithAHuman is not { } partner || !world.Party.IsBotDriven(partner) || world.Party.Living(partner) is not { } bot || HumansSpot is not { } at) return;
        if (WaitsForAHuman || goesOnTo?.Invoke()[(int)partner] is not { } ends) StandBy(bot, at);
        else KeepAheadOf(bot, at, ends);
    }

    private static void StandBy(SimCharacter bot, Vector2 human)
    {
        var (stands, apart) = (bot.Position.Flat(), Vector2.Distance(bot.Position.Flat(), human));
        if (apart < IsByAHuman) return;
        bot.MoveTo(Vector2.Lerp(human, stands, StandsByAHuman / apart).OnTheFloor(), apart > HasToCatchUp ? AiManager.SprintSpeed : AiManager.RunSpeed);
    }

    private static void KeepAheadOf(SimCharacter bot, Vector2 human, Vector2 ends)
    {
        var humansWay = Vector2.Distance(human, ends);
        var spot = human + (ends - human) * MathF.Min(1f, StaysAheadOfAHuman / MathF.Max(humansWay, 0.1f));
        if (Vector2.Distance(bot.Position.Flat(), spot) < IsBesideAHuman) return;
        bot.MoveTo(spot.OnTheFloor(), Vector2.Distance(bot.Position.Flat(), ends) > humansWay ? AiManager.SprintSpeed : AiManager.RunSpeed);
    }

    private IAiMove InTheirCamps(Vector2 west, Vector2 east) => AiMove.BySeat(role =>
        world.Party.Seats.Contains(role) ? (IsInTheWestCamp(role) ? west : east) + CloseInTheirCamp(role) : (Vector2?)null);

    private bool IsInTheWestCamp(PartyRole role) => TanksCamp.Contains(role) != tanksCampIsEast;

    private static Vector2 CloseInTheirCamp(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(0f, -0.8f),
        PartyRole.RegenHealer => new(0f, 0.8f),
        PartyRole.MeleeDpsA => new(-0.8f, 0f),
        _ => new(0.8f, 0f),
    };

    private float TanksCampsRing => world.Party.FirstHuman is { } human && humansRing is { } ring
        ? TanksCamp.Contains(human) ? ring : -ring
        : OnTheUsualSide(tanksCampIsEast ? 1f : -1f);

    private float OnTheUsualSide(float camp)
    {
        var stands = HasToGoRound ? Turned(new(camp, 0f), 1) : new Vector2(camp, 0f);
        return MathF.Sign(Vector2.Dot(stands, Turned(new(1f, 0f), QuartersFromTheSolidSouth)));
    }

    private IAiMove TowardTheRings(Vector2 withTheSolidSouth) => AiMove.BySeat(role =>
        world.Party.Seats.Contains(role) ? OnTheSideOf(TanksCamp.Contains(role) ? TanksCampsRing : -TanksCampsRing, withTheSolidSouth) + CloseInTheirCamp(role) : (Vector2?)null);

    private Vector2 OnTheSideOf(float ring, Vector2 inTheWest) => Turned(inTheWest with { X = -inTheWest.X * ring }, QuartersFromTheSolidSouth);
}
