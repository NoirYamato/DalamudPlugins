using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top;

// Quickening Dynamis as a P5 piece opens on it: a piece played alone puts on what the fight so far left, one played on
// from the piece before keeps what that piece gave.
internal static class TopDynamis
{
    public static void AtLeast(SimCharacter member, int stacks)
    {
        var current = member.FindStatus(StatusId.QuickeningDynamis)?.Stacks ?? 0;
        if (current < stacks) member.AddStatus(StatusId.QuickeningDynamis, statusParam: (ushort)(stacks - current));
    }

    public static int Of(SimCharacter member) => member.FindStatus(StatusId.QuickeningDynamis)?.Stacks ?? 0;
}
