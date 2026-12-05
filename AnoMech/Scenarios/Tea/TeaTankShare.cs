using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea;

// A tank buster shared round one point: the hit each death is dealt as, how far it reaches from the point, centre to
// centre, how many must share it, a human tank's own mitigation it asks in Mitigation.Effective's terms, and the
// caller's reasons. With no TooFew a share of fewer than Needs kills nobody for being short.
public sealed record TeaTankShareRule(
    uint ActionId,
    float Reach,
    int Needs,
    float Mitigation,
    string NonTank,
    string? TooFew,
    string ShortOfMitigation);

public static class TeaTankShare
{
    // Everyone whose centre is within Reach of `centre` shares it, a non-tank and one under a tank's invulnerability
    // counted. The invulnerable die of nothing; each other dies of the first rule it breaks: a non-tank seat, fewer than
    // Needs in it (with a TooFew), a human tank short of its own mitigation. That last is asked only of a member the first
    // two let through, since it spends the shields it counted. One call judges one hit: a buster of several hits asks once
    // per hit, so a shield counts toward the first of them alone. Returns who was in it, in the party's order.
    public static IReadOnlyList<SimCharacter> Judge(TeaTankShareRule rule, Vector3 centre, SimParty party, Verdicts verdicts)
    {
        var inIt = party.ActiveMembers().Where(member => TeaParty.Apart(member.Position, centre) <= rule.Reach).ToList();
        foreach (var member in inIt.Where(member => !TeaParty.Invulnerable(member)))
        {
            var why = !TeaParty.OnATankSeat(member) ? rule.NonTank
                : rule.TooFew is { } tooFew && inIt.Count < rule.Needs ? tooFew
                : TeaParty.ShortOfMitigation(member, rule.Mitigation, rule.ActionId, party) ? rule.ShortOfMitigation
                : null;
            if (why is not null) verdicts.Kill(member, rule.ActionId, why);
        }
        return inIt;
    }
}
