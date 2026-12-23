using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Core.UserActions;

// Who the player's own press went at.
internal static class PressTarget
{
    // The client's stand-in for "the current target". UNVERIFIED that a press is reported with it rather than with its
    // target's own id.
    private const uint CurrentTarget = 0xE0000000;

    public static ulong Of(PlayerAction action)
        => (uint)action.TargetId == CurrentTarget ? Plugin.TargetManager?.Target?.GameObjectId ?? 0ul : action.TargetId;
}
