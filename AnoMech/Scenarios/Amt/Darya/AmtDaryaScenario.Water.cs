using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Darya.AmtDaryaConstants;

namespace AnoMech.Scenarios.Amt.Darya;

// The marches, the puddles, the walls and crosses, the rings and bubbles, the deadly tiles and the shackles.
public sealed partial class AmtDaryaScenario
{
    private const float MarchesFor = 3f, MarchesFar = 18f, ReadiesTheMarch = 1f;

    private void AlluringOrder(AmtDaryaOrder order, float bar, float statuses, float marchesAfter, float marksLast, float tidalspout)
    {
        clock.Add(bar, () => darya?.Cast(AmtDaryaActions.AlluringOrder));
        clock.Add(statuses, () =>
        {
            foreach (var (role, arrow) in order.Arrows) world.Party.Living(role)?.AddStatus(StatusOf(arrow), marchesAfter);
            foreach (var role in order.Marked) world.Party.Living(role)?.AddStatus(StatusId.TidalspoutTarget, marksLast);
        });
        March(order, statuses + marchesAfter);
        clock.Add(tidalspout, () => AtThose(AmtDaryaActions.Tidalspout, order.Marked));
    }

    private void AtThose(EnemyAction action, IEnumerable<PartyRole> roles)
    {
        foreach (var role in roles)
            if (world.Party.Living(role) is { } member) darya?.CastFromHelper(action, member);
    }

    private static ushort StatusOf(AmtDaryaArrow arrow) => arrow switch
    {
        AmtDaryaArrow.Forward => StatusId.ForwardMarch,
        AmtDaryaArrow.Back => StatusId.AboutFace,
        AmtDaryaArrow.Left => StatusId.LeftFace,
        _ => StatusId.RightFace,
    };

    private static ushort ParamOf(AmtDaryaArrow arrow) => arrow switch
    {
        AmtDaryaArrow.Forward => StatusParam.MarchesForward,
        AmtDaryaArrow.Back => StatusParam.MarchesBack,
        AmtDaryaArrow.Left => StatusParam.MarchesLeft,
        _ => StatusParam.MarchesRight,
    };

    private void March(AmtDaryaOrder order, float at)
    {
        var marches = new List<(SimCharacter Member, AmtDaryaArrow Arrow, ForcedMarch March)>();
        clock.Add(at - ReadiesTheMarch, () =>
        {
            foreach (var (role, arrow) in order.Arrows)
                if (world.Party.Living(role) is { } member) marches.Add((member, arrow, ForcedMarch.Ready(world, member)));
        });
        clock.Add(at, () =>
        {
            foreach (var (member, arrow, march) in marches.Where(one => one.Member.IsAlive()))
            {
                member.RemoveStatus(StatusOf(arrow));
                member.AddStatus(StatusId.ForcedMarch, MarchesFor, ParamOf(arrow));
                march.SetOff(member.Rotation + arrow.Turn(), MarchesFar, MarchesFor);
            }
        });
        clock.Add(at + MarchesFor, () => marches.ForEach(one => one.March.End()));
    }

    // UNVERIFIED: when each thing on the floor comes and goes.
    private void SwimmingInTheAir(float looks, float bar, float puddles, float hydrofall)
    {
        clock.Add(looks, () =>
        {
            StandStill();
            darya?.TurnTo(state.LooksTo.Facing());
        });
        Bar(bar, ActionId.SwimmingInTheAir);
        List<SimEventObject?> up = [];
        clock.Add(puddles, () => up = OnTheFloor(EObjId.Puddle, state.Puddles));
        clock.Add(hydrofall, () =>
        {
            foreach (var puddle in state.Puddles) FromHelper(AmtDaryaActions.Hydrofall, FlatOn(puddle));
        });
        clock.Add(hydrofall + 1f, () => up.ForEach(puddle => puddle?.FadeAway()));
    }

    private static Placement FlatOn(Vector2 spot) => new(spot.OnTheFloor(), Geometry.South);

    private List<SimEventObject?> OnTheFloor(uint eObjId, IEnumerable<Vector2> spots) =>
        spots.Select(spot => world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = eObjId, Placement = FlatOn(spot) })).ToList();

    // -- Ceaseless Current --

    private void CeaselessCurrent(float bar, float first, IReadOnlyList<float> next)
    {
        Bar(bar, ActionId.CeaselessCurrentBar);
        var from = state.WallsStartAt.Way();
        float[] facings = [from.X < 0f ? Geometry.East : Geometry.West, from.Y < 0f ? Geometry.South : Geometry.North];
        foreach (var facing in facings)
        {
            var row = new Placement(Vector3.Zero, facing).MoveForward(-Geometry.LastTile * Geometry.TileWide);
            clock.Add(first, () => FromHelper(AmtDaryaActions.FirstWall, row.MoveForward(-Geometry.HalfATile)));
            for (var step = 0; step < next.Count; step++)
            {
                var stands = row.MoveForward((step + 1) * Geometry.TileWide);
                clock.Add(next[step], () => FromHelper(AmtDaryaActions.NextWall, stands));
            }
        }
    }

    private void CrossCurrent(float marks, float hit)
    {
        clock.Add(marks, () =>
        {
            MarkEachLiving(LockonId.CrossCurrent);
            foreach (var member in TheLiving) darya?.CastFromHelper(ActionId.CrossCurrentBar, member);
        });
        clock.Add(hit, () =>
        {
            foreach (var tile in TheirTiles) FromHelper(AmtDaryaActions.CrossCurrent, tile.Placement);
        });
    }

    private List<AmtDaryaTile> TheirTiles => TheLiving.Select(member => AmtDaryaTile.Under(member.Position.Flat())).ToList();

    // -- Sunken Treasure --

    private static List<Vector2> RingsAt(float standOut) => Enum.GetValues<AmtDaryaCorner>().Select(corner => corner.Way() * standOut).ToList();

    private static Vector2 BubbleAt(AmtDaryaWall wall) => wall.Way() * 12f;

    private static List<Vector2> BubblesOnThatSide(AmtDaryaWall wall, float side) =>
        [.. new[] { -1f, 1f }.Select(aside => (wall.Way() * side + new Vector2(wall.Way().Y, wall.Way().X) * aside) * 8f)];

    private const float CracksBeforeItBursts = 10.2f;
    // UNVERIFIED.
    private const float CracksAgainAfter = 3f;

    private void SunkenTreasure(float bar, float shows, List<Vector2> rings, List<Vector2> first, List<Vector2> last, float bursts, float lastBursts)
    {
        Bar(bar, ActionId.SunkenTreasure);
        Bursts(EObjId.Ring, rings, AmtDaryaActions.RingBursts, shows, bursts);
        Bursts(EObjId.Bubble, first, AmtDaryaActions.BubbleBursts, shows, bursts);
        Bursts(EObjId.Bubble, last, AmtDaryaActions.BubbleBursts, shows + ComesAfterTheOneBefore, lastBursts);
    }

    private void Bursts(uint eObjId, List<Vector2> spots, EnemyAction action, float shows, float at)
    {
        List<SimEventObject?> up = [];
        clock.Add(shows, () => up = OnTheFloor(eObjId, spots));
        clock.Add(at - CracksBeforeItBursts, () => up.ForEach(one => one?.PlayBeat(Beat.Cracks, Beat.CracksMask)));
        clock.Add(at - CracksBeforeItBursts + CracksAgainAfter, () => up.ForEach(one => one?.PlayBeat(Beat.CracksAgain, Beat.CracksAgainMask)));
        clock.Add(at, () =>
        {
            foreach (var spot in spots) FromHelper(action, FlatOn(spot));
            up.ForEach(Goes);
        });
    }

    // Its beat is what tells others that it is gone.
    private static void Goes(SimEventObject? one)
    {
        one?.PlayBeat(Beat.Goes, Beat.GoesMask);
        one?.FadeAway();
    }

    // -- Aqua Spear --

    // UNVERIFIED: how soon after the hit a tile kills, and when they go.
    private const float TheTilesKillFrom = 195.3f;
    internal const float TheTilesGoAt = 273.0f;

    private void AquaSpear(float bar, float marks, float hit)
    {
        Bar(bar, ActionId.AquaSpearBar);
        clock.Add(marks, () =>
        {
            foreach (var tile in AmtDaryaState.SpearsTiles) darya?.CastFromHelper(ActionId.AquaSpearOnATile, at: tile.NorthEdge);
            MarkEachLiving(LockonId.AquaSpear);
            foreach (var member in TheLiving) darya?.CastFromHelper(ActionId.AquaSpearOnAPlayer, member);
        });

        List<AmtDaryaTile> tiles = [];
        List<SimEventObject?> shown = [];
        clock.Add(hit, () =>
        {
            tiles = [.. AmtDaryaState.SpearsTiles, .. TheirTiles];
            foreach (var tile in tiles) FromHelper(AmtDaryaActions.AquaSpear, tile.Placement);
        });
        if (state.StartsAt >= TheTilesGoAt) return;
        clock.Since(hit, () =>
        {
            if (tiles.Count == 0) tiles = [.. AmtDaryaState.SpearsTiles, .. AmtDaryaState.ThePartysTiles];
            shown = OnTheFloor(EObjId.Tile, tiles.Distinct().Select(tile => tile.Middle));
        });
        clock.Since(TheTilesKillFrom, () => state.DeadlyTiles.AddRange(tiles.Distinct()));
        clock.Add(TheTilesGoAt, () =>
        {
            state.DeadlyTiles.Clear();
            shown.ForEach(Goes);
        });
    }

    private readonly HashSet<SimCharacter> onADeadlyTile = [];

    // Once each time they step on one, however long they live on there.
    private void KillOnTheDeadlyTiles()
    {
        if (state.DeadlyTiles.Count == 0) onADeadlyTile.Clear();
        else
            foreach (var member in TheLiving)
                if (!state.DeadlyTiles.Any(tile => tile.Holds(member.Position.Flat()))) onADeadlyTile.Remove(member);
                else if (onADeadlyTile.Add(member)) member.Die(ActionId.AquaSpear, "stepped on a tile it had hit");
    }

    private void AquaBall(float bar, IReadOnlyList<float> drops)
    {
        Bar(bar, ActionId.AquaBallBar);
        foreach (var drop in drops)
            clock.Add(drop, () =>
            {
                foreach (var member in TheLiving) darya?.CastFromHelper(AmtDaryaActions.AquaBall, member.Position);
            });
    }

    // -- Sea Shackles --

    private const float NearShoreAtLeast = 10f;
    // UNVERIFIED: how far from each other Far Shore's two may be.
    private const float FarShoreAtMost = 5f;
    private const float LooksAtTheShacklesEvery = 0.2f, TheyHurtEvery = 1.2f;
    private const float HydrobulletTargetLasts = 22f;

    // One's fall frees the other, and hurts it once as it does, however well the two stood.
    private void SeaShackles(float bar, float ties, float judges, float hurts, float until, float hydrobullet)
    {
        Bar(bar, ActionId.SeaShackles);
        foreach (var pair in state.Shackles)
        {
            SimTether? tether = null;
            var (areTied, shownInOrder) = (false, false);
            var status = pair.Shackle == AmtDaryaShackle.NearShore ? StatusId.NearShoreShackles : StatusId.FarShoreShackles;
            clock.Add(ties, () =>
            {
                if (!StandTogether()) return;
                foreach (var role in pair.Both) world.Party.Living(role)?.AddStatus(status, until - ties);
                (areTied, tether) = (true, Tie(inOrder: false));
            });
            clock.Add(ties, () => world.Party.Living(pair.Marked)?.AddStatus(StatusId.HydrobulletTarget, HydrobulletTargetLasts));
            clock.Every(LooksAtTheShacklesEvery, ties, until, () =>
            {
                if (!areTied || StandTogether()) return;
                areTied = false;
                tether?.Despawn();
                foreach (var role in pair.Both) world.Party.Living(role)?.RemoveStatus(status);
                AtThose(AmtDaryaActions.Explosion, pair.Both);
            });
            clock.Every(LooksAtTheShacklesEvery, judges, until, () =>
            {
                if (tether is not { IsActive: true } || IsInOrder(pair) == shownInOrder) return;
                shownInOrder = !shownInOrder;
                tether.Despawn();
                tether = Tie(shownInOrder);
            });
            clock.Every(TheyHurtEvery, hurts, until, () =>
            {
                if (tether is { IsActive: true } && !IsInOrder(pair)) AtThose(AmtDaryaActions.Explosion, pair.Both);
            });
            continue;

            bool StandTogether() => pair.Both.All(role => world.Party.Living(role) is not null);

            SimTether? Tie(bool inOrder) => world.Party.Living(pair.Marked) is { } one && world.Party.Living(pair.Other) is { } other
                ? world.Tether(one, other, inOrder ? TetherId.InOrder : pair.Shackle == AmtDaryaShackle.NearShore ? TetherId.NearShore : TetherId.FarShore, until - clock.Now)
                : null;
        }
        clock.Add(hydrobullet, () => AtThose(AmtDaryaActions.LastHydrobullet, state.Shackles.Select(pair => pair.Marked)));
    }

    private bool IsInOrder(AmtDaryaPair pair)
    {
        if (world.Party.Get(pair.Marked) is not { } one || world.Party.Get(pair.Other) is not { } other) return true;
        var apart = one.Position.FlatDistance(other.Position);
        return pair.Shackle == AmtDaryaShackle.NearShore ? apart >= NearShoreAtLeast : apart <= FarShoreAtMost;
    }
}
