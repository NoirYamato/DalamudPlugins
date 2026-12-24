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
    private const float FirstTrapAmongDarts = 124.06f;
    private const float BombsAreSpent = 121.6f;
    private const float WaitsOutsideTheMiddleBomb = 14.5f;
    private const float OnTheOuterRing = 13.2f, OnTheInnerRing = 10.8f;
    private const float BesideTheOuterLine = 5.2f, BesideTheInnerLine = 6.4f;

    private int? gathersOnLine;

    private void TheFirstDartboard()
    {
        moves.Move(82.5f, AroundHer);
        if (state.Trap(2) == AaiTrap.Stack) StackOnThreeColours();
        else SpreadOnThreeColours();
        moves.Move(125.8f, AroundHer);
    }

    private IReadOnlyList<Vector2> TurnedBombs => state.TurningBombs.LitSpots(state.RingSteps);

    private void SpreadOnThreeColours()
    {
        moves.Move(111.6f, Spots);
        clock.Every(LooksEvery, 116f, FirstTrapAmongDarts - 1.2f, () => looks.Send(Spots()));

        IAiMove Spots() => Spread(TurnedBombs, FirstDartsColours());
    }

    private void StackOnThreeColours()
    {
        moves.Move(111.6f, BehindTheirLine);
        clock.Every(LooksEvery, 116f, BombsAreSpent - 0.4f, () => looks.Send(BehindTheirLine()));
        clock.Every(LooksEvery, BombsAreSpent, FirstTrapAmongDarts + 0.3f, () => looks.Send(OnTheirOwnCells()));
    }

    private IReadOnlyDictionary<PartyRole, AaiColour> FirstDartsColours()
    {
        var colours = new Dictionary<PartyRole, AaiColour>
        {
            [PartyRole.MainTank] = AaiColour.Blue, [PartyRole.RegenHealer] = AaiColour.Yellow, [PartyRole.MeleeDpsA] = AaiColour.Red, [PartyRole.PhysRangedDps] = AaiColour.Red,
        };
        if (AaiStaticeState.Dps.All(state.FirstDarts.Contains))
            colours[PartyRole.MeleeDpsA] = state.FirstDarts.Contains(PartyRole.MainTank) ? AaiColour.Yellow : AaiColour.Blue;
        return state.FirstDarts.ToDictionary(role => role, role => colours[role]);
    }

    private static Vector2 WaitsOn(int line, bool theMiddleOneBurns) => Geometry.At(30f * line, theMiddleOneBurns ? WaitsOutsideTheMiddleBomb : Geometry.BoardSplitsAt);

    private int LineTheyGatherOn()
    {
        var middle = state.TurningBombs.Holds(AaiBombs.Middle);
        if (humanStandsAt is { } stands && IsClear(stands, TurnedBombs))
            gathersOnLine = Enumerable.Range(0, 12).MinBy(line => Vector2.Distance(WaitsOn(line, middle), stands));
        var outer = TurnedBombs.Where(bomb => bomb != Vector2.Zero).ToList();
        return gathersOnLine ??= Enumerable.Range(0, 12).MaxBy(line => MathF.Round(outer.Min(bomb => Vector2.Distance(WaitsOn(line, middle), bomb)), 1));
    }

    private IAiMove BehindTheirLine() => Together(WaitsOn(LineTheyGatherOn(), state.TurningBombs.Holds(AaiBombs.Middle)));

    private IAiMove OnTheirOwnCells()
    {
        var line = gathersOnLine ?? LineTheyGatherOn();
        var cells = new List<Vector2>
        {
            Geometry.At(30f * line + BesideTheOuterLine, OnTheOuterRing), Geometry.At(30f * line - BesideTheOuterLine, OnTheOuterRing),
            Geometry.At(30f * line + BesideTheInnerLine, OnTheInnerRing), Geometry.At(30f * line - BesideTheInnerLine, OnTheInnerRing),
        };
        var darts = FirstDartsColours();
        if (world.Party.FirstHuman is { } human && darts.ContainsKey(human) && HumansSpot is { } at && cells.Any(cell => Vector2.Distance(cell, at) < 1.5f))
            darts = WithTheHumansColour(darts, human, AaiDartboard.ColourAt(at));
        var spots = new Dictionary<PartyRole, Vector2>();
        foreach (var (role, colour) in darts)
        {
            spots[role] = cells.First(cell => AaiDartboard.ColourAt(cell) == colour);
            cells.Remove(spots[role]);
        }
        foreach (var role in Cardinals.Keys.Where(role => !spots.ContainsKey(role))) spots[role] = cells[0];
        return Each(role => spots[role]);
    }

    private const float ChainsComeOn = 235.68f;
    private const float DartsHaveLanded = 241.4f;
    private const float ToTheEnd = 95f, PastTheEnd = 130f, PastTheArmAhead = 130f;
    private const float EndStandsOut = 18.3f, PairStandsOut = 14f, PassesAt = 10f;
    private const float BesideTheArmsLine = 5f;
    private const float DecidedOnceOut = 3f;
    private const float WaitsForTheHumanUntil = 236.8f;

    private void TheLastDartboard()
    {
        moves.Move(213.0f, AroundHer);
        moves.Move(225.3f, () => Together(Vector2.Zero));
        clock.Every(LooksEvery, 233f, ChainsComeOn - 0.3f, () => looks.Send(BesideItsPartner(state.LastChained)));
        clock.Every(LooksEvery / 2f, ChainsComeOn + 0.15f, DartsHaveLanded - 0.4f, () => looks.Send(BehindTheArm()));
        clock.Every(LooksEvery / 2f, DartsHaveLanded, 245.2f, () => looks.Send(OutOfTheArmsWay()));
        moves.Move(245.6f, AroundHer);
    }

    private float TheArmsLine => state.Arms.BetweenTheAllowed(state.Forbidden);

    private IAiMove BesideItsPartner(IReadOnlyList<PartyRole> chained)
    {
        if (world.Party.FirstHuman is not { } human || !chained.Contains(human) || humanStandsAt is not { } stands || stands.Length() > DecidedOnceOut) return Each(_ => null);
        return AiMove.Single(chained.First(role => role != human), stands + new Vector2(BesideEachOther, 0f));
    }

    private float SideOf(PartyRole role)
    {
        var side = GoClockwiseOfTheArm.Contains(role) ? 1f : -1f;
        if (state.LastChained.Contains(role)) return TheHumansSide(state.LastChained) is { } theirs ? theirs.Role == role ? theirs.Side : -theirs.Side : side;
        var pair = Cardinals.Keys.Except(state.LastChained).ToList();
        if (TheHumansSide(pair) is { } humans) return humans.Role == role ? humans.Side : -humans.Side;
        var own = pair.FirstOrDefault(state.LastDarts.Contains, role);
        var chainedDart = state.LastChained.Where(state.LastDarts.Contains).ToList();
        var crossed = state.LastDarts.Contains(own) && chainedDart is [var other] && SideOf(other) == (GoClockwiseOfTheArm.Contains(own) ? 1f : -1f);
        return crossed ? -side : side;
    }

    private (PartyRole Role, float Side)? TheHumansSide(IReadOnlyList<PartyRole> among)
    {
        if (world.Party.FirstHuman is not { } human || !among.Contains(human) || HumansSpot is not { } at || at.Length() < DecidedOnceOut) return null;
        return (human, MathF.Sin((Geometry.Bearing(at) - TheArmsLine) * MathF.PI / 180f) < 0f ? -1f : 1f);
    }

    private bool RunsAheadOfTheArm(PartyRole role) => SideOf(role) == state.Arms.Way;

    private bool WaitsForTheHumanToChoose(PartyRole role) =>
        clock.Now < WaitsForTheHumanUntil && state.LastChained.Contains(role) && world.Party.FirstHuman is { } human && state.LastChained.Contains(human) && TheHumansSide(state.LastChained) is null;

    private IAiMove BehindTheArm() => Each(role =>
    {
        if (WaitsForTheHumanToChoose(role)) return null;
        var side = SideOf(role);
        if (!state.LastChained.Contains(role)) return Geometry.At(TheArmsLine + side * BesideTheArmsLine, PairStandsOut);
        return RunsAheadOfTheArm(role) ? Geometry.At(TheArmsLine + side * ToTheEnd, EndStandsOut) : RoundTheArmBehind(role, side);
    });

    private Vector2 RoundTheArmBehind(PartyRole role, float side)
    {
        var passes = Geometry.At(TheArmsLine + side * PastTheArmAhead, PassesAt);
        var at = world.Party.Living(role)?.Position.Flat() ?? Vector2.Zero;
        return clock.Now < 237.2f && at.Length() < OnTheOuterRing ? passes : Geometry.At(TheArmsLine + side * ToTheEnd, EndStandsOut);
    }

    private IAiMove OutOfTheArmsWay() => Each(role =>
    {
        var side = SideOf(role);
        if (!state.LastChained.Contains(role)) return Geometry.At(TheArmsLine + side * BesideTheArmsLine, InTheSlice);
        return Geometry.At(TheArmsLine + side * (RunsAheadOfTheArm(role) ? PastTheEnd : ToTheEnd), EndStandsOut);
    });
}
