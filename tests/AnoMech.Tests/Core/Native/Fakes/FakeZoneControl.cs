using System.Numerics;
using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Tests;

// Starts in the inn; Enter puts the player at the spawn and the zone takes packets at once, its arena loaded LoadFrames
// frames later; Revert puts them back.
internal sealed class FakeZoneControl(FakeCharacter player, SimTimeline timeline) : IZoneControl
{
    private Vector3 innPosition;
    private float innRotation;

    public bool IsActive { get; private set; }

    // Frames the client takes to load a zone, and how many of them the one on now has left.
    public int LoadFrames { get; set; }
    private int loadFramesLeft;

    public bool IsReady(bool mapEffects) => IsActive && TakesPackets;

    // Off: the zone never gets as far as taking packets.
    public bool TakesPackets { get; set; } = true;

    public bool HasLoaded => IsActive && loadFramesLeft == 0;

    public void Frame()
    {
        if (IsActive && loadFramesLeft > 0) loadFramesLeft--;
    }

    public bool IsInInn() => !IsActive;

    // What the start gate says in the inn: why not, and whether that settles by itself.
    public (string? Blocked, bool Settles) StartGate { get; set; }

    public string? StartBlockedReason(out string? settling)
    {
        settling = StartGate.Settles ? StartGate.Blocked : null;
        return StartGate.Blocked;
    }

    public void EndSpeedBuffs() { }

    public bool Enter(uint territoryId, Vector3 playerSpawn)
    {
        innPosition = player.Position;
        innRotation = player.Rotation;
        player.Position = playerSpawn;
        IsActive = true;
        loadFramesLeft = LoadFrames;
        return true;
    }

    public void Revert()
    {
        if (!IsActive) return;
        player.Position = innPosition;
        player.Rotation = innRotation;
        IsActive = false;
    }

    public void ApplyWeather(byte weatherId) => timeline.Add("weather", id: weatherId.ToString(), name: "Weather", detail: "apply");
    public void SetWeather(byte weatherId, float transition = 0.5f)
        => timeline.Add("weather", id: weatherId.ToString(), name: "Weather", detail: $"transition={SimTimeline.F(transition, "F1")}");
    public void TickWeather() { }
    public void TickGuard() { }
    public bool InjectIncomingPacket(uint sourceEntityId, ushort opcode, ReadOnlySpan<byte> body, string what) => false;
    public void HoldSendFirewall(bool hold) { }
    public uint MaxActionEffectCounter => 0;

    public void Dispose() { }
}
