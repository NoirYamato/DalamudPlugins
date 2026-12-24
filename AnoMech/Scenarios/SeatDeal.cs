using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios;

// One card for each of a party's seats.
public static class SeatDeal
{
    // Every deal of the cards the seats may hold is as likely as the next. A pick no deal can give along with the seats'
    // before it is left out.
    public static IReadOnlyDictionary<PartyRole, T> Of<T>(Rng rng, PartySeats seats, IReadOnlyList<T> cards, IReadOnlyList<(PartyRole Role, T Card)> picks,
        Func<PartyRole, T, bool>? canHold = null) where T : struct, Enum
    {
        var deals = Orders(cards)
            .Select(order => seats.Roles.Zip(order).ToDictionary(pair => pair.First, pair => pair.Second))
            .Where(deal => canHold is null || deal.All(held => canHold(held.Key, held.Value)))
            .ToList();
        foreach (var (role, card) in picks)
            if (deals.Where(deal => deal[role].Equals(card)).ToList() is { Count: > 0 } left) deals = left;
        return deals[rng.Next(deals.Count)];
    }

    // The seats set to take `card`, for a setting's conflicts.
    public static List<PartyRole> Held<T>(this PerRoleSetting<T> setting, PartySeats seats, T card) where T : struct, Enum =>
        seats.Roles.Where(role => setting[role] is { } held && held.Equals(card)).ToList();

    private static IEnumerable<IReadOnlyList<T>> Orders<T>(IReadOnlyList<T> cards)
    {
        if (cards.Count == 0) return [[]];
        return cards.Distinct().SelectMany(first =>
        {
            var rest = cards.ToList();
            rest.Remove(first);
            return Orders(rest).Select(order => (IReadOnlyList<T>)[first, .. order]);
        });
    }
}
