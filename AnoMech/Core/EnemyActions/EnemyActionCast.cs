using System;
using System.Collections.Generic;

namespace AnoMech.Core.EnemyActions;

// One cast in flight, for EnemyActionHandler to tell whether a CancelCast reached it before its
// resolve and release.
internal sealed class EnemyActionCast
{
    public bool IsCancelled { get; private set; }

    // Its resolve and its release, while still to come.
    public List<Action> Steps { get; } = [];

    internal void Cancelled() => IsCancelled = true;
}
