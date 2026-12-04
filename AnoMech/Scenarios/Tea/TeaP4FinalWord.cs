using System.Runtime.CompilerServices;
using AnoMech.Core.SimObjects;
using Actions = AnoMech.Scenarios.Tea.TeaP4Actions;

namespace AnoMech.Scenarios.Tea;

// The Final Word part's casts on Perfect Alexander, and its pieces.
public sealed partial class TeaP4PerfectAlexander
{
    public TeaP4Ordained Ordained { get; }

    // His bar that shows which order comes: it does nothing itself, and its resolve is the caller's to schedule.
    public void OrdainedMotionOrStillness(float at, TeaP4Order order, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => At(at, () =>
        {
            if (Played && Alexander.Enemy is { } alexander && alexander.IsAlive())
                alexander.Cast(order == TeaP4Order.Motion ? Actions.OrdainedMotion : Actions.OrdainedStillness);
        }, file, line);
}
