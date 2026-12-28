using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P5ParadiseRegained;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P5ParadiseRegained.FruP5ParadiseRegainedState;
using static AnoMech.Scenarios.Fru.P5Pandora.FruP5PandoraState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P5Pandora;

// The first two cycles go on to Paradise Regained (three two-player towers, each of the first two going off with a wing
// cleave on her target and a buster on the wing's bait) and Polarizing Strikes (four rounds of a light and a dark line
// stack on the two nearest her, each echoed where it went). Upstream's Paradise Regained scenario's events and rules,
// moved onto the phase's clock, its second wing 0.18 s sooner and both its cleaves 15° narrower, as the game plays them.
// Pandora, Ryne and Gaia speak through the first cycle's only.
public sealed partial class FruP5PandoraScenario
{
    private const uint NoActor = 0xE0000000;
    private const float SecondCleaveAt = 19.22f;
    private const float SecondBusterAt = 20.02f;

    private readonly MapEffectTower?[] towers = new MapEffectTower?[3];
    private SimTether? wingTether;
    // Per cycle and round: where the light and the dark line point, from the center.
    private readonly (float Light, float Dark)?[,] lineAims = new (float, float)?[Cycles - 1, 4];

    private void ResetParadiseRegained()
    {
        Array.Clear(towers);
        Array.Clear(lineAims);
        wingTether = null;
    }

    private void TickParadiseRegained()
    {
        foreach (var tower in towers) tower?.Tick(party);
    }

    private void ParadiseRegained(int cycle)
    {
        var at = ParadiseRegainedAt[cycle];
        var wings = state.ParadiseRegained[cycle];
        clock.Add(at + 1f, () => pandora?.SetTarget(Living(PartyRole.MainTank), follow: false));
        if (cycle == 0) clock.Add(at + 1.16f, PandoraBattleTalk);
        clock.Add(at + 1.3f, () =>
        {
            pandora?.KeepFacing(null);
            pandora?.Cast(ActionId.ParadiseRegained, animationLock: 3.1f);
        });
        clock.Add(at + TowerShowAt(0), () => ShowTower(wings, 0));
        if (cycle == 0) clock.Add(at + 7.27f, () => BattleTalk(0x27, RyneBattleTalk));
        clock.Add(at + 8.3f, () =>
        {
            pandora?.SetModelState(4);
            TetherWingBait(wings, 0);
            pandora?.Cast(wings.DarkFirst ? ActionId.WingsDarkThenLight : ActionId.WingsLightThenDark, animationLock: 0.2f);
        });
        clock.Add(at + TowerShowAt(1), () => ShowTower(wings, 1));
        clock.Add(at + 12.4f, TargetWingBait);
        if (cycle == 0) clock.Add(at + 12.4f, () => BattleTalk(0x28, GaiaBattleTalk));
        clock.Add(at + TowerShowAt(2), () => ShowTower(wings, 2));
        clock.Add(at + 15.5f, () => FaceTank(PartyRole.MainTank));
        clock.Add(at + TowerHitAt(0), () => { ResolveTower(wings, 0); WingCleave(wings, 0); });
        clock.Add(at + 16.5f, () => WingBuster(wings, 0));
        clock.Add(at + 17f, () => TetherWingBait(wings, 1));
        clock.Add(at + TowerHitAt(1), () => ResolveTower(wings, 1));
        clock.Add(at + SecondCleaveAt, () => { FaceTank(PartyRole.OffTank); WingCleave(wings, 1); });
        clock.Add(at + SecondBusterAt, () => { WingBuster(wings, 1); pandora?.SetModelState(0); });
        clock.Add(at + 20.5f, () => wingTether?.Despawn());
        clock.Add(at + TowerHitAt(2), () => ResolveTower(wings, 2));
        clock.Add(at + 23.1f, () =>
        {
            pandora?.SetRotation(MathF.PI);
            pandora?.SetTarget(Living(PartyRole.MainTank), follow: false);
        });
    }

    // The tanks have turned her north as the bar starts, and she holds that facing through the rounds; she turns back
    // to the main tank after the last echo.
    private void PolarizingStrikes(int cycle)
    {
        var at = PolarizingStrikesAt[cycle];
        clock.Add(at + 30.35f, () =>
        {
            pandora?.KeepFacing(null);
            pandora?.SetRotation(MathF.PI);
            pandora?.Cast(ActionId.PolarizingStrikes, animationLock: 2.1f);
        });
        for (var round = 0; round < 4; round++)
        {
            var r = round;
            clock.Add(at + LinesAt(r) - 0.1f, () => AimLines(cycle, r));
            clock.Add(at + LinesAt(r), () => CastLines(cycle, r));
            if (r < 3) clock.Add(at + PathsCastAt(r), () => pandora?.Cast(ActionId.PolarizingPaths, animationLock: 2.1f));
            clock.Add(at + EchoAt(r), () => Echo(cycle, r));
        }
        if (cycle == 0) clock.Add(at + 49.45f, () => BattleTalk(0x29, GaiaBattleTalk));
        clock.Add(at + EchoAt(3) + 0.6f, () => pandora?.KeepFacing(Living(PartyRole.MainTank)));
    }

    private void ShowTower(FruP5ParadiseRegainedState wings, int tower)
    {
        var slot = wings.TowerSlot(tower);
        world.Map.AddEffect(MapEffect.TowerShow, slot);
        world.Map.AddEffect(MapEffect.TowerBase, (byte)(slot - MapEffect.ParadiseFirstTower + MapEffect.ParadiseFirstTowerBase));
        towers[tower] = new MapEffectTower(world.Map, slot, wings.TowerPosition(tower), TowerRadius, MapEffect.TowerOccupied[..2], MapEffect.DarklitTowerEmpty);
    }

    private void BattleTalk(uint line, uint speaker) => world.Map.DirectorUpdate(0x80000027U, line, 0x2U, speaker, NoActor);

    private void PandoraBattleTalk()
    {
        if (pandora is { } boss) world.Map.DirectorUpdate(0x80000027U, 0x23U, 0x2U, BNpcNameId.Pandora, boss.EntityId);
    }

    private void FaceTank(PartyRole role)
    {
        if (Living(role) is { } tank) pandora?.Face(tank);
    }

    private void ResolveTower(FruP5ParadiseRegainedState wings, int tower)
    {
        towers[tower] = null;
        world.Map.AddEffect(MapEffect.TowerHide, wings.TowerSlot(tower));
        pandora?.CastFromHelper(Actions.ParadiseTowerExplosion, at: new Placement(wings.TowerPosition(tower), 0f).Face(Vector3.Zero));
    }

    private void ResolveTowers(ActionResolved resolved)
        => Towers.ResolveTower(world, resolved, ActionId.ParadiseTowerExplosion, Actions.ParadiseTowerFailure, minSoakers: 2);

    // The buster goes to whoever the tether holds: the nearest player for dark, the farthest for light.
    private void TetherWingBait(FruP5ParadiseRegainedState wings, int wing)
    {
        wingTether?.Despawn();
        wingTether = wings.IsDark(wing)
            ? world.Tether(pandora, End.ClosestPlayer(), TetherId.WingsDark)
            : world.Tether(pandora, End.FarthestPlayer(), TetherId.WingsLight);
    }

    private void TargetWingBait()
    {
        if (wingTether?.B is { } bait) pandora?.SetTarget(bait, follow: false);
    }

    private void WingCleave(FruP5ParadiseRegainedState wings, int wing)
        => pandora?.Cast(wings.IsDark(wing) ? FruP5Actions.WingsCleaveDark : FruP5Actions.WingsCleaveLight);

    private void WingBuster(FruP5ParadiseRegainedState wings, int wing)
    {
        if (wingTether?.B is not { } bait) return;
        pandora?.CastFromHelper(wings.IsDark(wing) ? Actions.WingsBusterDark : Actions.WingsBusterLight, bait,
            at: new Placement(Vector3.Zero, MathF.PI));
    }

    private void AimLines(int cycle, int round)
    {
        if (pandora is not { } boss) return;
        var nearest = party.ActiveMembers().OrderBy(m => Vector3.DistanceSquared(m.Position, boss.Position)).Take(2).ToList();
        if (nearest.Count < 2) return;
        var right = new Vector3(MathF.Cos(boss.Rotation), 0f, -MathF.Sin(boss.Rotation));
        var (light, dark) = Vector3.Dot(nearest[0].Position - nearest[1].Position, right) > 0f
            ? (nearest[0], nearest[1])
            : (nearest[1], nearest[0]);
        lineAims[cycle, round] = (FromCenter(light), FromCenter(dark));
    }

    private static float FromCenter(SimCharacter bait) => new Placement(Vector3.Zero, 0f).Face(bait.Position).Rotation;

    private void CastLines(int cycle, int round)
    {
        if (lineAims[cycle, round] is not { } aim) return;
        pandora?.CastFromHelper(Actions.CruelPathOfLight, at: new Placement(Vector3.Zero, aim.Light));
        pandora?.CastFromHelper(Actions.CruelPathOfDarkness, at: new Placement(Vector3.Zero, aim.Dark));
    }

    // The echo repeats each line where it went, still turned to its bait.
    private void Echo(int cycle, int round)
    {
        if (lineAims[cycle, round] is not { } aim) return;
        pandora?.CastFromHelper(Actions.CruelPathOfLightEcho, at: new Placement(Vector3.Zero, aim.Light));
        pandora?.CastFromHelper(Actions.CruelPathOfDarknessEcho, at: new Placement(Vector3.Zero, aim.Dark));
    }
}
