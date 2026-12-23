using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Umad.UmadActions;
using static AnoMech.Scenarios.Umad.UmadConstants;
using static AnoMech.Scenarios.Umad.UmadP5Constants;

namespace AnoMech.Scenarios.Umad;

// Dancing Mad P5's actions around Flood, Celestriad and the exaflares, whose own are in UmadActions.
public static class UmadP5Actions
{
    private static readonly VulnSpec Invulnerable = new() { Protections = TankPresses.InvulnerabilityStatuses.ToList() };
    private static readonly VulnSpec TankVulns = MagicVulns with { Protections = Invulnerable.Protections };
    private static readonly IEnemyActionEffect MagicVuln = ApplyStatus(StatusId.MagicVulnerabilityUp, 0.96f);

    public static readonly EnemyAction UltimaRepeaterHit = Raidwide(P5ActionId.UltimaRepeaterHit, 0.32f);
    public static readonly EnemyAction Forsaken = Raidwide(P5ActionId.Forsaken, 0.98f);
    public static readonly EnemyAction ForsakenAgain = Raidwide(P5ActionId.ForsakenAgain, 0.96f);

    private static EnemyAction Raidwide(uint actionId, float damageDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { ImpactDelay = damageDelay },
    };

    // Two tanks share it; one alone needs an invulnerability.
    public static readonly EnemyAction FellForcesTanks = OnOne(P5ActionId.FellForcesTanks, 0.63f,
        Damage(TankVulns, TankBuster, Stack(2, new Hit(Invulnerable, Lethal))), MagicVuln);

    // A healer lives through all of theirs; the DPS' kills one of them alone.
    public static readonly EnemyAction FellForcesHealers = OnOne(P5ActionId.FellForcesHealers, 0.67f, Damage(MagicVulns), MagicVuln);
    public static readonly EnemyAction FellForcesDps = OnOne(P5ActionId.FellForcesDps, 0.57f, Damage(MagicVulns, split: Stack(2)), MagicVuln);

    public static readonly EnemyAction Holy = OnOne(P5ActionId.Holy, 0.62f,
        Damage(MagicVulns), ApplyStatus(StatusId.MagicVulnerabilityUp, P5Duration.HolyVuln));

    // The first in enmity is left Surprise Flare, the second Surprise Holy.
    public static readonly EnemyAction FlareOnFirst = Flare(P5StatusId.SurpriseFlare);
    public static readonly EnemyAction FlareOnSecond = Flare(P5StatusId.SurpriseHoly);

    private static EnemyAction Flare(ushort surprise) => OnOne(P5ActionId.Flare, 0.63f,
        Damage(TankVulns, TankBuster), MagicVuln, On(OnlyCastTarget, ApplyStatus(surprise, P5Duration.Surprise, atImpact: true)));

    public static readonly EnemyAction ChaoticFlare = OnOne(P5ActionId.ChaoticFlare, 0.67f,
        Damage(TankVulns, TankBuster, Stack(2, new Hit(Invulnerable, Lethal))), MagicVuln);

    public static readonly EnemyAction FlareDiffusion = OnOne(P5ActionId.FlareDiffusion, 0.63f,
        Damage(TankVulns, TankBuster), MagicVuln) with
    { DeathExplanation = "within 25 y of whoever had Surprise Flare" };

    // Seven share it, or one takes it under an invulnerability.
    public static readonly EnemyAction ChaoticHoly = OnOne(P5ActionId.ChaoticHoly, 0.62f,
        Damage(TankVulns, split: Stack(7, new Hit(Invulnerable, Lethal))), MagicVuln);

    private static EnemyAction OnOne(uint actionId, float damageDelay, params IReadOnlyList<IEnemyActionEffect> effects) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = effects,
        Timing = new() { ImpactDelay = damageDelay },
    };

    // Seven only just live through it; six don't.
    public static readonly EnemyAction ForsakenBonds = OnOne(P5ActionId.ForsakenBonds, 0.8f, Damage(MagicVulns, split: Stack(7)));

    public static readonly EnemyAction ForsakenGround = Puddle(P5ActionId.ForsakenGround) with { DeathExplanation = "where the floor went" };
    public static readonly EnemyAction ForsakenPuddle = Puddle(P5ActionId.ForsakenPuddle);

    // UNVERIFIED, both: when their damage lands and that it kills; they have caught no one.
    private static EnemyAction Puddle(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
    };
}
