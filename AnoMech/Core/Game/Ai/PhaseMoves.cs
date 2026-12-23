using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Ai;

// A strat's moves written on its phase's clock (PhaseClock), for a run that can start mid-phase (Start from). A move
// before the run's start isn't played, but where it would have sent each seat is kept, so StartSpots can put every seat
// where its last move before the start left it. Times are the phase's whether the call comes as the run starts or from
// a callback later; AiManager's own calls count from now.
public sealed class PhaseMoves(AiManager ai, PhaseClock clock)
{
    private const float DefaultJitter = 0.3f;

    private readonly List<(float At, Func<Vector2?[]> Spots)> before = [];

    public void Move(float time, Func<IAiMove> positions, float jitter = DefaultJitter, float? arrivalTime = null, bool sprint = false,
        float? facing = null, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (!clock.Plays(time))
        {
            Before(time, positions);
            return;
        }
        var now = clock.Now;
        ai.Move(time - now, positions, jitter, arrivalTime - now, sprint, facing, file, line);
    }

    // Spots a strat sends seats to some other way (a placement, a walk), kept as a move's would be when they fall
    // before the start.
    public void Before(float time, Func<IAiMove> positions)
    {
        if (!clock.Plays(time)) before.Add((time, () => Slots(positions())));
    }

    public void Provoke(float time, PartyRole role, Func<SimEnemy?> enemy, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (clock.Plays(time)) ai.Provoke(time - clock.Now, role, enemy, file, line);
    }

    public void Kbi(float time, IReadOnlyCollection<PartyRole>? roles = null, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (clock.Plays(time)) ai.Kbi(time - clock.Now, roles, file, line);
    }

    public void Automarker(float time, Func<Dictionary<PartyRole, Sign>> mapping, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (clock.Plays(time)) ai.Automarker(time - clock.Now, mapping, file, line);
    }

    // Where each seat stands as the run starts: its last spot before the start.
    public Vector2?[] StartSpots() => LastSpots.Before(clock.StartsAt, before);

    // A later start: every seat, the player's too, on its own, facing the middle.
    public void PutEveryoneOnTheirStartSpots(SimWorld world)
    {
        var spots = StartSpots();
        for (var seat = 0; seat < spots.Length; seat++)
        {
            if (world.Party.Get(seat) is not { } member || spots[seat] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }

    private static Vector2?[] Slots(IAiMove move) => Enumerable.Range(0, 8).Select(slot => move[slot]).ToArray();
}
