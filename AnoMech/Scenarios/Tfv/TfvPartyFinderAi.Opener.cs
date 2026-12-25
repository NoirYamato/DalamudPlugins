using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tfv;

public sealed partial class TfvPartyFinderAi
{
    private static readonly IReadOnlyDictionary<PartyRole, Vector2> TowerOf = new Dictionary<PartyRole, Vector2>
        { [T] = TfvTowers.NorthWest, [M] = TfvTowers.NorthEast, [H] = TfvTowers.SouthEast, [R] = TfvTowers.SouthWest };

    private void Opener()
    {
        EveryoneKeeps(-1f, TfvScenario.OwnColour);
        walker.Go(-1f, Spots(tank: new(0f, -2.4f), healer: new(1.3f, 0.8f), melee: new(-1.3f, 0f), ranged: new(0f, 2f)));

        EveryoneKeeps(27.6f, _ => TfvColour.Light);
        EveryoneTakes(_ => TfvPuddle.LightMiddle, 27.6f, 33.4f);
        WaitsInTheMiddle(27.6f);
        FirstBounds(bar: 30.02f);
        walker.Go(42.15f, role => Swapped(role, TowerOf, WhereTheHumanIs, within: 4.5f));

        var safe = state.Blazes[0].Safe;
        walker.Go(46.3f, Together(safe));
        Combo(0, bar: 56.98f, from: 60.78f, safe);

        EveryoneKeeps(67.25f, TfvScenario.OwnColour);
        EveryoneTakes(OwnPoolInTheMiddle, 67.25f, 73.8f);
        walker.Go(67.25f, Together(new(0f, -0.6f)));
        walker.Go(74.15f, role => ChainSpot(role, 0));
        SharesTheLash(0, mark: 82.80f, window: 0, from: 79.6f);
        walker.Go(93.4f, Spots(tank: new(-3f, -4.4f), healer: new(0.6f, 0.6f), melee: new(-4.6f, 1.4f), ranged: new(-8f, -0.6f)));
    }

    private void FirstBounds(float bar)
    {
        var roll = state.Bounds[0];
        var rings = 36.95f + TfvRings.GoOffAfter;
        if (roll.GetOut)
        {
            walker.Go(bar + FreeToWalkAfter, role => ExitOf(roll, bar, role, Northern, Western) * InsideTheGap + Beside(role) * 0.7f);
            walker.Go(bar + OutThroughTheGapAfter, role => ExitOf(roll, bar, role, Northern, Western) * PastTheGap + Beside(role) * 0.7f);
        }
        else
            walker.Go(bar + FreeToWalkAfter, role => (Western(role) != GoesTheOtherWay(WestOrEast) ? -Vector2.UnitX : Vector2.UnitX) * 2f + Beside(role));
        walker.Go(rings - 1.2f, BesideTheHumansRing);

        static bool Northern(PartyRole role) => role is T or M;
        static bool Western(PartyRole role) => role is T or R;
        static Vector2 WestOrEast(PartyRole role) => Western(role) ? -Vector2.UnitX : Vector2.UnitX;
        Vector2? BesideTheHumansRing(PartyRole role)
        {
            if (Human is not { } human || WhereTheHumanIs is not { } at || PartnerIn(roll, human) != role) return null;
            if (roll.GetOut && at.Length() < 9f || !roll.GetOut && at.Length() > 5f) return null;
            return at + Beside(role);
        }
    }

    private static PartyRole PartnerIn(TfvBoundsRoll roll, PartyRole role)
    {
        var northAndSouth = roll.GetOut && System.MathF.Abs(roll.LastGaps[0].Y) > 0.5f;
        return northAndSouth
            ? role switch { T => M, M => T, H => R, _ => H }
            : role switch { T => R, R => T, H => M, _ => H };
    }
}
