using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;

namespace AnoMech.Scenarios.EmptyRoom;

// Shapes every room shows alike, borrowed from Zeless Gah's fight for the omens they draw.
public static class EmptyRoomActions
{
    public static readonly EnemyAction Circle = new(30399)
    {
        Effects = [Damage()],
    };

    public static readonly EnemyAction Cone = new(30397)
    {
        Area = new() { Size = MathF.PI / 12f },
        Effects = [Damage()],
    };

    public static readonly EnemyAction Shove = new(30405)
    {
        Effects = [Damage(), Push(distance: 5f, speed: 15f)],
    };
}
