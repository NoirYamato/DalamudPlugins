using System;
using System.Linq;

namespace AnoMech.Scenarios.Tfv;

// Both bosses' health as a party that keeps them near each other brings it down. It only shows: no damage is played.
internal sealed class TfvHealth(TfvFight fight)
{
    private const float Every = 15f, LooksEvery = 1f;

    // Every quarter of a minute from the pull, in percent.
    private static readonly float[] Griefs =
        [100, 96, 92, 88, 83, 80, 77, 76, 74, 73, 72, 70, 68, 63, 58, 54, 52, 52, 50, 49, 47, 45, 43, 39, 36, 34, 29, 25, 20, 17, 16, 14, 14, 12, 10, 8, 5, 1];
    private static readonly float[] Eaters =
        [100, 95, 89, 89, 88, 85, 82, 79, 78, 75, 73, 71, 68, 66, 65, 64, 60, 53, 47, 45, 43, 39, 36, 35, 32, 32, 30, 28, 27, 26, 24, 22, 18, 15, 9, 4, 3, 1];

    private float looksAt = float.NegativeInfinity;

    public void Tick()
    {
        if (fight.Now < looksAt) return;
        looksAt = fight.Now + LooksEvery;
        fight.Grief?.ShowHealth(At(Griefs) / 100f);
        fight.Eater?.ShowHealth(At(Eaters) / 100f);
    }

    private float At(float[] curve)
    {
        var at = Math.Clamp(fight.Now / Every, 0f, curve.Length - 1f);
        var before = (int)at;
        var after = Math.Min(before + 1, curve.Length - 1);
        return curve[before] + (curve[after] - curve[before]) * (at - before);
    }
}
