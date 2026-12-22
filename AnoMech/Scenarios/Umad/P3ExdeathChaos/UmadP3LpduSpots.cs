using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Umad.P3BlackHole;
using static AnoMech.Scenarios.Umad.UmadBots;

namespace AnoMech.Scenarios.Umad.P3ExdeathChaos;

// Where LPDU's plan for the phase puts a seat, given where the bosses are: what its two halves share.
internal static class UmadP3LpduSpots
{
    // How far from its middle each boss lets its target get before it walks after them.
    public const float ChaosReach = 6.5f;
    public const float ExdeathReach = 4.3f;

    private const float LeadsBy = 2.6f;

    // Past Thunder III's circle around whoever takes it, with room for the tank who waits.
    private const float ClearOfThunder = 11f;
    private const float WaitsForThunder = 9f;
    private const float HitTaken = 0.15f;

    // Off the edges of both pairs of Implosion's cones, leaning out of whichever goes next.
    private const float ConeLean = 0.19f;

    // Where a tank stands to have `boss` at `place`: ahead of it across the place, still in reach of its swings, until it is
    // there, then at `rest`, as far as its reach lets them.
    public static Vector2 Holds(Vector2 boss, Vector2 place, float reach, Vector2 rest, float slack = 0.8f)
    {
        var off = place - boss;
        if (off.Length() > slack) return boss + Vector2.Normalize(off) * (reach - 0.1f + MathF.Min(off.Length(), LeadsBy));
        var from = rest - boss;
        return from.Length() <= reach - 0.3f ? rest : boss + Vector2.Normalize(from) * (reach - 0.3f);
    }

    // Two hits, each on whoever is closest to Exdeath: whoever takes one stands on his `outer` side and everyone else across.
    public static Vector2 Thunder(PartyRole seat, UmadP3Thunder plan, bool secondHit, Vector2 exdeath, Vector2 outer)
    {
        if (seat == (secondHit ? plan.Second : plan.First)) return exdeath + outer * 1.5f;
        if (seat.IsTank()) return exdeath - outer * WaitsForThunder + new Vector2(-outer.Y, outer.X) * 2.5f;
        return exdeath - outer * ClearOfThunder + Shoulder(seat) * 4f;
    }

    public static bool SecondHit(float now, float firstHitAt) => now > firstHitAt + HitTaken;

    // The diagonal of Chaos's cones nearest `towards`, `out` from him.
    public static Vector2 BetweenTheCones(Vector2 chaos, float facing, bool frontFirst, int wave, Vector2 towards, float outBy)
    {
        var firstAxis = facing + (frontFirst ? 0f : MathF.PI / 2f);
        var wanted = MathF.Atan2(towards.X - chaos.X, towards.Y - chaos.Y);
        var quarter = MathF.Round((wanted - firstAxis - MathF.PI / 4f) / (MathF.PI / 2f));
        var diagonal = firstAxis + MathF.PI / 4f + quarter * MathF.PI / 2f;
        var leansOut = (((int)quarter % 2 + 2) % 2 == 0) == (wave == 0);
        return chaos + Bearing(diagonal + (leansOut ? ConeLean : -ConeLean)) * outBy;
    }

    // A rotation as the floor sees it: zero is south, a quarter turn east.
    public static Vector2 Bearing(float rotation) => new(MathF.Sin(rotation), MathF.Cos(rotation));

    public static float DistanceToBeam(Vector2 from, Vector2 through, Vector2 at)
    {
        var along = Vector2.Normalize(through - from);
        var offset = at - from;
        var ahead = Vector2.Dot(offset, along);
        return ahead <= 0f ? offset.Length() : (offset - along * ahead).Length();
    }

    // Who carries which hole's tether, once each of a set's lines has begun with someone of its own. A tether starts on
    // anyone, and whoever has one can't take another, so carriers who start on each other's keep them.
    public static int[] KeepWhatTheyStartWith(IReadOnlyList<int> tetherOfLine, IReadOnlyList<int?> heldByLine)
    {
        var settled = tetherOfLine.ToArray();
        for (var line = 0; line < settled.Length; line++)
        {
            var round = new List<int> { line };
            while (heldByLine[round[^1]] is { } held && Array.IndexOf(settled, held) is var next and >= 0 && next != round[^1])
            {
                if (next == line)
                {
                    foreach (var one in round) settled[one] = heldByLine[one]!.Value;
                    return settled;
                }
                if (round.Contains(next)) break;
                round.Add(next);
            }
        }
        return settled;
    }
}
