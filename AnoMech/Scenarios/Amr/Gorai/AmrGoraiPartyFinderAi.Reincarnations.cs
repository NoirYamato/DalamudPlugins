using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amr.Gorai;

public abstract partial class AmrGoraiPartyFinderAi
{
    private const float LooksEvery = 0.3f;
    private const float HoldsATetherAt = 7f;
    private const float GoesRoundHimAt = 4.5f;
    private const float PassesOutsideBy = 1.5f, StepsOutsideBy = 0.35f, KeepsOutsideWithin = 1f;
    private const float TakesATetherFrom = 3.5f, TakesATetherTo = 9f;
    private const float InsideTheHolder = 1.5f, StepsOverItsLine = 0.2f;
    private const float StepsRoundHimBy = MathF.PI / 4f;
    private const float ConesNeedApart = MathF.PI / 4f - 0.05f;

    private static readonly float[] LeansInATower = [0f, 0.1f, -0.1f, 0.2f, -0.2f];

    private void FirstReincarnation()
    {
        moves.Move(102.5f, () => AiMove.Light(tank: new(0f, 6.5f), healer: new(-1.5f, 8.5f), melee: new(1.5f, 6.5f), ranged: new(1f, 8.5f)));
        clock.Every(LooksEvery, 117.0f, AmrGoraiScenario.FirstBursts[^1] - 0.1f, () => looks.Send(AtTheTowers()));
    }

    private static int WaveOf(AmrFirstHand hand, Func<int, bool> which) => AmrGoraiState.Hands(hand).Select(one => one.Wave).Where(which).DefaultIfEmpty(-1).Min();

    private AmrTower TowerOf(PartyRole role, int wave) =>
        state.FirstTowers.Single(tower => AmrGoraiState.Hands(state.FirstHands[role]).Contains(tower.Takes) && tower.Takes.Wave == wave);

    private bool Shows(int wave) => clock.Now >= AmrGoraiScenario.FirstBursts[wave] - AmrGoraiScenario.TowersShowFor;

    private IAiMove AtTheTowers()
    {
        var wave = AmrGoraiScenario.FirstBursts.Count(burst => burst < clock.Now);
        var soakers = state.FirstHands.Where(held => WaveOf(held.Value, one => one == wave) == wave).Select(held => held.Key).ToList();
        var takers = state.FirstHands.Keys.Except(soakers).ToList();
        var spots = soakers.ToDictionary(role => role, role => TowerOf(role, wave).Spot);
        var taking = WhoTakesFromWhom(takers);
        foreach (var (taker, holder) in taking)
            spots[taker] = HumansTether(besides: taker, takers, taking) is { } theirs
                ? OutsideOf(theirs, taker, OnTheWay(taker, holder))
                : RoundHim(taker, OnTheWay(taker, holder), takers.Where(HoldsATether).Select(SpotOf));
        foreach (var taker in takers.Where(role => !spots.ContainsKey(role)))
            if (WhereItHolds(taker, wave, soakers, takers, spots) is { } spot) spots[taker] = spot;
        return AiMove.BySeat(role => spots.TryGetValue(role, out var spot) ? spot : (Vector2?)null);
    }

    private Vector2 SpotOf(PartyRole role) => world.Party.Get(role)?.Position.Flat() ?? Vector2.Zero;

    private Dictionary<PartyRole, Vector2> WhoTakesFromWhom(List<PartyRole> takers)
    {
        var holders = state.Purgations.Select(AmrGoraiScenario.HolderOf).OfType<SimCharacter>().ToList();
        var free = holders.Where(holder => !takers.Any(role => ReferenceEquals(world.Party.Get(role), holder))).Select(holder => holder.Position.Flat()).ToList();
        var empty = takers.Where(role => !holders.Contains(world.Party.Get(role)!)).ToList();
        var taking = new Dictionary<PartyRole, Vector2>();
        if (free.Count == 0 || empty.Count == 0) return taking;
        if (free.Count == 1 || empty.Count == 1)
        {
            var human = empty.FirstOrDefault(world.Party.IsHuman, empty[0]);
            taking[human] = free.MinBy(holder => HowFar(human, holder));
            return taking;
        }
        var straight = HowFar(empty[0], free[0]) + HowFar(empty[1], free[1]);
        var crossed = HowFar(empty[0], free[1]) + HowFar(empty[1], free[0]);
        if (world.Party.FirstHuman is { } player && empty.Contains(player))
        {
            var which = HowFar(player, free[0]) <= HowFar(player, free[1]) ? 0 : 1;
            taking[player] = free[which];
            taking[empty.Single(role => role != player)] = free[1 - which];
            return taking;
        }
        taking[empty[0]] = free[straight <= crossed ? 0 : 1];
        taking[empty[1]] = free[straight <= crossed ? 1 : 0];
        return taking;
    }

    private Vector2? HumansTether(PartyRole besides, List<PartyRole> takers, Dictionary<PartyRole, Vector2> taking)
    {
        if (world.Party.FirstHuman is not { } human || human == besides || !takers.Contains(human)) return null;
        return HoldsATether(human) ? SpotOf(human) : taking.TryGetValue(human, out var theirs) ? theirs : null;
    }

    private float HowFar(PartyRole taker, Vector2 holder) => Vector2.Distance(SpotOf(taker), OnTheWay(taker, holder));

    private Vector2 OnTheWay(PartyRole taker, Vector2 holder)
    {
        var from = Himself;
        var beam = AwayFrom(from, holder, otherwise: South);
        var most = MathF.Max(1f, MathF.Min(TakesATetherTo, Vector2.Distance(from, holder) - InsideTheHolder));
        var along = Math.Clamp(Vector2.Dot(SpotOf(taker) - from, beam), MathF.Min(TakesATetherFrom, most), most);
        var onItsLine = from + beam * along;
        return onItsLine + AwayFrom(SpotOf(taker), onItsLine, otherwise: Vector2.Zero, StepsOverItsLine) * StepsOverItsLine;
    }

    private Vector2 RoundHim(PartyRole taker, Vector2 to, IEnumerable<Vector2> pastNoneOf)
    {
        var from = SpotOf(taker) - Himself;
        if (from.Length() < StandsOnASide || Apart(from, to - Himself) < StepsRoundHimBy) return to;
        var tethered = pastNoneOf.Select(spot => spot - Himself).ToList();
        if (tethered.Count == 0) return to;
        var way = tethered.Any(spot => AngleOnTo(from, spot) < AngleOnTo(from, to - Himself)) ? -1f : 1f;
        return Himself + Turned(Vector2.Normalize(from), way * StepsRoundHimBy) * GoesRoundHimAt;
    }

    private Vector2 OutsideOf(Vector2 humansTether, PartyRole taker, Vector2 to)
    {
        var from = SpotOf(taker) - Himself;
        if (from.Length() < StandsOnASide) return to;
        var outside = Vector2.Distance(humansTether, Himself) + PassesOutsideBy;
        var (on, tetherOn) = (AngleOnTo(from, to - Himself), AngleOnTo(from, humansTether - Himself));
        var (radius, back) = tetherOn < on ? (outside, GoesRoundHimAt) : (GoesRoundHimAt, outside);
        var turn = on * radius <= (MathF.Tau - on) * back ? on : on - MathF.Tau;
        var isBeside = Apart(from, humansTether - Himself) < KeepsOutsideWithin;
        var step = isBeside ? StepsOutsideBy : StepsRoundHimBy;
        if (MathF.Abs(turn) < step) return to;
        return Himself + Turned(Vector2.Normalize(from), MathF.Sign(turn) * step) * (isBeside ? outside : GoesRoundHimAt);
    }

    private static float AngleOnTo(Vector2 from, Vector2 to)
    {
        var angle = MathUtil.NormalizeRotation(Bearing(to) - Bearing(from));
        return angle < 0f ? angle + MathF.Tau : angle;
    }

    private bool HoldsATether(PartyRole role) => state.Purgations.Any(tether => ReferenceEquals(AmrGoraiScenario.HolderOf(tether), world.Party.Get(role)));

    private Vector2? WhereItHolds(PartyRole taker, int wave, List<PartyRole> soakers, List<PartyRole> takers, Dictionary<PartyRole, Vector2> spots)
    {
        var next = WaveOf(state.FirstHands[taker], one => one > wave);
        var others = takers.Where(role => role != taker).Select(role => world.Party.IsHuman(role) ? SpotOf(role) : spots.GetValueOrDefault(role, Vector2.Zero))
            .Where(spot => spot.Length() > StandsOnASide);
        if (next >= 0 && Shows(next))
        {
            var tower = TowerOf(taker, next).Spot;
            var keepOff = soakers.Select(role => world.Party.IsHuman(role) && SpotOf(role).Length() > StandsOnASide ? SpotOf(role) : TowerOf(role, wave).Spot).Concat(others).ToList();
            return LeansInATower.Select(lean => Turned(tower, lean)).MaxBy(spot => MathF.Min(ConesNeedApart, keepOff.Min(one => Apart(one, spot))));
        }
        if (!HoldsATether(taker)) return null;
        var clearOf = soakers.Select(role => TowerOf(role, wave).Spot).Concat(others).ToList();
        return Enumerable.Range(0, 8).Select(way => Turned(South * HoldsATetherAt, way * MathF.PI / 4f))
            .Where(spot => clearOf.All(one => Apart(one, spot) > ConesNeedApart)).OrderBy(spot => Vector2.Distance(spot, SpotOf(taker))).Cast<Vector2?>().FirstOrDefault();
    }

    private const float InnerSpot = 6.5f, CornerSpot = 13f;
    private const float LineMargin = 1.4f;

    private void LastReincarnation()
    {
        moves.Move(240.6f, AroundHim);
        moves.Move(255.6f, WhereTheTowersDrop);
        clock.Every(0.5f, 258.1f, 262.6f, () => looks.Send(WhereTheTowersDrop()));
        moves.Move(263.15f, () => InTheirOwnQuarters(InnerSpot), sprint: true);
        clock.Every(0.5f, 265.65f, 267.2f, () => looks.Send(InTheirOwnQuarters(InnerSpot)));
        moves.Move(267.85f, () => InTheirOwnQuarters(CornerSpot), jitter: 0.2f);
        moves.Move(270.35f, () => ClearOf(state.Flicker.FirstLines, role => DroppedForIt(role).Spot), jitter: 0.2f);
        moves.Move(272.75f, () => ClearOf(state.Flicker.SecondLines, SpotOf), jitter: 0.2f);
        moves.Move(276.0f, AroundHim);
    }

    private PartyRole OtherOfItsPair(PartyRole role) => state.LastHands.Keys.Single(other => other != role && FirstColour(other) == FirstColour(role));

    private AmrColour FirstColour(PartyRole role) => AmrGoraiState.Hands(state.LastHands[role])[0];

    private AmrColour ThirdColour(PartyRole role) => AmrGoraiState.Hands(state.LastHands[role])[2];

    private float SideOf(PartyRole role, Func<PartyRole, float> humans, Func<PartyRole, float> bots)
    {
        var other = OtherOfItsPair(role);
        return world.Party.IsHuman(role) ? humans(role) : world.Party.IsHuman(other) ? -humans(other) : bots(role);
    }

    private float SideWhereItStands(PartyRole role, float otherwise)
    {
        var along = Vector2.Dot(SpotOf(role), state.AlongTheHalves);
        return MathF.Abs(along) < StandsOnASide ? otherwise : MathF.Sign(along);
    }

    private float NorthOrWestFirst(PartyRole role) => role < OtherOfItsPair(role) ? -1f : 1f;

    private bool IsOnTheHalfItDropsOn(PartyRole role) => Vector2.Dot(SpotOf(role), state.HalfOf(AmrGoraiState.Other(FirstColour(role)))) > StandsOnASide;

    private IAiMove WhereTheTowersDrop() => AiMove.BySeat(role =>
    {
        if (!state.LastHands.ContainsKey(role)) return (Vector2?)null;
        var side = SideOf(role, humans: human => IsOnTheHalfItDropsOn(human) ? SideWhereItStands(human, NorthOrWestFirst(human)) : NorthOrWestFirst(human), bots: NorthOrWestFirst);
        return state.HalfOf(AmrGoraiState.Other(FirstColour(role))) * AmrGoraiConstants.Geometry.OuterTowers + state.AlongTheHalves * side * AmrGoraiConstants.Geometry.InnerTowers;
    });

    private List<AmrTower> DroppedOnItsHalf(PartyRole role) =>
        state.DroppedTowers.Where(tower => Vector2.Dot(tower.Spot, state.HalfOf(FirstColour(role))) > 0f).ToList();

    private AmrTower DroppedForIt(PartyRole role)
    {
        var fits = DroppedOnItsHalf(role).Where(tower => tower.Takes.Colour == ThirdColour(role)).ToList();
        if (fits.Count == 0) return DroppedOnItsHalf(role).FirstOrDefault(new AmrTower(state.HalfOf(FirstColour(role)) * AmrGoraiConstants.Geometry.OuterTowers, default));
        var side = SideOf(role, humans: human => SideWhereItStands(human, NorthOrWestFirst(human)), bots: bot => SideWhereItDropped(bot));
        return fits.MaxBy(tower => Vector2.Dot(tower.Spot, state.AlongTheHalves) * side);
    }

    private readonly Dictionary<PartyRole, float> droppedOnSide = [];

    private float SideWhereItDropped(PartyRole role)
    {
        if (!droppedOnSide.TryGetValue(role, out var side)) droppedOnSide[role] = side = SideWhereItStands(role, NorthOrWestFirst(role));
        return side;
    }

    private IAiMove InTheirOwnQuarters(float away) => AiMove.BySeat(role =>
    {
        if (!state.LastHands.ContainsKey(role)) return (Vector2?)null;
        var side = MathF.Sign(Vector2.Dot(DroppedForIt(role).Spot, state.AlongTheHalves));
        return (state.HalfOf(FirstColour(role)) + state.AlongTheHalves * side) * away;
    });

    private IAiMove ClearOf(IReadOnlyList<Placement> lines, Func<PartyRole, Vector2> wish)
    {
        var areas = lines.Select(line => new AoeQuery(AmrGoraiConstants.ActionId.FlickeringLine, line)).ToList();
        return AiMove.BySeat(role => world.Party.IsBotDriven(role) && state.LastHands.ContainsKey(role)
            ? new ClearFloor(areas, AmrZone.GoraisRoom.Arena, around: wish(role), reach: 6f, step: 0.25f, margin: LineMargin).Nearest(wish(role))
            : (Vector2?)null);
    }
}
