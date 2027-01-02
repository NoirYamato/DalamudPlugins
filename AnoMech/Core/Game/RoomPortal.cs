using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Core.Game;

// The way on from a boss room, a whirl on the floor that plays from the moment its level object is there. The duty's server
// keeps it shut until the boss is dead, and no map effect reaches it; a client that loads the room by itself has to switch
// it off. Watched for the whole stay: the object can come after the zone is up, and nothing here says it stays off.
internal sealed class RoomPortal(uint? layoutId)
{
    private bool shut;
    private bool cameBack;
    private bool missed;

    // A frame of the stay. arenaIsUp: a run can start, so the object has had its time to load.
    public void Tick(bool arenaIsUp)
    {
        if (layoutId is not { } portal) return;
        switch (Natives.Layout.IsShown(portal))
        {
            case true:
                Natives.Layout.Hide(portal);
                if (!shut) DiagnosticLog.Info($"[RoomPortal] Shut the portal {portal}.");
                else if (!cameBack) DiagnosticLog.Warn($"[RoomPortal] The portal {portal} came back; shutting it each time from now on.");
                cameBack = shut;
                shut = true;
                break;
            case null when arenaIsUp && !shut && !missed:
                missed = true;
                DiagnosticLog.Warn($"[RoomPortal] The room has no portal {portal} to shut; if one shows on its floor, its id has changed.");
                break;
        }
    }
}
