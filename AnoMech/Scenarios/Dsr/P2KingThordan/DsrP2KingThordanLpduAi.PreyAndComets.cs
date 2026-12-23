using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2Constants;
using static AnoMech.Scenarios.Dsr.P2KingThordan.DsrP2KingThordanState;

namespace AnoMech.Scenarios.Dsr.P2KingThordan;

public sealed partial class DsrP2KingThordanLpduAi
{
    private const float PairsOut = 10.9f;
    private const float WallRun = 19.7f;
    private const float RidesFrom = 2.3f;
    private const float InnerTowerSpotOut = 3.6f;
    private const float OuterTowerSpotOut = 18.8f;
    private const float PastTheFire = 13f;
    private const float PastTheIce = 19.5f;
    private const float OnTheFarSideBy = 2f;
    private const float KeepsBehindTheOtherBy = 38f;
    private const float ShortestRun = 96f;
    private const float ClearOfAComet = 5.35f;
    private const float AStepRound = 15f;

    private static readonly IReadOnlyList<float> RunTurns = [0f, 22f, 45f, 69f, 94f, 118f, 142f];

    private Dictionary<PartyRole, int> iceAt = [];
    private Dictionary<PartyRole, DsrP2Tower> towerOf = [];
    private Dictionary<PartyRole, int> secondAt = [];
    private readonly Dictionary<PartyRole, (float From, float Turn)> runs = [];
    private Vector2? humanStood;
    private int wavesRun;

    private void ForgetThePrey()
    {
        iceAt = PerRole.All.ToDictionary(role => role, Home);
        towerOf = [];
        secondAt = [];
        runs.Clear();
        humanStood = null;
        wavesRun = 0;
    }

    private void SecondHalfOfSanctity()
    {
        clock.Add(117.75f, () => Everyone(role => Compass.Polar(Home(role) * 90f, PairsOut), 0.2f));
        clock.Every(0.3f, 122.10f, 129.20f, TakeTheCardinals);
        clock.Add(129.50f, DealTheTowers);
        clock.Every(0.2f, 129.55f, 133.30f, TakeTheFirstTowers);
        clock.Add(133.70f, DealTheSecondTowers);
        for (var wave = 0; wave < CometsAppearAt.Count; wave++)
        {
            var which = wave;
            clock.Add(CometsAppearAt[wave] + 0.06f, () => RunOn(which));
        }
        clock.Every(0.2f, 133.75f, 146.60f, TakeTheSecondTowers);
        clock.Add(142.90f, () => ai.Kbi(0f, PerRole.All.Where(role => world.Party.IsBotDriven(role) && At(world.Party.Living(role)).Length() > 10f).ToList()));
    }

    private void TakeTheCardinals()
    {
        iceAt = CardinalsFor(state.Prey).ToDictionary(one => one.Key, one => one.Value);
        if (world.Party.FirstHuman is { } human)
        {
            var stands = At(world.Party.Living(human));
            var cardinal = Enumerable.Range(0, 4).OrderBy(one => Vector2.Distance(stands, Compass.Polar(one * 90f, PairsOut))).First();
            if (cardinal != iceAt[human] && Vector2.Distance(stands, Compass.Polar(cardinal * 90f, PairsOut)) < 5f)
            {
                var other = iceAt.First(one => one.Key != human && IsASupport(one.Key) == IsASupport(human) && one.Value == cardinal).Key;
                (iceAt[other], iceAt[human]) = (iceAt[human], cardinal);
            }
        }
        Everyone(role => Compass.Polar(iceAt[role] * 90f, PairsOut), 0.2f);
    }

    private float FromTheCardinal(PartyRole role, DsrP2Tower tower) => MathF.Round(Turn(iceAt[role] * 90f, tower.Degrees));

    private List<DsrP2Tower> OuterTowersOf(PartyRole role)
        => state.Towers.Where(tower => tower.Quadrant == iceAt[role]).OrderBy(tower => FromTheCardinal(role, tower) switch { 0f => 0, < 0f => 1, _ => 2 }).ToList();

    private bool WithThePrey(PartyRole role) => IsASupport(role) == (state.PreyOn == DsrP2PreyOn.Supports);

    private void DealTheTowers()
    {
        towerOf = [];
        humanStood = null;
        var prey = state.Prey.Order().ToList();
        var pairs = from one in OuterTowersOf(prey[0]) from other in OuterTowersOf(prey[1]) where one != other select (one, other);
        if (pairs.OrderByDescending(pair => MathF.Round(MathF.Abs(Turn(pair.one.Degrees, pair.other.Degrees)))).Cast<(DsrP2Tower, DsrP2Tower)?>().FirstOrDefault() is { } apart)
            (towerOf[prey[0]], towerOf[prey[1]]) = apart;
        foreach (var role in PerRole.All.Where(role => !towerOf.ContainsKey(role)).OrderBy(role => WithThePrey(role) ? 0 : 1))
            if (OuterTowersOf(role).Where(tower => !towerOf.ContainsValue(tower)).Cast<DsrP2Tower?>().FirstOrDefault() is { } outer)
                towerOf[role] = outer;
        var inside = PerRole.All.Where(role => !towerOf.ContainsKey(role)).ToList();
        var left = state.Towers.Where(tower => !towerOf.ContainsValue(tower)).ToList();
        foreach (var (role, tower) in Cheapest(inside, left, InnerCost)) towerOf[role] = tower;
    }

    private float InnerCost(PartyRole role, DsrP2Tower tower) => FromTheCardinal(role, tower) switch
    {
        45f => 0f,
        -45f => 1f,
        135f => 1.6f,
        -135f => 2.5f,
        _ => 6f,
    };

    private static Vector2 TowerSpot(DsrP2Tower tower)
    {
        if (tower.Quadrant is not { } quadrant) return Compass.Polar(tower.Degrees, InnerTowerSpotOut);
        var turn = MathF.Round(Turn(quadrant * 90f, tower.Degrees));
        return Compass.Polar(quadrant * 90f + MathF.Sign(turn) * 25f, OuterTowerSpotOut);
    }

    private void TakeTheFirstTowers()
    {
        if (world.Party.FirstHuman is { } human && towerOf.ContainsKey(human) && HeadsFor(human) is { } theirs) Swap(towerOf, human, theirs);
        Everyone(role => towerOf.TryGetValue(role, out var tower) ? OnTheWayTo(tower, At(world.Party.Living(role))) : null, 0.12f);
    }

    private static Vector2 OnTheWayTo(DsrP2Tower tower, Vector2 stands)
    {
        if (tower.Quadrant is not { } quadrant) return TowerSpot(tower);
        var cardinal = quadrant * 90f;
        if (stands.Length() < PastTheFire - 0.4f) return Compass.Polar(cardinal, PastTheFire);
        var acrossTheIce = MathF.Sign(MathF.Round(Turn(cardinal, tower.Degrees))) * Turn(cardinal, Bearing(stands)) < -OnTheFarSideBy;
        return acrossTheIce ? Compass.Polar(cardinal, PastTheIce) : TowerSpot(tower);
    }

    private DsrP2Tower? HeadsFor(PartyRole human)
    {
        var stands = At(world.Party.Living(human));
        var way = humanStood is { } stood ? stands - stood : Vector2.Zero;
        var stopped = StoppedSinceTheLastLook(stands);
        var nearest = state.Towers.OrderBy(tower => Vector2.Distance(stands, tower.Position.Flat())).First();
        if (stopped) return Vector2.Distance(stands, nearest.Position.Flat()) < 3.2f ? nearest : null;
        var outward = Vector2.Dot(way, stands) > 0f && stands.Length() > PastTheFire - 0.5f;
        var candidates = state.Towers.Where(tower => (tower.Quadrant is not null) == outward).ToList();
        if (candidates.Count == 0 || way.Length() < 0.6f || !outward && Vector2.Dot(way, stands) > 0f && stands.Length() > 5f) return null;
        var heads = candidates.OrderByDescending(tower => Towards(tower, stands, way)).First();
        return Towards(heads, stands, way) > 0.985f ? heads : null;
    }

    private static float Towards(DsrP2Tower tower, Vector2 stands, Vector2 way)
    {
        var to = TowerSpot(tower) - stands;
        return to.Length() < 0.3f ? 1f : Vector2.Dot(Vector2.Normalize(to), Vector2.Normalize(way));
    }

    private bool StoppedSinceTheLastLook(Vector2 stands)
    {
        var stopped = humanStood is { } stood && Vector2.Distance(stood, stands) < 0.4f;
        humanStood = stands;
        return stopped;
    }

    private void DealTheSecondTowers()
    {
        foreach (var role in PerRole.All)
            secondAt[role] = state.Prey.Contains(role) ? (iceAt[role] * 2 + 4) % 8 : WithThePrey(role) ? iceAt[role] * 2 : iceAt[role] * 2 + 1;
    }

    private void RunOn(int wave)
    {
        wavesRun = wave + 1;
        var prey = state.Prey.Order().ToList();
        foreach (var role in prey)
        {
            if (!world.Party.IsBotDriven(role) || world.Party.Living(role) is not { } member) continue;
            if (wave == 0)
            {
                var from = Bearing(At(member));
                var other = world.Party.Living(prey.First(one => one != role));
                var ahead = other is null ? 360f : (Turn(from, Bearing(At(other))) + 360f) % 360f;
                runs[role] = (from, MathF.Max(ShortestRun, ahead - KeepsBehindTheOtherBy));
            }
            if (wave + 1 >= RunTurns.Count || !runs.TryGetValue(role, out var run)) continue;
            var turn = run.Turn >= RunTurns[^1] ? RunTurns[wave + 1] : run.Turn * (wave + 1) / (RunTurns.Count - 1);
            Send(role, Compass.Polar(NextStop(run.From + turn, wave + 1), WallRun), 0.04f);
        }
    }

    private float NextStop(float planned, int wave)
    {
        foreach (var turn in new[] { 0f, 4f, -4f, 8f, -8f, 12f, 16f, 20f })
            if (state.Comets.All(comet => comet.Wave == wave || Vector2.Distance(comet.Position.Flat(), Compass.Polar(planned + turn, WallRun)) >= ClearOfAComet))
                return planned + turn;
        return planned;
    }

    private void TakeTheSecondTowers()
    {
        if (world.Party.FirstHuman is { } human && secondAt.ContainsKey(human) && !state.Prey.Contains(human) && SecondTowerOf(human) is { } theirs)
            Swap(secondAt, human, theirs);
        foreach (var role in PerRole.All)
        {
            if (!world.Party.IsBotDriven(role) || world.Party.Living(role) is not { } member || !secondAt.TryGetValue(role, out var way)) continue;
            if (state.Prey.Contains(role) && wavesRun < CometsAppearAt.Count) continue;
            if (At(member).Length() > 10f) AlongTheWall(role, way * 45f, sprint: state.Prey.Contains(role));
            else SendTo(role, Compass.Polar(way * 45f, RidesFrom), 0.1f);
        }
    }

    private int? SecondTowerOf(PartyRole human)
    {
        var stands = At(world.Party.Living(human));
        if (!StoppedSinceTheLastLook(stands) || clock.Now < 137.5f || stands.Length() < 1.2f) return null;
        var way = (int)MathF.Round(Bearing(stands) / 45f) % 8;
        if (stands.Length() is > 6f and < 15f) return null;
        return secondAt.Any(one => one.Value == way && WithThePrey(one.Key) == WithThePrey(human) && !state.Prey.Contains(one.Key)) ? way : null;
    }

    private void AlongTheWall(PartyRole role, float degrees, bool sprint)
    {
        var from = Bearing(At(world.Party.Living(role)));
        var turn = Turn(from, degrees);
        SendTo(role, Compass.Polar(from + Math.Clamp(turn, -AStepRound, AStepRound), WallRun), 0.08f, sprint);
    }
}
