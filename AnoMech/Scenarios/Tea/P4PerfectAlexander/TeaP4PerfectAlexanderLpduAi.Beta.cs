using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Tea.P4PerfectAlexander.TeaP4PerfectAlexanderPlan;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

public partial class TeaP4PerfectAlexanderLpduAi
{
    private const float ALightFollowersJitter = 0.3f;
    private const float ABaitsJitter = 0.3f;
    private const float ARadiantPointsJitter = 1.5f;

    private const float ABetaBeaconIsOffItsSpotBeyond = 0.1f;
    private const float ALightBeaconIsFollowedWithin = 2f;
    private const float TheDarkLongBaitsFromTheLightLongAtLeast = 30.6f;
    private const float TheDarkLongBaitsOutAtMost = 18.8f;
    private const float TheStackLooksEvery = 0.25f;
    private const float TheStackLooksSendFrom = 59.34f;
    private const float AHumanBeaconStandsStillWithin = 0.1f;
    private const float AHumanBeaconHasStoodStillFor = 0.5f;
    private const float AHumanBeaconIsOffItsStackBeyond = 1f;
    private const float AHumanBeaconStandsFromTheOtherStackAtLeast = 12f;
    private const float AStackIsSentAgainOnceItsBeaconMoves = 1f;
    private const float ABotSprintsAWalkOfAtLeast = 20f;
    private const float TheRadiantPointIn = 1f;
    private const float TheRadiantPointAtMost = 16.5f;
    private const float ALooksTimeTolerance = 0.01f;

    private readonly Dictionary<bool, (Vector2 On, float Since)> aHumanBeaconStoodStill = [];
    private readonly Dictionary<bool, Vector2> aStackWasLastSentOnto = [];
    private (bool Light, Vector2? Onto)? theStackFollowingAHumanBeacon;

    private void ForgetTheBetaPart()
    {
        aHumanBeaconStoodStill.Clear();
        aStackWasLastSentOnto.Clear();
        theStackFollowingAHumanBeacon = null;
    }

    private void FateCalibrationBetaIntoTheReturn(float start)
    {
        ai.Move(start + 24.8f, TheBeaconsAndTheDarkFollowersTakeTheirSpotsBeforeTheMarch, ABeaconOrADarkFollowersJitter);
        ai.Move(start + 24.8f, TheLightFollowersTakeTheirSpotsAcrossTheArena, ALightFollowersJitter);
        ai.Move(start + 47.9f, TheDarkFollowersHangOffAHumanDarkBeaconOffItsSpot, ABeaconOrADarkFollowersJitter);
        ai.Move(start + 47.9f, TheLightFollowersHangOffAHumanLightBeaconNearTheDot, ALightFollowersJitter);
        ai.Move(start + 55.39f, TheThreeBaitersTakeTheirWalls, ABaitsJitter);
        if (state.BetaOpticalSight == TeaP4OpticalSightKind.Spread) ai.Move(start + 58.59f, EveryoneSpreadsOnItsBetaSpot, ASpreadsJitter);
        else
        {
            ai.Move(start + 58.59f, EachColourStacksOnItsCentre, AStacksJitter);
            EveryLook(TheStackLooksEvery, start + 58.59f, start + 63.39f, at =>
            {
                world.Events.Add(at, () => theStackFollowingAHumanBeacon = AStackFollowsAHumanBeaconThatStandsStill(at, at >= start + TheStackLooksSendFrom - ALooksTimeTolerance));
                ai.Move(at, TheStacksBotsFarFromTheirHumanBeaconSprintOntoIt, AStacksJitter, sprint: true);
                ai.Move(at, TheStacksOtherBotsWalkOntoTheirHumanBeacon, AStacksJitter);
            });
        }
        ai.Move(start + 64.61f, TheBotsFarFromTheRadiantPointSprintToIt, ARadiantPointsJitter, sprint: true);
        ai.Move(start + 64.61f, EveryoneElseWalksToTheRadiantPoint, ARadiantPointsJitter);
        ai.Move(start + 69.81f, EveryoneOnTheUptimeLayout);
    }

    private IAiMove TheBeaconsAndTheDarkFollowersTakeTheirSpotsBeforeTheMarch()
        => Spots(PerRole.All.Where(seat => !IsALightFollower(state.BetaRoles[seat])).Select(seat => (seat, BetaSpotOf(state.BetaRoles[seat]))).ToArray());

    private IAiMove TheLightFollowersTakeTheirSpotsAcrossTheArena()
        => Spots(PerRole.All.Where(seat => IsALightFollower(state.BetaRoles[seat])).Select(seat => (seat, BetaSpotOf(state.BetaRoles[seat]))).ToArray());

    private IAiMove TheDarkFollowersHangOffAHumanDarkBeaconOffItsSpot()
    {
        if (AHumanBetaBeaconOffItsSpot(TeaP4BetaRole.DarkBeacon) is not { } standsOn) return Nobody();
        var spot = BetaSpotOf(TeaP4BetaRole.DarkBeacon);
        return Spots(BotsOf(TeaP4BetaRole.DarkLong, TeaP4BetaRole.DarkShort, TeaP4BetaRole.DarkNothing)
            .Select(seat => (seat, standsOn + BetaSpotOf(state.BetaRoles[seat]) - spot)).ToArray());
    }

    private IAiMove TheLightFollowersHangOffAHumanLightBeaconNearTheDot()
    {
        if (AHumanBetaBeaconOffItsSpot(TeaP4BetaRole.LightBeacon) is not { } standsOn) return Nobody();
        var dot = BetaSpotOf(TeaP4BetaRole.LightBeacon);
        if (Vector2.Distance(standsOn, dot) > ALightBeaconIsFollowedWithin) return Nobody();
        return Spots(BotsOf(TeaP4BetaRole.LightLong, TeaP4BetaRole.LightShort, TeaP4BetaRole.LightSharedSentence)
            .Select(seat => (seat, BetaSpotOf(state.BetaRoles[seat]) + standsOn - dot)).ToArray());
    }

    private Vector2? AHumanBetaBeaconOffItsSpot(TeaP4BetaRole beacon)
    {
        var seat = state.BetaSeatOf(beacon);
        if (IsABot(seat) || !IsAlive(seat)) return null;
        var standsOn = StandsOn(seat);
        return Vector2.Distance(standsOn, BetaSpotOf(beacon)) > ABetaBeaconIsOffItsSpotBeyond ? standsOn : null;
    }

    private IAiMove TheThreeBaitersTakeTheirWalls()
        => Spots(BetaBaits.Select(bait => (state.BetaSeatOf(bait.Key), bait.Key == TeaP4BetaRole.DarkLong ? TheDarkLongsBaitOutOfTheLightLongsRestrainingOrder() : bait.Value))
            .ToArray());

    private Vector2 TheDarkLongsBaitOutOfTheLightLongsRestrainingOrder()
    {
        var bait = BetaBaits[TeaP4BetaRole.DarkLong];
        var lightLong = state.BetaSeatOf(TeaP4BetaRole.LightLong);
        if (!IsAlive(lightLong)) return bait;
        var from = StandsOn(lightLong);
        if (Vector2.Distance(bait, from) >= TheDarkLongBaitsFromTheLightLongAtLeast) return bait;
        var way = Vector2.Normalize(bait);
        var along = Vector2.Dot(way, from);
        var outTo = along + MathF.Sqrt(MathF.Max(0f, along * along - from.LengthSquared() + TheDarkLongBaitsFromTheLightLongAtLeast * TheDarkLongBaitsFromTheLightLongAtLeast));
        return MathF.Min(outTo, TheDarkLongBaitsOutAtMost) * way;
    }

    private IAiMove EveryoneSpreadsOnItsBetaSpot()
        => Spots(PerRole.All.Select(seat => (seat, BetaSpotOf(seat, state.BetaRoles, TeaP4OpticalSightKind.Spread))).ToArray());

    private IAiMove EachColourStacksOnItsCentre()
        => Spots(PerRole.All.Select(seat => (seat, BetaSpotOf(seat, state.BetaRoles, TeaP4OpticalSightKind.Stack))).ToArray());

    private (bool Light, Vector2? Onto)? AStackFollowsAHumanBeaconThatStandsStill(float at, bool sends)
    {
        (bool Light, Vector2? Onto)? follow = null;
        foreach (var light in new[] { true, false })
        {
            var beacon = light ? TeaP4BetaRole.LightBeacon : TeaP4BetaRole.DarkBeacon;
            var seat = state.BetaSeatOf(beacon);
            if (IsABot(seat) || !IsAlive(seat)) continue;
            var standsOn = StandsOn(seat);
            if (!aHumanBeaconStoodStill.TryGetValue(light, out var still) || Vector2.Distance(still.On, standsOn) > AHumanBeaconStandsStillWithin)
                aHumanBeaconStoodStill[light] = still = (standsOn, at);
            if (!sends || follow is not null) continue;
            var onItsStack = Vector2.Distance(standsOn, BetaSpotOf(beacon, TeaP4OpticalSightKind.Stack)) <= AHumanBeaconIsOffItsStackBeyond;
            var farFromTheOtherStack = Vector2.Distance(standsOn, BetaSpotOf(light ? TeaP4BetaRole.DarkBeacon : TeaP4BetaRole.LightBeacon, TeaP4OpticalSightKind.Stack))
                                       >= AHumanBeaconStandsFromTheOtherStackAtLeast;
            if (aStackWasLastSentOnto.TryGetValue(light, out var sent))
            {
                if (Vector2.Distance(sent, standsOn) <= AStackIsSentAgainOnceItsBeaconMoves) continue;
                if (onItsStack)
                {
                    aStackWasLastSentOnto.Remove(light);
                    follow = (light, null);
                }
                else if (farFromTheOtherStack)
                {
                    aStackWasLastSentOnto[light] = standsOn;
                    follow = (light, standsOn);
                }
                continue;
            }
            if (at - still.Since < AHumanBeaconHasStoodStillFor - ALooksTimeTolerance || onItsStack || !farFromTheOtherStack) continue;
            aStackWasLastSentOnto[light] = standsOn;
            follow = (light, standsOn);
        }
        return follow;
    }

    private IEnumerable<PartyRole> TheStacksBotsOfAHumanBeacon()
        => theStackFollowingAHumanBeacon is { } follow
            ? PerRole.All.Where(seat => state.BetaRoles[seat].IsLight() == follow.Light && IsABot(seat) && IsAlive(seat))
            : [];

    private IAiMove TheStacksBotsFarFromTheirHumanBeaconSprintOntoIt()
        => Spots(TheStacksBotsOfAHumanBeacon().Where(seat => Vector2.Distance(StandsOn(seat), TheStackOf(seat)) >= ABotSprintsAWalkOfAtLeast)
            .Select(seat => (seat, TheStackOf(seat))).ToArray());

    private IAiMove TheStacksOtherBotsWalkOntoTheirHumanBeacon()
        => Spots(TheStacksBotsOfAHumanBeacon().Where(seat => Vector2.Distance(StandsOn(seat), TheStackOf(seat)) < ABotSprintsAWalkOfAtLeast)
            .Select(seat => (seat, TheStackOf(seat))).ToArray());

    private Vector2 TheStackOf(PartyRole seat)
        => theStackFollowingAHumanBeacon?.Onto ?? BetaSpotOf(seat, state.BetaRoles, TeaP4OpticalSightKind.Stack);

    private Vector2? TheRadiantPoint()
    {
        if (fight.Clones.LandedAt(state.RadiantJumper) is not { } landedAt) return null;
        var landed = Flat(landedAt);
        return landed.Length() <= TheRadiantPointIn ? Vector2.Zero : MathF.Min(landed.Length() - TheRadiantPointIn, TheRadiantPointAtMost) * Vector2.Normalize(landed);
    }

    private IAiMove TheBotsFarFromTheRadiantPointSprintToIt()
        => TheRadiantPoint() is { } point
            ? Spots(Living().Where(seat => IsABot(seat) && Vector2.Distance(StandsOn(seat), point) >= ABotSprintsAWalkOfAtLeast).Select(seat => (seat, point)).ToArray())
            : Nobody();

    private IAiMove EveryoneElseWalksToTheRadiantPoint()
        => TheRadiantPoint() is { } point
            ? Spots(PerRole.All.Where(seat => !(IsAlive(seat) && IsABot(seat) && Vector2.Distance(StandsOn(seat), point) >= ABotSprintsAWalkOfAtLeast)).Select(seat => (seat, point)).ToArray())
            : Nobody();

    private IEnumerable<PartyRole> BotsOf(params TeaP4BetaRole[] roles) => state.BetaRoles.SeatsOf(roles).Where(seat => IsABot(seat) && IsAlive(seat));

    private static bool IsALightFollower(TeaP4BetaRole role) => role.IsLight() && role != TeaP4BetaRole.LightBeacon;
}
