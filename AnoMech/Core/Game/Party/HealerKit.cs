using System.Collections.Generic;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;

namespace AnoMech.Core.Game.Party;

// What the healers' statuses do to HP ("Require healing"): the mitigation they give, the shields they bank, and how
// they raise healing done and taken. The actions that put them on are JobActions' healing rows.
internal static class HealerKit
{
    // Counted on anyone who carries them, bot or human.
    public static readonly IReadOnlyDictionary<ushort, Mitigation> Mitigation = new Dictionary<ushort, Mitigation>
    {
        [299]  = new(Damage: 0.10f),   // Sacred Soil
        [2711] = new(Damage: 0.10f),   // Desperate Measures (Expedient)
        [317]  = new(Magic: 0.05f),    // Fey Illumination
        [2618] = new(Damage: 0.10f),   // Kerachole
        [2619] = new(Damage: 0.10f),   // Taurochole
        [3003] = new(Damage: 0.10f),   // Holos
        [1873] = new(Damage: 0.10f),   // Temperance
        [2708] = new(Damage: 0.15f),   // Aquaveil
        [849]  = new(Damage: 0.10f),   // Collective Unconscious
        [2717] = new(Damage: 0.10f),   // Exaltation
        [3896] = new(Damage: 0.10f),   // Sun Sign
        [3890] = new(Damage: 0.10f),   // The Bole
    };

    // Each shield's potency, for one put on some way that names no amount.
    public static readonly IReadOnlyDictionary<ushort, float> Shields = new Dictionary<ushort, float>
    {
        [297]  = 540f,   // Galvanize
        [2607] = 540f,   // Eukrasian Diagnosis
        [2609] = 320f,   // Eukrasian Prognosis
        [3365] = 300f,   // Holosakos
        [2612] = 300f,   // Haima
        [2613] = 200f,   // Panhaima
        [1218] = 500f,   // Divine Benison
        [3903] = 400f,   // Divine Caress
        [1889] = 400f,   // Intersection
        [1921] = 312f,   // Neutral Sect
        [3892] = 400f,   // The Spire
    };

    private static readonly (ushort Status, float Bonus)[] HealingDoneUp =
    [
        (1872, 0.20f),   // Temperance
        (1892, 0.20f),   // Neutral Sect
        (3898, 0.20f),   // Philosophia
        (317, 0.10f),    // Fey Illumination
    ];

    private static readonly (ushort Status, float Bonus)[] HealingTakenUp =
    [
        (1912, 0.10f),   // Asylum
        (2621, 0.10f),   // Autophysis
        (2622, 0.20f),   // Krasis
        (2710, 0.10f),   // Protraction
        (3888, 0.10f),   // The Arrow
    ];

    public static float HealingDone(SimCharacter? caster) => caster == null ? 1f : Bonus(caster, HealingDoneUp);

    public static float HealingTaken(SimCharacter target) => Bonus(target, HealingTakenUp);

    private static float Bonus(SimCharacter member, (ushort Status, float Bonus)[] table)
    {
        var factor = 1f;
        foreach (var (status, bonus) in table)
            if (member.HasStatus(status)) factor *= 1f + bonus;
        return factor;
    }

    public static BotHealKit? BotKit(JobId job) => job switch
    {
        JobId.WhiteMage => new BotHealKit(PartyHeal: 124, PartyPotency: 400f, PartyRegenHeal: 133, PartyRegenStatus: 150, SingleHeal: 135, SinglePotency: 800f),
        JobId.Scholar => new BotHealKit(PartyHeal: 186, PartyPotency: 520f, PartyRegenHeal: 0, PartyRegenStatus: 0, SingleHeal: 185, SinglePotency: 840f),
        JobId.Astrologian => new BotHealKit(PartyHeal: 3600, PartyPotency: 400f, PartyRegenHeal: 3601, PartyRegenStatus: 836, SingleHeal: 3610, SinglePotency: 800f),
        JobId.Sage => new BotHealKit(PartyHeal: 24286, PartyPotency: 300f, PartyRegenHeal: 0, PartyRegenStatus: 0, SingleHeal: 24284, SinglePotency: 450f),
        _ => null,
    };
}
