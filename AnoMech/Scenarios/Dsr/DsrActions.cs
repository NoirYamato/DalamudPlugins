using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

public static class DsrActions
{
    // A jump or a tower on someone still burning from the last one kills them.
    private static readonly VulnSpec Burning =
        VulnerableTo(StatusId.FireResistanceDownII).VulnerableTo(StatusId.PhysicalVulnerabilityUp);

    internal static readonly ITargetAdjustment Tanks = new OnlyThose(DamageCheck.IsTank);
    internal static readonly ITargetAdjustment AllButTanks = new OnlyThose(who => !DamageCheck.IsTank(who));
    internal static readonly ITargetAdjustment Invulnerable = new OnlyThose(TankPresses.InvulnerabilityUp);
    internal static readonly ITargetAdjustment Mortal = new OnlyThose(who => !TankPresses.InvulnerabilityUp(who));

    // Only a tank's invulnerability lives through it, and shows for it.
    internal static readonly IEnemyActionEffect KillsTheMortal = On(Mortal, Damage(Lethal));

    internal static readonly VulnSpec ThroughAnInvulnerability = VulnSpec.None with { Protections = TankPresses.InvulnerabilityStatuses };

    // A boss turns on anyone else only once both tanks are down.
    internal static string SwingPastTheTanks(string whose) => $"{whose} swing goes at whoever is left once both tanks are down, and only a tank lives through it";

    // A tank buster that asks `mitigation` only of a player on a tank's job: a human seated as a tank on another has none
    // of its cooldowns.
    internal static Distribution Buster(float mitigation) => new BusterDistribution(mitigation);

    private sealed record BusterDistribution(float Mitigation) : Distribution
    {
        internal override (Hit? Hit, string? Reason) Assign(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits, int index, SimCharacter target)
            => (TankPresses.OnATankJob(target) ? TankBuster.MinMit(Mitigation) : TankBuster, null);
    }

    // A line at the main tank, which anyone lives through.
    public static readonly EnemyAction AutoAttack = new(ActionId.NidhoggAutoAttack)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.8f },
    };

    public static readonly EnemyAction FinalChorus = new(ActionId.FinalChorusRaidwide)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.31f },
    };

    // The clone lands where the jumper stood, facing their way: the arrow towers follow that facing.
    // Anyone clipped besides the jumper is thrown into the wall.
    private static EnemyAction Jump(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(Burning),
            // amplitudes UNVERIFIED: the vuln assumed 3000 like FRU's same byte; the resistance down is retail's byte.
            ApplyStatus(StatusId.FireResistanceDownII, 12f, amplitude: 84),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 3f, amplitude: 3000),
            On(ExceptCastTarget, DsrThrows.Throw(KnockbackId.DiveFromGraceJump, StatusId.ThrownByAJump)),
        ],
        Timing = new() { ImpactDelay = 0.58f },
        DeathExplanation = "hit by a jump while still burning from a jump or tower",
    };

    public static readonly EnemyAction DarkHighJump = Jump(ActionId.DarkHighJump);
    public static readonly EnemyAction DarkSpineshatterDive = Jump(ActionId.DarkSpineshatterDive);
    public static readonly EnemyAction DarkElusiveJump = Jump(ActionId.DarkElusiveJump);

    private static readonly IEnemyActionEffect[] TowerEffects =
    [
        Damage(Burning),
        // amplitudes UNVERIFIED, as for Jump.
        ApplyStatus(StatusId.PhysicalVulnerabilityUp, 7f, amplitude: 3000),
        ApplyStatus(StatusId.FireResistanceDownII, 12f, amplitude: 84),
    ];

    public static readonly EnemyAction DarkdragonDive = new(ActionId.DarkdragonDive)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects = TowerEffects,
        Timing = new() { ImpactDelay = 0.79f },
        DeathExplanation = "soaked a tower while still burning from a jump or tower",
    };

    public static readonly EnemyAction[] DarkdragonDiveForSoakers =
    [
        .. Array.ConvertAll(ActionId.DarkdragonDiveForSoakers, id => new EnemyAction(id)
        {
            Cast = new() { AnimationLock = 1.6f },
            Effects = TowerEffects,
            Timing = new() { ImpactDelay = 0.79f },
            DeathExplanation = "soaked a tower while still burning from a jump or tower",
        }),
    ];

    // It kills whoever still burns from a jump or a tower; the rest live with a Damage Down.
    public static readonly EnemyAction DarkdragonDiveFail = new(ActionId.DarkdragonDiveFail)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(VulnerableTo(StatusId.FireResistanceDownII)), DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.76f },
        DeathExplanation = "hit by a tower that went short of players",
    };

    public static readonly EnemyAction EyeOfTheTyrant = new(ActionId.EyeOfTheTyrant)
    {
        Cast = new() { AnimationLock = 3.4f, FaceTarget = false },
        Effects = [Damage(split: Stack(5))],
        Timing = new() { ImpactDelay = 0.89f },
        DeathExplanation = "needs the five who aren't jumping, all in one stack",
    };

    // Neither wheel kills: whoever it catches is pushed and takes a Damage Down. Only Lashing Wheel's push reaches the wall.
    public static readonly EnemyAction GnashingWheel = new(ActionId.GnashingWheel)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(), DsrMistakes.DamageDown, Knockback(KnockbackId.GnashAndLashWheel, ignoresKbi: false)],
        Timing = new() { ImpactDelay = 0.88f },
        DeathExplanation = "inside Gnashing Wheel; get out",
    };

    public static readonly EnemyAction LashingWheel = new(ActionId.LashingWheel)
    {
        Cast = new() { AnimationLock = 3.1f },
        Area = new() { Size = 8f },
        Effects = [Damage(), DsrMistakes.DamageDown, DsrThrows.Throw(KnockbackId.GnashAndLashWheel, StatusId.PushedByLashingWheel, ignoresKbi: false)],
        Timing = new() { ImpactDelay = 0.88f },
        DeathExplanation = "outside Lashing Wheel; get in",
    };

    // A tank lives through one, with a Damage Down.
    public static readonly EnemyAction Geirskogul = new(ActionId.Geirskogul)
    {
        Effects = [On(AllButTanks, Damage(Lethal)), On(Tanks, Damage(), DsrMistakes.DamageDown)],
        Timing = new() { ImpactDelay = 1.19f },
        Cast = new() { OmenDelay = 3.5f, AnimationLock = 2.1f },
        DeathExplanation = "in a Geirskogul line; each is aimed at whoever is closest to its clone when it starts",
    };

    // UNVERIFIED that it kills a tank too: worked out from what it does to the others.
    public static readonly EnemyAction DrachenlanceCleave = new(ActionId.DrachenlanceCleave)
    {
        Cast = new() { OmenDelay = 2.5f, AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.52f },
        DeathExplanation = "in front of Nidhogg for Drachenlance",
    };

    // The second, which goes south wherever the main tank has him.
    public static readonly EnemyAction DrachenlanceCleaveDueSouth = DrachenlanceCleave with
    {
        DeathExplanation = "south of Nidhogg for the second Drachenlance; it always goes due south",
    };

    public const float DoomLasts = 26f;

    // Only the four the server picked at random.
    public static readonly EnemyAction Deathstorm = new(ActionId.Deathstorm)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new()
        {
            CastTypeOverride = CastType.Circle,
            AdjustTargets = Designated(Designations.Doomed),
        },
        Effects = [ApplyStatus(StatusId.Doom, DoomLasts, atImpact: true)],
        Timing = new() { ImpactDelay = 1.01f },
    };

    // Lightning Storm leaves anyone but a tank too little for the ring behind it. UNVERIFIED: the first circle's delay; only a
    // later ring was ever seen to hit.
    private static EnemyAction HeavyImpact(uint actionId, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.9f },
        Effects =
        [
            On(AllButTanks, Damage(VulnerableTo(StatusId.LightningResistanceDownII))),
            On(Tanks, Damage()),
            ApplyStatus(StatusId.Stun, 6f, atImpact: true),
            DsrMistakes.DamageDown,
        ],
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = "caught by a Heavy Impact ring; let each one pass and step in behind it",
    };

    public static readonly EnemyAction HeavyImpactHit = HeavyImpact(ActionId.HeavyImpactHit, CastSpec.ActionEffectOffset + 0.4f);

    public static readonly IReadOnlyList<EnemyAction> HeavyImpactRings =
        [.. ActionId.HeavyImpactRings.Select((id, i) => HeavyImpact(id, 0.4f) with { Area = new() { Size = 6f * (i + 1) } })];

    public static readonly EnemyAction SpearOfTheFury = new(ActionId.SpearOfTheFury)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
        DeathExplanation = "in Ser Zephirin's Spear of the Fury line",
    };

    public static readonly EnemyAction TwistingDive = new(ActionId.TwistingDive)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.97f },
        DeathExplanation = "in Vedrfolnir's Twisting Dive line",
    };

    // Cast at whoever walks into a twister: they die, and everyone else near it is thrown to the wall.
    // UNVERIFIED: the animation lock, taken from UCOB's Twister.
    public static readonly EnemyAction Twister = new(ActionId.Twister)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [On(OnlyCastTarget, Instakill()), On(ExceptCastTarget, Damage(), DsrThrows.Throw(KnockbackId.Twister, StatusId.ThrownByATwister))],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "walked into a twister",
    };

    public static readonly EnemyAction Cauterize = new(ActionId.Cauterize)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
        DeathExplanation = "in Darkscale's Cauterize line",
    };

    public static readonly EnemyAction LightningStormHit = new(ActionId.LightningStormHit)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(StatusId.LightningResistanceDownII)),
            // amplitude UNVERIFIED: retail's byte; resistance downs don't decode like vulns.
            ApplyStatus(StatusId.LightningResistanceDownII, 3f, amplitude: 24),
        ],
        Timing = new() { ImpactDelay = 0.22f },
        DeathExplanation = "Lightning Storm spreads overlapped",
    };

    // Resolves so the puddle can follow. UNVERIFIED: what the drop does to anyone under it; no pull
    // shows it hitting.
    public static readonly EnemyAction WingsOfSalvationHit = new(ActionId.WingsOfSalvationHit)
    {
        Cast = new() { AnimationLock = 1.1f },
    };

    private static EnemyAction DragonsGaze(uint actionId, float impactDelay, string from) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Gaze(lookAway: true, Damage(), ApplyStatus(StatusId.Hysteria, 7f, atImpact: true), DsrMistakes.DamageDown)],
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = $"looked at {from}; turn away from both gazes at once",
    };

    public static readonly EnemyAction DragonsGazeHit = DragonsGaze(ActionId.DragonsGazeHit, 0.27f, "King Thordan");
    public static readonly EnemyAction DragonsGlory = DragonsGaze(ActionId.DragonsGlory, 0.89f, "the eye");

    public static readonly EnemyAction FaithUnmoving = new(ActionId.FaithUnmoving)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), DsrThrows.Throw(KnockbackId.FaithUnmoving, StatusId.PushedByFaithUnmoving, ignoresKbi: false)],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.76f },
    };

    // One raidwide on whoever still holds Burning Chains. On its own it hurts; with Heavensflame right behind it, it kills.
    public static readonly EnemyAction HolyChain = new(ActionId.HolyChain)
    {
        Cast = new() { AnimationLock = 2.3f },
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = HavingStatus(StatusId.BurningChains) },
        Effects = [Damage(), DsrMistakes.DamageDown, On(AllButTanks, ApplyStatus(StatusId.SearedByHolyChain, 1.5f))],
        Timing = new() { ImpactDelay = 0.87f },
        DeathExplanation = "Burning Chains held; they break once you are 30y farther from your partner than when they bound you",
    };

    public static readonly EnemyAction HeavensflameHit = new(ActionId.HeavensflameHit)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(StatusId.FireResistanceDownII).VulnerableTo(StatusId.SearedByHolyChain)),
            // amplitude UNVERIFIED: retail's byte; resistance downs don't decode like vulns.
            ApplyStatus(StatusId.FireResistanceDownII, HeavensflameLeavesFor, amplitude: 24),
        ],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "two Heavensflames overlapped, or one came on top of Holy Chain; each reaches 10y round its player",
    };

    public const float HeavensflameLeavesFor = 2.96f;

    // Falls off with distance from the knight. A second Spiral Pierce or Skyward Leap on anyone kills,
    // through the Magic Vulnerability Up the first one left. UNVERIFIED: the lethal range; the tethered
    // always stood at the far wall, 41-43.5y from their knight.
    public static readonly EnemyAction SpiralPierce = new(ActionId.SpiralPierce)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Damage(VulnerableTo(StatusId.MagicVulnerabilityUp), split: Falloff(40f)),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 12f, amplitude: 3000),
        ],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "Spiral Pierce; the tethered take it alone, at the wall across from their knight",
    };

    public static readonly EnemyAction SkywardLeap = new(ActionId.SkywardLeap)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Damage(VulnerableTo(StatusId.MagicVulnerabilityUp)),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 12f, amplitude: 3000),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 3f, amplitude: 1000),
        ],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "hit by Skyward Leap and a Spiral Pierce; the leap lands 24y around the blue marker",
    };

    // Only the two the server picked at random.
    public static readonly EnemyAction ChainLightning = new(ActionId.ChainLightning)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new()
        {
            CastTypeOverride = CastType.Circle,
            AdjustTargets = Designated(Designations.Thunderstruck),
        },
        Effects = [Damage(), ApplyStatus(StatusId.Thunderstruck, 15f, atImpact: true)],
        Timing = new() { ImpactDelay = 1.0f },
    };

    internal const int ParalysisAmplitude = 75;

    // Goes off on its holder, who takes nothing. Of anyone else in it only a tank lives.
    public static readonly EnemyAction ChainLightningHit = new(ActionId.ChainLightningHit)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new()
        {
            CastTypeOverride = CastType.Circle,
            AdjustTargets = ExceptOriginator,
        },
        Effects =
        [
            On(AllButTanks, Damage(Lethal)),
            On(Tanks, Damage(), DsrMistakes.DamageDown, ApplyStatus(StatusId.Paralysis, 45f, atImpact: true, amplitude: ParalysisAmplitude)),
        ],
        Timing = new() { ImpactDelay = 0.31f },
        DeathExplanation = "within 5y of a Thunderstruck player as it ran out",
    };

    // UNVERIFIED: the half-angle; players standing 20.6° apart were each hit once.
    public static readonly EnemyAction AscalonsMercyRevealedHit = new(ActionId.AscalonsMercyRevealedHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 12f },
        Effects =
        [
            Damage(VulnerableTo(StatusId.PhysicalVulnerabilityUp)),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 3f, amplitude: 2000),
        ],
        Timing = new() { ImpactDelay = 0.4f },
        DeathExplanation = "caught in two of Ascalon's Mercy Revealed's cones; one goes at each player",
    };

    // UNVERIFIED: that it takes no life.
    public static readonly EnemyAction AltarFlareHit = new(ActionId.AltarFlareHit)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 1.1f },
        DeathExplanation = "in an Altar Flare circle; each lands where its target stood four seconds before",
    };

    public static readonly EnemyAction LiquidHeaven = new(ActionId.LiquidHeaven)
    {
        Cast = new() { AnimationLock = 1.2f },
        Effects = [Damage(VulnerableTo(StatusId.MagicVulnerabilityUp))],
        Timing = new() { ImpactDelay = 1.08f },
        DeathExplanation = "hit by Liquid Heaven while still carrying Magic Vulnerability Up from Spiral Pierce or Skyward Leap",
    };

    public static readonly EnemyAction VidofnirCauterize = Cauterize with
    {
        ActionId = ActionId.VidofnirCauterize,
        DeathExplanation = "in Vidofnir's Cauterize line",
    };

    internal static readonly IEnemyActionEffect[] DimensionHit =
        [KillsTheMortal, DsrMistakes.DamageDown, ApplyStatus(StatusId.Heavy, 30f, atImpact: true, statusParam: StatusId.HeavyParam)];

    // UNVERIFIED: when its omen comes up.
    public static readonly EnemyAction EmptyDimension = new(ActionId.EmptyDimension)
    {
        Cast = new() { OmenDelay = 4.0f, AnimationLock = 3.1f },
        Area = new() { Size = 6f },
        Effects = DimensionHit,
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 1.16f },
        DeathExplanation = "outside Empty Dimension's safe centre; stand under Ser Grinnaux",
    };

    internal static readonly IEnemyActionEffect Floored =
        ApplyStatus(StatusId.DownForTheCount, 5.95f, statusParam: StatusId.DownForTheCountParam);

    // The charge stops at its target, so it runs over only those in between. What it does to them is each phase's: its hit
    // falls with the tether's length.
    public static readonly EnemyAction HolyShieldBash = new(ActionId.HolyShieldBash)
    {
        Cast = new() { AnimationLock = 1.6f },
        Area = new() { AdjustTargets = new UpToTheTarget() },
        Timing = new() { ImpactDelay = 0.62f },
    };

    // UNVERIFIED: its half-angle.
    public static readonly EnemyAction HolyShieldBashCone = new(ActionId.HolyShieldBashCone)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 8f, AdjustTargets = ExceptCastTarget },
        Effects = [Damage(TankBuster), Floored],
        Timing = new() { ImpactDelay = 0.18f },
        DeathExplanation = "beside whoever took Holy Shield Bash; keep clear of the tether's holder",
    };

    public static readonly EnemyAction HolyBladedanceHit = new(ActionId.HolyBladedanceHit)
    {
        Cast = new() { AnimationLock = 0.5f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.18f },
        DeathExplanation = "in Holy Bladedance's cone; it goes at the tank Holy Shield Bash floored",
    };

    // Longer than from one of his swings to the next.
    private const float HurtByASwingFor = 3.5f;

    // One swing leaves anyone but a tank short of living through the next.
    public static readonly EnemyAction ThordanAttack = new(ActionId.ThordanAttack)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(VulnerableTo(StatusId.BadlyHurt)), On(AllButTanks, ApplyStatus(StatusId.BadlyHurt, HurtByASwingFor))],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "in front of King Thordan; his attacks sweep a cone at his target",
    };

    // UNVERIFIED: how much of each buster a tank's own presses have to take with Require tank mitigation on, the party's
    // mitigation and shields covering the rest. Every set of LPDU's sheet reaches it, for the Mights with a shield spent on
    // the first of them.
    public const float HeavenlyHeelMitigation = 0.3f;
    public const float AscalonsMightMitigation = 0.25f;

    public const float SlashedFor = 15f;

    public static readonly EnemyAction HeavenlyHeel = new(ActionId.HeavenlyHeel)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Damage(TankBuster, Buster(HeavenlyHeelMitigation)),
            ApplyStatus(StatusId.SlashingResistanceDown, SlashedFor, atImpact: true, amplitude: -100),
        ],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.89f },
        DeathExplanation = "Heavenly Heel kills a tank without a cooldown, and anyone else",
    };

    public static readonly EnemyAction AscalonsMight = new(ActionId.AscalonsMight)
    {
        Cast = new() { AnimationLock = 1.7f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(ThroughAnInvulnerability.VulnerableTo(StatusId.SlashingResistanceDown), TankBuster, Buster(AscalonsMightMitigation))],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "Ascalon's Might needs an invulnerability on whoever took Heavenly Heel, or the other tank to provoke; it kills anyone else in front of him",
    };

    public static readonly EnemyAction AncientQuaga = new(ActionId.AncientQuaga)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 1.34f },
    };

    // Both go off together, each more than a tank's health: two on one tank take its invulnerability.
    private static readonly VulnSpec OneSoulTether = ThroughAnInvulnerability.VulnerableTo(StatusId.SoulTetherTaken);

    // 249,000 unmitigated on a tank's 97,500 health. UNVERIFIED: how much of it is left to the healers.
    private const float SoulTetherMitigation = 0.5f;

    public static readonly EnemyAction SoulTether = new(ActionId.SoulTether)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(OneSoulTether, TankBuster, Buster(SoulTetherMitigation)), ApplyStatus(StatusId.SoulTetherTaken, 1f)],
        Timing = new() { ImpactDelay = 1.16f },
        DeathExplanation = "Soul Tether is a tank buster on whoever holds the tether; one tank takes both only under its invulnerability",
    };

    // Retail only splits the damage, and six have lived through it; held to all eight here.
    public static readonly EnemyAction AkhMorn = new(ActionId.AkhMorn)
    {
        Cast = new() { AnimationLock = 1.6f, FaceTarget = false },
        Effects = [Damage(split: Stack(8))],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 1.05f },
        DeathExplanation = "Akh Morn is a party stack",
    };

    public static readonly EnemyAction AkhMornFollowUp = AkhMorn with
    {
        ActionId = ActionId.AkhMornFollowUp,
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 1.03f },
    };

    // A hit is Damage Down.
    public static readonly EnemyAction FlameBlast = new(ActionId.FlameBlast)
    {
        Cast = new() { OmenDelay = 3.0f, AnimationLock = 2.1f },
        Effects = [Damage(Lethal), DefeatCaster()],
        Timing = new() { ImpactDelay = 0.48f },
        DeathExplanation = "in a Scarlet Price's Flame Blast cross",
    };

    // UNVERIFIED: lethal; nobody was ever caught by this one.
    public static readonly EnemyAction HraesvelgrCauterize = new(ActionId.HraesvelgrCauterize)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.1f },
        DeathExplanation = "in Hraesvelgr's Cauterize; its lane runs from where he lands",
    };

    public static readonly EnemyAction HotTailHit = new(ActionId.HotTailHit)
    {
        Cast = new() { OmenDelay = 5.5f, AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.84f },
        DeathExplanation = "in Hot Tail; it takes the middle band",
    };

    // UNVERIFIED: the omen delay, taken from Hot Tail.
    public static readonly EnemyAction HotWingHit = new(ActionId.HotWingHit)
    {
        Cast = new() { OmenDelay = 5.5f, AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.84f },
        DeathExplanation = "in Hot Wing; only the middle band is safe",
    };

    // Goes off on its holder, who takes nothing; anyone else in it dies.
    public static readonly EnemyAction SpreadingFlames = new(ActionId.SpreadingFlames)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new() { AdjustTargets = ExceptOriginator },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.65f },
        DeathExplanation = "caught in someone's Spreading Flames",
    };

    // Three or more in it all die. Alone, retail lets the holder live through it and kills them with
    // the Entangled Pyre it sets off, through the Fire Resistance Down this hit just gave them. Here
    // Exactly(2) kills the lone holder outright instead: the same death, credited to this action.
    public static readonly EnemyAction EntangledFlames = new(ActionId.EntangledFlames)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(VulnerableTo(StatusId.FireResistanceDownII), split: Exactly(2)),
            ApplyStatus(StatusId.FireResistanceDownII, 3f, amplitude: 72),
        ],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "Entangled Flames takes exactly two, one of them without a debuff",
    };

    // A party-wide Damage Down.
    public static readonly EnemyAction EntangledPyre = new(ActionId.EntangledPyre)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "Entangled Flames went off on its holder alone, or on a dead holder",
    };

    // The nearest one within 5y takes the Vow, anyone else in it Suppuration. It passes over those
    // with Mortal Atonement, the one handing it on included.
    public static readonly EnemyAction MortalVowPass = new(ActionId.MortalVowPass)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new() { AdjustTargets = NotHavingStatus(StatusId.MortalAtonement) },
        Effects =
        [
            Damage(),
            On(Front(1), ApplyStatus(StatusId.MortalVow, 34f, statusParam: StatusId.MortalVowParam, amplitude: DamageOverTimeAmplitude)),
            On(BehindFront(1), ApplyStatus(StatusId.Suppuration, 120f)),
        ],
        Timing = new() { ImpactDelay = 0.3f },
    };

    // UNVERIFIED: that it leaves an invulnerable tank nothing.
    public static readonly EnemyAction ExaflaresEdgeHit = new(ActionId.ExaflaresEdgeHit)
    {
        Cast = new() { AnimationLock = 1.9f },
        Effects = [KillsTheMortal],
        Timing = new() { ImpactDelay = CastSpec.ActionEffectOffset + 0.27f },
        DeathExplanation = "in an Exaflare's Edge eruption; each rolls forward and to both sides, never back",
    };

    public static readonly EnemyAction ExaflaresEdgeFollowUp = ExaflaresEdgeHit with
    {
        ActionId = ActionId.ExaflaresEdgeFollowUp,
        Timing = new() { ImpactDelay = 0.27f },
    };

    public static readonly EnemyAction FlamesOfAscalon = new(ActionId.FlamesOfAscalon)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [KillsTheMortal, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "inside Flames of Ascalon; a red sword means get away from Thordan",
    };

    public static readonly EnemyAction IceOfAscalon = new(ActionId.IceOfAscalon)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = 8f },
        Effects = [KillsTheMortal, DsrMistakes.DamageDown],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "outside Ice of Ascalon; a blue sword means get inside Thordan's ring, though for a Gigaflare only just",
    };

    private sealed class UpToTheTarget : ITargetAdjustment
    {
        private const float Past = 0.5f;

        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            if (ctx.Target is not { } target) return hits;
            var reach = ctx.Caster.Position.FlatDistance(target.Position) + Past;
            return hits.Where(hit => hit == target || ctx.Caster.Position.FlatDistance(hit.Position) <= reach).ToList();
        }
    }
}
