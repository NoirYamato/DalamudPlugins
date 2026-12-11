using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Party;

// A bot healer heals about half of what the party takes: it owes each member half of the HP every hit takes from that
// member (a shield that soaks a hit leaves less to owe), less the HP its own heals gave back, and at each GCD heals the
// party when three or more are owed most of a party heal, or else the member owed the most, when that is most of a
// single-target heal. The player covers the other half; seated elsewhere on a healer's job, the two bots cover it all.
public sealed partial class PartyHealth
{
    private sealed class BotHealer(SimCharacter member, BotHealKit kit, float firstAt)
    {
        public const float Gcd = 2.5f;
        private const float Share = 0.5f;
        private const float WorthAHeal = 0.6f;
        private const float LooksAgainAfter = 0.5f;

        private readonly Dictionary<SimCharacter, float> owed = [];
        private float nextAt = firstAt;

        public SimCharacter Member { get; } = member;

        public void Took(SimCharacter target, float lost) => owed[target] = owed.GetValueOrDefault(target) + lost * Share;

        public void Covered(SimCharacter target, float given)
        {
            if (owed.TryGetValue(target, out var left)) owed[target] = Math.Max(0f, left - given);
        }

        public void Tick(PartyHealth health)
        {
            if (health.Clock < nextAt) return;
            nextAt = health.Clock + LooksAgainAfter;
            if (Member.Dead || Member is not ISimPartyMember seat) return;
            var due = health.Members.Select(m => (Member: m, Owed: Math.Min(owed.GetValueOrDefault(m), 1f - m.Hp))).ToList();
            if (due.Count(d => d.Owed >= WorthAHeal * kit.PartyPotency * health.PotencyShare(d.Member)) >= 3)
            {
                var regenUp = due.Count(d => d.Member.HasStatus(kit.PartyRegenStatus));
                seat.UseAction(kit.PartyRegenHeal != 0 && regenUp * 2 < due.Count ? kit.PartyRegenHeal : kit.PartyHeal, Member);
                nextAt = health.Clock + Gcd;
                return;
            }
            var worst = due.Where(d => d.Owed >= WorthAHeal * kit.SinglePotency * health.PotencyShare(d.Member))
                .OrderByDescending(d => d.Owed).Select(d => d.Member).FirstOrDefault();
            if (worst == null) return;
            seat.UseAction(kit.SingleHeal, worst);
            nextAt = health.Clock + Gcd;
        }
    }
}

// The heals a bot healer of one job casts: a party heal (and the one that leaves a regen, used while fewer than half
// the party carries that regen), and a single-target heal. Potencies are what each restores and banks at once.
internal sealed record BotHealKit(uint PartyHeal, float PartyPotency, uint PartyRegenHeal, ushort PartyRegenStatus, uint SingleHeal, float SinglePotency);
