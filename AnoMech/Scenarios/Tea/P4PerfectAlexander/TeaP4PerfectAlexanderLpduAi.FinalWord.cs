using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Tea.P4PerfectAlexander;

public partial class TeaP4PerfectAlexanderLpduAi
{
    private const float ABeaconOrADarkFollowersJitter = 0f;
    private const float ASpreadsJitter = 0.15f;
    private const float AStacksJitter = 0.3f;
    private const float TheWaitsJitter = 1.5f;

    private const float MotionsStep = 4.2f;

    private const float TheDarkFollowersFirstLookAtAHumanDarkBeaconAt = 24.25f;
    private const float TheDarkFollowersLastLookAtAHumanDarkBeaconAt = 25.5f;
    private const float TheDarkFollowersLookEvery = 0.25f;
    private const float AHumanDarkBeaconStandsStillWithin = 0.1f;
    private const float AHumanDarkBeaconIsOffItsSpotBeyond = 0.3f;
    private const float AHumanDarkBeaconIsFollowedWithin = 3.5f;
    private const float TheDarkFollowersStandFromTheirBeacon = 3.3f;
    private const float TheDarkFollowersAreSentAgainBeyond = 0.3f;

    private static readonly Vector2 TheLightBeaconsSpotAtTheNorthWall = new(0f, -17.9f);
    private static readonly Vector2 TheDarkBeaconsSpotInsideC = new(0f, 12.9f);
    private static readonly Vector2 TheKnotAtTheEdgeOfC = new(0f, 9.6f);
    private static readonly Vector2 WhereTheMarchEnds = new(0f, -10.4f);
    private static readonly Vector2 TheWaitNorthOfHim = new(0f, -7.0f);

    private static readonly PartyRole[] TheNorthGroup = [MainTank, ShieldHealer, MeleeDpsA, CasterDps];

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> TheStackSpots = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(0.21f, -9.51f), [ShieldHealer] = new(1.27f, -8.60f), [MeleeDpsA] = new(-0.56f, -6.69f), [CasterDps] = new(1.62f, -6.13f),
        [OffTank] = new(3.24f, 5.99f), [RegenHealer] = new(5.07f, 3.59f), [MeleeDpsB] = new(3.10f, 4.16f), [PhysRangedDps] = new(5.85f, 5.78f),
    };

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> TheSpreadSpots = new Dictionary<PartyRole, Vector2>
    {
        [MainTank] = new(0.21f, -9.51f), [OffTank] = new(4.37f, 11.28f), [RegenHealer] = new(10.78f, -1.06f), [ShieldHealer] = new(1.76f, 0.07f),
        [MeleeDpsA] = new(-8.39f, 1.69f), [MeleeDpsB] = new(-4.44f, 8.39f), [PhysRangedDps] = new(12.90f, 5.71f), [CasterDps] = new(-7.26f, -6.69f),
    };

    private Vector2? theHumanDarkBeaconStoodOnAtTheLastLook;
    private Vector2? theDarkFollowersWereLastSentOffAHumanDarkBeaconOn;

    private void ForgetTheFinalWordPart()
    {
        theHumanDarkBeaconStoodOnAtTheLastLook = null;
        theDarkFollowersWereLastSentOffAHumanDarkBeaconOn = null;
    }

    private void TheFinalWordIntoOpticalSight(float start)
    {
        ai.Move(start + 17.2f, TheLightBeaconSprintsToTheNorthWall, ABeaconOrADarkFollowersJitter, sprint: true);
        ai.Move(start + 17.2f, TheDarkBeaconTakesItsSpotInsideC, ABeaconOrADarkFollowersJitter);
        ai.Move(start + 17.2f, TheDarkFollowersStandBetweenItsBeaconAndHim, ABeaconOrADarkFollowersJitter);
        ai.Move(start + 17.2f, TheLightFollowersJoinTheKnotAtTheEdgeOfC);
        if (state.FirstOrder == TeaP4Order.Motion)
        {
            ai.Move(start + 22.97f, EveryoneStepsAsideAsOrdainedMotionTakesEffect, ABeaconOrADarkFollowersJitter);
            ai.Move(start + 23.67f, TheBeaconsAndTheDarkFollowersStepBackOntoTheirSpots, ABeaconOrADarkFollowersJitter);
            ai.Move(start + 23.67f, TheLightFollowersStepBackIntoTheKnot);
        }
        EveryLook(TheDarkFollowersLookEvery, start + TheDarkFollowersFirstLookAtAHumanDarkBeaconAt, start + TheDarkFollowersLastLookAtAHumanDarkBeaconAt,
            at => ai.Move(at, TheDarkFollowersStandOffAHumanDarkBeaconWhereItStands, ABeaconOrADarkFollowersJitter));
        if (state.SecondOrder == TeaP4Order.Motion)
        {
            ai.Move(start + 34.12f, TheFollowersWalkSouthAsOrdainedMotionTakesEffect, ABeaconOrADarkFollowersJitter);
            ai.Move(start + 34.12f, TheBeaconsWalkToTheWait, ABeaconOrADarkFollowersJitter);
        }
        ai.Move(start + 34.72f, EveryoneWaitsNorthOfHim, TheWaitsJitter);
        EveryoneTakesItsOpticalSightSpots(start + 41.9f, state.FirstOpticalSight);
        EveryoneTakesItsOpticalSightSpots(start + 48.07f, state.SecondOpticalSight);
        ai.Move(start + 53.07f, EveryoneOnTheUptimeLayout);
    }

    private void EveryoneTakesItsOpticalSightSpots(float at, TeaP4OpticalSightKind kind)
    {
        if (kind == TeaP4OpticalSightKind.Spread) ai.Move(at, EveryoneSpreadsOnItsOwnSpot, ASpreadsJitter);
        else ai.Move(at, EachGroupStacksOnItsSpots, AStacksJitter);
    }

    private IAiMove TheLightBeaconSprintsToTheNorthWall() => Spots((Beacon(TeaP4Colour.Light), TheLightBeaconsSpotAtTheNorthWall));

    private IAiMove TheDarkBeaconTakesItsSpotInsideC() => Spots((Beacon(TeaP4Colour.Dark), TheDarkBeaconsSpotInsideC));

    private IAiMove TheDarkFollowersStandBetweenItsBeaconAndHim() => Spots(Followers(TeaP4Colour.Dark).Select(seat => (seat, TheKnotAtTheEdgeOfC)).ToArray());

    private IAiMove TheLightFollowersJoinTheKnotAtTheEdgeOfC() => Spots(Followers(TeaP4Colour.Light).Select(seat => (seat, TheKnotAtTheEdgeOfC)).ToArray());

    private IAiMove EveryoneStepsAsideAsOrdainedMotionTakesEffect()
        => Spots(Living().Select(seat => (seat, StandsOn(seat) + new Vector2(TheNorthGroup.Contains(seat) ? -MotionsStep : MotionsStep, 0f))).ToArray());

    private IAiMove TheBeaconsAndTheDarkFollowersStepBackOntoTheirSpots()
        => Spots(
            [(Beacon(TeaP4Colour.Light), TheLightBeaconsSpotAtTheNorthWall), (Beacon(TeaP4Colour.Dark), TheDarkBeaconsSpotInsideC),
             .. Followers(TeaP4Colour.Dark).Select(seat => (seat, TheKnotAtTheEdgeOfC))]);

    private IAiMove TheLightFollowersStepBackIntoTheKnot() => TheLightFollowersJoinTheKnotAtTheEdgeOfC();

    private IAiMove TheDarkFollowersStandOffAHumanDarkBeaconWhereItStands()
    {
        var beacon = Beacon(TeaP4Colour.Dark);
        if (IsABot(beacon) || world.Party.Get(beacon) is not { } member || !member.IsAlive()) return Nobody();
        var standsOn = StandsOn(beacon);
        var stoodStill = theHumanDarkBeaconStoodOnAtTheLastLook is { } before && Vector2.Distance(before, standsOn) < AHumanDarkBeaconStandsStillWithin;
        theHumanDarkBeaconStoodOnAtTheLastLook = standsOn;
        var offItsSpot = Vector2.Distance(standsOn, TheDarkBeaconsSpotInsideC);
        var nothingSentYet = theDarkFollowersWereLastSentOffAHumanDarkBeaconOn is null;
        if (!stoodStill || (nothingSentYet && offItsSpot <= AHumanDarkBeaconIsOffItsSpotBeyond) || offItsSpot > AHumanDarkBeaconIsFollowedWithin) return Nobody();
        var spot = standsOn + TheDarkFollowersStandFromTheirBeacon * Vector2.Normalize(WhereTheMarchEnds - standsOn);
        if (theDarkFollowersWereLastSentOffAHumanDarkBeaconOn is { } sent && Vector2.Distance(sent, spot) <= TheDarkFollowersAreSentAgainBeyond) return Nobody();
        theDarkFollowersWereLastSentOffAHumanDarkBeaconOn = spot;
        return Spots(Followers(TeaP4Colour.Dark).Where(IsABot).Select(seat => (seat, spot)).ToArray());
    }

    private IAiMove TheFollowersWalkSouthAsOrdainedMotionTakesEffect()
        => Spots(Followers(TeaP4Colour.Light).Concat(Followers(TeaP4Colour.Dark)).Where(IsAlive)
            .Select(seat => (seat, StandsOn(seat) + new Vector2(0f, MotionsStep))).ToArray());

    private IAiMove TheBeaconsWalkToTheWait() => Spots((Beacon(TeaP4Colour.Light), TheWaitNorthOfHim), (Beacon(TeaP4Colour.Dark), TheWaitNorthOfHim));

    private static IAiMove EveryoneWaitsNorthOfHim() => Spots(PerRole.All.Select(seat => (seat, TheWaitNorthOfHim)).ToArray());

    private static IAiMove EveryoneSpreadsOnItsOwnSpot() => Spots(PerRole.All.Select(seat => (seat, TheSpreadSpots[seat])).ToArray());

    private IAiMove EachGroupStacksOnItsSpots()
    {
        if (fight.OpticalSight.StackMarked is not { } marked) return EveryoneSpreadsOnItsOwnSpot();
        var trade = TeaP4PerfectAlexanderPlan.StackGroups(marked.First, marked.Second).Trade;
        PartyRole TakesTheSpotOf(PartyRole seat) => trade is not { } traded ? seat : seat == traded.Seat ? traded.With : seat == traded.With ? traded.Seat : seat;
        return Spots(PerRole.All.Select(seat => (seat, TheStackSpots[TakesTheSpotOf(seat)])).ToArray());
    }

    private PartyRole Beacon(TeaP4Colour colour) => state.FinalWord.First(role => role.Beacon && role.Colour == colour).Seat;

    private IEnumerable<PartyRole> Followers(TeaP4Colour colour) => state.FinalWord.Where(role => !role.Beacon && role.Colour == colour).Select(role => role.Seat);

    private IEnumerable<PartyRole> Living() => PerRole.All.Where(IsAlive);

    private bool IsAlive(PartyRole seat) => world.Party.Get(seat) is { } member && member.IsAlive();

    private Vector2 StandsOn(PartyRole seat) => Flat(world.Party.Get(seat)!.Position);
}
