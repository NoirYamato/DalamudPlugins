using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

public abstract partial class AmtPariPartyFinderAi
{
    private void Fireflight()
    {
        moves.Move(22.6f, () => Together(new(0f, 1f)));
        moves.Move(28.6f, WhereHerFirstRidesLeaveRoom, jitter: 0.15f);
        moves.Move(38.6f, AlongTheSideHerLastRideSpares, jitter: 0.15f);
        SetOff(40.65f, InFrontOfHerAtTheEndWall);
        Look(42.0f, 45.4f, InFrontOfHerAtTheEndWall);
    }

    private float SideTheFirstRideSpares => state.FireflightArm == AmtArm.Left ? -1f : 1f;

    private bool OneSpotIsSpared => (state.FireflightArm == AmtArm.Left) == (state.FireflightSide == AmtSide.West);

    private IAiMove WhereHerFirstRidesLeaveRoom()
    {
        if (!OneSpotIsSpared) return Together(new(SideTheFirstRideSpares * 18.6f, 4.2f));
        return Gathered(role => new Vector2(SideTheFirstRideSpares, 1f) * role switch
        {
            MainTank => new Vector2(7.5f, 2.4f),
            RegenHealer => new Vector2(4.8f, 2.7f),
            MeleeDpsA => new Vector2(8.1f, 4.8f),
            _ => new Vector2(6f, 5.4f),
        });
    }

    private IAiMove AlongTheSideHerLastRideSpares()
        => Together(OneSpotIsSpared ? new(SideTheFirstRideSpares * -12.5f, 3.5f) : new(SideTheFirstRideSpares * 16.5f, -2.5f));

    private IAiMove InFrontOfHerAtTheEndWall()
    {
        var end = AmtPariPlaces.Ride(state.FireflightSide)[^1];
        var ahead = -Vector2.Normalize(end);
        if (state.FireflightShare == AmtShare.Stack) return Together(end + ahead * 4.9f);
        return AroundTheHuman(role => role switch
        {
            MainTank => Of(0.9f, 5.8f),
            RegenHealer => Of(6.3f, 3.0f),
            MeleeDpsA => Of(0.9f, -5.8f),
            _ => Of(6.3f, -3.0f),
        });

        Vector2 Of(float forward, float right) => end + ahead * forward + ahead.RightOf() * right;
    }

    private const float ItsMiddle = 15f, ClearOfItsStrip = 12.8f;

    private void Wheel()
    {
        SetOff(57.6f, () => InTheClearCorner(ClearOfItsStrip));
        Look(60.5f, 64.15f, () => InTheClearCorner(ClearOfItsStrip));
        Look(64.3f, 66.55f, () => InTheClearCorner(11.2f), worthMaking: 0.4f);
    }

    private IAiMove InTheClearCorner(float inner)
    {
        var corner = state.WheelCorner.Way();
        const float outer = 18.9f;
        if (state.WheelShare == AmtShare.Stack)
            return InPairs(role => role is MainTank or MeleeDpsA, corner * MathF.Max(inner + 0.6f, 12f), corner * 18.4f);
        var between = corner * (inner + outer) / 2f;
        var toTheRight = (-corner).RightOf() * (outer - inner) / 2f;
        return AroundTheHuman(role => role switch
        {
            MainTank => corner * inner,
            RegenHealer => between - toTheRight,
            MeleeDpsA => between + toTheRight,
            _ => corner * outer,
        });
    }

    private static readonly float[] NightsCut = [102.58f, 105.66f, 108.73f, 111.81f];
    private const float HerStripIsGone = 100.3f;
    private const float AsideOfHer = 2.6f;

    private float besideHer = 1f;

    private void FourLongNights()
    {
        moves.Move(95.9f, () => ForHerCut(0, depth: 3.4f));
        Look(97.0f, 100.1f, () => ForHerCut(0, depth: 3.4f));
        Look(HerStripIsGone, NightsCut[0], () => ForHerCut(0));
        for (var cut = 1; cut < NightsCut.Length; cut++)
        {
            var next = cut;
            Look(NightsCut[cut - 1] + 0.12f, NightsCut[cut], () => ForHerCut(next));
        }
    }

    private static float SparedSide(int cut, AmtHalf half) => -AmtPariPlaces.Way(AmtPariPlaces.FacesAtCut(cut)).Y * (half == AmtHalf.Front ? 1f : -1f);

    private IAiMove ForHerCut(int cut, float? depth = null)
    {
        if (Human is { } human && MathF.Abs(human.X) > AsideOfHer) besideHer = MathF.Sign(human.X);
        var side = SparedSide(cut, state.Nights[cut]);
        var near = new Vector2(0f, side * (depth ?? 1.5f));
        var party = new Vector2(besideHer * 5.5f, side * (depth ?? 2f));
        var baits = WhoBaits(state.Baits[cut], NightsCut[cut]);
        var outThere = Spot(baits).X;
        var far = new Vector2((MathF.Abs(outThere) > AsideOfHer ? MathF.Sign(outThere) : besideHer) * 11.6f, side * (depth ?? 1.8f));
        return Gathered(role => role == baits ? state.Baits[cut] == AmtBait.Near ? near : far : party + Quarter(role) * ShoulderToShoulder);
    }

    private PartyRole WhoBaits(AmtBait bait, float cut)
    {
        PartyRole[] order = bait == AmtBait.Near ? [MainTank, MeleeDpsA, PhysRangedDps, RegenHealer] : [RegenHealer, PhysRangedDps, MeleeDpsA, MainTank];
        var fresh = order.Where(role => World.Party.Living(role)?.HasStatus(StatusId.DarkResistanceDown) != true).ToList();
        if (fresh.Count == 0) return order[0];
        if (World.Party.FirstHuman is not { } human || clock.Now < cut - 1.3f) return fresh[0];
        var out_ = Spot(human).Length();
        var offersItself = bait == AmtBait.Near ? out_ < 2.8f : out_ > 8.8f;
        if (offersItself && fresh.Contains(human)) return human;
        var staysWithTheParty = out_ is > 4.2f and < 7.5f;
        return staysWithTheParty && fresh[0] == human && fresh.Count > 1 ? fresh[1] : fresh[0];
    }

    private void KindledFlame()
    {
        moves.Move(260.4f, () => Together(state.Kindled.Clear));
        moves.Move(261.6f, OneFlameToAPair);
        Look(262.6f, 266.7f, OneFlameToAPair);
    }

    private const float PlainlyThere = 1.5f;

    private IAiMove OneFlameToAPair()
    {
        var corner = state.Kindled.Clear / 5f;
        var (near, far) = (corner * 1.6f, corner * 8.5f);
        var toTheRight = (-corner).RightOf() * 3.45f;
        var (left, right) = (state.Kindled.Clear - toTheRight, state.Kindled.Clear + toTheRight);
        if (Human is { } human && ToTheNearer(left, right) + PlainlyThere < ToTheNearer(near, far))
        {
            var tradePlaces = state.Flames.Contains(MainTank) == state.Flames.Contains(RegenHealer);
            return InPairs(role => role is RegenHealer || role == (tradePlaces ? MeleeDpsA : MainTank), left, right);
        }
        var asEver = state.Flames.Contains(MainTank) != state.Flames.Contains(MeleeDpsA);
        return InPairs(role => role is MeleeDpsA || role == (asEver ? MainTank : RegenHealer), near, far);

        float ToTheNearer(Vector2 one, Vector2 other) => MathF.Min(Vector2.Distance(human, one), Vector2.Distance(human, other));
    }

    private static readonly float[] CharmedCut = [293.87f, 296.93f, 300.02f, 303.09f];

    private void CharmedFlight()
    {
        moves.Move(289.0f, () => BetweenTheCrosses(0, 3.4f));
        moves.Move(291.9f, () => BetweenTheCrosses(0), jitter: 0.2f);
        for (var cut = 1; cut < CharmedCut.Length; cut++)
        {
            var next = cut;
            moves.Move(CharmedCut[cut - 1] + 0.1f, () => BetweenTheCrosses(next), jitter: 0.2f);
        }
    }

    private IAiMove BetweenTheCrosses(int set, float depth = 2.3f)
        => Together(new(state.Baubles[set].Any(bauble => bauble.X is > 0f and < 10f) ? -1.8f : 1.8f, SparedSide(set, state.CharmedNights[set]) * depth));
}
