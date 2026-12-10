using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Tea.P2Bjcc.TeaP2BjccPart;

namespace AnoMech.Scenarios.Tea.P2Bjcc;

public partial class TeaP2BjccLpduAi : IScenarioAi<TeaP2BjccState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float BaitJitter = 0.15f;

    private const float TheOffTankFirstLooksForTheMainTankAt = 9.25f;
    private const float TheOffTankLastLooksForTheMainTankAt = 12.5f;
    private const float TheOffTankLooksEvery = 0.25f;
    private const float TheMainTankHasLeftTheStackBeyond = 0.5f;
    private const float TheOffTankStandsInsideTheMainTankBy = 0.65f;

    private const float TheLandingIsFirstLookedForAt = 20.4f;
    private const float TheLandingIsLastLookedForAt = 21.4f;
    private const float TheLandingIsLookedForEvery = 0.25f;
    private const float TheRayCannotReachASpotFartherFromWhereHeLandedThan = 26.5f;

    private const float ThePhysicalRangedStepsAlongTheRimBy = 6.6f;
    private const float ThePhysicalRangedStepsOffTheRaysLineByDegrees = 75f;
    private const float ThePhysicalRangedStepsNoFurtherOutThan = 19.0f;

    private static readonly Vector3 BruteJusticeWhereTheLineUpLeftHim = new(-4.4f, 0f, -3.9f);
    private static readonly Vector3 CruiseChaserWhereTheLineUpLeftHim = new(-8.1f, 0f, 0f);

    private static readonly Vector2 TheMainTanksSpotOnTheLineUp = new(-9.5f, 0.5f);
    private static readonly Vector2 TheOffTanksSpotOnTheLineUp = new(-0.6f, -0.5f);
    private static readonly Vector2 TheMainTanksSpotAtTheWestWall = new(-16.8f, -4.5f);
    private static readonly Vector2 TheOffTanksSpotAtTheWestWall = new(-17.4f, -4.7f);
    private static readonly Vector2 ThePhysicalRangedsBaitAtTheEastWall = new(18.0f, 0f);

    private Vector2 theStackWasLastTakenOn;
    private bool theOffTankFollowedTheMainTankAway;
    private bool theOffTankHasSeenHimLand;
    private bool thePhysicalRangedHasStepped;

    private TeaP2BjccState state = null!;
    private SimWorld world = null!;
    private TeaP2BruteJusticeAndCruiseChaser fight = null!;
    private AiManager ai = null!;

    public void Run(TeaP2BjccState s, SimWorld w)
    {
        state = s;
        world = w;
        fight = s.Fight!;
        ai = new AiManager(world);
        theStackWasLastTakenOn = TheMainTanksSpotAtTheWestWall;
        theOffTankFollowedTheMainTankAway = theOffTankHasSeenHimLand = thePhysicalRangedHasStepped = false;
        ForgetTheChakramsPart();
        ForgetTheMissileCommandPart();
        ForgetTheVerdictPart();
        var parts = state.Parts;
        if (parts.First == Chakrams) StartInTheMiddleAsLimitCutLeftThem();
        if (parts.Plays(Chakrams)) ChakramsIntoTheFirstWater(parts.Start(Chakrams));
        if (parts.First == MissileCommand) StartWhereTheFirstWaterLeftEveryone();
        if (parts.Plays(MissileCommand)) MissileCommandIntoVerdict(parts.Start(MissileCommand));
        if (parts.First == TeaP2BjccPart.Verdict) StartWhereTheMissilesLeftEveryone();
        if (parts.Plays(TeaP2BjccPart.Verdict)) VerdictIntoGavel(parts.Start(TeaP2BjccPart.Verdict));
        if (parts.First == SuperJump) StartOnTheGavelLineUpWithBothBossesWhereItLeftThem();
        if (parts.Plays(SuperJump)) SuperJumpIntoTheKill(parts.Start(SuperJump));
    }

    private void StartOnTheGavelLineUpWithBothBossesWhereItLeftThem()
    {
        fight.Stand(TeaP2Boss.BruteJustice, new Placement(BruteJusticeWhereTheLineUpLeftHim, 0f).Face(OnTheFloor(TheMainTanksSpotOnTheLineUp)));
        fight.Stand(TeaP2Boss.CruiseChaser, new Placement(CruiseChaserWhereTheLineUpLeftHim, 0f).Face(OnTheFloor(TheOffTanksSpotOnTheLineUp)));
        world.Events.Add(0f, () => PutEveryoneOn(EveryoneOnTheGavelLineUp()));
    }

    private void SuperJumpIntoTheKill(float start)
    {
        ai.Move(start + 0.5f, BothTanksStackAtTheWestWall, BaitJitter);
        ai.Move(start + 0.5f, TheFiveStandSouthOfTheBossesClearOfThePunch);
        ai.Move(start + 0.5f, ThePhysicalRangedCrossesAloneToTheEastWall, BaitJitter);
        EveryLook(TheOffTankLooksEvery, start + TheOffTankFirstLooksForTheMainTankAt, start + TheOffTankLastLooksForTheMainTankAt,
            at => ai.Move(at, TheOffTankStepsInsideTheMainTankIfItStandsElsewhere, BaitJitter, sprint: true));
        ai.Move(start + 16.5f, TheFiveWalkWestBeyondTheRaysReachAsSuperJumpsBarShows);
        EveryLook(TheLandingIsLookedForEvery, start + TheLandingIsFirstLookedForAt, start + TheLandingIsLastLookedForAt, at =>
        {
            ai.Move(at, ThePhysicalRangedStepsAlongTheRimOutOfTheRayOnceHeHasLandedOnIt, BaitJitter);
            ai.Move(at, TheOffTankGoesBackToTheWestWallOnceHeHasLandedIfItFollowedTheMainTankAway, BaitJitter);
        });
    }

    private static void EveryLook(float every, float from, float until, Action<float> schedule)
    {
        for (var look = 0; from + look * every <= until + 0.001f; look++)
            schedule(from + look * every);
    }

    private void WhereTheTornadoesStandAndCheck(List<TrafficHazard> hazards)
    {
        foreach (var tornado in fight.Tornadoes.Where(tornado => !tornado.Gone))
        {
            var round = tornado.Rage.BotsWalkRound + TheBotsKeepOutOfATornadoBy;
            hazards.Add(TrafficHazard.Circle(Flat(tornado.Centre), round, 0f, float.PositiveInfinity));
            if (!tornado.Frozen)
                hazards.Add(TrafficHazard.Circle(Flat(tornado.Centre), round, tornado.FirstChecksAt - ABotIsOutOfATornadoBeforeItsFirstCheckBy, float.PositiveInfinity));
        }
    }

    private static IAiMove EveryoneOnTheGavelLineUp()
        => Spots(
            (MainTank, TheMainTanksSpotOnTheLineUp), (OffTank, TheOffTanksSpotOnTheLineUp), (RegenHealer, new(-6.4f, -0.5f)), (ShieldHealer, new(-3.5f, 0.5f)),
            (MeleeDpsA, new(-0.6f, 0f)), (MeleeDpsB, new(-3.5f, 0f)), (PhysRangedDps, new(-6.4f, 0f)), (CasterDps, new(-9.5f, 0f)));

    private IAiMove BothTanksStackAtTheWestWall()
    {
        theStackWasLastTakenOn = TheMainTanksSpotAtTheWestWall;
        return Spots((MainTank, TheMainTanksSpotAtTheWestWall), (OffTank, TheOffTanksSpotAtTheWestWall));
    }

    private static IAiMove TheFiveStandSouthOfTheBossesClearOfThePunch()
        => Spots(
            (RegenHealer, new(-10.0f, 5.1f)), (ShieldHealer, new(-9.9f, 2.3f)), (MeleeDpsA, new(-7.3f, 0.3f)), (MeleeDpsB, new(-8.3f, 1.1f)),
            (CasterDps, new(-7.7f, 4.3f)));

    private static IAiMove ThePhysicalRangedCrossesAloneToTheEastWall() => Spots((PhysRangedDps, ThePhysicalRangedsBaitAtTheEastWall));

    private IAiMove TheOffTankStepsInsideTheMainTankIfItStandsElsewhere()
    {
        if (world.Party.Get(MainTank) is not { } mainTank || !mainTank.IsAlive()) return Nobody();
        var holdsBruteJusticeAt = Flat(mainTank.Position);
        if (Vector2.Distance(holdsBruteJusticeAt, theStackWasLastTakenOn) <= TheMainTankHasLeftTheStackBeyond) return Nobody();
        theStackWasLastTakenOn = holdsBruteJusticeAt;
        theOffTankFollowedTheMainTankAway = true;
        return Spots((OffTank, TowardTheMiddle(holdsBruteJusticeAt, TheOffTankStandsInsideTheMainTankBy)));
    }

    private IAiMove TheOffTankGoesBackToTheWestWallOnceHeHasLandedIfItFollowedTheMainTankAway()
    {
        if (!theOffTankFollowedTheMainTankAway || theOffTankHasSeenHimLand || fight.BruteJusticeLandedOn is not { } landedOn) return Nobody();
        theOffTankHasSeenHimLand = true;
        return TheRayCannotReach(TheOffTanksSpotAtTheWestWall, Flat(landedOn)) ? Spots((OffTank, TheOffTanksSpotAtTheWestWall)) : Nobody();
    }

    private static bool TheRayCannotReach(Vector2 spot, Vector2 landed) => Vector2.Distance(spot, landed) > TheRayCannotReachASpotFartherFromWhereHeLandedThan;

    private static IAiMove TheFiveWalkWestBeyondTheRaysReachAsSuperJumpsBarShows()
        => Spots(
            (RegenHealer, new(-16.5f, 3.8f)), (ShieldHealer, new(-15.5f, 1.9f)), (MeleeDpsA, new(-13.6f, 0.8f)), (MeleeDpsB, new(-14.7f, -0.8f)),
            (CasterDps, new(-14.0f, 3.9f)));

    private IAiMove ThePhysicalRangedStepsAlongTheRimOutOfTheRayOnceHeHasLandedOnIt()
    {
        if (thePhysicalRangedHasStepped || fight.BruteJusticeLandedOn is not { } landedOn || world.Party.Get(PhysRangedDps) is not { } baiter
            || !ReferenceEquals(fight.SuperJumpsTarget, baiter))
            return Nobody();
        thePhysicalRangedHasStepped = true;
        var landed = Flat(landedOn);
        var towardTheRay = TheRaysBearingFrom(landed);
        var clockwise = Off(landed, ThePhysicalRangedStepsAlongTheRimBy, towardTheRay + ThePhysicalRangedStepsOffTheRaysLineByDegrees);
        var counterClockwise = Off(landed, ThePhysicalRangedStepsAlongTheRimBy, towardTheRay - ThePhysicalRangedStepsOffTheRaysLineByDegrees);
        var towardTheMiddle = Off(landed, ThePhysicalRangedStepsAlongTheRimBy, BearingFrom(landed, Vector2.Zero));
        return Spots((PhysRangedDps, WellInsideTheRim(clockwise) ? clockwise : WellInsideTheRim(counterClockwise) ? counterClockwise : towardTheMiddle));
    }

    private static bool WellInsideTheRim(Vector2 spot) => spot.Length() <= ThePhysicalRangedStepsNoFurtherOutThan;

    private float TheRaysBearingFrom(Vector2 landed)
        => world.Party.Find.Farest(OnTheFloor(landed)) is { } farthest
            ? BearingFrom(landed, Flat(farthest.Position))
            : 180f - (fight.BruteJustice.Enemy?.Rotation ?? 0f) * 180f / MathF.PI;

    private void TheSpotsGoToWhoeverStandsOnThem(Dictionary<PartyRole, Vector2> spots, IReadOnlyCollection<PartyRole> sentThere, float jitter, float deadline)
    {
        var human = world.Party.PlayerRole;
        if (IsABot(human) || !spots.TryGetValue(human, out var itsOwn) || world.Party.Get(human) is not { } member || !member.IsAlive()
            || traffic is not { } planner || !planner.TheHumanHasStoodStillFor(AHumanHasTakenASpotOnceStillFor))
            return;
        var stands = Flat(member.Position);
        foreach (var (bot, spot) in spots.ToList())
        {
            if (bot == human || !IsABot(bot) || !world.Party.Get(bot).IsAlive() || Vector2.Distance(stands, spot) > AHumanTakesASpotWithin) continue;
            (spots[bot], spots[human]) = (itsOwn, spot);
            if (sentThere.Contains(bot)) planner.Send(new Dictionary<PartyRole, ContactTraffic.Order> { [bot] = new(itsOwn, jitter) }, deadline);
            return;
        }
    }

    private void PutEveryoneOn(IAiMove spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(OnTheFloor(spot), 0f).Face(Vector3.Zero));
        }
    }

    private static Vector2 TowardTheMiddle(Vector2 spot, float by) => spot.Length() <= by ? spot : spot - Vector2.Normalize(spot) * by;

    private static float BearingFrom(Vector2 from, Vector2 to) => MathF.Atan2(to.X - from.X, from.Y - to.Y) * 180f / MathF.PI;

    private static Vector2 Off(Vector2 from, float distance, float bearingDegrees)
    {
        var radians = bearingDegrees * MathF.PI / 180f;
        return from + distance * new Vector2(MathF.Sin(radians), -MathF.Cos(radians));
    }

    private static Vector2 Flat(Vector3 position) => new(position.X, position.Z);

    private static Vector3 OnTheFloor(Vector2 spot) => new(spot.X, 0f, spot.Y);

    private static IAiMove Nobody() => AiMove.Create().NaturalOrder();

    private static IAiMove Spots(params (PartyRole Seat, Vector2 Spot)[] spots)
        => AiMove.Create(PerRole.All.Select(role => spots.Where(spot => spot.Seat == role).Select(spot => (Vector2?)spot.Spot).FirstOrDefault()).ToArray())
                 .Assignments(PerRole.All);
}
