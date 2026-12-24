using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Amr.Moko.AmrMokoConstants;

namespace AnoMech.Scenarios.Amr.Moko;

public abstract partial class AmrMokoPartyFinderAi
{
    private const float WalksFrom = 213.9f, WalksUntil = 236f, AStepTakes = 0.25f;
    private const int StepsOut = 14;
    private const float LikesRoomOf = 1.5f;

    private static readonly float[] LinesGoOffAt = [220.88f, 223.91f, 226.85f, 229.92f];
    private static readonly float[] WavesAfter = [1.43f, 3.47f, 5.48f, 7.49f, 9.49f];

    private void Upwell()
    {
        IReadOnlyList<Vector2>? path = null;
        for (var step = 0; step <= (int)((WalksUntil - WalksFrom) / AStepTakes); step++)
        {
            var next = step;
            clock.Add(WalksFrom + step * AStepTakes, () => looks.Send(Together((path ??= BetweenTheWaves())[next])));
        }
    }

    private readonly record struct Wells(float At, AmrLine Line, float From, float To)
    {
        public float Room(Vector2 spot)
        {
            var line = Line.Along();
            var way = new Vector2(MathF.Sin(line.Rotation), MathF.Cos(line.Rotation));
            var from = spot - line.Position.Flat();
            var apart = MathF.Abs(from.X * way.Y - from.Y * way.X);
            return MathF.Max(From - apart, apart - To);
        }
    }

    private List<Wells> EveryWave()
    {
        var wells = new List<Wells>();
        for (var i = 0; i < state.Upwells.Count; i++)
        {
            wells.Add(new Wells(LinesGoOffAt[i] - 0.3f, state.Upwells[i], float.NegativeInfinity, Geometry.LineIsWide / 2f));
            for (var wave = 0; wave < WavesAfter.Length; wave++)
                wells.Add(new Wells(LinesGoOffAt[i] + WavesAfter[wave], state.Upwells[i], (wave + 1) * Geometry.WaveIsWide, (wave + 2) * Geometry.WaveIsWide));
        }
        return wells;
    }

    private List<Vector2> BetweenTheWaves()
    {
        var wells = EveryWave();
        var spots = Enumerable.Range(-StepsOut, 2 * StepsOut + 1).SelectMany(x => Enumerable.Range(-StepsOut, 2 * StepsOut + 1).Select(z => new Vector2(x, z))).ToList();
        var index = spots.Select((spot, at) => (spot, at)).ToDictionary(one => one.spot, one => one.at);
        var steps = (int)((WalksUntil - WalksFrom) / AStepTakes) + 1;
        var ends = Him + BehindTheBlade(AmrMokoPlaces.North, state.Triples[2][0].Blade) * UnderHim;
        Vector2[] strides = [Vector2.Zero, new(1f, 0f), new(-1f, 0f), new(0f, 1f), new(0f, -1f), new(1f, 1f), new(1f, -1f), new(-1f, 1f), new(-1f, -1f)];

        var cost = spots.Select(spot => Vector2.Distance(spot, ends) * 0.2f).ToArray();
        var follow = new int[steps][];
        for (var step = steps - 1; step >= 0; step--)
        {
            var from = WalksFrom + step * AStepTakes;
            var due = wells.Where(well => well.At >= from - AStepTakes * 1.5f && well.At < from + AStepTakes * 1.5f).ToList();
            var here = spots.Select(spot => spot.Length() * 0.004f + due.Sum(well => MathF.Max(0f, LikesRoomOf - well.Room(spot)) * (well.Room(spot) < 0.4f ? 1000f : 1f))).ToArray();
            var before = new float[spots.Count];
            follow[step] = new int[spots.Count];
            for (var at = 0; at < spots.Count; at++)
            {
                before[at] = float.PositiveInfinity;
                foreach (var stride in strides)
                {
                    if (!index.TryGetValue(spots[at] + stride, out var next)) continue;
                    var all = here[at] + stride.Length() * 0.05f + cost[next];
                    if (all < before[at]) (before[at], follow[step][at]) = (all, next);
                }
            }
            cost = before;
        }

        var starts = Enumerable.Range(0, spots.Count).MinBy(at => cost[at]);
        var path = new List<Vector2>();
        for (var step = 0; step < steps; step++)
        {
            path.Add(spots[starts]);
            starts = follow[step][starts];
        }
        return path;
    }
}
