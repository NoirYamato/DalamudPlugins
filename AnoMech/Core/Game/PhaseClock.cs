using System;
using System.Runtime.CompilerServices;

namespace AnoMech.Core.Game;

// A phase's timeline written on the phase's own clock and played from a later point of it, as a scenario's Start from
// asks: a time on the phase's clock comes that much less into the run, and what falls before the run's start is not
// played, nor what falls at `endsAt` or after. Started at zero it plays the timeline as written.
public sealed class PhaseClock(EventScheduler events, float startsAt = 0f, float endsAt = float.PositiveInfinity)
{
    public float StartsAt => startsAt;

    // Where the phase's clock stands now.
    public float Now => events.Elapsed + startsAt;

    public bool Plays(float time) => time >= startsAt && time < endsAt;

    // When `time` on the phase's clock comes on the run's.
    public float RunTime(float time) => time - startsAt;

    // Schedules `action` at `time` on the phase's clock, unless that falls outside the run.
    public void Add(float time, Action action, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (Plays(time)) events.Add(time - Now, action, file, line);
    }

    // What stays from `time` on: at once in a run that starts later.
    public void Since(float time, Action action, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (time < endsAt) events.Add(MathF.Max(time, startsAt) - Now, action, file, line);
    }

    // `action` again and again from one time to the other, `every` seconds apart.
    public void Every(float every, float from, float until, Action action, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        for (var at = from; at <= until; at += every) Add(at, action, file, line);
    }
}
