using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// Strength of the Ward's first half: three dives leave one line clear, Ser Guerrique's rings roll out from one cardinal,
// Lightning Storm strikes everyone and a second Mercy follows from the middle.
public sealed partial class DsrP2KingThordanScenario
{
    private static readonly IReadOnlyList<DsrActor> DivingKnights = [DsrKnights.Ignasse, DsrKnights.Paulecrain, DsrKnights.Vellguine];
    private static readonly IReadOnlyList<DsrActor> KnightsOfTheSecondHalf =
        [DsrKnights.Adelphel, DsrKnights.Janlenoux, DsrKnights.Grinnaux, DsrKnights.Hermenost];

    private static readonly IReadOnlyList<float> RingsAt = [44.29f, 46.16f, 48.04f, 49.91f];

    private void StrengthOfTheWard()
    {
        clock.Add(21.26f, () => world.Map.DirectorUpdate(DirectorCheckpoint, 0x0, P2DirectorStep.StrengthOfTheWard));
        clock.Add(21.36f, () => DsrKnights.KingThordan.Says(P2Yell.MyKnightsToArms));
        ThordanJumps(21.47f, () => new Placement(Vector3.Zero, thordan?.Rotation ?? MathF.PI));
        clock.Add(22.58f, () => thordan?.Cast(ActionId.KnightsOfTheRound, animationLock: 2.1f));
        Called(StrengthKnights, 24.24f, 24.61f);
        clock.Add(25.70f, () => thordan?.Cast(P2ActionId.StrengthOfTheWard, animationLock: 2.1f));
        clock.Add(30.46f, () => DsrKnights.KingThordan.Says(P2Yell.ThePowerIsMine));
        ThordanLeavesTheFight(32.76f, 32.82f);
        clock.Add(32.86f, () =>
        {
            foreach (var knight in StrengthKnights) WarpsOut(knight);
        });

        clock.Add(33.97f, () =>
        {
            thordan?.SetPosition(Vector3.Zero);
            for (var i = 0; i < DivingKnights.Count; i++) Moves(DivingKnights[i], AtFacingTheMiddle(state.Divers[i], P2Geometry.DiversOut));
            Moves(DsrKnights.Guerrique, WhereGuerriqueStands);
            foreach (var (knight, at) in LeapPlaces()) Moves(knight, at);
        });
        clock.Add(34.07f, () =>
        {
            DsrKnights.Ignasse.Says(P2Yell.SerVellguineOnYourMark);
            DsrKnights.Paulecrain.Says(P2Yell.ScamperAllYouWill);
            DsrKnights.Vellguine.Says(P2Yell.Charge);
        });
        clock.Add(34.16f, () =>
        {
            ThordanWarpsIn();
            foreach (var knight in DivingKnights) WarpsIn(knight);
            WarpsIn(DsrKnights.Guerrique);
        });
        clock.Add(38.32f, () => DsrKnights.Guerrique.Says(KnightYell.Yah));

        clock.Add(36.38f, () =>
        {
            thordan?.Cast(ActionId.LightningStorm, animationLock: 1.1f);
            foreach (var knight in DivingKnights) Here(knight)?.Cast(DsrP2Actions.SpiralThrust);
            Here(DsrKnights.Guerrique)?.Cast(ActionId.HeavyImpact, animationLock: 1.1f);
            thordan?.CastFromHelper(DsrActions.HeavyImpactHit, at: WhereGuerriqueStands);
        });
        clock.Add(42.55f, () =>
        {
            foreach (var member in world.Party.ActiveMembers()) thordan?.CastFromHelper(DsrActions.LightningStormHit, member);
        });
        clock.Add(43.81f, () => Leaves(DsrKnights.Guerrique));
        clock.Add(44.30f, () =>
        {
            foreach (var knight in DivingKnights) FadesAway(knight);
        });
        // A run that starts on the leaps finds the groups where the last rings would still catch them.
        if (state.StartsWith != DsrP2KingThordanPart.SkywardLeap)
            for (var i = 0; i < RingsAt.Count; i++)
            {
                var ring = DsrActions.HeavyImpactRings[i];
                clock.Add(RingsAt[i], () => thordan?.CastFromHelper(ring, at: WhereGuerriqueStands));
            }
        Mercy(44.47f);
        clock.Add(44.49f, () =>
        {
            foreach (var knight in KnightsOfTheSecondHalf) WarpsIn(knight);
        });
    }

    private Placement WhereGuerriqueStands => AtFacingTheMiddle(state.GuerriqueAt, P2Geometry.GuerriqueOut);

    private void FadesAway(DsrActor knight)
    {
        if (!knights.Remove(knight.Name, out var here)) return;
        here.SetVisibleInEnemyList(false);
        here.FadeOut();
    }
}
