using System.Collections.Generic;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Umad.UmadActions;
using static AnoMech.Scenarios.Umad.UmadConstants;
using static AnoMech.Scenarios.Umad.UmadP3Constants;

namespace AnoMech.Scenarios.Umad;

// Dancing Mad P3's actions around Limit Cut and Black Hole, whose own are in UmadActions.
public static class UmadP3Actions
{
    private static readonly IEnemyActionEffect ElementVuln = ApplyStatus(StatusId.MagicVulnerabilityUp, P3Duration.ElementVuln);
    private static readonly IEnemyActionEffect Blown = PushFromTarget((ctx, target) => WindPush(ctx.Origin.Position, target), 40f);

    public static readonly EnemyAction BowelsOfAgony = new(P3ActionId.BowelsOfAgony)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns)],
        Timing = new() { ImpactDelay = 1.45f },
    };

    // UNVERIFIED: when its damage lands; it has caught no one.
    public static readonly EnemyAction ThunderIIICircle = new(P3ActionId.ThunderIIICircle)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.52f },
        DeathExplanation = "the circle around Exdeath",
    };

    public static readonly EnemyAction StrayFlames = Element(P3ActionId.StrayFlames, donut: false, 0.66f);
    public static readonly EnemyAction StraySpray = Element(P3ActionId.StraySpray, donut: true, 0.66f);
    public static readonly EnemyAction Inferno = CrystalAnswers(P3ActionId.Inferno, donut: true, 0.63f);
    public static readonly EnemyAction Tsunami = CrystalAnswers(P3ActionId.Tsunami, donut: false, 0.63f);

    private static EnemyAction Element(uint actionId, bool donut, float damageDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new() { Size = donut ? P3Geometry.DonutHole : null },
        Effects = [Damage(MagicVulns), ElementVuln],
        Timing = new() { ImpactDelay = damageDelay },
    };

    // UNVERIFIED: what it does to a bystander's wind, spent here as Vacuum Wave spends it, from where its target stands.
    private static EnemyAction CrystalAnswers(uint actionId, bool donut, float damageDelay) => Element(actionId, donut, damageDelay) with
    {
        Effects =
        [
            Damage(MagicVulns), ElementVuln,
            On(ExceptCastTarget, On(HavingStatus(StatusId.Headwind), Blown), On(HavingStatus(StatusId.Tailwind), Blown)),
            On(ExceptCastTarget, new ConsumeWindEffect(ctx => ctx.Origin.Position)),
        ],
    };

    public static readonly EnemyAction BigBang = new(ActionId.BigBang)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "what Knock Down left where it was taken",
    };

    // Freezes the local player if they stand still; the bots are taken to keep moving.
    public static readonly EnemyAction BlizzardIIIFreeze = new(ActionId.BlizzardIII_Raidwide)
    {
        Cast = new() { AnimationLock = 4.1f },
        Effects = [Damage(MagicVulns), new FreezeTheStillEffect()],
        Timing = new() { ImpactDelay = 1f },
    };

    private sealed class FreezeTheStillEffect : IEnemyActionEffect
    {
        public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        {
            foreach (var target in hits)
                if (target is SimPlayer { IsMoving: false } && !ctx.IsKilled(target) && target.IsAlive())
                    ctx.AddStatus(target, StatusId.DeepFreeze, P3Duration.DeepFreeze);
        }
    }
}
