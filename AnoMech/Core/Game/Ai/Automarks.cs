using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Ai;

// The signs a raid's automarker plays: up one at a time once the debuffs they read have landed, in the order the strat
// hands them, and off together once those debuffs are gone. One for each strat's run.
public sealed class Automarks(SimWorld world)
{
    private const float FirstWithin = 0.35f;
    private const float NextAfterAtLeast = 0.1f;
    private const float NextWithin = 0.35f;

    private readonly Dictionary<Sign, PartyRole> up = [];

    public void GoUp(float time, Func<IReadOnlyList<(PartyRole Seat, Sign Sign)>> inOrder, float firstWithin = FirstWithin,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        world.Events.Add(time, () =>
        {
            var signs = inOrder();
            if (signs.Count == 0) return;
            DiagnosticLog.Info($"[Automarks] up@{time:F1}: [{string.Join(", ", signs.Select(s => $"{s.Seat}={s.Sign}"))}].");
            // A stream of its own, so that signs never move what else the run rolls.
            var rng = world.Stream("automarks");
            var delay = firstWithin * rng.NextSingle();
            foreach (var (seat, sign) in signs)
            {
                world.Events.Add(delay, () => Put(sign, seat), file, line);
                delay += NextAfterAtLeast + (NextWithin - NextAfterAtLeast) * rng.NextSingle();
            }
        }, file, line);
    }

    public void ComeOff(float time, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        world.Events.Add(time, () =>
        {
            up.Clear();
            world.Party.ClearMarks();
        }, file, line);
    }

    // The client keeps who carries each sign, not which sign each member carries, so a member given another sign would
    // carry both.
    private void Put(Sign sign, PartyRole seat)
    {
        if (world.Party.Get(seat) is not { } member || !member.IsAlive()) return;
        foreach (var (held, _) in up.Where(s => s.Value == seat && s.Key != sign).ToList())
        {
            up.Remove(held);
            world.Party.ClearMark(held);
        }
        up[sign] = seat;
        world.Party.Mark(sign, member);
    }
}
