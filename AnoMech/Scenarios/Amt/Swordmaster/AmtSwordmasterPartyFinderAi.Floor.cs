using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Swordmaster.AmtSwordmasterConstants;

namespace AnoMech.Scenarios.Amt.Swordmaster;

public sealed partial class AmtSwordmasterPartyFinderAi
{
    private const float LavaIsAboutToRise = 118f, LavaIsGone = 225.4f, HeatIsLit = 152.9f, HeatIsOut = 195.12f;
    private const float RocksAreAboutToLand = 235.4f, RocksAreGone = 299.1f;
    private const float KeepsOffTheLava = 0.6f, KeepsOffAFire = 0.6f, KeepsOffTheHeat = 0.8f;

    private WayRound? ways;
    private (bool Lava, bool Heat, int Rocks) waysAreFor;

    private void ForgetTheFloor()
    {
        ways = null;
        pastTheRocks = null;
        fromWhereTheyWentDown.Clear();
    }

    private WayRound WaysOverTheFloor()
    {
        var now = clock.Now;
        var lava = now is >= LavaIsAboutToRise and < LavaIsGone;
        var heat = now is >= HeatIsLit and < HeatIsOut;
        var fires = now is >= RocksAreAboutToLand and < RocksAreGone ? RocksOnTheFloor() : [];
        var wanted = (lava, heat, fires.Count);
        if (ways is not null && waysAreFor == wanted) return ways;
        waysAreFor = wanted;
        List<Hole> holes = [.. fires.Select(rock => new Hole(rock, Geometry.FireUnderARockReaches)), .. (heat ? state.Heat : []).Select(spot => new Hole(spot, Geometry.SilentHeatReaches))];
        return ways = lava
            ? new WayRound(AmtFloors.InTheLava, AmtFloors.InTheLava.Bends(KeepsOffTheLava + 0.1f), holes, heat ? KeepsOffTheHeat : KeepsOffTheLava)
            : new WayRound(AmtFloors.Whole, [], holes, KeepsOffAFire);
    }

    private IReadOnlyList<Vector2> RocksOnTheFloor() => clock.Now < TheRocksHaveLanded
        ? state.Rocks.Select(way => way * Geometry.RocksStandAt).ToList()
        : state.StandingRocks.Select(rock => rock.Position.Flat()).ToList();

    private const float TheRocksHaveLanded = 238.3f;
    private const float BetweenTheArms = 14.4f, ClearOfTheHush = 10.2f;
    private const float RoomToSpare = 0.7f;

    private readonly Dictionary<float, ClearFloor> fromWhereTheyWentDown = [];

    private Vector2 ClearOf(float order, Vector2 wish, params uint[] areas)
    {
        if (!fromWhereTheyWentDown.TryGetValue(order, out var floor))
            fromWhereTheyWentDown[order] = floor = new ClearFloor(areas.SelectMany(Places).ToList(), AmtFloors.Whole, Vector2.Zero, 18f, 0.5f, RoomToSpare);
        return floor.Nearest(wish);
    }

    private IEnumerable<AoeQuery> Places(uint area) => state.Echoes.SelectMany(echo => area switch
    {
        ActionId.EchoingEight => new[] { 0f, MathF.PI / 4f }.Select(turn => new AoeQuery(area, new Placement(echo.OnTheFloor(), turn))),
        ActionId.EchoingOrbit => [new AoeQuery(area, new Placement(echo.OnTheFloor(), 0f), size: Geometry.RingSpares)],
        _ => [new AoeQuery(area, new Placement(echo.OnTheFloor(), 0f))],
    });

    private Vector2 WhereTheyWentDown => state.Echoes.Count == 0 ? Vector2.Zero : state.Echoes.Aggregate(Vector2.Zero, (sum, echo) => sum + echo) / state.Echoes.Count;

    private void TheFirstEchoes()
    {
        From(55.3f, role => Together(role, HumanAt(Vector2.Zero)));
        if (state.FirstEcho == AmtEcho.Orbit)
        {
            From(63.45f, role => ClearOf(63.45f, WhereTheyWentDown + Vector2.Normalize(Quarter(role)) * ClearOfTheHush, ActionId.EchoingHush));
            From(67.05f, role => Together(role, WhereTheyWentDown));
        }
        else From(63.45f, role => ClearOf(63.45f, WhereTheyWentDown + ALittleOffTheWall(role) * BetweenTheArms, ActionId.EchoingHush, ActionId.EchoingEight));
    }

    private Vector2 HumanAt(Vector2 spot) => Human is not null && Vector2.Distance(goesTo, spot) < AStepOffItsSpot ? goesTo : spot;

    private static Vector2 ALittleOffTheWall(PartyRole role) => new Vector2(MathF.Sin(MathF.PI / 8f), MathF.Cos(MathF.PI / 8f)) * Quarter(role);

    private const float ByTheLastWounds = 8.7f, BetweenTwoWounds = 6.65f, InTheFirstWounds = 3.5f;

    private void WaitingWounds()
    {
        From(70.85f, role => BesideTheLast(role, ByTheLastWounds));
        From(74.7f, role => BesideTheLast(role, InTheFirstWounds));

        Vector2 BesideTheLast(PartyRole role, float out_) => state.LastWounds.IsEastOrWest()
            ? new Vector2(state.LastWounds.Way().X * out_, Quarter(role).Y * BetweenTwoWounds)
            : new Vector2(Quarter(role).X * BetweenTwoWounds, state.LastWounds.Way().Y * out_);
    }

    private static readonly IReadOnlyDictionary<PartyRole, Vector2> Tiles = new Dictionary<PartyRole, Vector2>
    {
        [PartyRole.MainTank] = new(-7f, -15f),
        [PartyRole.MeleeDpsA] = new(7f, -15f),
        [PartyRole.RegenHealer] = new(-7f, 17f),
        [PartyRole.PhysRangedDps] = new(7f, 17f),
    };

    private const float TheHumanHasPickedATile = 88.5f;

    private void SilentEight()
    {
        From(86.0f, role => TileOf(role));
        From(94.27f, role => ClearOf(94.27f, new Vector2(0f, 1f) + Quarter(role) * new Vector2(Shoulder, 1.5f), ActionId.EchoingEight));
    }

    private Vector2 TileOf(PartyRole role)
    {
        if (Human is not { } human || clock.Now < TheHumanHasPickedATile) return Tiles[role];
        var taken = TheOneItTakes(goesTo, [.. Tiles.Select(tile => (tile.Key, tile.Value))]);
        return Tiles[role == taken ? human : role];
    }

    private static readonly Vector2 DeepInTheCorner = new(16.5f, 13.5f);

    private Vector2 SafeCorner => state.PlummetAt.Across().Way();

    private const float SeesARockAfter = 0.6f, AllRocksAreDown = 235.3f;

    private WalkPlan? pastTheRocks;
    private int rocksSeen;

    private void Plummets()
    {
        From(226.8f, role => PastTheRocks().Toward(Spot(role), clock.Now));
        From(AllRocksAreDown, role => Together(role, SafeCorner * DeepInTheCorner));
    }

    private WalkPlan PastTheRocks()
    {
        var seen = state.Plummets.Where(rock => !rock.IsTheLargest && clock.Now >= rock.Bar + SeesARockAfter).ToList();
        if (pastTheRocks is not null && rocksSeen == seen.Count) return pastTheRocks;
        rocksSeen = seen.Count;
        return pastTheRocks = new WalkPlan(
            seen.Select(rock => Danger.Circle(rock.Bar + rock.Rock.ReleasesAfter(), rock.Falls,
                rock.Rock.ActionId == ActionId.LargePlummet ? Geometry.LargePlummetReaches : Geometry.SmallPlummetReaches)).ToList(),
            AmtFloors.Whole, Geometry.Wall, clock.Now, spot => Vector2.Distance(spot, SafeCorner * DeepInTheCorner));
    }

    private Vector2 TowardTheRanged
    {
        get
        {
            var corner = Vector2.Normalize(SafeCorner);
            return state.Rocks.Contains(SafeCorner) ? new Vector2(corner.Y, -corner.X) : corner;
        }
    }

    private const float IntoTheCorner = 25f;
    private const float RunsApartFrom = 241.95f, HasChosenACorner = 4f;

    private void Bonds()
    {
        From(236.3f, role => TowardTheRanged * role switch
        {
            PartyRole.MainTank => -7.4f,
            PartyRole.MeleeDpsA => -2.9f,
            PartyRole.RegenHealer => 3f,
            _ => 7.7f,
        });
        From(RunsApartFrom, role => TowardTheRanged * CornerOf(role) * IntoTheCorner);
    }

    private float CornerOf(PartyRole role)
    {
        var pair = state.Bonds.Single(bond => bond.One == role || bond.Other == role);
        var other = pair.One == role ? pair.Other : pair.One;
        if (Human == other && Vector2.Dot(goesTo, TowardTheRanged) is var goes && MathF.Abs(goes) > HasChosenACorner) return -MathF.Sign(goes);
        return role switch
        {
            PartyRole.MainTank => -1f,
            PartyRole.PhysRangedDps => 1f,
            _ => other switch
            {
                PartyRole.MainTank => 1f,
                PartyRole.PhysRangedDps => -1f,
                _ => role == PartyRole.MeleeDpsA ? -1f : 1f,
            },
        };
    }

    private void TheLastEchoes()
    {
        From(247.65f, role => ClearOf(247.65f, BesideTheDiagonal(role), ActionId.EchoingHush, ActionId.EchoingEight));
        From(254.75f, OffTheRocks);
    }

    private Vector2 BesideTheDiagonal(PartyRole role)
    {
        var along = TowardTheRanged * (Vector2.Dot(Spot(role), TowardTheRanged) >= 0f ? 1f : -1f);
        var aside = new Vector2(along.Y, -along.X) * (role is PartyRole.MainTank or PartyRole.RegenHealer ? 1f : -1f);
        return along * 6.4f + aside * 5.65f;
    }

    private Vector2? OffTheRocks(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(0f, -4.8f),
        PartyRole.MeleeDpsA => new(4.8f, 0f),
        PartyRole.RegenHealer => new(-4.8f, 0f),
        _ => new(0f, 4.8f),
    };
}
