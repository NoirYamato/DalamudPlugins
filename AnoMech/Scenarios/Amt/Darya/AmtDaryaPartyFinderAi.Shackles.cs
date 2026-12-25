using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

public sealed partial class AmtDaryaPartyFinderAi
{
    private const float HasSetOff = 1.2f;
    private const float StandsInACamp = 4f;
    private const float StaysAheadOfAHuman = 2.5f;
    private const float IsBesideAHuman = 0.3f;

    private bool tanksCampIsEast;
    private float? humanWaitsAt;
    private IAiMove? goesOnTo;

    private void SeaShackles()
    {
        moves.Move(278.5f, () => AiMove.Light(tank: new(0f, -4.5f), healer: new(0f, 4.5f), melee: new(-1.8f, 1.5f), ranged: new(1.8f, 1.5f)));
        clock.Add(283.2f, () => humanWaitsAt = HumansSpot?.X);
        clock.Every(0.1f, 283.3f, 285.0f, SetOffWithAHuman);
        clock.Add(284.2f, () =>
        {
            if (humanWaitsAt is null) GoToTheirCamps();
        });
        clock.Every(0.3f, 285.1f, 287.2f, () =>
        {
            TakeTheCampAHumanLeaves();
            GoToTheirCamps();
        });

        moves.Move(290.0f, () => InTheirCamps(new(-9f, 0f), new(9f, 0f)), CloseTogether);
        if (HasToGoRound) GoOn(295.6f, () => InTheirCamps(new(0f, -9.5f), new(0f, 9.5f)));
        GoOn(HasToGoRound ? 297.6f : 295.6f, () => TowardTheRings(new(-6.5f, -4f)));
        GoOn(299.46f, () => TowardTheRings(new(-7.5f, 2.5f)));
        GoOn(301.46f, () => TowardTheRings(new(-10f, 9.5f)));
        GoOn(303.46f, () => TowardTheRings(new(-15.6f, 15.8f)));
        GoOn(306.21f, () => TowardTheRings(new(-15.2f, -11f)));
        clock.Every(0.2f, 295.7f, 311.0f, KeepUpWithAHuman);
    }

    private void GoOn(float at, Func<IAiMove> spots)
    {
        moves.Move(at, () => ButForFarShoreWithAHuman(spots()), CloseTogether);
        clock.Add(at, () => goesOnTo = spots());
    }

    private int QuartersFromTheSolidSouth => (int)state.FirstBubbles;

    private bool HasToGoRound => QuartersFromTheSolidSouth % 2 == 1;

    private void GoToTheirCamps() => looks.Send(InTheirCamps(new(-7f, 0f), new(7f, 0f)));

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

    private void KeepUpWithAHuman()
    {
        if (FarShoreWithAHuman is not { } partner || !world.Party.IsBotDriven(partner) || world.Party.Living(partner) is not { } bot) return;
        if (HumansSpot is not { } at || goesOnTo?[(int)partner] is not { } ends) return;
        var humansWay = Vector2.Distance(at, ends);
        var spot = at + (ends - at) * MathF.Min(1f, StaysAheadOfAHuman / MathF.Max(humansWay, 0.1f));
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

    private IAiMove TowardTheRings(Vector2 withTheSolidSouth) =>
        InTheirCamps(OnTheSideOf(new(-1f, 0f), withTheSolidSouth), OnTheSideOf(new(1f, 0f), withTheSolidSouth));

    private Vector2 OnTheSideOf(Vector2 camp, Vector2 withTheSolidSouth)
    {
        var stands = HasToGoRound ? Turned(camp, 1) : camp;
        var asTurned = Turned(withTheSolidSouth, QuartersFromTheSolidSouth);
        return Vector2.Dot(stands, Turned(new(-1f, 0f), QuartersFromTheSolidSouth)) > 0f
            ? asTurned
            : Turned(withTheSolidSouth with { X = -withTheSolidSouth.X }, QuartersFromTheSolidSouth);
    }
}
