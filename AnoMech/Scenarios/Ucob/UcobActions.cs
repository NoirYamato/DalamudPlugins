using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Scenarios.Ucob;

public static class UcobActions
{

    public static readonly EnemyAction AutoAttack = new(ActionId.AutoAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 1.03f },
    };

    // -- Twintania --

    // Her swing on her target. UNVERIFIED: its damage delay.
    public static readonly EnemyAction TwintaniaAutoAttack = new(ActionId.TwintaniaAutoAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 1.03f },
    };

    private static readonly VulnSpec SlashingVulnerable = VulnerableTo(StatusId.SlashingResistanceDownII);

    // Her cleave on her target. UNVERIFIED: the cone's half-angle.
    public static readonly EnemyAction Plummet = new(ActionId.Plummet)
    {
        Area = new() { Size = 45f * System.MathF.PI / 180f },
        Effects = [Damage(SlashingVulnerable, TankBuster)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Plummet is taken by the tank she faces, without Death Sentence's vulnerability",
    };

    // The buster that leaves its target the slashing vulnerability the next one kills through.
    public static readonly EnemyAction DeathSentence = new(ActionId.DeathSentence)
    {
        Effects = [Damage(SlashingVulnerable, TankBuster), ApplyStatus(StatusId.SlashingResistanceDownII, DeathSentenceVulnerability)],
        Timing = new() { DamageDelay = 0.9f },
        DeathExplanation = "Death Sentence is taken by the tank she faces, without its vulnerability from the last one",
    };

    public const float DeathSentenceVulnerability = 34f;

    // The bar only: the twisters drop on their own.
    public static readonly EnemyAction Twister = new(ActionId.Twister)
    {
        Cast = new() { AnimationLock = 1.0f },
    };

    // A twister going off under whoever walked into it. The sheet's shape is Custom: it is a circle.
    public static readonly EnemyAction TwisterSetOff = new(ActionId.TwisterSetOff)
    {
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [OnTarget(Damage(Lethal)), OnOthers(Damage())],
        Timing = new() { DamageDelay = 2.4f },
        DeathExplanation = "walked into a twister",
    };

    public static readonly EnemyAction FireballForFive = new(ActionId.Fireball)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(5))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "the first Fireball is shared by five",
    };

    public static readonly EnemyAction FireballForSix = FireballForFive with
    {
        Effects = [Damage(split: Distribution.Stack(6))],
        DeathExplanation = "the late Fireball is shared by everyone but the tanks",
    };

    public static readonly EnemyAction LiquidHell = new(ActionId.LiquidHell)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.6f },
    };

    // The bar only, on herself: the marked players get the hatch markers.
    public static readonly EnemyAction Generate = new(ActionId.Generate);

    // An oviform set off inside a neurolink: everyone it catches outside one dies, and anyone it catches still under
    // the last hatch's Mana Hypersensitivity. UNVERIFIED: that one caught outside a neurolink dies.
    public static readonly EnemyAction Hatch = new(ActionId.Hatch)
    {
        Effects =
        [
            new UcobHatches.OutsideANeurolinkDies(),
            Damage(VulnerableTo(StatusId.ManaHypersensitivity)),
            ApplyStatus(StatusId.ManaHypersensitivity, ManaHypersensitivity),
            DefeatCaster(),
        ],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "a hatch is taken in a neurolink, once until its Mana Hypersensitivity wears off",
    };

    // The game's runs 15.96 s.
    public const float ManaHypersensitivity = 16f;

    // An oviform set off outside every neurolink. UNVERIFIED: that it kills.
    public static readonly EnemyAction DeepHatch = new(ActionId.DeepHatch)
    {
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "an oviform set off outside a neurolink",
    };

    // -- Nael deus Darnus --

    // Her swing on her target. UNVERIFIED: its damage delay.
    public static readonly EnemyAction NaelAutoAttack = new(ActionId.NaelAutoAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 1.03f },
    };

    private static readonly VulnSpec PiercingVulnerable = VulnerableTo(StatusId.PiercingResistanceDownII);

    // One of five hits on her target. UNVERIFIED: each hit's damage delay.
    public static readonly EnemyAction BahamutsClaw = new(ActionId.BahamutsClaw)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(PiercingVulnerable, TankBuster)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Bahamut's Claw is taken by a tank without Ravensbeak's vulnerability",
    };

    // The buster whose vulnerability the next Claw kills through: the tanks swap after it.
    public static readonly EnemyAction Ravensbeak = new(ActionId.Ravensbeak)
    {
        Effects = [Damage(PiercingVulnerable, TankBuster), ApplyStatus(StatusId.PiercingResistanceDownII, RavensbeakVulnerability)],
        Timing = new() { DamageDelay = 0.9f },
        DeathExplanation = "Ravensbeak is taken by a tank without its vulnerability",
    };

    public const float RavensbeakVulnerability = 45f;

    // Bahamut's Claw comes as five hits 0.8 s apart.
    public const int ClawHits = 5;
    public const float ClawHitsApart = 0.80f;

    // Her bar before the tower falls; the tower's hit comes from Ragnarok.
    public static readonly EnemyAction HeavensfallBar = new(ActionId.HeavensfallBar);

    // The party knocked back from the middle: players 8.75 y out stood 17.9 y out after it (pushes up to 11 y).
    // UNVERIFIED: the push itself (the Knockback row).
    public static EnemyAction Heavensfall(float knockback) => new(ActionId.Heavensfall)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(), Push(knockback, HeavensfallSpeed)],
        Timing = new() { DamageDelay = 0.6f },
    };

    private const float HeavensfallSpeed = 20f;

    // One of eight cones from the middle, half the floor between them. UNVERIFIED: its half-angle (players it misses
    // stand 14.7 degrees or more off its line, the few it hits 12 median) and damage delay.
    public static readonly EnemyAction ThermionicBurst = new(ActionId.ThermionicBurst)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = ThermionicBurstHalfAngle * System.MathF.PI / 180f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "stood in a Thermionic Burst cone",
    };

    public const float ThermionicBurstHalfAngle = 11.25f;

    public static readonly EnemyAction MeteorStream = new(ActionId.MeteorStream)
    {
        Cast = new() { FaceTarget = false },
        Effects = [OnOthers(Damage(Lethal)), OnTarget(Damage())],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Meteor Streams are taken one each",
    };

    // Her landing on whoever held Twintania last: only a tank may stand in it.
    public static readonly EnemyAction DalamudDive = new(ActionId.DalamudDive)
    {
        Cast = new() { FaceTarget = false },
        Effects = [OnOthers(Damage(Lethal)), OnTarget(Damage(TankBuster))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Dalamud Dive is taken by its tank alone",
    };

    // Her bar that brings the dragons; the damage up it leaves on her and Nael Geminus is the scenario's.
    public static readonly EnemyAction BahamutsFavor = new(ActionId.BahamutsFavor);

    // Point blank round her, throwing whoever it catches into the wall.
    public static readonly EnemyAction IronChariot = new(ActionId.IronChariot)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "caught by Iron Chariot",
    };

    // Everywhere from 5 y off her centre out to the edge: players hit stood 5.55 y off or more, those missed 4.59 or less.
    public static readonly EnemyAction LunarDynamo = new(ActionId.LunarDynamo)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = new() { Size = DynamoSafeWithin },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "caught by Lunar Dynamo",
    };

    public const float DynamoSafeWithin = 5f;

    // A stack on a random player that the whole party shares.
    public static readonly EnemyAction ThermionicBeam = new(ActionId.ThermionicBeam)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(split: Distribution.Stack(8))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Thermionic Beam is shared by the whole party",
    };

    // She lands on a random player: anyone else it catches is thrown into the wall.
    public static readonly EnemyAction RavenDive = new(ActionId.RavenDive)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [OnOthers(Damage(Lethal)), OnTarget(Damage())],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "caught in another player's Raven Dive",
    };

    // A puddle where a divebomb baiter stood; its pull and bleed are played by UcobHypernovas.
    public static readonly EnemyAction Hypernova = new(ActionId.Hypernova)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.6f },
    };

    // Fire, Ice, Thunder and Doom: their rules are UcobElements'.
    public static readonly EnemyAction Fireball = new(ActionId.NaelFireball)
    {
        Cast = new() { FaceTarget = false },
        Effects = [new UcobElements.Fire(), Damage()],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "a Fireball on a Firescorched player",
    };

    public static readonly EnemyAction Iceball = new(ActionId.Iceball)
    {
        Cast = new() { FaceTarget = false },
        Effects = [new UcobElements.Ice(), Damage()],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "an Iceball on an Icebitten player",
    };

    public static readonly EnemyAction ChainLightning = new(ActionId.ChainLightning)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.SingleTarget },
        Effects = [ApplyStatus(StatusId.Thunderstruck, UcobElements.ThunderstruckFor)],
    };

    // Round a Thunderstruck player as it runs out: whoever else it catches is paralysed. UNVERIFIED: that Paralysis
    // only marks them (the sim does not freeze a paralysed player's actions).
    public static readonly EnemyAction ChainLightningBurst = new(ActionId.ChainLightningBurst)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [Damage(), OnOthers(ApplyStatus(StatusId.Paralysis, UcobElements.ParalysisFor))],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction Deathstorm = new(ActionId.Deathstorm)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.SingleTarget },
    };

    // A puddle under a random player; it leaves a patch of light that cleanses Doom. UNVERIFIED: that it kills whoever
    // stands in it.
    public static readonly EnemyAction WingsOfSalvation = new(ActionId.WingsOfSalvation)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "stood in Wings of Salvation as it landed",
    };

    // A dragon's dive along its line through its marked player's spot, each dragon its own id in UcobDragon's order.
    // Its marked player takes it; anyone else it catches dies. UNVERIFIED: that the marked player lives through it, and
    // the ~11 y throw, which is not played.
    public static EnemyAction Cauterize(int dragon, SimCharacter? baiter) => new((uint)(ActionId.CauterizeFirst + dragon))
    {
        Cast = new() { FaceTarget = true },
        Effects = [Damage(), new SparesItsBaiter(baiter)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "caught by another player's divebomb",
    };

    private sealed class SparesItsBaiter(SimCharacter? baiter) : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            foreach (var hit in hits)
                if (hit != baiter && hit.IsAlive() && !ctx.IsKilled(hit)) ctx.Kill(hit);
        }
    }

    // -- Twintania and Nael --

    // Bahamut Prime's favour on each of them as their phase starts: the damage up it leaves is the scenario's.
    public static readonly EnemyAction BahamutPrimesFavor = new(ActionId.BahamutPrimesFavor)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.SingleTarget },
    };

    // Nael's raid-wide: everyone takes it, and no one dies of it, as no health is played.
    public static readonly EnemyAction Megaflare = new(ActionId.Megaflare)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.6f },
    };

    // Twintania's bar as Nael falls, cut short when she does.
    public static readonly EnemyAction TwinFury = new(ActionId.TwinFury);

    // -- Exaflare --

    public static readonly EnemyAction Exaflare = new(ActionId.Exaflare)
    {
        Cast = new() { AnimationLock = 3.1f },
    };

    public static readonly EnemyAction ExaflareFirst = new(ActionId.ExaflareFirst)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.52f },
    };

    public static readonly EnemyAction ExaflareRest = new(ActionId.ExaflareRest)
    {
        Cast = new() { AnimationLock = 1.5f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.22f },
    };

    // -- Golden Bahamut --

    // A tank's invulnerability takes it through any Akh Morn hit.
    private static readonly VulnSpec Invulnerable = TankPresses.InvulnerabilityStatuses
        .Aggregate(VulnSpec.None, (spec, statusId) => spec.ProtectedBy(statusId));

    // Every hit of one Akh Morn lands on his target; only tanks may stand in it. A shared one needs both tanks in each
    // hit; one a tank takes alone needs its invulnerability, asked of a human tank only with "Require tank mitigation"
    // on. UNVERIFIED: each hit's damage delay.
    public static readonly EnemyAction AkhMornShared = new(ActionId.AkhMorn)
    {
        Effects = [Damage(Invulnerable, TankBuster, split: Distribution.Stack(2))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Akh Morn is shared by both tanks",
    };

    public static readonly EnemyAction AkhMornSharedRest = AkhMornShared with { ActionId = ActionId.AkhMornRest };

    public static readonly EnemyAction AkhMornAlone = new(ActionId.AkhMorn)
    {
        Effects = [Damage(Invulnerable, TankBuster.MinMit(1f))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "this Akh Morn is taken by one tank under its invulnerability",
    };

    public static readonly EnemyAction AkhMornAloneRest = AkhMornAlone with { ActionId = ActionId.AkhMornRest };

    // A stack round its target that the whole party shares. The sheet's shape is Custom: it is a circle. UNVERIFIED: its
    // damage delay.
    public static readonly EnemyAction MornAfah = new(ActionId.MornAfah)
    {
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [Damage(split: Distribution.Stack(8))],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Morn Afah is shared by the whole party",
    };

    // The same, which a human takes under a tank's limit break 3 when "Require tank mitigation" is on.
    public static readonly EnemyAction MornAfahUnderTankLimitBreak3 = MornAfah with
    {
        Effects = [Damage(Normal.MinMit(0.8f), split: Distribution.Stack(8))],
        DeathExplanation = "this Morn Afah is shared by the whole party under a tank's limit break 3",
    };

    // The enrage's bar and hits, shown only: a run that reaches it is a clear.
    public static readonly EnemyAction MornAfahEnrage = new(ActionId.MornAfahEnrage)
    {
        Effects = [Damage(Normal)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction MornAfahEnrageRest = MornAfahEnrage with { ActionId = ActionId.MornAfahEnrageRest };
}
