using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Core.Game;

// Whether the arena of a stay is there to be played in. The zone takes packets right after the zone-in, the client has its
// models up seconds later on a slow disk, and what a run does to an arena still loading is lost: a floor it raises stays away.
public sealed class ArenaLoad
{
    // The party is seated as the zone takes packets; its doppels are standing by then.
    private const float SeatedSeconds = 2f;
    private const float LoadedSeconds = 1f;
    // Past this the client's word is taken as missed: a zone that never gives it can still be played.
    internal const float PatienceSeconds = 30f;

    private float takingPackets;
    private float loaded;
    private bool wordMissed;

    // The client has the zone's models up.
    public bool IsLoaded => wordMissed || Natives.Zone.HasLoaded;

    // A run can start.
    public bool IsUp { get; private set; }

    internal void Tick(float deltaSeconds, bool takesPackets)
    {
        if (IsUp || !takesPackets) return;
        takingPackets += deltaSeconds;
        if (!IsLoaded && takingPackets >= PatienceSeconds)
        {
            wordMissed = true;
            DiagnosticLog.Warn($"[ArenaLoad] The client never said the arena had loaded in {PatienceSeconds:F0}s; going on without its word.");
        }
        if (IsLoaded)
        {
            if (loaded == 0f && !wordMissed) DiagnosticLog.Info($"[ArenaLoad] The arena was loaded {takingPackets:F1}s after the zone took packets.");
            loaded += deltaSeconds;
        }
        IsUp = takingPackets >= SeatedSeconds && loaded >= LoadedSeconds;
    }
}
