using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaState;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

public sealed partial class UwuP4UltimaLpduAi
{
    private const float WallSpotTurn = 19f;
    private const float InFromTheWall = 9.5f;
    private const float PredationWall = 18.8f;
    private const float RainTurn = 30f;
    private static readonly Vector2 MainTankActiveOne = new(-4f, -3f);
    private static readonly Vector2 OffTankActiveOne = new(4f, -3f);
    private static readonly Vector2 PartyNorth = new(0f, -9.3f);
    private static readonly Vector2 LandslideBait = new(0f, -12.5f);
    private static readonly Vector2 MainTankLeft = new(5.5f, -12.5f);
    private static readonly Vector2 PartyRight = new(-5f, -13f);
    private static readonly Vector2 OffTankOnUltima = new(-3.5f, -7.2f);
    private static readonly Vector2[] EruptionPath = [new(-4f, 15f), new(-10.5f, 8.5f), new(-15f, -1f), new(-13f, -8.5f)];

    private Vector2?[] ActiveOne()
    {
        var spots = Ring(WaymarkFour + new Vector2(0f, 0.5f), Spread);
        spots[(int)PartyRole.MainTank] = MainTankActiveOne;
        spots[(int)PartyRole.OffTank] = OffTankActiveOne;
        return spots;
    }

    private IEnumerable<Beat> PredationBeats(float s) =>
    [
        new(s + 13.0f, PredationWallSpot, Plans: true, Until: s + 20.7f, ThenAt: s + 20.65f, ThenUntil: s + 23.1f),
        new(s + 20.65f, PredationWallSpot, Plans: true, Until: s + 23.1f),
        new(s + 25.9f, InFromTheWallSpot, Plans: true, Until: s + 28.1f),
        new(s + 28.6f, () => ActiveTwoNorth(eruptionBaitsSouth: true), Plans: true, Until: s + 39.5f),
        new(s + 39.75f, () => EruptionStep(1), Plans: true, Until: s + 45f, Jitter: 0.1f),
        new(s + 41.72f, () => EruptionStep(2), Plans: true, Until: s + 47f, Jitter: 0.1f),
        new(s + 43.73f, () => EruptionStep(3), Plans: true, Until: s + 49f, Jitter: 0.1f),
        new(s + 45.75f, () => ActiveTwoNorth(eruptionBaitsSouth: false), Plans: true, Until: s + 49.5f),
        new(s + 49.9f, () => ActiveTwoNorth(eruptionBaitsSouth: false), Plans: true, Until: s + 53.35f, Jitter: 0.1f),
        new(s + 53.35f, () => Ring(LandslideBait, TightSpread), Plans: true, Until: s + 55.0f, Jitter: 0.1f),
        new(s + 55.05f, () => Ring(WaymarkOne, TightSpread), Plans: true, Until: s + 57.6f, ThenAt: s + 57.6f, ThenUntil: s + 59.2f, Jitter: 0f),
        new(s + 55.75f, () => Ring(WaymarkOne, TightSpread), Plans: true, Until: s + 57.6f, ThenAt: s + 57.6f, ThenUntil: s + 59.2f, Jitter: 0f),
        new(s + 57.65f, () => Ring(WaymarkOne, TightSpread), Plans: true, Until: s + 59.2f, Jitter: 0f),
        new(s + 59.3f, SplitMainTankLeftPartyRight, Plans: true, Until: s + 72f),
        new(s + 66.7f, () => Only(PartyRole.OffTank, OffTankOnUltima), Plans: true, Until: s + 72f),
        new(s + 73.3f, () => RainDodge(-RainTurn), Plans: true, Until: s + 75.4f),
        new(s + 75.45f, () => RainDodge(-RainTurn), Plans: true, Until: s + 76.5f),
        new(s + 76.85f, () => RainDodge(0f), Plans: true, Until: s + 79f),
    ];

    internal int PredationCardinal()
    {
        var all = Enumerable.Range(0, 4).ToList();
        var candidates = all.Where(c => c != state.TitanCardinal
            && Vector2.Distance(At(CardinalBearing(c), WallRadius), state.Garuda) > UwuP4UltimaScenario.WickedTornadoOuter).ToList();
        if (candidates.Count == 0) candidates = all.Where(c => c != state.TitanCardinal).ToList();
        return candidates
            .OrderByDescending(c => MathF.Round(Vector2.Distance(At(CardinalBearing(c), WallRadius), state.Ultima), 1))
            .ThenByDescending(c => MathF.Round(Vector2.Distance(At(CardinalBearing(c), WallRadius), state.Ifrit), 1))
            .First();
    }

    internal float PredationWallBearing()
    {
        var wall = CardinalBearing(PredationCardinal());
        var left = At(wall - WallSpotTurn, PredationWall);
        var right = At(wall + WallSpotTurn, PredationWall);
        return Vector2.Distance(left, state.Ultima) >= Vector2.Distance(right, state.Ultima) ? wall - WallSpotTurn : wall + WallSpotTurn;
    }

    private Vector2?[] PredationWallSpot() => Ring(At(PredationWallBearing(), PredationWall), TightSpread);

    private Vector2?[] InFromTheWallSpot() => Ring(At(PredationWallBearing(), InFromTheWall), Spread);

    private Vector2?[] ActiveTwoNorth(bool eruptionBaitsSouth)
    {
        var spots = Ring(PartyNorth, TightSpread);
        if (!eruptionBaitsSouth) return spots;
        spots[(int)PartyRole.PhysRangedDps] = EruptionPath[0];
        spots[(int)PartyRole.CasterDps] = Mirrored(EruptionPath[0]);
        return spots;
    }

    private Vector2?[] EruptionStep(int step)
    {
        var spots = new Vector2?[8];
        spots[(int)PartyRole.PhysRangedDps] = EruptionPath[step];
        spots[(int)PartyRole.CasterDps] = Mirrored(EruptionPath[step]);
        return spots;
    }

    private static Vector2 Mirrored(Vector2 v) => new(-v.X, v.Y);

    private Vector2?[] SplitMainTankLeftPartyRight()
    {
        var spots = Ring(PartyRight, Spread);
        spots[(int)PartyRole.MainTank] = MainTankLeft;
        return spots;
    }

    private Vector2?[] RainDodge(float turn)
    {
        var spots = Ring(Turn(PartyRight, turn), Spread);
        spots[(int)PartyRole.MainTank] = Turn(MainTankLeft, turn);
        spots[(int)PartyRole.OffTank] = Turn(OffTankOnUltima, turn);
        return spots;
    }
}
