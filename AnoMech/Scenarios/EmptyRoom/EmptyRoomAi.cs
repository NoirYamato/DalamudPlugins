using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.EmptyRoom;

public sealed class EmptyRoomAi : IScenarioAi<EmptyRoomScenario>
{
    public string Name => "Stand clear";

    public void Run(EmptyRoomScenario state, SimWorld world)
    {
        var ai = new AiManager(world);
        ai.Move(1f, ClearOfEverything);
        ai.Move(34f, ClearOfEverything);
    }

    private static IAiMove ClearOfEverything() => AiMove.Light(
        tank: new Vector2(7f, -4f),
        healer: new Vector2(4f, 7f),
        melee: new Vector2(6f, 2f),
        ranged: new Vector2(-3f, 8f));
}
