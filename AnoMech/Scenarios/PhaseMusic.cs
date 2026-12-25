using System;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios;

// A phase's track that comes in at `From` on the phase's clock, after the phase has begun, and is heard `HeardAfter` later.
public readonly record struct PhaseMusic(ushort Track, float From, float HeardAfter = 0f)
{
    public const ushort Silence = 1;

    // What the client takes to bring a track up once the fight has changed to it.
    public const float ClientsDelay = 1.45f;

    // How far into the track a run starting at `startsAt` begins.
    public float SecondsIn(float startsAt) => MathF.Max(0f, startsAt - From - HeardAfter);

    // For a run that starts before the track: `before` as it starts, that far into it, then the track.
    public void Play(SimWorld world, float startsAt, ushort before = Silence, float beforeSecondsIn = 0f)
    {
        if (startsAt >= From) return;
        var track = Track;
        world.Events.Add(0f, () => world.SwitchBgm(before, beforeSecondsIn));
        world.Events.Add(From - startsAt, () => world.SwitchBgm(track));
    }
}
