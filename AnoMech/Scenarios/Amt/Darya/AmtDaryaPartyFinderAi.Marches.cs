using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

public sealed partial class AmtDaryaPartyFinderAi
{
    private const float MarchesFar = 18f;
    private const float BesideItsPartner = 0.7f;
    private const float HasChosenItsWay = 1.8f;

    private const float StandsStill = 0.05f;

    private Vector2 humanWasAt;
    private float? humanLooks;

    private readonly record struct March(Vector2 From, float Heading);

    private void FirstMarch()
    {
        moves.Move(81.3f, () => FromWhereTheyMarch(FirstMarches()), CloseTogether);
        clock.Every(0.4f, 83.0f, 89.9f, () => looks.Send(FromWhereTheyMarch(FirstMarches())));
        clock.Every(0.3f, 83.2f, 90.0f, () => TurnTheirArrows(state.FirstOrder, FirstMarches()));
        clock.Every(0.1f, 90.1f, 90.4f, () => TurnTheirArrows(state.FirstOrder, FirstMarches()));
        clock.Every(0.1f, 82.9f, 90.4f, SeeWhichWayAHumanLooks);
    }

    private static IAiMove FromWhereTheyMarch(IReadOnlyDictionary<PartyRole, March> marches) =>
        AiMove.BySeat(role => marches.TryGetValue(role, out var march) ? march.From : (Vector2?)null);

    private void TurnTheirArrows(AmtDaryaOrder order, IReadOnlyDictionary<PartyRole, March> marches) =>
        Face(role => marches.TryGetValue(role, out var march) ? MathUtil.NormalizeRotation(march.Heading - order.Arrows[role].Turn()) : null);

    private Dictionary<PartyRole, March> FirstMarches()
    {
        var free = state.FreeCorners.Both().OrderBy(corner => ((int)corner - (int)state.LooksTo + 3) % 4).ToList();
        return Marches(state.FirstOrder, free[0].Way() * 16.2f, free[1].Way() * 16.2f);
    }

    private Dictionary<PartyRole, March> Marches(AmtDaryaOrder order, Vector2 tanksPairEnds, Vector2 healersPairEnds)
    {
        var (tanksPair, healersPair) = Pairs(order);
        var (first, second) = (tanksPairEnds, healersPairEnds);
        if (world.Party.FirstHuman is { } human && WhereAHumanMeansToMarch(order) is { } way)
        {
            var (own, other) = tanksPair.Contains(human) ? (first, second) : (second, first);
            if (Vector2.Dot(way, Vector2.Normalize(other)) > Vector2.Dot(way, Vector2.Normalize(own)) + 0.5f) (first, second) = (second, first);
        }
        return tanksPair.Select((role, place) => (role, MarchTo(first, place)))
            .Concat(healersPair.Select((role, place) => (role, MarchTo(second, place)))).ToDictionary(march => march.role, march => march.Item2);
    }

    private void SeeWhichWayAHumanLooks()
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } at) return;
        if (Vector2.Distance(at, humanWasAt) < StandsStill) humanLooks = world.Party.Get(human)!.Rotation;
        humanWasAt = at;
    }

    private Vector2? WhereAHumanMeansToMarch(AmtDaryaOrder order)
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } at) return null;
        if (at.Length() > HasChosenItsWay) return at;
        if (humanLooks is not { } faces) return null;
        var heads = faces + order.Arrows[human].Turn();
        return new Vector2(MathF.Sin(heads), MathF.Cos(heads));
    }

    private static March MarchTo(Vector2 end, int place)
    {
        var way = Vector2.Normalize(end);
        var aside = new Vector2(-way.Y, way.X) * (place == 0 ? BesideItsPartner : -BesideItsPartner);
        return new March(end - way * MarchesFar + aside, Bearing(way));
    }

    private static (PartyRole[] Tanks, PartyRole[] Healers) Pairs(AmtDaryaOrder order)
    {
        PartyRole[] tanks = [PartyRole.MainTank, PartyRole.PhysRangedDps], healers = [PartyRole.RegenHealer, PartyRole.MeleeDpsA];
        if (tanks.Count(order.Marked.Contains) == 1) return (tanks, healers);
        return ([PartyRole.MainTank, PartyRole.MeleeDpsA], [PartyRole.RegenHealer, PartyRole.PhysRangedDps]);
    }

    private int QuartersFromTheSouth => (int)state.CrackedBubble;

    private bool ConesGoAcrossFirst => state.TreasuresCones == AmtDaryaAxis.EastWest == (QuartersFromTheSouth % 2 == 0);

    private void SecondMarch()
    {
        var side = new Dictionary<PartyRole, float>();
        moves.Move(155.0f, () => FromWhereTheyMarch(SecondMarches()), CloseTogether);
        clock.Every(0.4f, 160.8f, 165.7f, () => looks.Send(FromWhereTheyMarch(SecondMarches()), worthMaking: 0.4f));
        clock.Every(0.3f, 161.0f, 165.7f, () => TurnTheirArrows(state.SecondOrder, SecondMarches()));
        clock.Every(0.1f, 165.8f, 166.1f, () => TurnTheirArrows(state.SecondOrder, SecondMarches()));
        clock.Every(0.1f, 160.7f, 166.1f, SeeWhichWayAHumanLooks);
        clock.Add(170.0f, () =>
        {
            foreach (var role in world.Party.Seats.Roles)
                if (world.Party.Living(role) is { } member) side[role] = MathF.Sign(Turned(member.Position.Flat(), (4 - QuartersFromTheSouth) % 4).X);
        });
        moves.Move(170.85f, () => OnTheirSides(side, ConesGoAcrossFirst ? new(7f, 3.5f) : new(3.5f, 7f)));
        moves.Move(173.85f, () => OnTheirSides(side, new(3.5f, -8f)));
    }

    private IAiMove OnTheirSides(IReadOnlyDictionary<PartyRole, float> side, Vector2 spot) => AiMove.BySeat(role =>
        side.TryGetValue(role, out var way) ? Turned(new Vector2(spot.X * way, spot.Y) + ApartInTheirPairs(role), QuartersFromTheSouth) : (Vector2?)null);

    private static Vector2 ApartInTheirPairs(PartyRole role) => role is PartyRole.MainTank or PartyRole.RegenHealer ? new(0.5f, 0.5f) : new(-0.5f, -0.5f);

    private Dictionary<PartyRole, March> SecondMarches()
    {
        var end = ConesGoAcrossFirst ? new Vector2(10.7f, 13.7f) : new Vector2(13.7f, 10.7f);
        return Marches(state.SecondOrder, Turned(end with { X = -end.X }, QuartersFromTheSouth), Turned(end, QuartersFromTheSouth));
    }
}
