using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Lala.AaiLalaConstants;

namespace AnoMech.Scenarios.Aai.Lala;

// Planar and Spatial Tactics, whose stacks count hits, and Symmetric Surge.
public sealed partial class AaiLalaScenario
{
    private const float AlphaLasts = 22f, BetaLasts = 23f, ForwardMarchLasts = 16f;
    private const float MineVectorsLast = 22f, SurgeVectorsLast = 37f;
    private const float MarchesFor = 6.01f, MarchesFar = 24f;
    private const float ReadiesTheMarch = 1f;
    private const float AMineGoesOffAfter = 0.25f;
    private const float FromTheMinesBarToTheMines = 13.1f;

    private void PlanarTactics(float bar, float statuses, float mines, float arrows, float march, float markers, float stacks)
    {
        clock.Add(bar, StandStill);
        Bar(bar, ActionId.PlanarTactics);
        clock.Add(statuses, () =>
        {
            EachLiving(state.Mines, (member, count) => member.AddStatus(StatusId.SuppressorAlpha, AlphaLasts, statusParam: (ushort)(count + 1)));
            EachLiving(state.MarchSigns, (member, sign) => member.AddStatus(StatusOf(sign)));
            foreach (var member in TheLiving) member.AddStatus(StatusId.ForwardMarch, ForwardMarchLasts);
            foreach (var role in state.MineMarkers) world.Party.Living(role)?.AddStatus(StatusId.SurgeVector, MineVectorsLast);
        });
        clock.Add(mines, () =>
        {
            lala?.Cast(ActionId.ArcaneMineBar, animationLock: BarsHoldHer);
            foreach (var tile in state.MinesLaid) lala?.CastFromHelper(AaiLalaActions.ArcaneMine, at: tile.NorthEdge);
        });
        clock.Add(mines + FromTheMinesBarToTheMines, () =>
        {
            state.MinesLeft.AddRange(state.MinesLaid);
            foreach (var tile in state.MinesLaid) world.Map.AddEffect(MapEffect.MineAppears, tile.MapSlot);
        });
        clock.Add(arrows, () => EachLiving(state.MarchSigns, ShowItsArrow));
        March(march);
        clock.Add(markers, () => Mark(state.MineMarkers.Select(world.Party.Living), LockonId.Stack));
        clock.Add(stacks, () => GoOffOn(state.MineMarkers));
        // UNVERIFIED: that a mine nobody has set off leaves with the stacks.
        clock.Add(stacks + PropsLeaveAfter, () =>
        {
            foreach (var tile in state.MinesLeft) world.Map.AddEffect(MapEffect.Goes, tile.MapSlot);
            state.MinesLeft.Clear();
        });
    }

    private void March(float at)
    {
        var marches = new List<(SimCharacter Member, AaiLalaSign Sign, ForcedMarch March)>();
        clock.Add(at - ReadiesTheMarch, () => EachLiving(state.MarchSigns, (member, sign) => marches.Add((member, sign, ForcedMarch.Ready(world, member)))));
        clock.Add(at, () =>
        {
            foreach (var (member, sign, march) in marches.Where(one => one.Member.IsAlive()))
            {
                member.RemoveStatus(StatusId.ForwardMarch);
                member.RemoveStatus(StatusOf(sign));
                member.AddStatus(StatusId.ForcedMarch, MarchesFor, sign.Turn == AaiLalaTurn.Clockwise ? StatusParam.MarchesRight : StatusParam.MarchesLeft);
                march.SetOff(member.Rotation + sign.Turn.Way(), MarchesFar, MarchesFor, atItsPace: true);
            }
        });
        clock.Add(at + MarchesFor, () => marches.ForEach(one => one.March.End()));
    }

    // A mine waits for somebody's middle, and is gone with the first. Under one with no stack left it goes off as a Massive
    // Explosion.
    private void SetOffMines()
    {
        foreach (var tile in state.MinesLeft.Where(tile => TheLiving.Any(member => tile.Holds(member.Position.Flat()))).ToList())
        {
            state.MinesLeft.Remove(tile);
            world.Map.AddEffect(MapEffect.Goes, tile.MapSlot);
            world.Events.Add(AMineGoesOffAfter, () =>
            {
                var isTooMany = TheLiving.Any(member => tile.Holds(member.Position.Flat()) && !member.HasStatus(StatusId.SuppressorAlpha));
                lala?.CastFromHelper(isTooMany ? AaiLalaActions.MassiveExplosionAlpha : AaiLalaActions.ArcaneCombustion, at: tile.Placement);
            });
        }
    }

    private void GoOffOn(IEnumerable<PartyRole> marked)
    {
        foreach (var role in marked)
            if (world.Party.Living(role) is { } member) lala?.CastFromHelper(AaiLalaActions.SymmetricSurge, member);
    }

    private void SpatialTactics(float bar, float statuses, float array, float shows, float pulses)
    {
        Bar(bar, ActionId.SpatialTactics);
        clock.Add(statuses, () => EachLiving(state.Hits, (member, hits) => member.AddStatus(StatusId.SuppressorBeta, BetaLasts, statusParam: (ushort)(hits + 1))));
        Bar(array, ActionId.SpatialArray);
        Pulses(state.SpatialArray, shows, pulses);
        GoesOffWithItsTile(BNpcBaseId.ArcaneGlobe, BNpcNameId.ArcaneGlobe, state.SpatialOrb, shows, PulseAt(pulses, AaiLalaAnalysis.FirstOrbsBeat), AaiLalaActions.SpatialRadiance);
        foreach (var (tile, beat) in state.Cubes)
            GoesOffWithItsTile(BNpcBaseId.ArcaneFont, BNpcNameId.ArcaneFont, tile, shows, PulseAt(pulses, beat), AaiLalaActions.InfernoDivide);
    }

    private void TakeAStack(ActionResolved resolved)
    {
        if (resolved.Action == AaiLalaActions.ArcaneCombustion) WithoutAStack(resolved, StatusId.SuppressorAlpha);
        // UNVERIFIED: that a hit too many is lived through.
        if (resolved.Action == AaiLalaActions.SpatialRadiance || resolved.Action == AaiLalaActions.InfernoDivide)
            mistakes.Give(WithoutAStack(resolved, StatusId.SuppressorBeta), "was hit once more than Subtractive Suppressor Beta had stacks");
    }

    // Each one hit gives up a stack; those with none left.
    private static List<SimCharacter> WithoutAStack(ActionResolved resolved, ushort suppressor)
    {
        var without = resolved.Hits.Where(hit => !hit.HasStatus(suppressor)).ToList();
        foreach (var hit in resolved.Hits.Except(without)) hit.RemoveStatus(suppressor, stacks: 1);
        return without;
    }

    // Alpha's goes off with its holder's death. UNVERIFIED: that it does as it runs out too.
    private void PunishAStackLeft(StatusLost lost)
    {
        if (lost is { StatusId: StatusId.SuppressorAlpha, Reason: StatusLossReason.Died or StatusLossReason.Expired })
            lala?.CastFromHelper(AaiLalaActions.MassiveExplosionAlpha, at: lost.Holder.Placement());
        if (lost is { StatusId: StatusId.SuppressorBeta, Reason: StatusLossReason.Expired })
            lala?.CastFromHelper(AaiLalaActions.MassiveExplosionBeta);
    }

    // -- Symmetric Surge --

    private static readonly PartyRole[] BothDps = [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    // UNVERIFIED: that a blue tile kills, how soon after it turns, and when they go.
    private const float ABlueTileBurnsAfter = 2f;
    internal const float TheBlueTilesGoAt = 239.0f;
    // UNVERIFIED: when the golems come and go.
    private const float FromTheFigureToTheGolems = 3.2f, FromTheGolemsBarToTheirLines = 14f;

    private void SymmetricSurge(float bar, float vectors, float figure, float plot)
    {
        clock.Add(bar, StandStill);
        Bar(bar, ActionId.SymmetricSurgeBar);
        clock.Add(vectors, () =>
        {
            foreach (var role in BothDps) world.Party.Living(role)?.AddStatus(StatusId.SurgeVector, SurgeVectorsLast);
        });
        Bar(figure, ActionId.ConstructiveFigure);
        var golems = new List<SimEnemy?>();
        clock.Add(figure + FromTheFigureToTheGolems, () => golems.AddRange(state.Golems.Select(stands => SpawnProp(BNpcBaseId.AloaloGolem, BNpcNameId.AloaloGolem, stands))));
        Bar(plot, ActionId.ArcanePlot);
        Pulses(state.Plot, shows: plot + 3.2f, bar: plot + 3.8f, leavesThemBlue: true);
        clock.Add(plot + 3.71f, () => golems.ForEach(golem => golem?.Cast(AaiLalaActions.AeroII)));
        clock.Add(plot + 3.71f + FromTheGolemsBarToTheirLines + PropsLeaveAfter, () => golems.ForEach(golem => golem?.FadeOut()));
    }

    private void PowerfulLight(float markers, float bar, float hit)
    {
        clock.Add(markers, () => Mark(TheLiving, LockonId.PowerfulLight));
        Bar(bar, ActionId.ArcanePoint);
        clock.Add(hit, () =>
        {
            var tiles = TheLiving.Select(member => AaiLalaTile.Under(member.Position.Flat())).ToList();
            foreach (var tile in tiles) lala?.CastFromHelper(AaiLalaActions.PowerfulLight, at: tile.Placement);
            TurnBlue(tiles.Distinct());
        });
    }

    private void TurnBlue(IEnumerable<AaiLalaTile> tiles)
    {
        foreach (var tile in tiles.Where(tile => state.BlueTiles.All(blue => blue.Tile != tile)))
        {
            state.BlueTiles.Add((tile, clock.Now + ABlueTileBurnsAfter));
            world.Map.AddEffect(MapEffect.Appears, tile.MapSlot);
        }
    }

    private void ClearTheBlueTiles()
    {
        foreach (var (tile, _) in state.BlueTiles) world.Map.AddEffect(MapEffect.Goes, tile.MapSlot);
        state.BlueTiles.Clear();
    }

    private void BurnOnTheBlueTiles()
    {
        if (state.BlueTiles.Count == 0) return;
        foreach (var member in TheLiving)
            if (state.BlueTiles.Any(blue => blue.DeadlyFrom <= clock.Now && blue.Tile.Holds(member.Position.Flat())))
                member.DieOfStatus(StatusId.Bleeding, "stood on a tile lit blue");
    }

    private void Theorems(float bar, float markers, float circles, float stacks)
    {
        clock.Add(bar, () =>
        {
            lala?.Cast(ActionId.ExplosiveTheoremBar, animationLock: BarsHoldHer);
            foreach (var member in TheLiving) lala?.CastFromHelper(AaiLalaActions.ExplosiveTheorem, member);
            Mark(TheLiving, LockonId.Spread);
        });
        clock.Add(markers, () => Mark(BothDps.Select(world.Party.Living), LockonId.Stack));
        clock.Add(circles, () =>
        {
            foreach (var member in TheLiving) lala?.CastFromHelper(AaiLalaActions.TelluricTheorem, member.Position);
        });
        clock.Add(stacks, () => GoOffOn(BothDps));
    }
}
