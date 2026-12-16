using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Scenarios.Uwu.UwuUtils;
using static AnoMech.Scenarios.Uwu.P4Ultima.UwuP4UltimaState;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.P4Ultima;

// Ultimate Predation and the active phase after it, on the part's clock (3 s before the cast): the primals take their
// spots and fire together, Garuda's Feather Rain follows, then Ultima comes back in the middle for his Ifrit, Titan and
// Garuda forms: Eruptions from the north, Infernal Fetters, Radiant Plumes, Titan's bombs and Landslides with Ultima's,
// the Tumults, the sisters' Wicked Wheels, Mistral Shriek, the Viscous and Homing Lasers on the main tank, and two
// Feather Rains. From his return he walks after his tank, who drags him north as the party goes there.
public sealed partial class UwuP4UltimaScenario
{
    private static readonly float[] EruptionWaves = [0f, 1.97f, 3.98f, 5.99f];
    private const float BombShowsAfterAdd = 0.65f;
    private const float BombBuriesAfterAdd = 1.133f;
    private const float BombFadesAfterBurst = 4.58f;
    private const float FettersLast = 21f;
    // UNVERIFIED: when Ifrit leaves after his dash, which no log line shows.
    private const float IfritLeavesAfterHisDash = 4.2f;

    private void Predation(float s)
    {
        When(s + 3.00f, () => ultima?.Cast(ActionId.UltimatePredation, animationLock: 4.5f));
        When(s + 10.47f, () => ultima?.SetTargetable(false));
        When(s + 10.56f, () => WarpOut(ultima));
        When(s + 12.61f, TakeTheirSpots);
        When(s + 12.70f, () =>
        {
            foreach (var boss in new[] { ultima, garuda, ifrit, titan }) WarpIn(boss);
        });
        When(s + 17.89f, () =>
        {
            garuda?.Cast(Actions.WickedWheelAwaken);
            ifrit?.Cast(Actions.CrimsonCyclone);
        });
        When(s + 17.89f + IfritLeavesAfterHisDash, () => WarpOut(ifrit));
        When(s + 18.65f, () => TitanLandslide(aim: null, forewarned: true));
        When(s + 22.85f, () => ultima?.Cast(Actions.CeruleumVent));
        When(s + 22.98f, () => garuda?.CastFromHelper(Actions.WickedTornado, at: new Placement(Ground(state.Garuda), 0f)));
        When(s + 23.03f, CrimsonCross);
        When(s + 25.75f, () => FliesOff(garuda));
        FeatherRain(() => garuda, s + 25.75f, s + 27.27f, state.PredationFeatherRain);
        When(s + 25.97f, () =>
        {
            WarpOut(titan);
            WarpOut(ultima);
        });
        When(s + 28.03f, () => Place(ultima, Vector2.Zero, 0f));
        When(s + 28.12f, () => WarpIn(ultima));
        When(s + 30.18f, () => TargetableOn(PartyRole.MainTank, follow: true));
        When(s + 30.18f, () => autos.HoldUntil(s + 30.23f));

        When(s + 33.34f, () => ultima?.Cast(ActionId.PostUltimatePredation2, animationLock: 2.1f));
        When(s + 37.36f, () => Place(ifrit, new Vector2(0f, -19.5f), 0f));
        When(s + 37.45f, () => WarpIn(ifrit));
        Eruptions(s + 39.59f);
        When(s + 44.46f, () => ultima?.Cast(ActionId.PostUltimatePredation3, animationLock: 2.1f));
        When(s + 47.46f, InfernalFetters);
        When(s + 48.48f, () => Place(titan, state.Active2Titan, FacingCentre(state.Active2Titan)));
        When(s + 48.57f, () => WarpIn(titan));
        When(s + 49.56f, () => WarpOut(ifrit));
        When(s + 49.60f, RadiantPlumes);
        When(s + 50.71f, () => titan?.Cast(ActionId.BoulderTitan, animationLock: 1.7f));
        When(s + 50.71f, ForewarnTheBombs);
        for (var i = 0; i < 6; i++) Bomb(s + 52.62f + 2.008f * i, state.Bomb(i));
        When(s + 54.92f, () => TitanLandslide(Get(LandslideTarget(0, state.TitanLandslideRoll))?.Position));
        When(s + 55.54f, UltimaLandslide);
        When(s + 60.89f, () => ultima?.Cast(ActionId.PostUltimatePredation1, animationLock: 2.1f));
        Tumults(s + 62.27f, 7, 1.115f);
        When(s + 64.91f, SistersAndGarudaTakeTheirSpots);
        When(s + 65.00f, () =>
        {
            foreach (var boss in new[] { garuda, suparna, chirada }) WarpIn(boss);
        });
        When(s + 65.00f, () => Viscous(PartyRole.MainTank));
        When(s + 66.60f, () => TargetOn(PartyRole.OffTank, follow: true));
        When(s + 67.14f, SistersWheels);
        When(s + 69.14f, () => garuda?.Cast(Actions.MistralShriek));
        When(s + 72.98f, () =>
        {
            FliesOff(suparna);
            FliesOff(chirada);
        });
        FeatherRain(() => suparna, s + 72.98f, s + 74.50f, state.Active2FeatherRains[0]);
        When(s + 74.23f, () => HomingLasers(PartyRole.MainTank));
        When(s + 75.03f, () =>
        {
            Place(suparna, new Vector2(-19.5f, 0f), FacingCentre(new Vector2(-19.5f, 0f)));
            Place(chirada, new Vector2(0f, -19.5f), 0f);
        });
        When(s + 76.51f, () => FliesOff(garuda));
        FeatherRain(() => garuda, s + 76.51f, s + 78.03f, state.Active2FeatherRains[1]);
        When(s + 77.30f, () => TargetOn(PartyRole.MainTank, follow: true));
    }

    private void TakeTheirSpots()
    {
        Place(ultima, state.Ultima, FacingCentre(state.Ultima));
        Place(garuda, state.Garuda, FacingCentre(state.Garuda));
        Place(ifrit, state.Ifrit, FacingCentre(state.Ifrit));
        Place(titan, state.Titan, Rotation(state.TitanFaces));
        var decides = world.Events.Elapsed - 12.61f;
        AddTitansLines(state.Titan, Rotation(state.TitanFaces), decides + 18.65f);
        state.AddCircle(state.Garuda, WickedWheelRadius, decides + 17.89f + ThreeSecondBarDecides);
        state.AddRect(state.Ifrit, BearingOf(-state.Ifrit), CrimsonCycloneLength, CrimsonCycloneHalfWidth, decides + 17.89f + ThreeSecondBarDecides);
        state.AddCircle(state.Ultima, CeruleumVentRadius, decides + 22.85f);
        state.AddDonut(state.Garuda, WickedWheelRadius, WickedTornadoOuter, decides + 22.98f);
        foreach (var bearing in state.CrossBearings)
            state.AddRect(At(bearing, CrossOut), bearing + 180f, CrimsonCycloneLength, CrossHalfWidth, decides + 23.03f);
    }

    private void CrimsonCross()
    {
        foreach (var bearing in state.CrossBearings)
        {
            var edge = At(bearing, CrossOut);
            ifrit?.CastFromHelper(Actions.CrimsonCycloneAwaken, at: new Placement(Ground(edge), FacingCentre(edge)));
        }
    }

    // His bar and four waves 2 s apart, each under the two farthest from him as the set starts.
    private void Eruptions(float at)
    {
        IReadOnlyList<SimCharacter> baits = [];
        When(at, () =>
        {
            baits = EruptionBaits();
            ifrit?.Cast(Actions.EruptionIfrit);
        });
        foreach (var wave in EruptionWaves)
            When(at + wave, () =>
            {
                foreach (var bait in baits.Where(bait => bait.IsAlive()))
                {
                    CastOnLocation(ifrit, Actions.EruptionPuddle, bait.Position);
                    state.AddCircle(Flat(bait.Position), EruptionRadius, world.Events.Elapsed + ThreeSecondBarDecides);
                }
            });
    }

    private List<SimCharacter> EruptionBaits()
    {
        if (ifrit is null) return [];
        var from = ifrit.Position;
        return party.ActiveMembers()
            .Where(member => member.IsAlive())
            .OrderByDescending(member => Vector3.DistanceSquared(member.Position, from))
            .Take(2)
            .ToList<SimCharacter>();
    }

    private void InfernalFetters()
    {
        var tank = Get(PartyRole.OffTank);
        var dps = Get(state.FettersDps);
        world.Tether(tank, dps, TetherId.InfernalFetters, FettersLast, StatusId.InfernalFetters);
        foreach (var member in new[] { tank, dps })
            if (member is not null && member.IsAlive()) ifrit?.CastFromHelper(ActionId.InfernalFetters, member);
    }

    private void RadiantPlumes()
    {
        ultima?.Cast(ActionId.RadiantPlumeUltima, animationLock: 2.1f);
        var decides = world.Events.Elapsed + 3.7f;
        foreach (var spot in Geometry.UltimaRadiantPlumePositions)
        {
            ultima?.CastFromHelper(Actions.RadiantPlumePuddle, spot, at: OnLocation(spot));
            state.AddCircle(Flat(spot), RadiantPlumeRadius, decides);
        }
    }

    // The party knows the spots the bombs drop on, clockwise from the first, as Titan casts.
    private void ForewarnTheBombs()
    {
        var now = world.Events.Elapsed;
        for (var i = 0; i < 6; i++)
        {
            var bury = now - 50.71f + 52.62f + 2.008f * i + BombBuriesAfterAdd;
            state.AddCircle(state.Bomb(i), BuryRadius, bury);
            state.AddCircle(state.Bomb(i), BurstRadius, bury + BurstAfterBury + BurstDecides);
        }
    }

    private void Bomb(float add, Vector2 at)
    {
        SimEnemy? bomb = null;
        When(add, () => bomb = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.BombBoulder,
            NameId: BNpcNameId.BombBoulder,
            Level: Level,
            EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.HiddenUntilPopIn,
            DisplayFlags: 0x40028,
            Engaged: false,
            LayoutId: BNpcLayoutId.BombBoulder,
            Placement: new Placement(Ground(at), 0f))));
        When(add + BombShowsAfterAdd, () => bomb?.ActorControl.PopIn(0));
        When(add + BombBuriesAfterAdd, () => bomb?.Cast(Actions.Bury));
        When(add + BombBuriesAfterAdd + BurstAfterBury, () => bomb?.Cast(Actions.Burst));
        When(add + BombBuriesAfterAdd + BurstAfterBury + BombFadesAfterBurst, () => bomb?.FadeOut());
    }

    private PartyRole? LandslideTarget(int index, int roll) =>
        state.LandslideTargetsPin is { } pin && index < pin.Count ? pin[index] : Rolled(roll);

    // Three lines from where he stands, the middle one at his target.
    private void UltimaLandslide()
    {
        if (ultima is null || Get(LandslideTarget(1, state.UltimaLandslideRoll)) is not { } target) return;
        var rotation = Facing(ultima.Position, target.Position);
        ultima.KeepFacing(null);
        ultima.SetPosition(new Placement(ultima.Position, rotation));
        ultima.Cast(ActionId.LandslideUltima, animationLock: 2.1f);
        var origin = ultima.Position;
        var decides = world.Events.Elapsed + 0.09f + LandslideDecides;
        foreach (var offset in Geometry.UltimaLandslideOffsets) AddLine(origin, rotation + offset, decides);
        When(0.09f, () =>
        {
            foreach (var offset in Geometry.UltimaLandslideOffsets)
                ultima?.CastFromHelper(Actions.LandslideLineUltima, at: new Placement(origin, rotation + offset));
        });
        When(2.3f, () =>
        {
            if (ultima?.Target is { } tank) ultima.KeepFacing(tank);
        });
    }

    private static readonly Vector2 SuparnaActive2 = new(-15f, 0f);
    private static readonly Vector2 ChiradaActive2 = new(15f, 0f);

    private void SistersAndGarudaTakeTheirSpots()
    {
        Place(garuda, Vector2.Zero, 0f);
        suparna = SpawnSister(BNpcNameId.Suparna, BNpcLayoutId.Suparna, SuparnaActive2);
        chirada = SpawnSister(BNpcNameId.Chirada, BNpcLayoutId.Chirada, ChiradaActive2);
    }

    private void SistersWheels()
    {
        var decides = world.Events.Elapsed + ThreeSecondBarDecides;
        foreach (var (sister, at) in new[] { (suparna, SuparnaActive2), (chirada, ChiradaActive2) })
        {
            sister?.Cast(Actions.WickedWheel);
            state.AddCircle(at, SistersWheelRadius, decides);
        }
    }

    private void Viscous(PartyRole role)
    {
        if (Get(role) is { } tank && tank.IsAlive()) ultima?.Cast(Actions.ViscousAetheroplasmUltima, tank);
    }

    private void HomingLasers(PartyRole role)
    {
        if (Get(role) is { } tank && tank.IsAlive()) ultima?.Cast(Actions.HomingLasers, tank);
    }
}
