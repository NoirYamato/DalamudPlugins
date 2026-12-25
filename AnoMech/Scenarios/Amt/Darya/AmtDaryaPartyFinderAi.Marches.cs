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
    private const float BesideItsPartner = 0.7f, WithinReachOfItsPartner = 3.5f;
    private const float StandsStill = 0.05f, LeadsThere = 8f, HasWalkedOn = 3f, IsOnItsWayThere = 3.7f, LeansThatWay = 0.5f;

    private Vector2 humanWasAt;
    private (Vector2 From, Vector2 To)? humansArrowLeads;
    private bool humanTakesTheOthersEnd;

    private readonly record struct March(Vector2 From, float Heading);

    private readonly record struct Ends(Vector2 TanksPairs, Vector2 HealersPairs)
    {
        public Ends Changed => new(HealersPairs, TanksPairs);
    }

    private void FirstMarch()
    {
        moves.Move(81.3f, () => FromWhereTheyMarch(FirstMarches()), CloseTogether);
        clock.Every(0.1f, 82.9f, 90.4f, () => SeeWhereAHumanMarches(state.FirstOrder, FirstEnds));
        clock.Every(0.4f, 83.0f, 89.9f, () => looks.Send(FromWhereTheyMarch(FirstMarches())));
        clock.Every(0.3f, 83.2f, 90.0f, () => TurnTheirArrows(state.FirstOrder, FirstMarches()));
        clock.Every(0.1f, 90.1f, 90.4f, () => TurnTheirArrows(state.FirstOrder, FirstMarches()));
        clock.Add(90.6f, ForgetWhereAHumanMarched);
    }

    private static IAiMove FromWhereTheyMarch(IReadOnlyDictionary<PartyRole, March> marches) =>
        AiMove.BySeat(role => marches.TryGetValue(role, out var march) ? march.From : (Vector2?)null);

    private void TurnTheirArrows(AmtDaryaOrder order, IReadOnlyDictionary<PartyRole, March> marches) =>
        Face(role => marches.TryGetValue(role, out var march) ? MathUtil.NormalizeRotation(march.Heading - order.Arrows[role].Turn()) : null);

    private Ends FirstEnds
    {
        get
        {
            var free = state.FreeCorners.Both().OrderBy(corner => ((int)corner - (int)state.LooksTo + 3) % 4).ToList();
            return new(free[0].Way() * 16.2f, free[1].Way() * 16.2f);
        }
    }

    private Dictionary<PartyRole, March> FirstMarches() => Marches(state.FirstOrder, FirstEnds);

    private Dictionary<PartyRole, March> Marches(AmtDaryaOrder order, Ends ends)
    {
        var (tanksPair, healersPair) = Pairs(order);
        if (humanTakesTheOthersEnd) ends = ends.Changed;
        return Of(tanksPair, ends.TanksPairs).Concat(Of(healersPair, ends.HealersPairs)).ToDictionary(march => march.Role, march => march.March);

        IEnumerable<(PartyRole Role, March March)> Of(PartyRole[] pair, Vector2 end) =>
            pair.Select((role, place) => (role, MarchTo(WithinReachOfAHuman(pair, end), place)));
    }

    private Vector2 WithinReachOfAHuman(PartyRole[] pair, Vector2 end)
    {
        if (world.Party.FirstHuman is not { } human || !pair.Contains(human) || humansArrowLeads is not { } arrow) return end;
        var apart = Vector2.Distance(arrow.To, end);
        return apart <= WithinReachOfItsPartner ? end : Vector2.Lerp(arrow.To, end, WithinReachOfItsPartner / apart);
    }

    private void ForgetWhereAHumanMarched() => (humansArrowLeads, humanTakesTheOthersEnd) = (null, false);

    private void SeeWhereAHumanMarches(AmtDaryaOrder order, Ends ends)
    {
        if (world.Party.FirstHuman is not { } human || HumansSpot is not { } at) return;
        var standsStill = Vector2.Distance(at, humanWasAt) < StandsStill;
        humanWasAt = at;
        var (own, others) = Pairs(order).Tanks.Contains(human) ? (ends.TanksPairs, ends.HealersPairs) : (ends.HealersPairs, ends.TanksPairs);
        if (humansArrowLeads is { } arrow && Vector2.Distance(at, arrow.From) > HasWalkedOn) humansArrowLeads = null;

        var to = at + Way(world.Party.Get(human)!.Rotation + order.Arrows[human].Turn()) * MarchesFar;
        var (offItsOwn, offTheOthers) = (Vector2.Distance(to, own), Vector2.Distance(to, others));
        if (standsStill && MathF.Min(offItsOwn, offTheOthers) < LeadsThere)
            (humansArrowLeads, humanTakesTheOthersEnd) = ((at, to), offTheOthers < offItsOwn);
        else if (humansArrowLeads is null && at.Length() > IsOnItsWayThere)
        {
            var leansToTheOthers = Vector2.Dot(Vector2.Normalize(at), Vector2.Normalize(others) - Vector2.Normalize(own));
            if (MathF.Abs(leansToTheOthers) > LeansThatWay) humanTakesTheOthersEnd = leansToTheOthers > 0f;
        }
    }

    private static Vector2 Way(float bearing) => new(MathF.Sin(bearing), MathF.Cos(bearing));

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

    private bool ConesHaveTheirBar => clock.Now > 164.7f;

    private void SecondMarch()
    {
        var side = new Dictionary<PartyRole, float>();
        moves.Move(155.0f, () => AiMove.BySeat(role => ApartInTheirPairs(role)), CloseTogether);
        clock.Every(0.1f, 160.7f, 166.1f, () => SeeWhereAHumanMarches(state.SecondOrder, SecondEnds));
        clock.Every(0.4f, 160.8f, 165.7f, () => looks.Send(FromWhereTheyMarch(SecondMarches()), worthMaking: 0.4f));
        clock.Every(0.3f, 161.0f, 165.7f, () => TurnTheirArrows(state.SecondOrder, SecondMarches()));
        clock.Every(0.1f, 165.8f, 166.1f, () => TurnTheirArrows(state.SecondOrder, SecondMarches()));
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

    private Ends SecondEnds
    {
        get
        {
            var end = !ConesHaveTheirBar ? new Vector2(12.2f, 12.2f) : ConesGoAcrossFirst ? new(10.7f, 13.7f) : new(13.7f, 10.7f);
            return new(Turned(end with { X = -end.X }, QuartersFromTheSouth), Turned(end, QuartersFromTheSouth));
        }
    }

    private Dictionary<PartyRole, March> SecondMarches() => Marches(state.SecondOrder, SecondEnds);
}
