using System;
using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Core.Game;

// A Start held back while something settles (IZoneControl.StartBlockedReason's `settling`).
// Once nothing is settling the held start runs through the caller's own path, whose checks
// report anything else still in the way.
public sealed class SettleWait(TimeProvider? time = null)
{
    private readonly TimeProvider time = time ?? TimeProvider.System;
    private Action? start;
    private double patience;
    private long? refusedSince;

    public string? WaitingOn { get; private set; }

    // `patience`: how many seconds it also waits out a state that refuses a start and doesn't settle, a jump or a cast.
    public void Hold(string settling, Action start, double patience = 0)
    {
        this.start = start;
        this.patience = patience;
        refusedSince = null;
        WaitingOn = settling;
    }

    public void Cancel()
    {
        start = null;
        WaitingOn = null;
    }

    // True when WaitingOn changed.
    public bool Tick()
    {
        if (start is not { } pending) return false;
        Natives.Zone.EndSpeedBuffs();
        var refused = Natives.Zone.StartBlockedReason(out var settling) != null;
        if (refused && settling != null)
        {
            refusedSince = null;
            if (settling == WaitingOn) return false;
            WaitingOn = settling;
            return true;
        }
        if (refused && time.GetElapsedTime(refusedSince ??= time.GetTimestamp()).TotalSeconds < patience) return false;
        Cancel();
        pending();
        return true;
    }
}
