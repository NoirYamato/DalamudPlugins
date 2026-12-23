using System.Collections.Generic;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// King Thordan back in the middle: Ancient Quaga, his last auto-attack, Heavenly Heel on one tank and three Mights for the
// other.
public sealed partial class DsrP2KingThordanScenario
{
    // When the slashing resistance Heavenly Heel takes is back.
    private const float SlashedUntil = 96.05f;

    // Where the towers find those who are still on the field: each paladin where his bash left him, by the far tank.
    private IEnumerable<(DsrActor Knight, Placement At)> PlacesAfterTheBash()
    {
        yield return (DsrKnights.Hermenost, AtFacingTheMiddle(state.HermenostAt, P2Geometry.LeapOut));
        foreach (var (knight, from) in new[] { (DsrKnights.Adelphel, state.AdelphelAt), (DsrKnights.Janlenoux, state.JanlenouxAt) })
        {
            var holder = At(state.LandsAt - 17f * float.Sign(Turn(state.LandsAt, from)), 20.2f);
            yield return (knight, new Placement(BashLands(At(from, P2Geometry.PaladinsOut), holder), 0f).Face(holder));
        }
    }

    private void QuagaAndHeel()
    {
        clock.Add(63.92f, () =>
        {
            if (thordan is null) return;
            keepsHisFacing = true;
            thordan.SetTargetable(true);
            thordan.SetVisibleInEnemyList(true);
            thordan.SetTarget(MainTank, follow: false, ThordanRunsAt);
        });
        clock.Add(64.01f, () => thordan?.Cast(DsrP2Actions.AncientQuaga));
        clock.Add(64.56f, () => Leaves(DsrKnights.Hermenost));
        clock.Add(66.05f, () =>
        {
            Leaves(DsrKnights.Adelphel);
            Leaves(DsrKnights.Janlenoux);
        });
        clock.Add(73.2f, () =>
        {
            keepsHisFacing = false;
            Follow(thordan?.Target);
        });
        Swing(74.13f);
        clock.Add(76.19f, () =>
        {
            if (thordan is { Targetable: true, Target: { } target } && target.IsAlive()) thordan.Cast(DsrP2Actions.HeavenlyHeel, target);
        });
        Might(83.29f);
        Might(84.97f);
        Might(86.62f);
    }
}
