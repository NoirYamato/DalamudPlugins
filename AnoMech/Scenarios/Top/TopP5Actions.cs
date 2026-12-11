using AnoMech.Core.EnemyActions;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top;

// NoirMech's TOP P5 actions, kept out of TopActions so upstream release merges stay clean.
public static class TopP5Actions
{
    // Omega-M's auto-attack in P5 Omega: only shown, but under "Require healing", which takes its HP.
    public static readonly EnemyAction OmegaMAutoAttack = new(ActionId.Unknown7c02)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [HpOnlyEffect.Instance],
    };
}
