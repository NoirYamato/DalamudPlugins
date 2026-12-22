using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Umad.P5Celestriad;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.UmadBots;
using static AnoMech.Scenarios.Umad.UmadP5Constants;
using Fight = AnoMech.Scenarios.Umad.P5UltimaKefka.UmadP5UltimaKefkaScenario;

namespace AnoMech.Scenarios.Umad.P5UltimaKefka;

public sealed class UmadP5UltimaKefkaLpduAi : IScenarioAi<UmadP5UltimaKefkaState>
{
    public string Name => "[LPDU] Light PF";
    public string? Group => "EU";

    private const float Done = 0.2f;

    private const float FloodRead = 20.9f;
    private const float FirstWaveOver = 25.93f;
    private const float WavesApart = 1.02f;
    private const float FloodOver = 29.1f;
    private const float FloodRadius = 3.4f;

    private const float HoliesRead = 0.3f;
    private const float Provokes = 0.8f;
    private const float InvulnerableBefore = 1.1f;

    private const float FirstTowersLit = 62.6f;
    private const float SecondTowersLit = 68.61f;
    private const float ThirdTowersLit = 74.56f;
    private const float FirstTowersOver = 69.05f;
    private const float SecondTowersOver = 74.9f;
    private const float ThirdTowersOver = 81.2f;
    private const float FirstChoiceAt = 63.72f;
    private const float SecondChoiceAt = 75.85f;
    private const float TowersRead = 0.6f;
    private const float ChoiceRead = 0.9f;
    private const float TowerSide = 0.95f;
    private const float TowerStep = 1.8f;

    private const float FirstLinesAt = 99.58f;
    private const float LinesApart = 2.5f;
    private const float LinesRead = 0.8f;
    private const float LinesBurnFor = 7.2f;
    private const float LaneAt = 8f;
    private const float Together = 1.2f;
    private const float SpreadsFrom = 119.32f;
    private const float SpreadSettled = 121f;
    private const float SpreadOver = 121.9f;
    private const float SpreadRadius = 7f;

    private const float CirclesRead = 0.2f;
    private const float EdgeSpot = 10.3f;
    private const float ClearsTheMiddle = 8.6f;

    private static readonly Dictionary<PartyRole, Vector2> Pairs = new()
    {
        [MainTank] = new(-0.3f, -7.8f), [OffTank] = new(0.7f, -8f), [RegenHealer] = new(-6.5f, 4.7f), [ShieldHealer] = new(-7.1f, 4f),
        [MeleeDpsA] = new(5.8f, 3.5f), [MeleeDpsB] = new(6.7f, 3.9f), [PhysRangedDps] = new(6.9f, 3.1f), [CasterDps] = new(5.4f, 4.2f),
    };

    private static readonly Dictionary<PartyRole, Vector2> Spread = new()
    {
        [MainTank] = new(-3.8f, -10.4f), [OffTank] = new(4.3f, -10.5f), [RegenHealer] = new(-10.8f, 3.7f), [ShieldHealer] = new(10.7f, 3.7f),
        [MeleeDpsA] = new(-4.6f, 10.4f), [MeleeDpsB] = new(4.2f, 10.4f), [PhysRangedDps] = new(-10.6f, -4.3f), [CasterDps] = new(11f, -4.7f),
    };

    private static readonly Dictionary<PartyRole, Vector2> Outward = new()
    {
        [RegenHealer] = new(-15.3f, 3.2f), [ShieldHealer] = new(15.3f, 3.2f), [MeleeDpsA] = new(-10.2f, 10f), [MeleeDpsB] = new(10.2f, 10f),
        [PhysRangedDps] = new(-15f, -6f), [CasterDps] = new(15f, -6f),
    };

    private static readonly PartyRole[] InwardOrder = [PhysRangedDps, RegenHealer, MeleeDpsA, MeleeDpsB, ShieldHealer, CasterDps];
    private static readonly Vector2[] Inward = [new(-6.6f, 0f), new(0f, 6.8f), new(6.6f, 0f)];

    private static readonly Vector2 TanksTogether = new(0f, -10.3f);
    private static readonly Vector2 WithTheHoly = new(0f, -7.8f);
    private static readonly Vector2 WithTheFlare = new(0f, -18.3f);
    private static readonly Vector2 FarFromTheFlare = new(0f, 12.5f);
    private static readonly Vector2 AsideOfTheSwings = new(3.7f, -7.8f);

    private static readonly Vector2[] Sides = [new(0f, -1f), new(1f, 0f), new(0f, 1f), new(-1f, 0f)];

    private static readonly Vector2 FirstForsakenStack = new(0f, 9.8f);
    private static readonly Vector2[] Corners = [new(7f, -7f), new(7f, 7f), new(-7f, 7f), new(-7f, -7f)];
    private const int FirstCorner = 2;

    private UmadP5UltimaKefkaState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private readonly PartyRole[] surprisedByHoly = new PartyRole[2];
    private readonly HashSet<PartyRole>[] holyFirst = [[], []];
    private PartyRole? taken;
    private int? corner;
    private Vector2 between;

    public void Run(UmadP5UltimaKefkaState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        (surprisedByHoly[0], surprisedByHoly[1]) = (MainTank, OffTank);
        foreach (var seats in holyFirst) seats.Clear();
        taken = null;
        corner = null;
        between = Vector2.Zero;
        world.Events.Add(0f, () => Place(world, seat => Want(seat, clock.StartsAt)));
        for (var i = 0; i < Fight.OrchestrasAt.Length; i++) Swap(i);
        foreach (var at in Fight.CirclesAt) clock.Add(at + CirclesRead, NextCorner);
    }

    public void Tick(UmadP5UltimaKefkaState s, SimWorld w, float delta)
    {
        var now = clock.Now;
        Drive(world, (seat, member) => now < Fight.CirclesAt[0] ? Want(seat, now) : AroundTheMiddle(Flat(member.Position), Want(seat, now)));
    }

    private Vector2 Want(PartyRole seat, float now) => now switch
    {
        < FloodRead => Pairs[seat],
        < FloodOver => InTheFlood(seat, now),
        _ when now < Fight.OrchestrasAt[0] + Fight.SurprisesAfter + Done => InTheOrchestra(seat, 0, now),
        _ when now < Fight.FellForcesAt[4] + Done => WithOneTankAside(seat, 0),
        < FirstTowersLit + TowersRead => Pairs[seat],
        < ThirdTowersOver => InTheTowers(seat, now),
        < FirstLinesAt + LinesRead => Pairs[seat],
        < SpreadsFrom => LaneAsOf(now) + Ring(seat) * Together,
        < SpreadOver => LaneAsOf(now) + Ring(SpotOf(seat, now)) * SpreadRadius,
        _ when now < Fight.OrchestrasAt[1] + Fight.SurprisesAfter + Done => InTheOrchestra(seat, 1, now),
        _ when now < Fight.FellForcesAt[8] + Done => WithOneTankAside(seat, 1),
        _ when now < Fight.FellForcesAt[9] + Done => Pairs[seat],
        _ => (corner is { } at ? Corners[at] : FirstForsakenStack) + Shoulder(seat),
    };

    private Vector2 InTheFlood(PartyRole seat, float now)
    {
        var turns = (int)MathF.Floor((now - FirstWaveOver) / WavesApart);
        var side = state.Flood.StartQuadrant + Math.Max(0, turns) * (state.Flood.RotationClockwise ? 1 : 3);
        return Sides[side % 4] * FloodRadius + Shoulder(seat);
    }

    private Vector2 InTheOrchestra(PartyRole seat, int nth, float now)
    {
        var into = now - Fight.OrchestrasAt[nth];
        if (into < Fight.FirstHoliesAfter + HoliesRead) return Spread[seat];
        if (seat.IsTank())
        {
            if (into < Fight.SecondHoliesAfter + Done) return TanksTogether + Shoulder(seat);
            return seat == surprisedByHoly[nth] ? WithTheHoly : WithTheFlare;
        }
        if (into >= Fight.SecondHoliesAfter + Done) return FarFromTheFlare + Shoulder(seat);
        if (holyFirst[nth].Contains(seat)) return Outward[seat];
        var place = Array.IndexOf([.. InwardOrder.Where(other => !holyFirst[nth].Contains(other))], seat);
        return place < Inward.Length ? Inward[place] : Outward[seat];
    }

    private Vector2 WithOneTankAside(PartyRole seat, int nth) => seat.IsTank() && seat != surprisedByHoly[nth] ? AsideOfTheSwings : Pairs[seat];

    private void Swap(int nth)
    {
        var at = Fight.OrchestrasAt[nth];
        clock.Add(at + Fight.FirstHoliesAfter + 0.05f, () =>
        {
            if (state.Kefka?.Target is ISimPartyMember { Role: MainTank or OffTank } first) surprisedByHoly[nth] = first.Role == MainTank ? OffTank : MainTank;
            holyFirst[nth].UnionWith(state.Holies[nth].Where(seat => world.Party.Get(seat) is { } member && member.IsAlive()).Take(3));
        });
        clock.Add(at + Fight.FirstHoliesAfter + Provokes, () =>
        {
            if (world.Party.Get(surprisedByHoly[nth]) is not { } tank || !tank.IsAlive() || state.Kefka is not { } kefka || kefka.Target == tank) return;
            if (StandsIn(tank)) kefka.Provoke(tank);
            else (tank as ISimPartyMember)?.UseAction(JobActions.Provoke, kefka);
        });
        clock.Add(at + Fight.SurprisesAfter - InvulnerableBefore, () =>
        {
            if (world.Party.Get(surprisedByHoly[nth]) is { } tank) TankPresses.Invulnerability(tank, JobId.Paladin);
        });
    }

    private static bool StandsIn(SimCharacter tank) => tank is ISimPartyMember member && !TankPresses.HasAnInvulnerability(member.ClassJob);

    private Vector2 InTheTowers(PartyRole seat, float now)
    {
        var (set, lit, choiceAt) = now switch
        {
            < FirstTowersOver => (0, FirstTowersLit, FirstChoiceAt),
            < SecondTowersOver => (1, SecondTowersLit, float.PositiveInfinity),
            _ => (2, ThirdTowersLit, SecondChoiceAt),
        };
        if (now < lit + TowersRead) return InTheTowers(seat, set == 0 ? 0 : set - 1, 0f);
        var step = now < choiceAt + ChoiceRead ? 0f : state.Celestriad.AeroVariant[set] == CatastrophicChoice.Aero ? -TowerStep : TowerStep;
        return InTheTowers(seat, set, step);
    }

    private Vector2 InTheTowers(PartyRole seat, int set, float step)
    {
        var celestriad = state.Celestriad;
        var element = celestriad.ElementForSet(seat, set);
        var lit = celestriad.SetActiveTowers[set].Select(tower => celestriad.AllTowers[tower]).Where(tower => tower.Element == element).ToList();
        var free = celestriad.PlayerDebuffElement[seat] is null;
        var at = Flat((free ? lit[^1] : lit[0]).Position);
        var outward = Vector2.Normalize(at);
        var partners = PerRole.All.Where(other => celestriad.PlayerDebuffElement[other] == celestriad.PlayerDebuffElement[seat]).ToList();
        return at + outward * step + new Vector2(-outward.Y, outward.X) * (partners.IndexOf(seat) == 0 ? -TowerSide : TowerSide);
    }

    private Vector2 LaneAsOf(float now)
    {
        var left = Lane(state.Exaflares.LeftOrder, now, 0);
        var right = Lane(state.Exaflares.RightOrder, now, 1);
        return new Vector2(left + right, right - left) / 2f;
    }

    private static float Lane(IReadOnlyList<int> order, float now, int firstWave)
    {
        var first = FirstLinesAt + firstWave * LinesApart;
        if (now < first + LinesRead) return 0f;
        var pair = Math.Clamp((int)MathF.Ceiling((now - first - LinesBurnFor) / (2f * LinesApart)), 0, 2);
        return (Math.Min(order[pair * 2], order[pair * 2 + 1]) - 2) * LaneAt;
    }

    private static Vector2 Ring(PartyRole spot)
    {
        if (spot == MainTank) return Vector2.Zero;
        var angle = ((int)spot - 1) * MathF.Tau / 7f;
        return new(MathF.Sin(angle), MathF.Cos(angle));
    }

    private PartyRole SpotOf(PartyRole seat, float now)
    {
        if (world.Party.Player is not { } player || world.Party.IsBotDriven(player) || !player.IsAlive()) return seat;
        var from = Flat(player.Position) - LaneAsOf(now);
        if (taken is null || now < SpreadSettled) taken = PerRole.All.MinBy(spot => Vector2.Distance(from, Ring(spot) * SpreadRadius));
        return seat == taken ? world.Party.PlayerRole : seat;
    }

    private void NextCorner()
    {
        if (corner is not { } from)
        {
            corner = Clear(FirstCorner) ? FirstCorner : FirstCorner - 1;
            return;
        }
        int[] around = [(from + 1) % 4, (from + 3) % 4];
        var to = around.Append(from).Where(Clear).Cast<int?>().FirstOrDefault(next => next == from || FloorHolds(Edge(from, next!.Value))) ?? from;
        if (to == from) return;
        corner = to;
        between = Edge(from, to);
    }

    private static Vector2 Edge(int from, int to) => Vector2.Normalize(Corners[from] + Corners[to]) * EdgeSpot;

    private bool Clear(int next) => state.Circles.All(circle => Vector2.Distance(circle, Corners[next]) > P5Geometry.HoleRadius + 0.5f);

    private bool FloorHolds(Vector2 at) => state.Holes.All(hole => Vector2.Distance(ForsakenHoles[hole], at) > P5Geometry.HoleRadius);

    private Vector2 AroundTheMiddle(Vector2 from, Vector2 to)
    {
        if (corner is null || between == Vector2.Zero) return to;
        var way = to - from;
        if (way.LengthSquared() < 0.01f) return to;
        var nearest = from + way * Math.Clamp(-Vector2.Dot(from, way) / way.LengthSquared(), 0f, 1f);
        return nearest.Length() < ClearsTheMiddle ? between : to;
    }
}
