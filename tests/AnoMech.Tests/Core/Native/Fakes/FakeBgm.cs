using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Tests;

internal sealed class FakeBgm(SimTimeline timeline) : IBgm
{
    public void Play(ushort bgmId, float secondsIn = 0f)
        => timeline.Add("bgm", id: bgmId.ToString(), name: "BGM", detail: $"seconds_in={SimTimeline.F(secondsIn)}");
    public void Switch(ushort bgmId, float secondsIn = 0f)
        => timeline.Add("bgm", id: bgmId.ToString(), name: "BGM", detail: secondsIn > 0f ? $"switch seconds_in={SimTimeline.F(secondsIn)}" : "switch");
    public void Sync(float secondsIn) { }
    public void Reset() { }
    public void Tick(float deltaSeconds) { }
    public void LogPosition(string label) { }

    public void Dispose() { }
}
