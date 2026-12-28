using AnoMech.Core.Native.Implementations.Pointers;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.Native.Implementations;

// The local player's recast groups, set the way the server does: its full recast-times packet.
internal static unsafe class RecastTimes
{
    // What the server sends at zone-in: every group 0 / 0.
    public static void ClearAll()
    {
        if (Plugin.ObjectTable.LocalPlayer is not { } player) return;
        var packet = new UpdateRecastTimesPacket();
        PacketDispatcherPointers.HandleUpdateRecastTimesPacket(player.EntityId, &packet);
    }

    // Ready, 0 / 0 as the server sends it. A total left behind reads as no charges on an action that has them: a press of
    // it queues, never runs and holds up every press after it.
    public static void Finish(RecastDetail* recast)
    {
        recast->IsActive = false;
        recast->Elapsed = 0f;
        recast->Total = 0f;
    }
}
