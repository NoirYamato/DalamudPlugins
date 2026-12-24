using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

public abstract partial class AaiStaticePartyFinderAi
{
    private const float FirstChainsComeOn = 198.45f;
    private const float FromTheNearClaw = 120f, FromTheFarClaw = 95f;
    private const float LeavesTheNearClaw = 198.4f, LeavesTheFarClaw = 199.4f;

    private sealed record TheEnds(Vector2 One, Vector2 Other, Vector2 Pair);

    private void TheFirstPresents()
    {
        moves.Move(179.6f, () => Together(Vector2.Zero));
        moves.Move(191.4f, () => Each(role => ClawsChase(role) is { } claw ? DrawsItAway(claw) : null));
        clock.Every(LooksEvery, 194f, FirstChainsComeOn - 0.3f, () => looks.Send(BesideItsPartner(state.FirstChained)));
        clock.Every(LooksEvery / 2f, 197.8f, 203.4f, () => looks.Send(ToTheClearEnds()));
        moves.Move(204.7f, AroundHer);
    }

    private AaiChase? ClawsChase(PartyRole role) => ChaseOf(role) is { With: AaiChaser.Claw } claw ? claw : null;

    private AaiChase? ChaseOf(PartyRole role) => state.Chases.Any(chase => chase.Player == role) ? state.Chases.First(chase => chase.Player == role) : null;

    private Vector2 DrawsItAway(AaiChase claw)
    {
        var pair = Geometry.Bearing(EndsOf(state.PresentsBombs).Pair);
        var toward = Geometry.Around(pair - claw.Bearing) < 180f ? 1f : -1f;
        return Geometry.At(claw.Bearing + toward * (IsNear(claw) ? FromTheNearClaw : FromTheFarClaw), EndStandsOut);
    }

    private bool IsNear(AaiChase claw) => Geometry.Apart(claw.Bearing, Geometry.Bearing(EndsOf(state.PresentsBombs).Pair)) <= 90f;

    private IAiMove ToTheClearEnds()
    {
        var ends = EndsOf(state.PresentsBombs);
        return Each(role => ChaseOf(role) switch
        {
            { With: AaiChaser.Missile } missile when clock.Now > FirstChainsComeOn + 0.1f => EndAwayFromItsMissile(missile, ends),
            { With: AaiChaser.Claw } claw when clock.Now > (IsNear(claw) ? LeavesTheNearClaw : LeavesTheFarClaw) => ends.Pair,
            _ => null,
        });
    }

    private Vector2 EndAwayFromItsMissile(AaiChase missile, TheEnds ends)
    {
        var (own, others) = FartherFrom(missile, ends);
        if (world.Party.FirstHuman is not { } human || !state.FirstChained.Contains(human) || HumansSpot is not { } at || at.Length() < DecidedOnceOut) return own;
        var theirs = Vector2.Distance(at, ends.One) < Vector2.Distance(at, ends.Other) ? ends.One : ends.Other;
        return human == missile.Player || theirs != own ? own : others;
    }

    private static (Vector2 Own, Vector2 Others) FartherFrom(AaiChase missile, TheEnds ends)
    {
        var from = AaiStaticeState.Unwrapped(missile);
        return Vector2.Distance(from, ends.One) > Vector2.Distance(from, ends.Other) ? (ends.One, ends.Other) : (ends.Other, ends.One);
    }

    private static TheEnds EndsOf(AaiBombs lit)
    {
        var (one, other, pair) = lit.Lit.Where(bomb => bomb != AaiBombs.Middle).ToList() switch
        {
            [1, 2] => (313f, 135f, 225f),
            [1, 3] => (47f, 225f, 313f),
            [1, 4] => (313f, 135f, 47f),
            [1, 5] => (225f, 47f, 135f),
            [2, 3] => (30f, 225f, 315f),
            [2, 4] => (135f, 315f, 30f),
            [3, 5] => (225f, 45f, 330f),
            _ => (135f, 330f, 45f),
        };
        return new(ByTheWallAt(one), ByTheWallAt(other), ByTheWallAt(pair));
    }

    private static Vector2 ByTheWallAt(float bearing) => Geometry.At(bearing, bearing is 30f or 330f ? 18.9f : 18.3f);

    private const float OutOfTheRings = 18f, InsideAStaffsHole = 11.5f;
    private const float WaitsRoundHer = 0.5f;
    private const float SettledBefore = 2.2f;

    private IReadOnlyDictionary<PartyRole, Vector2> lastTrapSpots = new Dictionary<PartyRole, Vector2>();

    private void TheLastPresents()
    {
        TakeTheTrap(4, from: 284.6f, hit: 292.0f);
        moves.Move(293.0f, AroundHer);
        moves.Move(299.6f, () => Each(role => state.LastTimers[role] == AaiTimer.Short ? BeforeTheMarchTo(PastTheRings) : PastTheRings));
        March(AaiTimer.Short, _ => PastTheRings);
        moves.Move(310.0f, ReadyForTheLastTrap);
        clock.Every(LooksEvery, 312f, AaiStaticeScenario.MarchesAt(AaiTimer.Long) - SettledBefore, () => looks.Send(ReadyForTheLastTrap()));
        March(AaiTimer.Long, role => lastTrapSpots[role]);
        moves.Move(320.7f, AroundHer);
    }

    private Vector2 PastTheRings => state.Guns[2].Blank switch
    {
        AaiSlice.One => Geometry.At(0f, InsideAStaffsHole),
        AaiSlice.Two => Geometry.At(45f, OutOfTheRings),
        AaiSlice.Three => Geometry.At(135f, OutOfTheRings),
        AaiSlice.Four => Geometry.At(180f, InsideAStaffsHole),
        AaiSlice.Five => Geometry.At(225f, OutOfTheRings),
        _ => Geometry.At(315f, OutOfTheRings),
    };

    private static Vector2 BeforeTheMarchTo(Vector2 end) => end.Length() < WaitsRoundHer
        ? end + new Vector2(0f, Geometry.MarchIsLong)
        : end - Vector2.Normalize(end) * Geometry.MarchIsLong;

    private void March(AaiTimer timer, Func<PartyRole, Vector2> to) => clock.Add(AaiStaticeScenario.MarchesAt(timer) - TurnsBefore, () =>
    {
        foreach (var role in state.LastTimers.Where(one => one.Value == timer).Select(one => one.Key)) TurnToMarch(role, to(role), state.LastMarches[timer]);
    });

    private IReadOnlyDictionary<PartyRole, Vector2> LastTrapSpots()
    {
        var lit = state.LastBombs.LitSpots();
        var theHumanIsStillToMarch = world.Party.FirstHuman is { } human && state.LastTimers[human] == AaiTimer.Long;
        return state.Trap(5) == AaiTrap.Stack ? Cardinals.ToDictionary(own => own.Key, own => ClearOfTheBombs(lit) + Geometry.At(own.Value, BesideEachOther)) : SpreadSpots(lit, NoDarts, theHumanIsStillToMarch);
    }

    private IAiMove ReadyForTheLastTrap()
    {
        lastTrapSpots = LastTrapSpots();
        return Each(role => state.LastTimers[role] == AaiTimer.Long ? BeforeTheMarchTo(lastTrapSpots[role]) : lastTrapSpots[role]);
    }
}
