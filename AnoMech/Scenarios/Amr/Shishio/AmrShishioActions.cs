using System;
using System.Collections.Generic;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Amr.Shishio.AmrShishioConstants;

namespace AnoMech.Scenarios.Amr.Shishio;

public static class AmrShishioActions
{
    public const float DamageDownLasts = 30f;
    public const float MagicVulnerabilityLasts = 3f;

    // The share of the hit a human tank has to take off with Require tank mitigation on.
    public const float SplittingCryMitigation = 0.25f;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;
    private const float AMoment = 0.12f;

    private static readonly VulnSpec Weakened = VulnerableTo(StatusId.JustStruck).VulnerableTo(StatusId.MagicVulnerabilityUp);

    private static readonly IEnemyActionEffect MagicVulnerability = ApplyStatus(StatusId.MagicVulnerabilityUp, MagicVulnerabilityLasts);

    // One is lived through, a second in the same moment or under the vulnerability of a Wail or an Aura is not. UNVERIFIED for
    // the tank, who has been seen to live through two ghosts at once.
    private static readonly IEnemyActionEffect[] AMistake =
        [Damage(Weakened), ApplyStatus(StatusId.JustStruck, AMoment), ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10)];

    // `turned` is the way its cast goes from his facing, which he keeps.
    private static EnemyAction Mistaken(uint actionId, string rule, float impactDelay, AreaSpec? area = null, float locks = 0.6f, float turned = 0f) => new(actionId)
    {
        Cast = new() { AnimationLock = locks, Rotation = turned },
        Area = area ?? new AreaSpec(),
        Effects = AMistake,
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = rule,
    };

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "Shishio's swing goes at whoever he is on; the tank has to be up",
    };

    public static readonly EnemyAction Enkyo = new(ActionId.Enkyo)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + 0.9f },
    };

    // UNVERIFIED: its hit, and Lightning Bolt's, which nobody has been seen to take.
    public static readonly EnemyAction RokujoRevel = Mistaken(ActionId.RokujoRevelHits, "Rokujo Revel cuts 14y wide across the whole floor along each red line",
        AfterTheBar + 0.5f, area: new() { StartsBehind = Geometry.RevelIsLong / 2f });

    private const string LevinRule = "a cloud goes off a second after a red line or another cloud's blast reaches it, 8, 12 or 23y wide by how many clouds he ate";

    public static readonly IReadOnlyDictionary<AmrBreaths, EnemyAction> LeapingLevin = new Dictionary<AmrBreaths, EnemyAction>
    {
        [AmrBreaths.One] = Mistaken(ActionId.LeapingLevinSmall, LevinRule, AfterTheBar + 0.31f),
        [AmrBreaths.Two] = Mistaken(ActionId.LeapingLevinMedium, LevinRule, AfterTheBar + 0.31f),
        [AmrBreaths.Three] = Mistaken(ActionId.LeapingLevinLarge, LevinRule, AfterTheBar + 0.31f),
    };

    public static readonly EnemyAction LightningBolt = Mistaken(ActionId.LightningBoltHits, "lightning strikes 6y round every cloud before they fire at each other",
        AfterTheBar + 0.4f);

    private const string LinesRule = "Cloud to Cloud goes from its cloud across the whole floor, 2, 6 or 12y wide by how many clouds he ate, and some of them at a player";

    public static readonly IReadOnlyDictionary<AmrBreaths, EnemyAction> CloudToCloud = new Dictionary<AmrBreaths, EnemyAction>
    {
        [AmrBreaths.One] = Mistaken(ActionId.CloudToCloudThin, LinesRule, AfterTheBar + 0.31f),
        [AmrBreaths.Two] = Mistaken(ActionId.CloudToCloudMedium, LinesRule, AfterTheBar + 0.31f),
        [AmrBreaths.Three] = Mistaken(ActionId.CloudToCloudWide, LinesRule, AfterTheBar + 0.31f),
    };

    // Aimed at its cloud's opposite or at a player, it wipes nothing but its line: 60 by 14 from him through his target.
    public static readonly EnemyAction SplittingCry = new(ActionId.SplittingCry)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects = [Damage(TankBuster.MinMit(SplittingCryMitigation))],
        Timing = new() { ImpactDelay = AfterTheBar + 0.89f },
        DeathExplanation = "Splitting Cry is a tank buster along a line 14y wide",
    };

    // UNVERIFIED: the Damage Down of Slither and of Thunder Vortex, whose hits were only seen to kill the badly hurt.
    public static readonly EnemyAction Slither = Mistaken(ActionId.Slither, "Slither sweeps the quarter behind him", AfterTheBar + 0.93f, locks: 1.6f,
        area: new() { Size = MathF.PI / 4f }, turned: MathF.PI);

    private const string PursuitRule = "Noble Pursuit runs over whoever stands in his way, 6y to either side";
    private const float AsFarAsTheSouthWall = 20f;

    // Cast at where he ends up, so the way there lies behind it, as far back as the floor goes; along the south wall only
    // from its middle.
    private static EnemyAction Pursuit(uint actionId, float? length = null) => Mistaken(actionId, PursuitRule,
        actionId == ActionId.NoblePursuit ? AfterTheBar + 0.8f : 0.8f, area: new() { Rotation = MathF.PI, Size = length }, locks: 0.3f);

    public static readonly EnemyAction NoblePursuit = Pursuit(ActionId.NoblePursuit);
    public static readonly EnemyAction NoblePursuitAlongTheSouth = Pursuit(ActionId.NoblePursuitAgain, AsFarAsTheSouthWall);
    public static readonly EnemyAction NoblePursuitAgain = Pursuit(ActionId.NoblePursuitAgain);

    public static readonly EnemyAction Levinburst = Mistaken(ActionId.Levinburst,
        "every ring he runs through goes off 5y before and behind it, from wall to wall across his way", 0.31f, area: new() { StartsBehind = 5f });

    private const string SwipeRule = "a thrall swipes the half of the room on the side of the arm it raises";

    public static readonly EnemyAction RightSwipe = Mistaken(ActionId.RightSwipe, SwipeRule, AfterTheBar + 0.89f, locks: 1.1f,
        area: new() { Size = MathF.PI / 2f }, turned: -MathF.PI / 2f);

    public static readonly EnemyAction LeftSwipe = Mistaken(ActionId.LeftSwipe, SwipeRule, AfterTheBar + 0.89f, locks: 1.1f,
        area: new() { Size = MathF.PI / 2f }, turned: MathF.PI / 2f);

    public static readonly EnemyAction UnnaturalAilment = new(ActionId.UnnaturalAilment)
    {
        Effects = [Damage(Weakened), MagicVulnerability],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "Scattered Wailing goes off 6y round each player; spread",
    };

    public static readonly EnemyAction UnnaturalForce = new(ActionId.UnnaturalForce)
    {
        Effects = [Damage(Weakened, split: Stack(2)), MagicVulnerability],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "Intensified Wailing takes two; one pair in each",
    };

    private const string VortexRule = "Thunder Vortex leaves only the 8y round him";
    private const string EyeRule = "the Eye goes off 15y round him";
    private const float HoleOfTheVortex = 8f;

    private static EnemyAction Around(uint actionId, string rule, bool barred, bool donut) => Mistaken(actionId, rule, (barred ? AfterTheBar : 0f) + 0.82f,
        area: donut ? new() { Size = HoleOfTheVortex } : null, locks: 1.6f);

    public static readonly EnemyAction ThunderVortex = Around(ActionId.ThunderVortex, VortexRule, barred: true, donut: true);

    // What each does as its bar ends, and four seconds after.
    public static readonly IReadOnlyDictionary<AmrVortex, (EnemyAction First, EnemyAction Then)> Vortex = new Dictionary<AmrVortex, (EnemyAction, EnemyAction)>
    {
        [AmrVortex.OutThenIn] = (Around(ActionId.EyeOfTheThunderVortex, EyeRule, barred: true, donut: false),
            Around(ActionId.EyeOfTheThunderVortexThen, VortexRule, barred: false, donut: true)),
        [AmrVortex.InThenOut] = (Around(ActionId.VortexOfTheThunderEye, VortexRule, barred: true, donut: true),
            Around(ActionId.VortexOfTheThunderEyeThen, EyeRule, barred: false, donut: false)),
    };

    public static readonly EnemyAction Reisho = Mistaken(ActionId.Reisho, "each ghost goes off 6y round itself every two seconds; keep yours away from everyone", 0.65f, locks: 0f);

    public static readonly EnemyAction VermilionAura = new(ActionId.VermilionAura)
    {
        Effects = [Damage(Weakened), MagicVulnerability],
        Timing = new() { ImpactDelay = AfterTheBar + 0.5f },
        DeathExplanation = "Vermilion Aura kills whoever Stygian Aura hits as well",
    };

    public static readonly EnemyAction StygianAura = new(ActionId.StygianAura)
    {
        Effects = [Damage(Weakened), MagicVulnerability],
        Timing = new() { ImpactDelay = AfterTheBar + 0.27f },
        DeathExplanation = "Stygian Aura goes off 15y round each of the two it marks; take it far from the other and from both towers",
    };

    // UNVERIFIED: that it kills everyone.
    public static readonly EnemyAction UnmitigatedExplosion = new(ActionId.UnmitigatedExplosion)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.5f },
        DeathExplanation = "nobody stood in one of the towers",
    };
}
