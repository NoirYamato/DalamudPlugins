using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

// One Ring a Ring o' Explosions: a bomb in the middle and five round it, linked in two threes, of which the three `Lit` go off.
public sealed record AaiBombs(IReadOnlyList<int> Lit)
{
    // The only one of the three that shows it. The links tell the other two.
    public int Glows { get; init; } = Lit[0];

    public const int Middle = 0, North = 1;
    public const int Outer = 5;

    private static readonly IReadOnlyList<int> All = Enumerable.Range(0, Outer + 1).ToList();

    public static IReadOnlyList<AaiBombs> Every { get; } =
        (from one in All from two in All from three in All where one < two && two < three select new AaiBombs([one, two, three])).ToList();

    public IReadOnlyList<int> Unlit { get; } = All.Except(Lit).ToList();

    public bool Holds(int bomb) => Lit.Contains(bomb);

    // `bomb` 0 stands in the middle and the others from the north on; the ring turns clockwise, a bomb's place a step.
    public static Vector2 Spot(int bomb, int steps = 0) => bomb == Middle ? Vector2.Zero : Geometry.At(72f * (bomb - North + steps), Geometry.BombsStandOut);

    public IReadOnlyList<Vector2> LitSpots(int steps = 0) => Lit.Select(bomb => Spot(bomb, steps)).ToList();

    // Whether the two of the ring that go off stand beside each other.
    public bool OuterTwoAreNeighbours => Lit.Where(bomb => bomb != Middle).ToList() is [var one, var other] && (other - one) is 1 or Outer - 1;
}
