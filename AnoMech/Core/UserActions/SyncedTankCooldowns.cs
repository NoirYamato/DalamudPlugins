using System.Collections.Generic;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.UserActions;

// What the tanks' cooldowns grant in a duty synced below the traits that strengthen them, where JobActions' table has them at
// level 100. Each is keyed by the base action, which a synced button is, and by the one it upgrades into, which a bot can use.
internal static class SyncedTankCooldowns
{
    private const int EnhancedSheltron = 74, Mastery = 82, BigCooldown = 92, EnhancedReprisal = 98;

    // Weakest first: the first form whose level the duty is below.
    private readonly record struct Form(int Below, IActionEffect[] Effects);

    private static readonly Form[] Sentinel = [new(BigCooldown, [Self(74, 15f)])];
    private static readonly Form[] Vengeance = [new(BigCooldown, [Self(89, 15f)])];
    private static readonly Form[] ShadowWall = [new(BigCooldown, [Self(747, 15f)])];
    private static readonly Form[] Nebula = [new(BigCooldown, [Self(1834, 15f)])];
    private static readonly Form[] Sheltron = [new(EnhancedSheltron, [Self(1856, 4f)]), new(Mastery, [Self(1856, 6f)])];
    private static readonly Form[] RawIntuition = [new(Mastery, [Self(735, 6f)])];
    private static readonly Form[] HeartOfStone = [new(Mastery, [Target(1840, 7f)])];

    private static readonly Dictionary<uint, Form[]> Forms = new()
    {
        [17] = Sentinel, [36920] = Sentinel,
        [44] = Vengeance, [36923] = Vengeance,
        [3636] = ShadowWall, [36927] = ShadowWall,
        [16148] = Nebula, [36935] = Nebula,
        [3542] = Sheltron, [25746] = Sheltron,
        [3551] = RawIntuition, [25751] = RawIntuition,
        [16161] = HeartOfStone, [25758] = HeartOfStone,
        [7382] = [new(Mastery, [Target(1174, 6f)])],                      // Intervention
        [16464] = [new(Mastery, [Self(1857, 6f), Target(1858, 6f)])],     // Nascent Flash
        [7535] = [new(EnhancedReprisal, [new EnemyStatusEffect(1193, 10f)])],
    };

    // Null where the level 100 effects apply.
    public static IActionEffect[]? For(SimCharacter caster, uint actionId)
    {
        if (!Forms.TryGetValue(actionId, out var forms)) return null;
        var level = ActionLevel.InDuty(caster);
        foreach (var form in forms)
            if (level < form.Below) return form.Effects;
        return null;
    }

    private static IActionEffect Self(ushort statusId, float duration) => new StatusEffect(statusId, duration);
    private static IActionEffect Target(ushort statusId, float duration) => new TargetStatusEffect(statusId, duration);
}
