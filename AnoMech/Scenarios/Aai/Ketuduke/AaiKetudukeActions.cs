using System;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Aai.Ketuduke.AaiKetudukeConstants;

namespace AnoMech.Scenarios.Aai.Ketuduke;

public static class AaiKetudukeActions
{
    public const float DamageDownLasts = 30f, DropsyLasts = 12f;
    public const float VulnerableToWaterFor = 1.96f;
    private const float VulnerableAfterAPuddle = 2f, VulnerableAfterACrystal = 3f;

    // UNVERIFIED: how far it reaches in.
    public const float TheDonutsInside = 8f;
    // UNVERIFIED: how wide it is and that it kills.
    public const float TheStripIsHalfAsWideAs = 5f;

    private const float WindsBlowAt = 18f, TheSeasPushAt = 15f;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;

    // UNVERIFIED: that a magic hit with it on always kills.
    private static readonly VulnSpec OnTheVulnerable = VulnerableTo(StatusId.MagicVulnerabilityUp);

    // Lived through once: the vulnerability it leaves kills on the next.
    private static IEnemyActionEffect[] AMistake(float vulnerableFor) =>
    [
        Damage(OnTheVulnerable),
        ApplyStatus(StatusId.MagicVulnerabilityUp, vulnerableFor),
        ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10),
    ];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.53f },
        DeathExplanation = "Ketuduke's swing goes at whoever he is on; the tank has to be up",
    };

    public static readonly EnemyAction TidalRoar = new(ActionId.TidalRoarHit)
    {
        Effects = [Damage(), ApplyStatus(StatusId.Dropsy, DropsyLasts, atImpact: true)],
        Timing = new() { ImpactDelay = 0.69f },
    };

    private static EnemyAction Net(uint actionId) => new(actionId)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
    };

    public static readonly EnemyAction BubbleNet = Net(ActionId.BubbleNetHit);
    public static readonly EnemyAction BubbleNetOverTheSnakes = Net(ActionId.BubbleNetOverTheSnakesHit);

    // -- Hydrofall and Hydrobullet --

    // UNVERIFIED: that a tank who takes one alone always dies.
    public static readonly EnemyAction Hydrofall = new(ActionId.HydrofallStack)
    {
        Effects = [Damage(OnTheVulnerable, split: Stack(2)), ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableToWaterFor)],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "Hydrofall is a stack of two; two of them on one player kill",
    };

    public static readonly EnemyAction Hydrobullet = new(ActionId.HydrobulletSpread)
    {
        Effects = [Damage(OnTheVulnerable), ApplyStatus(StatusId.MagicVulnerabilityUp, VulnerableToWaterFor)],
        Timing = new() { ImpactDelay = 0.63f },
        DeathExplanation = "Hydrobullet goes 15y round each player; two of them on one player kill",
    };

    // -- Crystals and winds --

    // The sheet's line starts at its caster, who lies in the middle of it.
    public static readonly EnemyAction BlockBursts = new(ActionId.BlockBursts)
    {
        Area = new() { StartsBehind = 38f },
        Effects = AMistake(VulnerableAfterACrystal),
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "Saturate; a crystal burns the whole row or column it lies along once the winds have moved it",
    };

    public static readonly EnemyAction OrbBursts = new(ActionId.OrbBursts)
    {
        Effects = AMistake(VulnerableAfterACrystal),
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "Saturate goes 8y round each orb, two of them once they have crossed the room",
    };

    // UNVERIFIED: that knockback immunity does nothing against a wind.
    private static EnemyAction Wind(uint actionId, uint moves) => new(actionId)
    {
        Effects =
        [
            On(HavingStatus(StatusId.BubbleNet), PushAlong(Geometry.AWindBlows, WindsBlowAt)),
            OnNpcs(moves, On(HavingStatus(StatusId.InABubble), PushAlong(Geometry.AWindBlows, WindsBlowAt))),
        ],
        // The first is over before the second blows.
        Timing = new() { ResolveSnapshotOffset = AfterTheBar, ImpactDelay = 0.5f },
    };

    public static readonly EnemyAction FirstGale = Wind(ActionId.FirstGale, BNpcBaseId.Block);
    public static readonly EnemyAction SecondGale = Wind(ActionId.SecondGale, BNpcBaseId.Block);
    public static readonly EnemyAction FlukeTyphoon = Wind(ActionId.FlukeTyphoonBlows, BNpcBaseId.Orb);

    // -- Bubbles and tides --

    public static readonly EnemyAction HydrobombPuddle = new(ActionId.HydrobombPuddle)
    {
        Effects = AMistake(VulnerableAfterAPuddle),
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "Hydrobomb goes off where each player stood; keep moving",
    };

    // UNVERIFIED: that a row is lived through.
    public static readonly EnemyAction SphereShatter = new(ActionId.SphereShatter)
    {
        Effects = AMistake(VulnerableAfterAPuddle),
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Sphere Shatter; a row of bubbles goes off to the middle of the room, and the other four rows after it",
    };

    // UNVERIFIED: that the first circle lands as late as the near tide, and when either donut does.
    private const float TheCircleLandsAfter = 0.97f, TheDonutLandsAfter = 0.6f;

    private static EnemyAction Tide(uint actionId, float? inside, string why) => new(actionId)
    {
        Area = new() { Size = inside },
        Effects = AMistake(VulnerableAfterAPuddle),
        Timing = new() { ImpactDelay = AfterTheBar + (inside is null ? TheCircleLandsAfter : TheDonutLandsAfter) },
        DeathExplanation = why,
    };

    private const string OutOfTheCircle = "the near tide goes 14y round him", IntoTheDonut = "the far tide leaves only the 8y round him clear";

    public static readonly EnemyAction RecedingTwintides = Tide(ActionId.RecedingTwintides, null, $"Receding Twintides; {OutOfTheCircle}");
    public static readonly EnemyAction NearTide = Tide(ActionId.NearTide, null, $"Encroaching Twintides; {OutOfTheCircle}");
    public static readonly EnemyAction EncroachingTwintides = Tide(ActionId.EncroachingTwintides, TheDonutsInside, $"Encroaching Twintides; {IntoTheDonut}");
    public static readonly EnemyAction FarTide = Tide(ActionId.FarTide, TheDonutsInside, $"Receding Twintides; {IntoTheDonut}");

    // -- The snakes --

    // UNVERIFIED: that the wrong one kills.
    private static EnemyAction Lashings(uint actionId, VulnSpec whom, Severity severity, string why) => new(actionId)
    {
        Area = new() { Size = MathF.PI / 2f },
        Effects = [Damage(whom, severity)],
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = why,
    };

    public static readonly EnemyAction LashingsOnTheFloor = Lashings(ActionId.LashingsOnTheFloor, ProtectedBy(StatusId.BubbleNet), Lethal,
        "Hundred Lashings of a snake on the floor kill whoever is not in a bubble");

    public static readonly EnemyAction LashingsInTheAir = Lashings(ActionId.LashingsInTheAir, VulnerableTo(StatusId.BubbleNet), Normal,
        "Hundred Lashings of a snake in a bubble kill whoever is in a bubble too");

    // -- Angry Seas and the towers --

    private static bool IsInTheStrip(SimCharacter member) => MathF.Abs(member.Position.X) < TheStripIsHalfAsWideAs;

    // Cast from the middle, it goes over the whole room.
    public static readonly EnemyAction AngrySeas = new(ActionId.AngrySeasHit)
    {
        Area = new() { StartsBehind = 23f },
        Effects =
        [
            On(new OnlyThose(IsInTheStrip), Damage(Lethal)),
            On(new OnlyThose(hit => !IsInTheStrip(hit)), Damage()),
            PushAwayFromLine(Geometry.TheSeasPush, TheSeasPushAt, pushDelay: 0.45f, ignoresKbi: false),
        ],
        Timing = new() { ImpactDelay = AfterTheBar + 0.7f },
        DeathExplanation = "Angry Seas kill within 5y of the line down the middle of the room",
    };

    public static readonly EnemyAction Burst = new(ActionId.Burst)
    {
        Effects = [Damage(OnTheVulnerable)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a tower's Burst kills whoever carries Magic Vulnerability Up",
    };

    public static readonly EnemyAction BigBurst = new(ActionId.BigBurst)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Big Burst: each of the four towers needs somebody in it",
    };
}
