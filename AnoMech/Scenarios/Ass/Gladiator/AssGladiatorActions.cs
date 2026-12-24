using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Ass.Gladiator.AssGladiatorConstants;

namespace AnoMech.Scenarios.Ass.Gladiator;

public static class AssGladiatorActions
{
    public const float DamageDownLasts = 30f;
    public const float ScreamsVulnerabilityLasts = 2.96f;

    // UNVERIFIED: the share of the hit a human tank has to take off with Require tank mitigation on.
    public const float SmiteMitigation = 0.2f;
    // UNVERIFIED: that it takes all four.
    private const int PassionNeeds = 4;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);

    // One is lived through, a second in the same moment is not.
    private static readonly IEnemyActionEffect[] KillsInPairs =
        [Damage(VulnerableTo(StatusId.JustStruck)), ApplyStatus(StatusId.JustStruck, 0.25f)];

    private static readonly IEnemyActionEffect[] AMistake = [.. KillsInPairs, DamageDown];

    // Only a tank lives through one.
    private static readonly IEnemyActionEffect[] KillsAllButATank = [Damage(TankBuster), DamageDown];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "the Gladiator's swing goes at whoever he is on; the tank has to be up",
    };

    public static readonly EnemyAction FlashOfSteel = new(ActionId.FlashOfSteel)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + 1.21f },
    };

    private static EnemyAction Rush(uint actionId, float turned) => new(actionId)
    {
        Cast = new() { Rotation = turned },
        Area = new() { Size = MathF.PI / 2f },
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = AfterTheBar + 0.53f },
        DeathExplanation = "Rush of Might cleaves the half of the floor ahead of where a mirage stops, then the half behind it",
    };

    public static readonly EnemyAction RushOfMightAhead = Rush(ActionId.RushOfMightAhead, turned: 0f);
    public static readonly EnemyAction RushOfMightBehind = Rush(ActionId.RushOfMightBehind, turned: MathF.PI);

    public static readonly EnemyAction SculptorsPassion = new(ActionId.SculptorsPassion)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(split: WildCharge(front: 1, min: PassionNeeds, frontHit: TankBuster))],
        Timing = new() { ImpactDelay = 1.22f },
        DeathExplanation = "Sculptor's Passion goes at the healer; all four share the line, the tank in front",
    };

    public static readonly EnemyAction MightySmite = new(ActionId.MightySmite)
    {
        Cast = new() { AnimationLock = 2.6f },
        Effects = [Damage(TankBuster.MinMit(SmiteMitigation))],
        Timing = new() { ImpactDelay = AfterTheBar + 2.49f },
        DeathExplanation = "Mighty Smite is a tank buster",
    };

    private static EnemyAction RingOut(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = AfterTheBar + 0.31f },
        DeathExplanation = "Ring of Might reaches 8y, 13y or 18y with one, two or three glows",
    };

    private static EnemyAction RingIn(uint actionId, float reaches) => new(actionId)
    {
        Area = new() { Size = reaches },
        Effects = KillsAllButATank,
        Timing = new() { ImpactDelay = AfterTheBar + 0.62f },
        DeathExplanation = "Ring of Might's second hit is everything outside its first; step in once the first is out",
    };

    public static readonly IReadOnlyDictionary<AssGlows, EnemyAction> RingsOut = new Dictionary<AssGlows, EnemyAction>
    {
        [AssGlows.One] = RingOut(ActionId.RingOfMightOutOneGlow),
        [AssGlows.Two] = RingOut(ActionId.RingOfMightOutTwoGlows),
        [AssGlows.Three] = RingOut(ActionId.RingOfMightOutThreeGlows),
    };

    public static readonly IReadOnlyDictionary<AssGlows, EnemyAction> RingsIn = new Dictionary<AssGlows, EnemyAction>
    {
        [AssGlows.One] = RingIn(ActionId.RingOfMightInOneGlow, 8f),
        [AssGlows.Two] = RingIn(ActionId.RingOfMightInTwoGlows, 13f),
        [AssGlows.Three] = RingIn(ActionId.RingOfMightInThreeGlows, 18f),
    };

    public static readonly EnemyAction EchoOfTheFallen = new(ActionId.EchoOfTheFallen)
    {
        Effects = KillsInPairs,
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "two Echoes of the Fallen at once; each goes 6y round its holder",
    };

    public static readonly EnemyAction ThunderousEcho = new(ActionId.ThunderousEcho)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.54f },
    };

    public static readonly EnemyAction LingeringEchoes = new(ActionId.LingeringEchoes)
    {
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.31f },
    };

    private static EnemyAction Flame(uint actionId, float rotation, ushort ends) => new(actionId)
    {
        Cast = new() { Rotation = rotation },
        Effects = [new EndsAFate(ends, otherwise: AMistake)],
        Timing = new() { ImpactDelay = AfterTheBar },
        DeathExplanation = "a flame burns whoever it has no curse to lift from: gold lifts Silvered Fate, silver Gilded Fate",
    };

    public static readonly EnemyAction GoldenFlame = Flame(ActionId.GoldenFlame, rotation: 0f, ends: StatusId.SilveredFate);
    public static readonly EnemyAction SilverFlame = Flame(ActionId.SilverFlame, rotation: MathF.PI, ends: StatusId.GildedFate);

    public static readonly EnemyAction RackAndRuin = new(ActionId.RackAndRuin)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.36f },
        DeathExplanation = "Rack and Ruin's lines run 5y wide from the north and west walls, then from the south and east ones between them",
    };

    public static readonly EnemyAction NothingBesideRemains = new(ActionId.NothingBesideRemains)
    {
        Effects = KillsInPairs,
        Timing = new() { ImpactDelay = AfterTheBar + 0.62f },
        DeathExplanation = "Nothing beside Remains goes 8y round each player; spread",
    };

    public static readonly EnemyAction SunderedRemains = new(ActionId.SunderedRemains)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.62f },
        DeathExplanation = "Sundered Remains reaches 10y: the middle first, then pairs turning clockwise",
    };

    public static readonly EnemyAction ChainsOfResentment = new(ActionId.ChainsOfResentment)
    {
        Area = new() { CastTypeOverride = CastType.SingleTarget },
        Effects = [Damage(), DamageDown],
        DeathExplanation = "the chain ran out; run far apart to break it",
    };

    public static readonly EnemyAction ScreamOfTheFallen = new(ActionId.ScreamOfTheFallen)
    {
        Effects = [Damage(VulnerableTo(StatusId.MagicVulnerabilityUp)), ApplyStatus(StatusId.MagicVulnerabilityUp, ScreamsVulnerabilityLasts)],
        Timing = new() { ImpactDelay = 0.27f },
        DeathExplanation = "two Screams of the Fallen; each goes 15y round its holder, who takes it to a wall",
    };

    public static readonly EnemyAction Explosion = new(ActionId.Explosion)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [Damage(VulnerableTo(StatusId.MagicVulnerabilityUp))],
        Timing = new() { ImpactDelay = AfterTheBar + 0.22f },
        DeathExplanation = "soaked a tower with Scream of the Fallen's vulnerability on; whoever isn't bursting takes it, 15y clear of both",
    };

    public static readonly EnemyAction MassiveExplosion = new(ActionId.MassiveExplosion)
    {
        Effects = [Damage(Lethal)],
        DeathExplanation = "nobody stood in a tower",
    };
}

// A flame that lifts one stack of the curse it is the cure for, harmlessly, and does `otherwise` to whoever holds none.
internal sealed class EndsAFate(ushort fate, params IEnemyActionEffect[] otherwise) : IEnemyActionEffect
{
    private static readonly IEnemyActionEffect ForNothing = Damage(Harmless);

    public void Apply(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
    {
        var cured = hits.Where(hit => hit.HasStatus(fate)).ToList();
        var burned = hits.Except(cured).ToList();
        if (cured.Count > 0) ForNothing.Apply(ctx, cured);
        foreach (var member in cured) member.RemoveStatus(fate, stacks: 1);
        if (burned.Count == 0) return;
        foreach (var effect in otherwise) effect.Apply(ctx, burned);
    }
}
