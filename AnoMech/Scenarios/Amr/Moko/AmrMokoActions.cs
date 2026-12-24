using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Scenarios.Amr.Moko.AmrMokoConstants;

namespace AnoMech.Scenarios.Amr.Moko;

public static class AmrMokoActions
{
    public const float DamageDownLasts = 30f;
    public const float MagicVulnerabilityLasts = 1.96f;
    public const float BindLasts = 3f;

    // UNVERIFIED: the share of the hit a human tank has to take off with Require tank mitigation on.
    public const float SliceMitigation = 0.2f;

    private const float AfterTheBar = CastSpec.ActionEffectOffset;
    private const float CutsCover = MathF.PI * 3f / 4f;

    private static readonly VulnSpec OnTheStruck = VulnerableTo(StatusId.JustStruck).VulnerableTo(StatusId.MagicVulnerabilityUp);

    private static readonly IEnemyActionEffect Strikes = ApplyStatus(StatusId.JustStruck, 0.5f);

    private static readonly IEnemyActionEffect DamageDown = ApplyStatus(StatusId.DamageDown, DamageDownLasts, atImpact: true, amplitude: -10);

    // One is lived through, a second in the same moment only by a tank (UNVERIFIED in Savage).
    private static readonly IEnemyActionEffect[] AMistake = [Damage(OnTheStruck), On(new WhoeverIsNoTank(), Strikes), DamageDown];

    public static readonly EnemyAction Attack = new(ActionId.Attack)
    {
        Cast = new() { AnimationLock = 0.1f, FaceTarget = false },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.8f },
        DeathExplanation = "Moko's swing goes at whoever he is on; the tank has to be up",
    };

    private static EnemyAction Raidwide(uint actionId, float shows) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = AfterTheBar + shows },
    };

    private const float KenkiReleaseShowsAfter = 2.2f;

    public static readonly EnemyAction KenkiRelease = Raidwide(ActionId.KenkiRelease, KenkiReleaseShowsAfter);
    public static readonly EnemyAction MoonlessNight = Raidwide(ActionId.MoonlessNight, 1.0f);

    public static readonly EnemyAction LateralSlice = new(ActionId.LateralSlice)
    {
        Cast = new() { AnimationLock = 1.6f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(TankBuster.MinMit(SliceMitigation))],
        Timing = new() { ImpactDelay = AfterTheBar + 0.75f },
        DeathExplanation = "Lateral Slice is a tank buster in a cone at the tank; the tank turns it away from the rest",
    };

    // -- His cuts --

    private const string CutRule = "a cut covers all but the quarter behind the blade over his head, and he turns to that blade's side for the next";

    private static EnemyAction Cut(uint actionId, AmrBlade blade) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.0f },
        Area = new() { Size = CutsCover, Rotation = blade.Turn() },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = CutRule,
    };

    private static Dictionary<AmrCut, EnemyAction> Cuts(uint orange, uint blue) => Enum.GetValues<AmrBlade>().SelectMany(blade => new[]
    {
        KeyValuePair.Create(new AmrCut(AmrForm.Orange, blade), Cut(orange + (uint)blade, blade)),
        KeyValuePair.Create(new AmrCut(AmrForm.Blue, blade), Cut(blue + (uint)blade, blade)),
    }).ToDictionary();

    // The first of a Triple Kasumi-giri is its bar.
    public static readonly IReadOnlyDictionary<AmrCut, EnemyAction> FirstCuts = Cuts(34276, 34286);
    public static readonly IReadOnlyDictionary<AmrCut, EnemyAction> LaterCuts = Cuts(34280, 34290);

    private static EnemyAction WithACut(uint actionId, float size, string rule) => new(actionId)
    {
        Area = new() { Size = size },
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.55f },
        DeathExplanation = rule,
    };

    public static readonly IReadOnlyDictionary<AmrForm, EnemyAction> RoundHisFeet = new Dictionary<AmrForm, EnemyAction>
    {
        [AmrForm.Orange] = WithACut(ActionId.UnboundSpirit, 0f, "an orange cut goes off 6y round his feet too; stand further out"),
        [AmrForm.Blue] = WithACut(ActionId.AzureCoil, Geometry.CoilReaches, "a blue cut goes off everywhere but 6y round his feet; stand under him"),
    };

    // Their markers lie along the cast.
    private static EnemyAction MarkedCut(uint actionId, AmrBlade blade, string rule) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.0f, Rotation = blade.Turn() },
        Area = new() { Size = CutsCover },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = rule,
    };

    private const string FleetingRule = "Fleeting Iai-giri lands behind the tethered player, facing as the player does, and cuts as the blade over his head shows";
    private const string TwinRule = "a shadow lands behind its player, facing as the player does, and cuts ahead first, then as its second blade shows";

    public static readonly IReadOnlyDictionary<AmrBlade, EnemyAction> FleetingCuts = new Dictionary<AmrBlade, EnemyAction>
    {
        [AmrBlade.Front] = MarkedCut(34294, AmrBlade.Front, FleetingRule),
        [AmrBlade.Right] = MarkedCut(34295, AmrBlade.Right, FleetingRule),
        [AmrBlade.Left] = MarkedCut(34296, AmrBlade.Left, FleetingRule),
    };

    public static readonly EnemyAction TwinsFirstCut = MarkedCut(ActionId.TwinsFirstCut, AmrBlade.Front, TwinRule);

    public static readonly IReadOnlyDictionary<AmrBlade, EnemyAction> TwinsSecondCuts = new Dictionary<AmrBlade, EnemyAction>
    {
        [AmrBlade.Right] = Cut(34508, AmrBlade.Right) with { DeathExplanation = TwinRule },
        [AmrBlade.Back] = Cut(34509, AmrBlade.Back) with { DeathExplanation = TwinRule },
        [AmrBlade.Left] = Cut(34510, AmrBlade.Left) with { DeathExplanation = TwinRule },
    };

    // UNVERIFIED at Shadow-twin, where only the tether between the two was seen.
    public static readonly EnemyAction TouchingShadowsRelease = new(ActionId.TouchingShadowsRelease)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(InstantDeath)],
        Timing = new() { ImpactDelay = AfterTheBar + KenkiReleaseShowsAfter },
        DeathExplanation = "two shadows that land within 6y of each other release their Kenki once they have cut, which kills everyone; stand further apart",
    };

    // -- The floor --

    public static readonly EnemyAction ScarletAuspice = new(ActionId.ScarletAuspice)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "Scarlet Auspice goes off 6y round him; step out",
    };

    public static readonly EnemyAction AzureAuspice = new(ActionId.AzureAuspice)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = Geometry.CoilReaches },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + 0.6f },
        DeathExplanation = "Azure Auspice goes off everywhere but 6y round him; step in",
    };

    // A line runs both ways from its middle.
    private static EnemyAction Line(uint actionId, float wide, float shows, string rule) => new(actionId)
    {
        Area = new() { AdjustTargets = new WhoeverStands((_, right) => MathF.Abs(right) <= wide / 2f) },
        Effects = AMistake,
        Timing = new() { ImpactDelay = AfterTheBar + shows },
        DeathExplanation = rule,
    };

    public static readonly EnemyAction BoundlessScarlet = Line(ActionId.BoundlessScarlet, Geometry.LineIsWide, 0.6f, "in one of Boundless Scarlet's four lines");
    public static readonly EnemyAction Explosion = Line(ActionId.Explosion, Geometry.ExplosionIsWide, 0.2f,
        "an orange line that glows explodes 15y to either side; stand in the corner both of a pair leave");
    public static readonly EnemyAction BoundlessAzure = Line(ActionId.BoundlessAzure, Geometry.LineIsWide, 0.6f, "in one of Boundless Azure's four lines");
    public static readonly EnemyAction Upwell = Line(ActionId.Upwell, Geometry.LineIsWide, 0.2f, "in a blue line as it welled up");

    // Its caster stands on the wave's inner edge, facing along it with the outside to its right.
    public static readonly EnemyAction UpwellsWave = new(ActionId.UpwellsWave)
    {
        Area = new() { AdjustTargets = new WhoeverStands((_, right) => right is >= 0f and <= Geometry.WaveIsWide) },
        Effects = AMistake,
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a blue line's waves roll 5y further out every 2s; step in behind one as it passes",
    };

    // -- Invocation of Vengeance --

    private static readonly IEnemyActionEffect LeavesVulnerable = ApplyStatus(StatusId.MagicVulnerabilityUp, MagicVulnerabilityLasts);

    private const int PyreNeeds = 2;

    public static readonly EnemyAction VengefulFlame = new(ActionId.VengefulFlame)
    {
        Effects = [Damage(OnTheStruck), Strikes, LeavesVulnerable],
        Timing = new() { ImpactDelay = 0.65f },
        DeathExplanation = "Vengeful Flame goes off 3y round each player who has it, and nobody lives through two; spread",
    };

    public static readonly EnemyAction VengefulPyre = new(ActionId.VengefulPyre)
    {
        Effects = [Damage(OnTheStruck, split: Stack(PyreNeeds)), Strikes, LeavesVulnerable],
        Timing = new() { ImpactDelay = 0.65f },
        DeathExplanation = "Vengeful Pyre takes two to live through, and nobody lives through two of them",
    };

    // -- Shadow-twin --

    public static readonly EnemyAction AccursedEdge = new(ActionId.AccursedEdge)
    {
        Effects = [Damage(OnTheStruck), Strikes, LeavesVulnerable, ApplyStatus(StatusId.Bind, BindLasts, atImpact: true)],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "Near or Far Edge goes 6y round the two nearest or the two farthest from him, and nobody lives through two",
    };

    private static EnemyAction ClawsReach(uint actionId, float impactDelay) => new(actionId)
    {
        Area = new() { AdjustTargets = new WhoeverStands((ahead, right) => ahead >= 0f && new Vector2(ahead, right).Length() <= Geometry.ClearoutReaches) },
        Effects = AMistake,
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = "Clearout sweeps half a circle 27y round each claw three times; what is left is a lens at the two walls between them",
    };

    public static readonly EnemyAction Clearout = ClawsReach(ActionId.Clearout, AfterTheBar + 1.15f);
    public static readonly EnemyAction SecondClearout = ClawsReach(ActionId.SecondClearout, 1.15f);
    public static readonly EnemyAction LastClearout = ClawsReach(ActionId.LastClearout, 1.15f);

    // -- Soldiers of Death --

    private static EnemyAction Shot(uint actionId, float impactDelay) => new(actionId)
    {
        Effects = AMistake,
        Timing = new() { ImpactDelay = impactDelay },
        DeathExplanation = "the archers shoot twice at the same places, four of them 10y round and the blue one 20y; two walls stay clear",
    };

    public static readonly IReadOnlyDictionary<AmrForm, EnemyAction> FirstShots = new Dictionary<AmrForm, EnemyAction>
    {
        [AmrForm.Orange] = Shot(ActionId.IronRain, AfterTheBar + 0.6f),
        [AmrForm.Blue] = Shot(ActionId.IronStorm, AfterTheBar + 0.6f),
    };

    public static readonly IReadOnlyDictionary<AmrForm, EnemyAction> SecondShots = new Dictionary<AmrForm, EnemyAction>
    {
        [AmrForm.Orange] = Shot(ActionId.IronRainAgain, AfterTheBar + 0.6f),
        [AmrForm.Blue] = Shot(ActionId.IronStormAgain, AfterTheBar + 0.6f),
    };
}

internal sealed class WhoeverIsNoTank : ITargetAdjustment
{
    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits) => hits.Where(hit => !DamageCheck.IsTank(hit)).ToList();
}

// Whom an area hits that its sheet row doesn't describe, by how far ahead of the caster and to its right each stands.
internal sealed class WhoeverStands(Func<float, float, bool> inside) : ITargetAdjustment
{
    public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
        => ctx.Party.ActiveMembers().Where(member => member.IsAlive() && Hits(ctx.Origin, member.Position.Flat())).ToList();

    private bool Hits(Placement origin, Vector2 at)
    {
        var ahead = new Vector2(MathF.Sin(origin.Rotation), MathF.Cos(origin.Rotation));
        var right = new Vector2(-ahead.Y, ahead.X);
        var from = at - origin.Position.Flat();
        return inside(Vector2.Dot(from, ahead), Vector2.Dot(from, right));
    }
}
