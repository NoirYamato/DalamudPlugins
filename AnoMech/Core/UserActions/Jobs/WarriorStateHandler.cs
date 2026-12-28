using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions.Jobs;

// Warrior's Burgeoning Fury: a stack for each Fell Cleave or Decimate under Inner Release, and the third turns into Wrathful,
// which opens Primal Wrath. Runs before JobActionHandler, which spends the Inner Release it asks for.
internal sealed class WarriorStateHandler : IUserActionHandler
{
    private const uint FellCleave = 3549, Decimate = 3550, PrimalWrath = 36924;
    private const ushort InnerRelease = 1177, BurgeoningFury = 3833, Wrathful = 3901;
    private const int FuryStacks = 3;
    private const float FurySeconds = 30f, WrathfulSeconds = 30f;

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action || actionId is not (FellCleave or Decimate)) return;
        if (PlayerJob.Current != JobId.Warrior || Plugin.Game?.Player is not { } player) return;
        if (!player.HasStatus(InnerRelease) || !ActionLevel.PlayerHas(PrimalWrath)) return;

        if (player.FindStatus(BurgeoningFury)?.Stacks == FuryStacks - 1)
        {
            player.RemoveStatus(BurgeoningFury);
            player.AddStatus(Wrathful, WrathfulSeconds);
        }
        else player.AddStatus(BurgeoningFury, FurySeconds);
    }
}
