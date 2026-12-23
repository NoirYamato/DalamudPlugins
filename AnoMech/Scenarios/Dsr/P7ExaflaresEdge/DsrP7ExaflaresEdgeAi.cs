using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

public sealed class DsrP7ExaflaresEdgeAi : IScenarioAi<DsrP7ExaflaresEdgeState>
{
    public string Name => "In or out beside the safe exaflare, then into it";

    private const float StackSpread = 0.3f;
    private const float Jitter = 0.05f;
    private const float OutOfFlamesRadius = 10f;

    public void Run(DsrP7ExaflaresEdgeState state, SimWorld world)
    {
        var ai = new AiManager(world);
        var safeStart = state.SafeExaflare.Start.Position;

        ai.Move(0.5f, () => AiMove.Stack(state.FlamesOfAscalon ? OutOfFlamesBesideSafeExaflare(safeStart) : Vector2.Zero, StackSpread), jitter: Jitter);
        ai.Move(9.15f, () => AiMove.Stack(safeStart.Flat(), StackSpread), jitter: Jitter, arrivalTime: 10.87f);
    }

    private static Vector2 OutOfFlamesBesideSafeExaflare(Vector3 safeStart)
    {
        var gap = new Direction(MathF.PI / 3f).Apply(Vector3.Normalize(safeStart) * OutOfFlamesRadius);
        return gap.Flat();
    }
}
