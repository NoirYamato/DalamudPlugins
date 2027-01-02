using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Swordmaster.AmtSwordmasterConstants;

namespace AnoMech.Scenarios.Amt.Swordmaster;

// The floor and all that falls on it: the edge, the lava, what goes off where the party stood, the heat, the rocks and the bonds.
public sealed partial class AmtSwordmasterScenario
{
    // UNVERIFIED: the lava's to a few tenths.
    private const float TheEdgeTurnsDeadlyAt = 19.1f, LavaRisesAt = 120.9f, LavaSinksAt = 225.2f;

    private void TheFloor()
    {
        FireOnTheFloor(EObjId.BurningEdge, TheEdgeTurnsDeadlyAt);
        clock.Since(TheEdgeTurnsDeadlyAt, () => world.EnforceArenaBoundary(AmtFloors.Whole, "walked off the floor"));
        if (clock.Plays(LavaSinksAt))
        {
            FireOnTheFloor(EObjId.Lava, LavaRisesAt, LavaSinksAt);
            clock.Since(LavaRisesAt, () => world.EnforceArenaBoundary(AmtFloors.InTheLava, "walked into the lava"));
            clock.Add(LavaSinksAt, () => world.EnforceArenaBoundary(AmtFloors.Whole, "walked off the floor"));
        }
        if (state.StartsWith == AmtSwordmasterPart.ThirdQuartering) world.Events.Add(0f, () => HeatGoesDown(AmtSideExtensions.All.Select(side => side.InTheCubby(HeatLiesInACubbyAt))));
        if (state.StartsWith == AmtSwordmasterPart.LargeSwords) world.Events.Add(0f, RocksLand);
        clock.Add(HeatDiesAt, HeatDies);
    }

    // There from the run's start, as the edge and the lava are. One that burns by then is spawned burning: a beat sent before
    // the client has an object's shared group, about a second after the spawn, is lost.
    private void FireOnTheFloor(uint baseId, float flaresUpAt, float goesOutAt = float.PositiveInfinity)
    {
        SimEventObject? fire = null;
        var burns = clock.StartsAt > flaresUpAt;
        world.Events.Add(0f, () => fire = SpawnOnTheFloor(baseId, Vector2.Zero, burns ? Fire.Burns : Fire.IsOut));
        clock.Add(flaresUpAt, () => fire?.PlayBeat(Fire.Burns, Fire.FlaresUp));
        clock.Add(goesOutAt, () => fire?.PlayBeat(Fire.IsOut, Fire.GoesOut));
    }

    private SimEventObject? SpawnOnTheFloor(uint baseId, Vector2 at, ushort state = 0) =>
        world.SpawnEventObject(new EventObjectSpawnConfig { EObjId = baseId, Placement = new Placement(at.OnTheFloor(), 0f), TimelineState = state });

    // -- Echoes and wounds --

    private void EchoingHush(float at, EnemyAction hush) => clock.Add(at, () =>
    {
        TheyGoDownWhereEachStands();
        foreach (var echo in state.Echoes) boss?.CastFromHelper(hush, at: new Placement(echo.OnTheFloor(), 0f));
    });

    private void TheyGoDownWhereEachStands()
    {
        state.Echoes.Clear();
        state.Echoes.AddRange(TheLiving.Select(member => member.Position.Flat()));
    }

    private const float BetweenTwoArms = MathF.PI / 4f;

    // A star is two crosses over each other.
    private void GoOffFromTheEchoes(AmtEcho echo)
    {
        foreach (var from in state.Echoes)
        {
            if (echo == AmtEcho.Orbit)
            {
                boss?.CastFromHelper(AmtSwordmasterActions.EchoingOrbit, at: new Placement(from.OnTheFloor(), 0f));
                continue;
            }
            foreach (var turn in (float[])[0f, BetweenTwoArms])
                boss?.CastFromHelper(AmtSwordmasterActions.EchoingEight, at: new Placement(from.OnTheFloor(), turn));
        }
    }

    // Three at a time: across the middle, then on one side of it, then on the other.
    private void WaitingWounds(float[] at)
    {
        AmtSide?[] rows = [null, state.LastWounds.Across(), state.LastWounds];
        foreach (var (when, row) in at.Zip(rows)) clock.Add(when, () =>
        {
            var middle = (row?.Way() ?? Vector2.Zero) * Geometry.WoundsStandApart;
            var along = new Vector2(state.LastWounds.Way().Y, state.LastWounds.Way().X) * Geometry.WoundsStandApart;
            foreach (var wound in (Vector2[])[middle - along, middle, middle + along])
                boss?.CastFromHelper(AmtSwordmasterActions.WaitingWounds, at: new Placement(wound.OnTheFloor(), 0f));
        });
    }

    private void SilentEight(float bar, float marks, float goesOff, float stars)
    {
        Bar(bar, ActionId.SilentEight);
        ResoundingSilence(marks, goesOff);
        clock.Add(stars, () => GoOffFromTheEchoes(AmtEcho.Eight));
    }

    private void ResoundingSilence(float marks, float goesOff)
    {
        clock.Add(marks, () =>
        {
            foreach (var member in TheLiving) member.AttachLockonVfx(LockonId.Silence);
        });
        clock.Add(goesOff, () =>
        {
            TheyGoDownWhereEachStands();
            foreach (var member in TheLiving) boss?.CastFromHelper(AmtSwordmasterActions.ResoundingSilence, member);
        });
    }

    // -- Silent Heat --

    private const float HeatBurnsFrom = 153.0f, HeatDiesAt = 195.1f;
    private const float HeatLiesInACubbyAt = 18.5f;
    // UNVERIFIED: both.
    private const float HeatKillsAfter = 2.5f, BurnsOutOfTheHeatFor = 15f;

    private readonly Dictionary<SimCharacter, float> inTheHeatSince = [];
    private readonly List<SimEventObject?> heat = [];

    private void SilentHeat(float bar, float marks, float bind, float goesOff)
    {
        Bar(bar, ActionId.SilentHeat);
        clock.Add(bind, () =>
        {
            foreach (var member in TheLiving) Bind(member);
        });
        ResoundingSilence(marks, goesOff);
        clock.Add(goesOff, () => HeatGoesDown(state.Echoes));
    }

    private void HeatGoesDown(IEnumerable<Vector2> at)
    {
        heat.Clear();
        state.Heat.Clear();
        state.Heat.AddRange(at);
        heat.AddRange(state.Heat.Select(spot => SpawnOnTheFloor(EObjId.SilentHeat, spot)));
    }

    private void HeatDies()
    {
        heat.ForEach(one => one?.BurnOut());
        state.Heat.Clear();
    }

    private void TheHeat()
    {
        if (clock.Now < HeatBurnsFrom) return;
        foreach (var member in TheLiving)
        {
            var stands = state.Heat.Any(spot => Vector2.Distance(spot, member.Position.Flat()) <= Geometry.SilentHeatReaches);
            if (stands && inTheHeatSince.TryAdd(member, clock.Now))
            {
                member.AddStatus(StatusId.BleedsInTheHeat);
                mistakes.Tell([member], "stood in what Silent Heat left on the floor");
            }
            else if (!stands && inTheHeatSince.Remove(member))
            {
                member.RemoveStatus(StatusId.BleedsInTheHeat);
                member.AddStatus(StatusId.BleedsOutOfTheHeat, BurnsOutOfTheHeatFor);
            }
            else if (stands && clock.Now - inTheHeatSince[member] >= HeatKillsAfter)
            {
                inTheHeatSince[member] = clock.Now;
                member.Die(SimCharacterDeathExtensions.Environment, "stayed in what Silent Heat left on the floor");
            }
        }
    }

    // -- The rocks --

    private const float TheTwoThatStayAt = 235.18f, TheyLandAt = 238.16f;

    private void Plummets()
    {
        foreach (var plummet in state.Plummets)
            clock.Add(plummet.Bar, () => boss?.CastFromHelper(plummet.Rock, at: new Placement(plummet.Falls.OnTheFloor(), 0f)));
        clock.Add(TheTwoThatStayAt, () =>
        {
            foreach (var rock in RocksStand()) boss?.CastFromHelper(AmtSwordmasterActions.FallingRock, at: rock);
        });
        clock.Add(TheyLandAt, RocksLand);
    }

    private IEnumerable<Placement> RocksStand() => state.Rocks.Select(way => new Placement((way * Geometry.RocksStandAt).OnTheFloor(), 0f));

    private readonly List<(SimEnemy Rock, SimEventObject? Fire)> rocks = [];

    private void RocksLand()
    {
        rocks.Clear();
        itsHealth.Clear();
        state.StandingRocks.Clear();
        foreach (var stands in RocksStand())
        {
            // On the players' side in the game's data.
            if (SpawnProp(BNpcBaseId.Rock, BNpcNameId.Rock, stands, targetable: true, isHostile: false) is not { } rock) continue;
            rocks.Add((rock, SpawnOnTheFloor(EObjId.FireUnderARock, stands.Position.Flat())));
            itsHealth[rock] = 1f;
            state.StandingRocks.Add(rock);
        }
    }

    // Of a rock's health, by a cone of his and by each large sword that runs over it, so that the last wave's second breaks it.
    private const float ACone = 0.03f, ALargeSword = 0.12f;
    private const float ABrokenRockLies = 1f;

    // An arm of a star that runs over a rock's middle breaks it.
    private void WearTheRocksDown(ActionResolved by)
    {
        foreach (var rock in state.StandingRocks.ToList())
        {
            var takes = by.Action.ActionId switch
            {
                ActionId.LashOfLight when by.NpcHits.Contains(rock) => ACone,
                ActionId.LargeWillOfTheUnderworld when by.NpcHits.Contains(rock) => ALargeSword,
                ActionId.EchoingEight when IsUnderAnArm(rock, by.Origin) => 1f,
                _ => 0f,
            };
            if (takes > 0f) world.Events.Add(by.Action.Timing.ImpactDelay, () => Loses(rock, takes));
        }
    }

    private static bool IsUnderAnArm(SimEnemy rock, Placement cross)
    {
        const float halfAnArm = 4f;
        var off = Vector2.Transform((rock.Position - cross.Position).Flat(), Matrix3x2.CreateRotation(cross.Rotation));
        return MathF.Min(MathF.Abs(off.X), MathF.Abs(off.Y)) <= halfAnArm;
    }

    private readonly Dictionary<SimEnemy, float> itsHealth = [];

    private void Loses(SimEnemy rock, float share)
    {
        if (!state.StandingRocks.Contains(rock)) return;
        var left = itsHealth[rock] -= share;
        if (left > 0f)
        {
            rock.ShowHealth(left);
            return;
        }
        state.StandingRocks.Remove(rock);
        rock.Defeat(ABrokenRockLies);
        foreach (var (_, fire) in rocks.Where(one => one.Rock == rock)) fire?.BurnOut();
    }

    private void TheFires()
    {
        foreach (var rock in state.StandingRocks)
        foreach (var member in TheLiving)
            if (member.Position.FlatDistance(rock.Position) <= Geometry.FireUnderARockReaches)
                member.Die(SimCharacterDeathExtensions.Environment, "stood in the fire under a rock");
    }

    // -- Steelsbreath Bonds --

    private void Bonds(float marks, float take)
    {
        clock.Add(marks, () =>
        {
            boss?.Cast(ActionId.SteelsbreathBonds);
            foreach (var member in TheLiving) member.AttachLockonVfx(LockonId.Bonds);
        });
        clock.Add(take, () =>
        {
            foreach (var (one, other) in state.Bonds)
            {
                var (first, second) = (world.Party.Living(one), world.Party.Living(other));
                if (first is not null && second is not null)
                    world.Tether(first, second, TetherId.Bonds, Geometry.BondsHoldFor).BreaksWhen(bond => bond.StretchGt(Geometry.BondsSnapPast));
                else Scream(first, second);
            }
        });
    }

    // At whoever of the two is left.
    private void Scream(params SimCharacter?[] bound)
    {
        foreach (var end in bound)
            if (end is not null && end.IsAlive()) boss?.CastFromHelper(AmtSwordmasterActions.SteelScream, end);
    }
}
