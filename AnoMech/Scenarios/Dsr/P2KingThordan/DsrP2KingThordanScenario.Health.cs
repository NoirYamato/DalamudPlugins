using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// King Thordan's health as a clear takes it down. Only shown: nothing in the phase hangs on it.
public sealed partial class DsrP2KingThordanScenario
{
    private const float HealthEvery = 1.5f;

    private static readonly IReadOnlyList<(float At, float Share)> HisHealth =
    [
        (3f, 1f), (22f, 0.72f), (32f, 0.65f), (46f, 0.62f), (64f, 0.62f), (76f, 0.54f), (88f, 0.43f), (97f, 0.36f), (117f, 0.33f),
        (151.4f, 0.31f), (170.5f, 0.095f), (DsrP2KingThordanParts.Ends, 0.01f),
    ];

    private void ShowHisHealth()
    {
        if (state.StartsWith != DsrP2KingThordanPart.Pull) world.Events.Add(0f, () => Warps.OnceThere(world, thordan, ShowHisHealthNow));
        for (var at = HisHealth[0].At; at < DsrP2KingThordanParts.Ends; at += HealthEvery) clock.Add(at, ShowHisHealthNow);
        clock.Add(151.36f, () => Warps.OnceThere(world, thordan, ShowHisHealthNow));
    }

    private void ShowHisHealthNow() => DsrHealth.Show(world, thordan, HisShare(clock.Now));

    internal static float HisShare(float at)
    {
        var next = HisHealth.TakeWhile(point => point.At <= at).Count();
        if (next == 0) return HisHealth[0].Share;
        if (next == HisHealth.Count) return HisHealth[^1].Share;
        var (from, to) = (HisHealth[next - 1], HisHealth[next]);
        return from.Share + (to.Share - from.Share) * (at - from.At) / (to.At - from.At);
    }
}
