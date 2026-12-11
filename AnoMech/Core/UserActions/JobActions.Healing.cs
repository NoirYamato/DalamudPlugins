using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.UserActions;

// "Require healing": what the healers' actions, and the few heals of the other roles, do to the party's HP. They apply
// beside the Actions table's effects, and only while the run keeps HP (PartyHealth.Active). Potencies are the actions'
// own at level 100, and in a fight synced below 85 (PartyHealth.Level) those each job's Enhanced Healing Magic raises
// take their values from before it (From85); one potency restores the fight's PartyDamage.HpPerPotency. No crits but
// Recitation's, and no MP. A ground effect (Asylum, Sacred Soil, Earthly Star, the Liturgy of the Bell) stands where its
// healer stood as they pressed it. The scholar's fairy isn't in the sim, so none of its heals is played.
internal static unsafe partial class JobActions
{
    private const ushort Zoe = 2611, EmergencyTactics = 792, Confession = 1219, NeutralSectHeal = 1892, NeutralSectShield = 1921;
    private const ushort Horoscope = 1890, HoroscopeHelios = 1891, Macrocosmos = 2718, Kardion = 2605, Kardia = 2604;
    private const ushort Soteria = 2610, Eudaimonia = 3899, Galvanize = 297, EukrasianDiagnosis = 2607, EukrasianPrognosis = 2609;
    private const ushort Catalyze = 1918;
    private const uint SpellCategory = 2;

    // What a critical heal restores against a normal one, at either fight's gear (UNVERIFIED: the stat is a player's).
    private const float CriticalHeal = 1.6f;

    private delegate IEnumerable<SimCharacter> Recipients(ActionContext ctx, PartyHealth health);

    // Whom the action lands on: its target, or the party in its circle round the caster (ActionTargets).
    private static readonly Recipients Landed = (ctx, _) => ActionTargets.Friendly(ctx);
    private static readonly Recipients Self = (ctx, _) => [ctx.Caster];
    private static Recipients AroundCaster(float radius) => (ctx, health) => health.MembersAround(ctx.Caster.Position, radius);
    private static Recipients AroundTarget(float radius) => (ctx, health) => health.MembersAround(TargetOf(ctx, health).Position, radius);

    private static readonly Dictionary<uint, IActionEffect[]> HealingActions = new()
    {
        // WHM
        [120]   = [Heals(From85(500f, 450f))],                                       // Cure
        [135]   = [Heals(From85(800f, 700f))],                                       // Cure II
        [131]   = [Heals(From85(600f, 550f), AroundTarget(10f)), ConfessionHeals(AroundTarget(10f))],   // Cure III
        [124]   = [Heals(From85(400f, 300f)), ConfessionHeals()],                    // Medica
        [133]   = [Heals(From85(250f, 200f)), Regens(150, 15f, From85(150f, 100f)), ConfessionHeals()],   // Medica II
        [37010] = [Heals(250f), Regens(3880, 15f, 175f), ConfessionHeals()],         // Medica III
        [137]   = [Regens(158, 18f, From85(250f, 200f))],                            // Regen
        [16531] = [Heals(From85(800f, 700f))],                                       // Afflatus Solace
        [16534] = [Heals(From85(400f, 300f)), ConfessionHeals()],                    // Afflatus Rapture
        [3570]  = [Heals(700f)],                                                     // Tetragrammaton
        [140]   = [Healing((ctx, h) => { foreach (var m in Landed(ctx, h)) h.HealToFull(ctx.Caster, m); })],   // Benediction
        [3571]  = [Heals(400f)],                                                     // Assize
        [3569]  = [Healing((ctx, h) => h.PlaceZone(ctx.Caster, 15f, 24f, 100f, 1912))],   // Asylum
        [7433]  = [Grants(Confession, 10f)],                                         // Plenary Indulgence
        [16536] = [Grants(1872, 20f, Self), Grants(1873, 20f, AroundCaster(50f))],   // Temperance
        [25861] = [Grants(2708, 8f)],                                                // Aquaveil
        [25862] = [Healing((ctx, h) => h.HangTheBell(ctx.Caster, 20f, 5))],          // Liturgy of the Bell
        [28509] = [Healing((ctx, h) => h.RingOut(ctx.Caster))],                      // Liturgy of the Bell, pressed again
        [7432]  = [Shields(1218, 15f, 500f)],                                        // Divine Benison
        [37011] = [Shields(3903, 10f, 400f)],                                        // Divine Caress

        // SCH
        [190]   = [Heals(From85(450f, 400f))],                                       // Physick
        [185]   = [GalvanizeHeal(300f, From85(540f, 375f), catalyzes: true), Consumes(EmergencyTactics)],   // Adloquium
        [186]   = [GalvanizeHeal(200f, From85(320f, 230f)), Consumes(EmergencyTactics)],   // Succor
        [37013] = [GalvanizeHeal(200f, 360f), Consumes(EmergencyTactics)],           // Concitation
        [189]   = [Heals(600f)],                                                     // Lustrate
        [3583]  = [Heals(400f, recited: true)],                                      // Indomitability
        [7434]  = [Blooms(1220, 45f, 800f, belowHalf: true, recited: true)],         // Excogitation
        [16542] = [Healing((ctx, h) => h.Recite(ctx.Caster, 15f))],                  // Recitation
        [188]   = [Healing((ctx, h) => h.PlaceZone(ctx.Caster, 15f, 15f, 100f, 299))],   // Sacred Soil
        [3585]  = [Healing((ctx, h) => h.SpreadShield(TargetOf(ctx, h), Galvanize, AroundTarget(30f)(ctx, h)))],   // Deployment Tactics
        [25867] = [Grants(2710, 10f), Healing((ctx, h) => { foreach (var m in Landed(ctx, h)) h.HealShare(ctx.Caster, m, 0.1f); })],   // Protraction
        [25868] = [Grants(2711, 20f)],                                               // Expedient
        [3586]  = [Grants(EmergencyTactics, 15f, Self)],                             // Emergency Tactics

        // AST
        [3594]  = [Heals(From85(500f, 400f))],                                       // Benefic
        [3610]  = [Heals(From85(800f, 700f))],                                       // Benefic II
        [3595]  = [Heals(From85(250f, 200f)), Regens(835, 15f, From85(250f, 200f)), NeutralSectShields(From85(625f, 600f))],   // Aspected Benefic
        [3600]  = [Heals(From85(400f, 330f)), HoroscopeGrows()],                     // Helios
        [3601]  = [Heals(From85(250f, 200f)), Regens(836, 15f, From85(150f, 100f)), NeutralSectShields(From85(312f, 250f)), HoroscopeGrows()],   // Aspected Helios
        [37030] = [Heals(250f), Regens(3894, 15f, 175f), NeutralSectShields(312f), HoroscopeGrows()],   // Helios Conjunction
        [3614]  = [Healing((ctx, h) => { foreach (var m in Landed(ctx, h)) h.Heal(ctx.Caster, m, 400f + 500f * Math.Clamp((1f - m.Hp) / 0.7f, 0f, 1f)); })],   // Essential Dignity
        [16556] = [Heals(200f), Shields(1889, 30f, 400f)],                           // Celestial Intersection
        [16553] = [Heals(200f), Regens(1879, 15f, 100f)],                            // Celestial Opposition
        [3613]  = [Grants(849, 10f), Regens(956, 15f, 100f, AroundCaster(8f))],      // Collective Unconscious
        [25873] = [Blooms(2717, 8f, 500f)],                                          // Exaltation
        [16557] = [Blooms(Horoscope, 10f, 200f)],                                    // Horoscope
        [16558] = [Healing((_, h) => { foreach (var m in h.Members) { h.Bloom(m, Horoscope); h.Bloom(m, HoroscopeHelios); } })],   // Horoscope, pressed again
        [25874] = [MacrocosmosStarts()],                                             // Macrocosmos
        [25875] = [Healing((_, h) => { foreach (var m in h.Members) h.Bloom(m, Macrocosmos); })],   // Microcosmos
        [16559] = [Grants(NeutralSectHeal, 20f, Self)],                              // Neutral Sect
        [37031] = [Grants(3896, 15f)],                                               // Sun Sign
        [7439]  = [Healing((ctx, h) => h.PlaceStar(ctx.Caster))],                    // Earthly Star
        [8324]  = [Healing((ctx, h) => h.DetonateStar(ctx.Caster))],                 // Stellar Detonation
        [7445]  = [Heals(400f)],                                                     // Lady of Crowns
        [37027] = [Grants(3890, 15f)],                                               // the Bole
        [37028] = [Regens(3891, 15f, 200f)],                                         // the Ewer
        [37025] = [Shields(3892, 30f, 400f)],                                        // the Spire
        [37024] = [Grants(3888, 15f)],                                               // the Arrow

        // SGE
        [24284] = [Heals(From85(450f, 400f), zoe: true), Consumes(Zoe)],             // Diagnosis
        [24286] = [Heals(300f, zoe: true), Consumes(Zoe)],                           // Prognosis
        [24291] = [Heals(300f, zoe: true), Shields(EukrasianDiagnosis, 30f, From85(540f, 375f), zoe: true), Consumes(Zoe)],   // Eukrasian Diagnosis
        [24292] = [Heals(100f, zoe: true), Shields(EukrasianPrognosis, 30f, From85(320f, 230f), zoe: true), Consumes(Zoe)],   // Eukrasian Prognosis
        [37034] = [Heals(100f, zoe: true), Shields(EukrasianPrognosis, 30f, 360f, zoe: true), Consumes(Zoe)],   // Eukrasian Prognosis II
        [24296] = [Heals(600f)],                                                     // Druochole
        [24299] = [Heals(400f)],                                                     // Ixochole
        [24298] = [Grants(2618, 15f), Regens(2938, 15f, 100f)],                      // Kerachole
        [24303] = [Heals(700f), Grants(2619, 15f)],                                  // Taurochole
        [24302] = [Regens(2620, 15f, 130f), Grants(2621, 10f)],                      // Physis II
        [24310] = [Heals(300f), Grants(3003, 20f), Shields(3365, 30f, 300f)],        // Holos
        [24305] = [HaimaShields(2612, 300f, 150f)],                                  // Haima
        [24311] = [HaimaShields(2613, 200f, 100f)],                                  // Panhaima
        [24301] = [Pepsis()],                                                        // Pepsis
        [24317] = [Grants(2622, 10f)],                                               // Krasis
        [24318] = [Heals(600f, AroundCaster(20f), zoe: true), Consumes(Zoe), KardiaHeals()],   // Pneuma
        [24300] = [Grants(Zoe, 30f, Self)],                                          // Zoe
        [24285] = [Healing((ctx, h) => SetKardion(ctx, h))],                         // Kardia
        [24294] = [Grants(Soteria, 15f, Self, stacks: 4)],                           // Soteria
        [24283] = [KardiaHeals()], [24306] = [KardiaHeals()], [24312] = [KardiaHeals()],     // Dosis I-III
        [24293] = [KardiaHeals()], [24308] = [KardiaHeals()], [24314] = [KardiaHeals()],     // Eukrasian Dosis I-III
        [24289] = [KardiaHeals()], [24307] = [KardiaHeals()], [24313] = [KardiaHeals()],     // Phlegma I-III
        [24304] = [KardiaHeals()], [24316] = [KardiaHeals()],                                // Toxikon I-II
        [24297] = [KardiaHeals()], [24315] = [KardiaHeals()], [37032] = [KardiaHeals()],     // Dyskrasia I-II, Eukrasian Dyskrasia

        // The other roles' own heals
        [7541]  = [Heals(800f, Self)],                                               // Second Wind
        [3552]  = [Heals(1200f, Self)],                                              // Equilibrium
        [3541]  = [Heals(1000f)],                                                    // Clemency
        [16015] = [Heals(300f, AroundCaster(5f))],                                   // Curing Waltz
    };

    private sealed class HealingEffect(Action<ActionContext, PartyHealth> apply) : IActionEffect
    {
        public void Apply(ActionContext ctx)
        {
            if (Plugin.Game?.World.Party.Health is { Active: true } health) apply(ctx, health);
        }
    }

    private static IActionEffect Healing(Action<ActionContext, PartyHealth> apply) => new HealingEffect(apply);

    // A potency that the job's Enhanced Healing Magic (level 85) raised: `below85` in a fight synced under it.
    private readonly record struct Potency(float AtLeast85, float Below85)
    {
        public static implicit operator Potency(float potency) => new(potency, potency);

        public float In(PartyHealth health) => health.Level < 85 ? Below85 : AtLeast85;
    }

    private static Potency From85(float atLeast85, float below85) => new(atLeast85, below85);

    // Zoe raises the sage's next healing spell by half, its shield too.
    private static float ZoeBoost(ActionContext ctx, bool zoe) => zoe && ctx.Caster.HasStatus(Zoe) ? 1.5f : 1f;

    // Healing magic potency raises a spell's heals, and the regens and shields it leaves; an ability's not.
    private static float SpellBoost(ActionContext ctx)
        => Natives.Data.Action(ctx.ActionId)?.ActionCategory == SpellCategory ? HealerKit.HealingDone(ctx.Caster) : 1f;

    // Recitation makes the heal a critical one, and is used up by it.
    private static float Recited(ActionContext ctx, PartyHealth health, bool recited)
        => recited && health.TakeRecitation(ctx.Caster) ? CriticalHeal : 1f;

    private static IActionEffect Heals(Potency potency, Recipients? on = null, bool zoe = false, bool recited = false) => Healing((ctx, h) =>
    {
        var boosted = potency.In(h) * ZoeBoost(ctx, zoe) * SpellBoost(ctx) * Recited(ctx, h, recited);
        foreach (var m in (on ?? Landed)(ctx, h)) h.Heal(ctx.Caster, m, boosted);
    });

    private static IActionEffect Shields(ushort statusId, float duration, Potency potency, Recipients? on = null, bool zoe = false) => Healing((ctx, h) =>
    {
        var boosted = potency.In(h) * ZoeBoost(ctx, zoe) * SpellBoost(ctx);
        foreach (var m in (on ?? Landed)(ctx, h)) h.Shield(m, statusId, duration, boosted);
    });

    // A regen heals what its spell's healing magic potency made it as it was cast.
    private static IActionEffect Regens(ushort statusId, float duration, Potency potencyPerTick, Recipients? on = null) => Healing((ctx, h) =>
    {
        var boosted = potencyPerTick.In(h) * SpellBoost(ctx);
        foreach (var m in (on ?? Landed)(ctx, h)) h.Regen(ctx.Caster, m, statusId, duration, boosted);
    });

    private static IActionEffect Grants(ushort statusId, float duration, Recipients? on = null, int stacks = 0) => Healing((ctx, h) =>
    {
        foreach (var m in (on ?? Landed)(ctx, h)) h.Grant(m, statusId, duration, stacks);
    });

    // A status that heals as it runs out (Excogitation also as its holder falls to half its HP).
    private static IActionEffect Blooms(ushort statusId, float duration, float potency, bool belowHalf = false, bool recited = false) => Healing((ctx, h) =>
    {
        var boosted = potency * Recited(ctx, h, recited);
        foreach (var m in Landed(ctx, h))
        {
            var status = h.Grant(m, statusId, duration);
            h.OnExpiry(status, m, _ => h.Heal(ctx.Caster, m, boosted), belowHalf);
        }
    });

    private static IActionEffect Consumes(ushort statusId) => Healing((ctx, _) => ctx.Caster.RemoveStatus(statusId));

    // Galvanize, a share of what the spell heals; Adloquium's critical heal also leaves Catalyze, as large. Under Emergency
    // Tactics both are healed instead.
    private static IActionEffect GalvanizeHeal(float heal, Potency shield, bool catalyzes = false) => Healing((ctx, h) =>
    {
        var tactics = ctx.Caster.HasStatus(EmergencyTactics);
        var critical = Recited(ctx, h, recited: true);
        var boost = SpellBoost(ctx) * critical;
        var healed = heal * boost;
        var galvanize = shield.In(h) * boost;
        var catalyze = catalyzes && critical > 1f ? galvanize : 0f;
        foreach (var m in Landed(ctx, h))
        {
            if (tactics) h.Heal(ctx.Caster, m, healed + galvanize + catalyze);
            else
            {
                h.Heal(ctx.Caster, m, healed);
                h.Shield(m, Galvanize, 30f, galvanize);
                if (catalyze > 0f) h.Shield(m, Catalyze, 30f, catalyze);
            }
        }
    });

    // Plenary Indulgence's Confession: Medica, Medica II and III, Cure III and Afflatus Rapture heal each of their
    // targets that carry it 200 more.
    private static IActionEffect ConfessionHeals(Recipients? on = null) => Healing((ctx, h) =>
    {
        foreach (var m in (on ?? Landed)(ctx, h))
            if (m.HasStatus(Confession)) h.Heal(ctx.Caster, m, 200f);
    });

    // Under Neutral Sect, Aspected Benefic and the Helios family also shield.
    private static IActionEffect NeutralSectShields(Potency potency) => Healing((ctx, h) =>
    {
        if (!ctx.Caster.HasStatus(NeutralSectHeal)) return;
        var boosted = potency.In(h) * SpellBoost(ctx);
        foreach (var m in Landed(ctx, h)) h.Shield(m, NeutralSectShield, 30f, boosted);
    });

    // A Helios on a carrier of Horoscope turns it into Horoscope Helios, which heals twice as much.
    private static IActionEffect HoroscopeGrows() => Healing((ctx, h) =>
    {
        foreach (var m in Landed(ctx, h))
        {
            if (!m.HasStatus(Horoscope)) continue;
            m.RemoveStatus(Horoscope);
            var status = h.Grant(m, HoroscopeHelios, 30f);
            h.OnExpiry(status, m, _ => h.Heal(ctx.Caster, m, 400f));
        }
    });

    // Heals 200 as it runs out or Microcosmos is pressed, and half of what its holder took under it.
    private static IActionEffect MacrocosmosStarts() => Healing((ctx, h) =>
    {
        foreach (var m in AroundCaster(20f)(ctx, h))
        {
            var status = h.Grant(m, Macrocosmos, 15f);
            h.OnExpiry(status, m, taken =>
            {
                h.Heal(ctx.Caster, m, 200f);
                h.HealShare(ctx.Caster, m, taken / 2f);
            });
        }
    });

    // Haima and Panhaima: a shield of `perStack` re-armed from five stacks as each breaks, healing `perStackLeft` for
    // each stack still up as it runs out.
    private static IActionEffect HaimaShields(ushort statusId, float perStack, float perStackLeft) => Healing((ctx, h) =>
    {
        foreach (var m in Landed(ctx, h))
        {
            if (h.Shield(m, statusId, 15f, perStack, stacks: 5, perStack: true) is { } status)
                h.OnExpiry(status, m, _ => h.Heal(ctx.Caster, m, perStackLeft * status.Stacks));
        }
    });

    private static IActionEffect Pepsis() => Healing((ctx, h) =>
    {
        foreach (var m in AroundCaster(20f)(ctx, h))
        {
            if (m.HasStatus(EukrasianDiagnosis)) { m.RemoveStatus(EukrasianDiagnosis); h.Heal(ctx.Caster, m, 450f); }
            if (m.HasStatus(EukrasianPrognosis)) { m.RemoveStatus(EukrasianPrognosis); h.Heal(ctx.Caster, m, 350f); }
        }
    });

    private static void SetKardion(ActionContext ctx, PartyHealth health)
    {
        var target = TargetOf(ctx, health);
        if (health.KardionOf(ctx.Caster) is { } before) before.RemoveStatus(Kardion);
        health.SetKardion(ctx.Caster, target);
        health.Grant(target, Kardion, 0f);
        health.Grant(ctx.Caster, Kardia, 0f);
    }

    // A sage's damage spell heals its Kardion 170 (130 below level 85; Soteria raising it by 70% while it has stacks), and
    // under Philosophia the party round it 150.
    private static readonly Potency KardiaPotency = From85(170f, 130f);

    private static IActionEffect KardiaHeals() => Healing((ctx, h) =>
    {
        if (h.KardionOf(ctx.Caster) is { Dead: false } kardion)
        {
            var soteria = ctx.Caster.HasStatus(Soteria);
            var potency = KardiaPotency.In(h);
            h.Heal(ctx.Caster, kardion, soteria ? potency * 1.7f : potency);
            if (soteria) ctx.Caster.AddStatus(Soteria, 0f, -1);
        }
        if (ctx.Caster.HasStatus(Eudaimonia))
            foreach (var m in AroundCaster(20f)(ctx, h)) h.Heal(ctx.Caster, m, 150f);
    });

    private static SimCharacter TargetOf(ActionContext ctx, PartyHealth health)
        => health.Members.FirstOrDefault(m => (ulong)m.GameObjectId == ctx.TargetId) ?? ctx.Caster;
}
