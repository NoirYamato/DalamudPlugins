using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPart;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

public partial class TeaP4PerfectAlexanderLpduAi
{
    private const float AnAlphaSpotsJitter = 0.3f;
    private const float AnAlphaMotionWalksJitter = 0f;
    private const float TheTradesJitter = 0.3f;
    private const float TheBustersJitter = 0.3f;

    private const float TheAlphaClumpsRadius = 18f;
    private const float TheAlphaClumpsSideOfThePartysPoint = 8.5f;
    private const float TheDefamationsRadius = 17.2f;

    private static readonly TeaP4BusterDuty TheFirstBusters = TeaP4PerfectAlexanderPlan.BusterDuty(1);

    private void FateCalibrationAlphaIntoTheFirstBusters(float start)
    {
        ai.Move(start + 26.92f, EachTakesItsAlphaSpotByItsPlaintOppositeTheSafeClone, AnAlphaSpotsJitter);
        if (state.AlphaFirst == TeaP4Order.Motion)
        {
            ai.Move(start + 38.95f, UnderTheFirstMotionEveryBotWalksInFromWhereItStands, AnAlphaMotionWalksJitter);
            ai.Move(start + 39.75f, AndWalksBackOntoItsAlphaSpot, AnAlphaSpotsJitter);
        }
        if (state.AlphaSecond == TeaP4Order.Motion)
        {
            ai.Move(start + 43.06f, UnderTheSecondMotionTheClumpsTradePlaces, TheTradesJitter);
            ai.Move(start + 43.06f, AndTheDefamationWalksIn, AnAlphaMotionWalksJitter);
        }
        ai.Move(start + 44.93f, EveryoneBackToTheUptimeLayoutOnceTheCrossesHaveFired);
        ai.Move(OnThePartsClock(start, TheFirstBusters.SharerGoesAt!.Value), TheOffTankSharesTheFirstCapitalPunishment, TheBustersJitter);
        ai.Move(OnThePartsClock(start, TheFirstBusters.SharerStepsBackAt!.Value), TheOffTankStepsBackOutOfOrdainedPunishment, TheBustersJitter);
        world.Events.Add(OnThePartsClock(start, TheFirstBusters.ProvokesAt), TheOffTankProvokesHimOffTheMainTank);
    }

    private static float OnThePartsClock(float start, float onTheFightsClock)
        => start + onTheFightsClock - TeaP4PerfectAlexanderParts.FightClock(Alpha);

    private float ThePartysPointOppositeTheSafeClone => state.SafeClone + 180f;

    private Vector2 TheAssaultsSpot => OnBearing(TheAlphaClumpsRadius, ThePartysPointOppositeTheSafeClone - TheAlphaClumpsSideOfThePartysPoint);

    private Vector2 TheSharedSentencesSpot => OnBearing(TheAlphaClumpsRadius, ThePartysPointOppositeTheSafeClone + TheAlphaClumpsSideOfThePartysPoint);

    private Vector2 TheDefamationsSpot => OnBearing(TheDefamationsRadius, state.SafeClone);

    private Vector2 AlphaSpotOf(PartyRole seat) => state.AlphaRoleOf(seat) switch
    {
        TeaP4AlphaRole.AggravatedAssault => TheAssaultsSpot,
        TeaP4AlphaRole.Defamation => TheDefamationsSpot,
        _ => TheSharedSentencesSpot,
    };

    private IAiMove EachTakesItsAlphaSpotByItsPlaintOppositeTheSafeClone() => Spots(PerRole.All.Select(seat => (seat, AlphaSpotOf(seat))).ToArray());

    private IAiMove UnderTheFirstMotionEveryBotWalksInFromWhereItStands()
        => Spots(Living().Select(seat => (seat, TowardTheMiddleFrom(StandsOn(seat)))).ToArray());

    private IAiMove AndWalksBackOntoItsAlphaSpot() => EachTakesItsAlphaSpotByItsPlaintOppositeTheSafeClone();

    private IAiMove UnderTheSecondMotionTheClumpsTradePlaces()
        => Spots(PerRole.All.Where(seat => state.AlphaRoleOf(seat) != TeaP4AlphaRole.Defamation)
            .Select(seat => (seat, state.AlphaRoleOf(seat) == TeaP4AlphaRole.AggravatedAssault ? TheSharedSentencesSpot : TheAssaultsSpot)).ToArray());

    private IAiMove AndTheDefamationWalksIn()
        => Spots(Living().Where(seat => state.AlphaRoleOf(seat) == TeaP4AlphaRole.Defamation)
            .Select(seat => (seat, TowardTheMiddleFrom(StandsOn(seat)))).ToArray());

    private static IAiMove EveryoneBackToTheUptimeLayoutOnceTheCrossesHaveFired() => EveryoneOnTheUptimeLayout();

    private static IAiMove TheOffTankSharesTheFirstCapitalPunishment() => Spots((TheFirstBusters.Shares!.Value, TheFirstBusters.SharerSpot!.Value));

    private static IAiMove TheOffTankStepsBackOutOfOrdainedPunishment() => Spots((TheFirstBusters.Shares!.Value, TheFirstBusters.BackTo!.Value));

    private void TheOffTankProvokesHimOffTheMainTank()
    {
        var provoker = TheFirstBusters.Provokes;
        if (!NobodyPressesFor(provoker) || world.Party.Get(provoker) is not { } member || !member.IsAlive() || fight.Alexander.Enemy is not { } alexander) return;
        fight.Presses.Provoke(member, alexander);
    }

    private static Vector2 TowardTheMiddleFrom(Vector2 at) => at - MotionsStep * Vector2.Normalize(at);

    private static Vector2 OnBearing(float radius, float bearing)
        => new(radius * MathF.Sin(bearing * MathF.PI / 180f), -radius * MathF.Cos(bearing * MathF.PI / 180f));
}
