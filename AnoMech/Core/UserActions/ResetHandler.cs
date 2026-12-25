using System;
using AnoMech.Core.Native.Implementations;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions;

// What the server resets for a fresh pull: every recast cleared, as it does at zone-in, and the
// job gauge emptied, then seeded from JobActions.StartingResources. The animation lock too: a limit
// break's is long enough to outlast the run it was pressed in.
internal sealed class ResetHandler : IUserActionHandler
{
    private readonly Random rng = new();

    public bool RunsWhenDisabled => true;

    public void OnScenarioStart()
    {
        RecastTimes.ClearAll();
        ClearAnimationLock();
        ClearGauge();
        if (Plugin.Game?.Player is { } player) JobActions.ApplyStartingResources(player, rng);
    }

    private static unsafe void ClearAnimationLock()
    {
        var am = ActionManager.Instance();
        if (am != null) am->AnimationLock = 0f;
    }

    // Its own scope: the seed opens gauge edits of its own.
    private static void ClearGauge()
    {
        using var edit = JobGaugeEdit.Begin();
        edit.Clear();
    }
}
