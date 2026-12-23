using System;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;

namespace AnoMech.Scenarios.Dsr;

// A phase's track that comes in at `From` on the phase's clock, after the phase has begun.
public readonly record struct DsrMusic(ushort Track, float From)
{
    // How far into the track a run starting at `startsAt` begins.
    public float SecondsIn(float startsAt) => MathF.Max(0f, startsAt - From);

    // For a run that starts before the track: `before` as it starts, then the track.
    public void Play(SimWorld world, float startsAt, ushort before = BgmId.Silence)
    {
        if (startsAt >= From) return;
        var track = Track;
        world.Events.Add(0f, () => world.SwitchBgm(before));
        world.Events.Add(From - startsAt, () => world.SwitchBgm(track));
    }
}
