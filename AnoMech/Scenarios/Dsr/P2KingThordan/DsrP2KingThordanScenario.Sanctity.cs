using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

// Sanctity of the Ward's first half: two gazes at once, Ser Zephirin's four stacks on the two swords in turn, and the
// paladins charging out to the wall and round it, leaving the Brightspheres that burst behind them.
public sealed partial class DsrP2KingThordanScenario
{
    private const float SphereShowsBeforeItsBar = 1.23f;
    private const float SphereFadesAfterItsBar = 2.02f;
    private const float EyeHeight = 6.5f;

    private SimCharacter? firstSword;
    private SimCharacter? secondSword;

    private void SanctityOfTheWard()
    {
        clock.Add(89.23f, () => world.Map.DirectorUpdate(DirectorCheckpoint, 0x0, P2DirectorStep.SanctityOfTheWard));
        clock.Add(89.35f, () => DsrKnights.KingThordan.Says(P2Yell.MyKnightsToArms));
        ThordanJumps(89.47f, () => new Placement(Vector3.Zero, thordan?.Rotation ?? MathF.PI));
        clock.Add(90.58f, () => thordan?.Cast(ActionId.KnightsOfTheRound, animationLock: 2.1f));
        Called(SanctityKnights, 92.20f, 92.59f);
        clock.Add(93.70f, () => thordan?.Cast(P2ActionId.SanctityOfTheWard, animationLock: 2.1f));
        clock.Add(98.43f, () => DsrKnights.KingThordan.Says(P2Yell.TheGloryIsMine));
        ThordanLeavesTheFight(100.73f, 100.80f);
        clock.Add(100.84f, () =>
        {
            foreach (var knight in SanctityKnights) WarpsOut(knight);
        });

        clock.Add(101.60f, () =>
        {
            thordan?.SetPosition(AtFacingTheMiddle(state.GazeAt, P2Geometry.GazeOut));
            Moves(DsrKnights.Zephirin, AtFacingTheMiddle(state.ZephirinAt, P2Geometry.ZephirinOut));
            Moves(DsrKnights.Janlenoux, new Placement(state.JanlenouxCharges, RotationOf(DsrP2KingThordanState.JanlenouxFaces)));
            Moves(DsrKnights.Adelphel, new Placement(state.AdelphelCharges, RotationOf(DsrP2KingThordanState.AdelphelFaces)));
            foreach (var (knight, at) in MeteorPlaces()) Moves(knight, at);
            Moves(DsrKnights.Grinnaux, InTheMiddleFacingSouth);
        });
        clock.Add(101.95f, () => world.Map.AddEffect(MapEffect.EyeOpens, (byte)state.EyeSlot));
        clock.Add(102.01f, () => DsrKnights.Zephirin.Says(P2Yell.LetUsSettleThis));
        clock.Add(102.10f, () =>
        {
            WarpsIn(DsrKnights.Zephirin);
            WarpsIn(DsrKnights.Adelphel);
            WarpsIn(DsrKnights.Janlenoux);
        });
        clock.Add(103.14f, () =>
        {
            firstSword = world.Party.Living(state.FirstSword) ?? world.Party.ActiveMembers().FirstOrDefault(member => member != world.Party.Living(state.SecondSword));
            secondSword = world.Party.Living(state.SecondSword) ?? world.Party.ActiveMembers().LastOrDefault(member => member != firstSword);
            firstSword?.AttachLockonVfx(P2LockonId.FirstSword);
            secondSword?.AttachLockonVfx(P2LockonId.SecondSword);
        });
        clock.Add(104.29f, ThordanWarpsIn);
        clock.Add(106.31f, () => thordan?.Cast(ActionId.DragonsGaze, animationLock: 1.1f));
        clock.Add(110.27f, () =>
        {
            DsrKnights.Adelphel.Says(P2Yell.ShineForMe);
            DsrKnights.Janlenoux.Says(P2Yell.SingForMe);
        });
        clock.Add(111.40f, () =>
        {
            world.Map.AddEffect(MapEffect.EyeGlares, (byte)state.EyeSlot);
            var eye = At(state.EyeAt, P2Geometry.EyeOut) + new Vector3(0f, EyeHeight, 0f);
            thordan?.CastFromHelper(DsrActions.DragonsGazeHit);
            thordan?.CastFromHelper(DsrActions.DragonsGlory, at: new Placement(eye, 0f).Face(Vector3.Zero));
        });
        clock.Add(112.35f, () => world.Map.AddEffect(MapEffect.EyeCloses, (byte)state.EyeSlot));

        for (var sever = 0; sever < SeversAt.Count; sever++)
        {
            var which = sever;
            clock.Add(SeversAt[sever], () => Sever(which % 2 == 0 ? firstSword : secondSword));
        }
        Charges(DsrKnights.Janlenoux, state.ChargesBy(state.JanlenouxCharges, DsrP2KingThordanState.JanlenouxFaces));
        Charges(DsrKnights.Adelphel, state.ChargesBy(state.AdelphelCharges, DsrP2KingThordanState.AdelphelFaces));
        clock.Add(116.07f, () =>
        {
            Leaves(DsrKnights.Adelphel);
            Leaves(DsrKnights.Janlenoux);
        });
        ThordanJumps(117.40f, () => P2Geometry.ThordanAtTheEdge);
        clock.Add(117.42f, () =>
        {
            foreach (var (knight, _) in MeteorPlaces()) WarpsIn(knight);
        });
        clock.Add(118.16f, () => Leaves(DsrKnights.Zephirin));
    }

    private static Placement InTheMiddleFacingSouth => new(Vector3.Zero, 0f);

    // He stops short of his target each time, and dashes on from there at the next.
    private void Sever(SimCharacter? sword)
    {
        if (Here(DsrKnights.Zephirin) is not { } zephirin) return;
        var target = sword is not null && sword.IsAlive() ? sword : world.Party.Find.Closest(zephirin.Position);
        if (target is null) return;
        var way = target.Position - zephirin.Position;
        var lands = way.Length() <= P2Geometry.ZephirinStopsShortBy
            ? zephirin.Placement()
            : new Placement(target.Position - Vector3.Normalize(way) * P2Geometry.ZephirinStopsShortBy, 0f).Face(target.Position);
        zephirin.Cast(DsrP2Actions.SacredSever, target);
        clock.Add(clock.Now + LandsAfter, () => zephirin.SetPosition(lands));
    }

    private void Charges(DsrActor knight, IReadOnlyList<Vector3> path)
    {
        for (var i = 0; i < BladesChargeAt.Count; i++)
        {
            var (from, to) = (path[i], path[i + 1]);
            var charge = i == 0 ? DsrP2Actions.ShiningBladeOut : DsrP2Actions.ShiningBladeRound;
            clock.Add(BladesChargeAt[i], () =>
            {
                Here(knight)?.SetPosition(new Placement(from, 0f).Face(to));
                Here(knight)?.Cast(charge, to);
            });
            clock.Add(BladesChargeAt[i] + LandsAfter, () => Here(knight)?.SetPosition(to));
        }
        var spheres = DsrP2KingThordanState.SpheresOf(path);
        for (var i = 0; i < spheres.Count; i++) Brightsphere(spheres[i], FirstSeverAt + SpheresBurstAfter[i] - BrightFlareBar);
    }

    private const float BrightFlareBar = 1.0f;

    private void Brightsphere(Vector3 at, float bar)
    {
        SimEnemy? sphere = null;
        clock.Add(bar - SphereShowsBeforeItsBar, () => sphere = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Brightsphere, NameId: BNpcNameId.Brightsphere,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Placement: new Placement(at, 0f))));
        clock.Add(bar, () => sphere?.Cast(DsrP2Actions.BrightFlare));
        clock.Add(bar + SphereFadesAfterItsBar, () => sphere?.FadeOut());
    }
}
