using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Fru.P4DarklitDragonsong;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P4UsurperOracle.FruP4UsurperOracleState;

namespace AnoMech.Scenarios.Fru.P4UsurperOracle;

public sealed partial class FruP4UsurperOracleLpduAi : IScenarioAi<FruP4UsurperOracleState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float PullRing = 4f;
    private const float AkhRhaiMiddleRing = 1.2f;
    private const float TowerAside = 1.2f;
    private const float TowerRing = 8.3f;
    private const float ConeBaitX = 5.6f;
    private const float ConeBaitZ = 2.6f;
    private const float WaterStackX = 4f;
    private const float NorthWaterZ = -6f;
    private const float SouthWaterZ = 7f;
    private const float SomberBaitX = 17f;
    private const float AwayFromSomberX = 1f;
    private const float AwayFromSomberNorthZ = -5f;
    private const float AwayFromSomberSouthZ = 7f;
    private const float SoloAkhMornZ = 6.5f;

    private static readonly PartyRole[] DpsOrder = [PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];
    private static readonly Vector2[] DarklitLineUp =
    [
        new(-6.1f, 1.9f), new(-6.2f, 3.3f), new(-1.1f, -2.3f), new(1.3f, -2.3f),
        new(-1.7f, 10.4f), new(3.5f, 9.6f), new(6.4f, 6.6f), new(7.4f, 2.7f),
    ];
    private static readonly Vector2 NorthTowerWest = new(-6.2f, -6.3f);
    private static readonly Vector2 NorthTowerEast = new(5.8f, -6.1f);
    private static readonly Vector2 SouthTowerWest = new(-3.9f, 6.6f);
    private static readonly Vector2 SouthTowerEast = new(3.7f, 6.7f);
    private static readonly Vector2 SupportsNorthSpread = new(-13f, 0f);
    private static readonly Vector2 SupportsSouthSpread = new(-6.5f, 0f);
    private static readonly Vector2 DpsNorthSpread = new(7f, 0f);
    private static readonly Vector2 DpsSouthSpread = new(0f, 0f);

    private FruP4UsurperOracleState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;

    internal sealed record Beat(float At, Func<Vector2?[]> Spots, float Jitter = 0.3f, float? ArriveBy = null);

    public void Run(FruP4UsurperOracleState s, SimWorld w)
    {
        state = s;
        world = w;
        var ai = new AiManager(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        var startsAt = state.StartsAt;
        var beats = Beats();
        world.Events.Add(0f, () => PutEveryoneOn(startsAt > 0f
            ? LastSpots.Before(startsAt, beats.Select(beat => (beat.At, beat.Spots)))
            : ThePull()));
        foreach (var beat in beats.Where(beat => clock.Plays(beat.At)))
            ai.Move(clock.RunTime(beat.At), () => AiMove.Create(beat.Spots()).NaturalOrder(), beat.Jitter,
                beat.ArriveBy is { } by ? clock.RunTime(by) : null);
        PlanCrystallizeTime();
    }

    public void Tick(FruP4UsurperOracleState s, SimWorld w, float delta) => TickCrystallizeTime();

    internal IReadOnlyList<Beat> Beats() =>
    [
        new(0f, ThePull),
        new(1.0f, () => Everyone(_ => AkhRhaiStack), ArriveBy: 6.0f),
        new(19.6f, () => Everyone(role => OnTheClock(role, AkhRhaiMiddleRing))),
        new(27.6f, () => Everyone(role => DarklitLineUp[(int)role])),
        new(35.2f, () => Everyone(TowerOrConeBait), ArriveBy: 41.0f),
        new(46.7f, () => Everyone(DarklitSpiritTakerSpread), Jitter: 0.2f, ArriveBy: 48.0f),
        new(49.4f, () => Everyone(WaterStack), ArriveBy: 52.7f),
        new(53.6f, () => Some(role => role == state.SomberDanceTank ? SomberDanceBait(role) : null), Jitter: 0f),
        new(56.8f, () => Some(role => role == state.SomberDanceTank ? null : AwayFromSomberDance(role))),
        new(61.3f, () => Everyone(role => AkhMornSpot(role, 0))),
        new(74.1f, () => Everyone(MornAfahStack)),
        new(CrystallizeAt + 61.7f, () => Everyone(role => AkhMornSpot(role, 1)), ArriveBy: 153.0f),
        new(156.8f, () => Everyone(MornAfahStack)),
    ];

    private FruP4DarklitDragonsongState Darklit => state.Darklit;

    private bool SafeEast => !Darklit.EastWing;

    private float SafeSide => SafeEast ? 1f : -1f;

    private static Vector2?[] ThePull() => Everyone(role => OnTheClock(role, PullRing));

    private Vector2 AkhRhaiStack => state.UsurperOnC ? FruLpdu.WaymarkThree : FruLpdu.WaymarkOne;

    private static Vector2 OnTheClock(PartyRole role, float ring) => FruLpdu.Direction(FruLpdu.Clock(role)) * ring;

    private PartyRole Chained(int link) => Darklit.ChainLink(link).Item1;

    private bool IsChained(PartyRole role) => Enumerable.Range(0, 4).Any(link => Chained(link) == role);

    private bool InNorthTower(PartyRole role) => role == Chained(0) || role == Chained(2);

    private static int WestFirst(PartyRole role) => role.IsDps() ? 2 + Array.IndexOf(DpsOrder, role) : role.IsTank() ? 1 : 0;

    private bool WestInItsTower(PartyRole role)
    {
        var partner = Enumerable.Range(0, 4).Select(Chained).First(other => other != role && InNorthTower(other) == InNorthTower(role));
        return WestFirst(role) < WestFirst(partner);
    }

    private PartyRole FreePartner(PartyRole role) => PerRole.All.First(other => other != role && !IsChained(other) && other.IsDps() == role.IsDps());

    private bool NorthBeforeTheWaters(PartyRole role) => IsChained(role)
        ? InNorthTower(role)
        : role.IsDps() ? WestFirst(role) < WestFirst(FreePartner(role)) : !role.IsTank();

    private bool DarklitNorth(PartyRole role)
    {
        var north = NorthBeforeTheWaters(role);
        if (IsChained(role)) return north;
        var freeWater = Darklit.FreeWater;
        var watersApart = NorthBeforeTheWaters(freeWater) != NorthBeforeTheWaters(Darklit.TetherWater);
        return watersApart || (role != freeWater && FreePartner(role) != freeWater) ? north : !north;
    }

    private Vector2 TowerOrConeBait(PartyRole role)
    {
        var north = DarklitNorth(role);
        if (IsChained(role)) return new(WestInItsTower(role) ? -TowerAside : TowerAside, north ? -TowerRing : TowerRing);
        return new(role.IsDps() ? ConeBaitX : -ConeBaitX, north ? -ConeBaitZ : ConeBaitZ);
    }

    private Vector2 DarklitSpiritTakerSpread(PartyRole role)
    {
        var north = DarklitNorth(role);
        if (IsChained(role))
            return WestInItsTower(role)
                ? north ? NorthTowerWest : SouthTowerWest
                : north ? NorthTowerEast : SouthTowerEast;
        return role.IsDps()
            ? north ? DpsNorthSpread : DpsSouthSpread
            : north ? SupportsNorthSpread : SupportsSouthSpread;
    }

    private Vector2 WaterStack(PartyRole role) => new(SafeSide * WaterStackX, DarklitNorth(role) ? NorthWaterZ : SouthWaterZ);

    private Vector2 SomberDanceBait(PartyRole role) => new(SafeSide * SomberBaitX, WaterStack(role).Y);

    private Vector2 AwayFromSomberDance(PartyRole role)
        => new(-SafeSide * AwayFromSomberX, DarklitNorth(role) ? AwayFromSomberNorthZ : AwayFromSomberSouthZ);

    private Vector2 AkhMornSpot(PartyRole role, int akhMorn) => role == state.AkhMornTank(akhMorn) ? new(0f, SoloAkhMornZ) : Vector2.Zero;

    private static Vector2 MornAfahStack(PartyRole role) => Vector2.Zero;

    private static Vector2?[] Everyone(Func<PartyRole, Vector2> spot)
    {
        var spots = new Vector2?[8];
        foreach (var seat in PerRole.All) spots[(int)seat] = spot(seat);
        return spots;
    }

    private static Vector2?[] Some(Func<PartyRole, Vector2?> spot)
    {
        var spots = new Vector2?[8];
        foreach (var seat in PerRole.All) spots[(int)seat] = spot(seat);
        return spots;
    }

    private void PutEveryoneOn(Vector2?[] spots)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || spots[(int)role] is not { } spot) continue;
            member.StopMoving();
            member.SetPosition(new Placement(new Vector3(spot.X, 0f, spot.Y), 0f).Face(Vector3.Zero));
        }
    }
}
