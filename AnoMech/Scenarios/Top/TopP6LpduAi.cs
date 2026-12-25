using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Top;

internal static class TopP6LpduAi
{
    internal static readonly Vector2 MainTankInsideNorthForTheAutos = new(0f, -5f);
    internal static readonly Vector2 OffTankOutsideEastAndFarthestForTheAutos = new(14.5f, 0f);
    internal static readonly Vector2 TheRestInsideSouthForTheAutos = new(0f, 6f);

    internal static readonly Vector2 MainTankOutsideTheHitboxNorthToReadTheArrows = new(0f, -14f);
    internal static readonly Vector2 TheRestOutsideTheHitboxSouthToReadTheArrows = new(0f, 14f);
    internal static readonly Vector2 TheMiddleWhereTheFirstPuddlesDrop = Vector2.Zero;

    internal static readonly Vector2 TanksAtTheFrontOfTheWildChargeLineInFrontOfC = new(0f, 6.5f);
    internal static readonly Vector2 TheRestBehindTheTanksInTheWildChargeLine = new(0f, 10.5f);

    internal const float ExaflarePathRadius = 14f;
    internal const float OutPastTheSecondPuddlesBesideTheFirstExaflareRadius = 15.5f;
    internal const int BesideTheFirstExaflareAwayFromTheSecond = -1;

    private const float StepOutOfTheHitboxAsTheCastStartsThisLongBeforeTheFirstExplosion = 11.9f;
    private const float StackInTheMiddleOnceTwoArrowsHaveShownThisLongBeforeTheFirstExplosion = 5.9f;
    private const float LeaveTheMiddleOnceTheFirstPuddlesHaveDroppedThisLongBeforeTheFirstExplosion = 1f;
    private static readonly float[] OnToEachOfTheFirstThreeExaflaresPointsOnceTheSecondPuddlesAreGoneThisLongAfterTheFirstExplosion = [2.8f, 4.6f, 6.4f];

    internal static Vector2 AutoSpot(PartyRole role) => role switch
    {
        MainTank => MainTankInsideNorthForTheAutos,
        OffTank => OffTankOutsideEastAndFarthestForTheAutos,
        _ => TheRestInsideSouthForTheAutos,
    };

    internal static Vector2 OutsideTheHitboxToReadTheArrows(PartyRole role) => role switch
    {
        MainTank => MainTankOutsideTheHitboxNorthToReadTheArrows,
        OffTank => OffTankOutsideEastAndFarthestForTheAutos,
        _ => TheRestOutsideTheHitboxSouthToReadTheArrows,
    };

    internal static Vector2 WildChargeLineSpot(PartyRole role)
        => role.IsTank() ? TanksAtTheFrontOfTheWildChargeLineInFrontOfC : TheRestBehindTheTanksInTheWildChargeLine;

    internal static IAiMove EveryoneOnTheirAutoSpot() => ByRole(role => AutoSpot(role));

    internal static IAiMove LineUpInFrontOfCWithTheTanksFirst() => ByRole(role => WildChargeLineSpot(role));

    internal static float BearingOfExaflare(int firstExaflare, bool clockwise, int exaflare)
        => 45f * (firstExaflare + (clockwise ? exaflare : -exaflare));

    internal static Vector2 OnTheExaflarePath(int firstExaflare, bool clockwise, int exaflare)
        => OnRing(BearingOfExaflare(firstExaflare, clockwise, exaflare),
                  exaflare == BesideTheFirstExaflareAwayFromTheSecond ? OutPastTheSecondPuddlesBesideTheFirstExaflareRadius : ExaflarePathRadius);

    internal static void StepOutOfTheHitboxToReadTheArrowsThenStackInTheMiddle(AiManager ai, TopP6UnlimitedWaveCannon wave)
    {
        var firstExplosion = wave.FirstExplosionAt;
        ai.Move(firstExplosion - StepOutOfTheHitboxAsTheCastStartsThisLongBeforeTheFirstExplosion,
                () => ByRole(role => OutsideTheHitboxToReadTheArrows(role)));
        ai.Move(firstExplosion - StackInTheMiddleOnceTwoArrowsHaveShownThisLongBeforeTheFirstExplosion,
                () => Everyone(TheMiddleWhereTheFirstPuddlesDrop));
    }

    internal static void StraightOutBesideTheFirstExaflareThenFollowThemRound(AiManager ai, TopP6UnlimitedWaveCannon wave)
    {
        var firstExplosion = wave.FirstExplosionAt;
        ai.Move(firstExplosion - LeaveTheMiddleOnceTheFirstPuddlesHaveDroppedThisLongBeforeTheFirstExplosion,
                () => Everyone(OnTheExaflarePath(wave.FirstPoint, wave.Clockwise, BesideTheFirstExaflareAwayFromTheSecond)));
        for (var exaflare = 0; exaflare < OnToEachOfTheFirstThreeExaflaresPointsOnceTheSecondPuddlesAreGoneThisLongAfterTheFirstExplosion.Length; exaflare++)
        {
            var point = OnTheExaflarePath(wave.FirstPoint, wave.Clockwise, exaflare);
            ai.Move(firstExplosion + OnToEachOfTheFirstThreeExaflaresPointsOnceTheSecondPuddlesAreGoneThisLongAfterTheFirstExplosion[exaflare], () => Everyone(point));
        }
    }

    internal static Vector2 OnRing(float bearingDegrees, float radius)
    {
        var radians = bearingDegrees * MathF.PI / 180f;
        return new Vector2(radius * MathF.Sin(radians), -radius * MathF.Cos(radians));
    }

    internal static IAiMove Everyone(Vector2 spot) => ByRole(_ => spot);

    internal static IAiMove ByRole(Func<PartyRole, Vector2?> spotOf)
        => AiMove.Create(PerRole.All.Select(spotOf).ToArray()).Assignments(PerRole.All);
}
