using System.Collections.Generic;

namespace AnoMech.Core.Game.Party;

// What one fight's hits take off the party ("Require healing"), on the fight's own HP scale: each hit as the party
// took it at the fight's item level, with the tanks' and DPS's party mitigation up but no healer's mitigation and
// none of the hit one's own. A heal of one potency restores HpPerPotency, at the potencies of the level the fight
// syncs to.
public sealed record PartyDamage(int Level, float HpPerPotency, float TankMaxHp, float HealerMaxHp, float DpsMaxHp, IReadOnlyDictionary<uint, HitDamage> Hits)
{
    public float MaxHp(PartyRole role) => role.IsTank() ? TankMaxHp : role.IsDps() ? DpsMaxHp : HealerMaxHp;

    // One potency of healing as a share of a member's max HP.
    public float PotencyShare(PartyRole role) => HpPerPotency / MaxHp(role);
}

// HP one hit takes from a tank and from anyone else. TankOwnMitigation is how much of it a tank took off with their
// own cooldowns, which the bot tanks have up without pressing anything.
// LeavesAtOne: the hit takes whatever HP its target has but one, whatever mitigation or shields are up.
public readonly record struct HitDamage(float NonTank, float Tank, float TankOwnMitigation = 0f, bool LeavesAtOne = false)
{
    public HitDamage(float everyone) : this(everyone, everyone) { }

    public static HitDamage ToOneHp => new(0f, 0f, LeavesAtOne: true);
}
