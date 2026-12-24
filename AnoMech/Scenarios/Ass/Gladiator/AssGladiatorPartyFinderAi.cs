using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ass.Gladiator;

public sealed class AssGladiatorPartyFinderAi : IScenarioAi<AssGladiatorState>
{
    public string Name => "Party finder";
    public string? Group => "EU/NA";

    private const float OffTheCorner = 3.3f;
    private const float RingMargin = 1.5f;
    private const float OutOfThePuddle = 6.5f;
    private const float QuarterOfACell = 2.5f;
    private const float InACell = 5f;
    private const float ChainCorner = 13f;
    private const float BeforeTheStepIn = 9.2f;
    private const float AfterTheStepIn = 3.2f;
    private const float AtTheWall = 18.75f;
    private const float StandsOnASide = 2f;
    private const float HeadsForASide = 1.5f;
    private const float AMoveWorthMaking = 0.6f;

    private static readonly Vector2 NorthWest = new(-1f, -1f), NorthEast = new(1f, -1f), SouthWest = new(-1f, 1f), SouthEast = new(1f, 1f);
    private static readonly Vector2 PullsHimSouth = new(0f, 5f);

    private AssGladiatorState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;
    private readonly Dictionary<PartyRole, Vector2> sentTo = [];
    private Vector2 humanLeftFrom;

    public void Run(AssGladiatorState s, SimWorld w)
    {
        state = s;
        world = w;
        sentTo.Clear();
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 7f), healer: new(-1.5f, 12f), melee: new(2f, 9f), ranged: new(1.5f, 13f)));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));

        moves.Move(0.3f, () => AiMove.Light(tank: PullsHimSouth, healer: new(-2f, 8.5f), melee: new(3f, 5f), ranged: new(3f, 9f)));
        moves.Move(5.0f, AroundHim);
        SpectersOfMight(0, glows: 30.0f, ahead: 38.45f, behind: 40.9f);
        SpectersOfMight(1, glows: 49.2f, ahead: 57.60f, behind: 60.0f);
        SculptorsPassion(60.6f, 67.9f);
        CurseOfTheFallen();
        HatefulVisage();
        AccursedVisage();
        SunderedRemains();
        ScreamAndTowers();
        SpectersOfMight(2, glows: 266.0f, ahead: 274.49f, behind: 276.9f);
        SpectersOfMight(3, glows: 285.3f, ahead: 293.73f, behind: 296.2f);
        SculptorsPassion(296.8f, 304.1f);
    }

    private static IAiMove AroundHim() => AiMove.Light(tank: new(0f, -6.3f), healer: new(-3.5f, 8f), melee: new(1f, 5.5f), ranged: new(3.5f, 8f));

    private static Vector2 Quarter(PartyRole role) => role switch
    {
        PartyRole.MainTank => NorthWest,
        PartyRole.MeleeDpsA => NorthEast,
        PartyRole.RegenHealer => SouthWest,
        _ => SouthEast,
    };

    private void SpectersOfMight(int wave, float glows, float ahead, float behind)
    {
        moves.Move(glows, () => ByTheCorner(wave, beyond: false));
        moves.Move(ahead, () => ByTheCorner(wave, beyond: true));
        moves.Move(behind, AroundHim);
    }

    private IAiMove ByTheCorner(int wave, bool beyond)
    {
        var west = AssGladiatorState.RunsPast(state.Specters[wave].West);
        var east = AssGladiatorState.RunsPast(state.Specters[wave].East);
        var away = AssGladiatorState.FromTheNorth(wave) ? 1f : -1f;
        var spot = new Vector2(west - east, away * (west + east + (beyond ? OffTheCorner : -OffTheCorner)));
        return AiMove.BySeat(role => spot + Quarter(role) * 0.4f);
    }

    private void SculptorsPassion(float linesUp, float hits)
    {
        moves.Move(linesUp, InALine);
        for (var look = 1.9f; look < hits - linesUp - 1f; look += 0.5f) clock.Add(linesUp + look, () => Send(InALine()));
        moves.Move(hits, AroundHim);
    }

    private IAiMove InALine()
    {
        var from = state.Gladiator?.Position.Flat() ?? Vector2.Zero;
        var along = Toward(from, world.Party.IsHuman(PartyRole.RegenHealer) ? world.Party.Get(PartyRole.RegenHealer)!.Position.Flat() : Vector2.Zero);
        return AiMove.Light(tank: from + along * 3.2f, healer: from + along * 10f, melee: from + along * 5.8f, ranged: from + along * 8f);
    }

    private static Vector2 Toward(Vector2 from, Vector2 to)
    {
        var way = to - from;
        return way.Length() < 1.5f ? new Vector2(0f, 1f) : Vector2.Normalize(way);
    }

    private void CurseOfTheFallen()
    {
        var reaches = AssGladiatorState.RingReaches(state.Ring);
        moves.Move(97.6f, () => AiMove.BySeat(role => Diagonal(role, 8f)));
        moves.Move(101.6f, () => AiMove.BySeat(role => Diagonal(role, reaches + RingMargin)));
        moves.Move(110.55f, () => AiMove.BySeat(role => Diagonal(role, DroppedItsPuddle(role) && !state.SpreadsFirst
            ? reaches + RingMargin - OutOfThePuddle
            : reaches - RingMargin)));
        if (state.SpreadsFirst) moves.Move(114.1f, () => AiMove.BySeat(role => DroppedItsPuddle(role) ? Diagonal(role, reaches + 5f) : null));
        moves.Move(115.8f, AroundHim);
    }

    private bool DroppedItsPuddle(PartyRole role) => state.Curses.TryGetValue(role, out var curse) && curse == AssCurse.Puddle;

    private static Vector2 Diagonal(PartyRole role, float away) => Vector2.Normalize(Quarter(role)) * away;

    private void HatefulVisage()
    {
        moves.Move(138.6f, () => AiMove.BySeat(role => Quarter(role) * 5f));
        moves.Move(142.2f, () => AiMove.BySeat(role => state.Hateful.SafeCell(Quarter(role)) + ClearOfTheFirstLines));
        moves.Move(151.65f, () => AiMove.BySeat(role => state.Hateful.SafeCell(Quarter(role)) - ClearOfTheFirstLines));
        moves.Move(153.9f, AroundHim);
    }

    private static readonly Vector2 ClearOfTheFirstLines = new(QuarterOfACell, QuarterOfACell);

    private void AccursedVisage()
    {
        moves.Move(173.8f, () => AiMove.BySeat(role => Quarter(role) * 5f));
        moves.Move(177.3f, () => AiMove.BySeat(role => CellOf(role) + ClearOfTheFirstLines));
        for (var look = 178.3f; look < 185.5f; look += 0.6f) clock.Add(look, () => Send(AiMove.BySeat(role => CellOf(role) + ClearOfTheFirstLines)));
        moves.Move(186.7f, () => AiMove.BySeat(role => CellOf(role) - ClearOfTheFirstLines));
        moves.Move(189.0f, AroundHim);
    }

    private Vector2 CellOf(PartyRole role)
    {
        if (!state.Fates.TryGetValue(role, out var fate)) return Vector2.Zero;
        var cells = new[] { NorthWest, NorthEast, SouthWest, SouthEast }.Select(state.Accursed.DoubleCell).ToList();
        if (fate == AssFate.GildedTwice) return cells.Single(cell => state.Accursed.FlamesOver(cell).All(flame => flame == AssFlame.Silver));
        if (fate == AssFate.SilveredTwice) return cells.Single(cell => state.Accursed.FlamesOver(cell).All(flame => flame == AssFlame.Gold));
        var mixed = cells.Where(cell => state.Accursed.FlamesOver(cell).Distinct().Count() == 2).ToList();
        var pair = state.Fates.Where(held => held.Value == AssFate.OneOfEach).Select(held => held.Key).Order().ToList();
        return Split(pair, mixed, prefers: (seat, cell) => InTheQuarter(cell, seat), HumansCell)[role];
    }

    private static bool InTheQuarter(Vector2 cell, PartyRole seat) => MathF.Sign(cell.X) == Quarter(seat).X && MathF.Sign(cell.Y) == Quarter(seat).Y;

    private void SunderedRemains()
    {
        moves.Move(208.2f, () => AiMove.BySeat(role => Quarter(role)));
        moves.Move(215.9f, () => AiMove.BySeat(role => LastCorner(role) * ChainCorner), sprint: true);
        moves.Move(219.4f, () => AiMove.BySeat(role => LastCorner(role) * BeforeTheStepIn), jitter: 0.1f);
        moves.Move(221.3f, () => AiMove.BySeat(role => LastCorner(role) * AfterTheStepIn), jitter: 0.1f, sprint: true);
        moves.Move(223.7f, AroundHim);
    }

    private Vector2 LastCorner(PartyRole role)
    {
        var north = role is PartyRole.MainTank or PartyRole.MeleeDpsA;
        return state.FirstCircles == AssAxis.NorthSouth ? north ? NorthWest : SouthEast : north ? NorthEast : SouthWest;
    }

    private void ScreamAndTowers()
    {
        moves.Move(226.6f, () => AiMove.BySeat(role => Quarter(role)));
        clock.Add(228.2f, () => humanLeftFrom = HumansSpot());
        moves.Move(228.9f, () => OnTheLines(soak: AssLine.Second));
        for (var look = 229.5f; look < 233f; look += 0.5f) clock.Add(look, () => Send(OnTheLines(soak: AssLine.Second)));
        moves.Move(234.6f, () => OnTheLines(soak: AssLine.First));
        for (var look = 235.2f; look < 237.2f; look += 0.5f) clock.Add(look, () => Send(OnTheLines(soak: AssLine.First)));
        moves.Move(238.7f, AroundHim);
    }

    private IAiMove OnTheLines(AssLine soak) => AiMove.BySeat(role => state.Lines.TryGetValue(role, out var line)
        ? SideOf(role, line) * (line == soak ? AssGladiatorConstants.Geometry.TowersStandOut : AtTheWall)
        : null);

    private Vector2 SideOf(PartyRole role, AssLine line)
    {
        var northSouth = state.FirstTowers == AssAxis.NorthSouth == (line == AssLine.Second);
        var sides = northSouth ? new List<Vector2> { new(0f, -1f), new(0f, 1f) } : [new(-1f, 0f), new(1f, 0f)];
        var pair = state.Lines.Where(held => held.Value == line).Select(held => held.Key).Order().ToList();
        return Split(pair, sides, prefers: (seat, side) => Vector2.Dot(Quarter(seat), side) > 0f, HumansSide)[role];
    }

    private Dictionary<PartyRole, Vector2> Split(IReadOnlyList<PartyRole> pair, IReadOnlyList<Vector2> places, Func<PartyRole, Vector2, bool> prefers,
        Func<IReadOnlyList<Vector2>, Vector2?> humans)
    {
        var chosen = pair.FirstOrDefault(world.Party.IsHuman, pair[0]);
        var other = pair[0] == chosen ? pair[1] : pair[0];
        var first = prefers(chosen, places[1]) || prefers(other, places[0]) && !prefers(chosen, places[0]) ? places[1] : places[0];
        if (world.Party.IsHuman(chosen) && humans(places) is { } taken) first = taken;
        return new() { [chosen] = first, [other] = first == places[0] ? places[1] : places[0] };
    }

    private Vector2 HumansSpot() => world.Party.FirstHuman is { } role ? world.Party.Get(role)!.Position.Flat() : Vector2.Zero;

    private Vector2? HumansCell(IReadOnlyList<Vector2> cells)
    {
        var at = HumansSpot();
        return First(cells, cell => MathF.Abs(at.X - cell.X) < InACell && MathF.Abs(at.Y - cell.Y) < InACell);
    }

    private Vector2? HumansSide(IReadOnlyList<Vector2> sides)
        => First(sides, side => Vector2.Dot(HumansSpot() - humanLeftFrom, side) > HeadsForASide)
            ?? First(sides, side => Vector2.Dot(HumansSpot(), side) > StandsOnASide);

    private static Vector2? First(IReadOnlyList<Vector2> places, Func<Vector2, bool> where)
    {
        foreach (var place in places)
            if (where(place)) return place;
        return null;
    }

    private void Send(IAiMove spots)
    {
        foreach (var role in world.Party.Seats.Roles)
        {
            if (spots[(int)role] is not { } spot || !world.Party.IsBotDriven(role) || world.Party.Living(role) is not { } bot) continue;
            if (Vector2.Distance(bot.Position.Flat(), spot) < AMoveWorthMaking || sentTo.TryGetValue(role, out var last) && last == spot) continue;
            sentTo[role] = spot;
            bot.MoveTo(spot.OnTheFloor(), AiManager.RunSpeed);
        }
    }
}
