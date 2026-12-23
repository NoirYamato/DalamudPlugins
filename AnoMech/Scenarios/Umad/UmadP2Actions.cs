using System;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Umad.UmadActions;
using static AnoMech.Scenarios.Umad.UmadConstants;
using static AnoMech.Scenarios.Umad.UmadP2Constants;

namespace AnoMech.Scenarios.Umad;

// Dancing Mad P2's actions around Forsaken, whose own are in UmadActions.
public static class UmadP2Actions
{
    private static readonly VulnSpec Invulnerable = new() { Protections = TankPresses.InvulnerabilityStatuses.ToList() };

    // Two tanks share it; one alone needs an invulnerability.
    public static readonly EnemyAction UltimateEmbrace = new(ActionId.UltimateEmbrace)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns, TankBuster.MinMit(P2Mitigation.Embrace), split: Stack(2, new Hit(Invulnerable, Lethal)))],
        Timing = new() { ImpactDelay = 1.1f },
    };

    public static readonly EnemyAction WingsLeft = HalfRoom(P2ActionId.WingsLeft, MathF.PI / 2f);
    public static readonly EnemyAction WingsRight = HalfRoom(P2ActionId.WingsRight, -MathF.PI / 2f);

    private static EnemyAction HalfRoom(uint actionId, float side) => new(actionId)
    {
        Cast = new() { AnimationLock = 3.1f },
        Area = new() { Rotation = side },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1f },
        DeathExplanation = "the half of the arena under the wing that glowed",
    };

    public static readonly EnemyAction WingsBuster = new(P2ActionId.WingsBuster)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects =
        [
            Damage(MagicVulns, TankBuster.MinMit(P2Mitigation.WingsBuster)),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 0.96f),
        ],
        Timing = new() { ImpactDelay = 0.62f },
    };

    public static readonly EnemyAction TrineBurst = new(P2ActionId.TrineBurst)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns), ApplyStatus(StatusId.DamageDown, P2Duration.TrineDamageDown)],
        Timing = new() { ImpactDelay = 0.36f },
    };

    public static readonly EnemyAction AeroIIIAssault = new(P2ActionId.AeroIIIAssault)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Push(P2Geometry.AeroThrow, P2Geometry.AeroSpeed, pushDelay: 0.7f)],
        Timing = new() { ImpactDelay = 0.7f },
    };
}
