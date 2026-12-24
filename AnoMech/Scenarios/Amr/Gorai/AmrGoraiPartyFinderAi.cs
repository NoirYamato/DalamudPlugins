using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Amr.Gorai;

public abstract partial class AmrGoraiPartyFinderAi : IScenarioAi<AmrGoraiState>
{
    public string Name => "Party finder";
    public abstract string? Group { get; }

    protected readonly record struct NextSpot(float At, AmrNumber Number, Vector2 Spot);

    protected abstract Vector2 BeforeTheThrow(AmrNumber number);
    protected abstract IReadOnlyList<AmrNumber> KeepTheirFooting { get; }
    protected abstract IReadOnlyList<NextSpot> OnceTheirNumbersAreUp { get; }

    private const float BesideEachOther = 0.35f;
    private const float ConeSidesStandOut = 6.5f;
    private const float ConeMargin = 1.5f;
    private const float ShockMargin = 0.3f;
    private const float StandsOnASide = 2.5f;
    private const float HasMadeForIt = 8f;
    private const float HammerIsDown = 79.9f;
    private const float StillInOneStack = 4f, WithinTheSameCorner = 11f;
    private const float StandsBesideBy = 0.8f;
    private const float RoomBesideAHuman = 0.5f;
    private const float FirstBoltsFall = 178.91f, ThirdBoltsAreDown = 181.2f, LastBoltsAreDown = 185.42f;
    private const float HasPartedBy = 182.3f;
    private const float EitherSideOfABolt = 0.15f;
    private const float HasSetOff = 1.8f, IsOnItsWay = 0.5f;

    private static readonly float[] AheadOfTheHealer = [1.2f, 0.8f, 0.5f];

    private static readonly Vector2 North = new(0f, -1f), East = new(1f, 0f), South = new(0f, 1f), West = new(-1f, 0f);
    private static readonly Vector2[] Sides = [North, East, South, West];
    private static readonly PartyRole[] MeleeAndRanged = [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];
    private static readonly PartyRole[] TankAndHealer = [PartyRole.MainTank, PartyRole.RegenHealer];

    private AmrGoraiState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;
    private AiLooks looks = null!;

    public void Run(AmrGoraiState s, SimWorld w)
    {
        state = s;
        world = w;
        looks = new AiLooks(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 6f), healer: new(-1.5f, 11f), melee: new(2f, 8f), ranged: new(1.5f, 12f)));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));

        moves.Move(0.3f, () => AiMove.Light(tank: new(0f, 6f), healer: new(-2f, 11f), melee: new(3f, 7f), ranged: new(3f, 11f)));
        moves.Move(5.0f, AroundHim);
        Seal(state.FirstSeal, ballad: 39.77f, goesOff: 47.81f);
        ImpurePurgation(spread: 48.7f, cones: 55.75f);
        Thundercall();
        TorchingTorment(84.4f, 95.05f);
        FirstReincarnation();
        CloudToGround();
        FightingSpirits();
        TorchingTorment(222.2f, 233.26f);
        LastReincarnation();
        Seal(state.LastSeal, ballad: 301.13f, goesOff: 309.20f);
        moves.Move(310.1f, AroundHim);
    }

    private static IAiMove AroundHim() => AiMove.Light(tank: new(0f, -7f), healer: new(-3.5f, 8f), melee: new(2f, 5f), ranged: new(3.5f, 8f));

    private Vector2? HumansSpot => world.Party.FirstHuman is { } role ? world.Party.Get(role)!.Position.Flat() : null;

    private Vector2 Himself => state.Gorai?.Position.Flat() ?? Vector2.Zero;

    private static Vector2 AwayFrom(Vector2 from, Vector2 to, Vector2 otherwise, float unlessWithin = StandsOnASide)
    {
        var way = to - from;
        return way.Length() < unlessWithin ? otherwise : Vector2.Normalize(way);
    }

    private static float Bearing(Vector2 way) => MathF.Atan2(way.X, way.Y);

    private static float Apart(Vector2 one, Vector2 other) => MathF.Abs(MathUtil.NormalizeRotation(Bearing(one) - Bearing(other)));

    private void Seal(AmrSeal seal, float ballad, float goesOff)
    {
        var humanStood = Vector2.Zero;
        clock.Add(ballad, () => humanStood = HumansSpot ?? Vector2.Zero);
        moves.Move(ballad + 0.5f, () => InTheOpenCorners(seal, humanStood, goesOff));
        clock.Every(0.5f, ballad + 1.5f, goesOff - 0.4f, () => looks.Send(InTheOpenCorners(seal, humanStood, goesOff)));
        clock.Add(goesOff + 0.05f, () => JoinTheHuman(seal));
    }

    private void JoinTheHuman(AmrSeal seal)
    {
        if (HumansPartner(PairWithTheTank(seal)) is { } partner && IsInItsCornerButAloneAt(SpotOf(partner))) looks.Send(AiMove.Single(partner, BesideTheHuman(partner, [])));
    }

    private PartyRole? HumansPartner(PartyRole[] pair)
    {
        if (world.Party.FirstHuman is not { } human) return null;
        return world.Party.Seats.Roles.Where(role => role != human && pair.Contains(role) == pair.Contains(human)).Cast<PartyRole?>().FirstOrDefault();
    }

    private bool IsLeftAloneAt(Vector2 spot) => HumansSpot is { } human && Vector2.Distance(human, spot) > StillInOneStack;

    private bool IsInItsCornerButAloneAt(Vector2 spot) => IsLeftAloneAt(spot) && Vector2.Distance(HumansSpot!.Value, spot) < WithinTheSameCorner;

    private Vector2? BesideTheHuman(PartyRole bot, IReadOnlyList<AoeQuery> areas)
    {
        if (HumansSpot is not { } human) return null;
        var wish = human + AwayFrom(human, SpotOf(bot), otherwise: Vector2.Zero, StandsBesideBy) * StandsBesideBy;
        var spot = new ClearFloor(areas, AmrZone.GoraisRoom.Arena, around: human, reach: 2.5f, step: 0.25f, margin: 2f * RoomBesideAHuman).Nearest(wish);
        return IsClear(spot, areas) && Vector2.Distance(spot, human) < StillInOneStack ? spot : null;
    }

    private static bool IsClear(Vector2 spot, IReadOnlyList<AoeQuery> areas) =>
        areas.All(area => area.SignedDistance(spot.OnTheFloor()) is not < RoomBesideAHuman);

    private bool HumanGoesTo(Vector2 other, Vector2 ratherThan, Vector2 from)
    {
        if (HumansSpot is not { } at) return false;
        float Nearer(Vector2 spot) => Vector2.Distance(spot, ratherThan) - Vector2.Distance(spot, other);
        return Nearer(at) > other.Length() || Nearer(at) > Nearer(from) + HasMadeForIt;
    }

    private static Vector2 NorthernOpenCorner(AmrSeal seal)
    {
        var (spot, mirrored) = (seal.Rocks, seal.Ballad) switch
        {
            (AmrRocks.First, AmrBallad.Red) => (new Vector2(-17.7f, -12.3f), false),
            (AmrRocks.First, _) => (new Vector2(-7.2f, -17.7f), false),
            (AmrRocks.Second, AmrBallad.Red) => (new Vector2(-12.3f, -17.7f), false),
            (AmrRocks.Second, _) => (new Vector2(-17.7f, -7.2f), false),
            (AmrRocks.FirstMirrored, AmrBallad.Red) => (new Vector2(-17.7f, -12.3f), true),
            (AmrRocks.FirstMirrored, _) => (new Vector2(-7.2f, -17.7f), true),
            (_, AmrBallad.Red) => (new Vector2(-12.3f, -17.7f), true),
            _ => (new Vector2(-17.7f, -7.2f), true),
        };
        return mirrored ? spot with { X = -spot.X } : spot;
    }

    private static IReadOnlyList<AoeQuery> WhatTheBalladBurns(AmrSeal seal)
    {
        var (rock, size, line) = seal.Ballad == AmrBallad.Red
            ? (AmrGoraiActions.GrownRock, (float?)null, AmrGoraiActions.WideFireSpread)
            : (AmrGoraiActions.SplitRock, AmrGoraiActions.SplitRock.Area.Size, AmrGoraiActions.SplitFireSpread);
        return
        [
            .. seal.RockSpots.Select(spot => new AoeQuery(rock.ActionId, new Placement(spot.OnTheFloor(), 0f), size: size)),
            .. seal.Lines.Select(from => new AoeQuery(line.ActionId, from)),
        ];
    }

    private static PartyRole[] PairWithTheTank(AmrSeal seal) => StacksAreInOnePair(seal.Stacks, [PartyRole.MainTank, PartyRole.MeleeDpsA])
        ? [PartyRole.MainTank, PartyRole.PhysRangedDps]
        : [PartyRole.MainTank, PartyRole.MeleeDpsA];

    private IAiMove InTheOpenCorners(AmrSeal seal, Vector2 humanStood, float goesOff)
    {
        var north = NorthernOpenCorner(seal);
        var northern = PairWithTheTank(seal);
        if (world.Party.FirstHuman is { } human && HumanGoesTo(northern.Contains(human) ? -north : north, ratherThan: northern.Contains(human) ? north : -north, humanStood))
            north = -north;
        var partner = HumansPartner(northern);
        var beside = partner is { } bot && IsInItsCornerButAloneAt(Planned(bot)) ? BesideTheHuman(bot, WhatTheBalladBurns(seal)) : null;
        return AiMove.BySeat(role => role != partner || beside is not { } spot ? Planned(role)
            : Vector2.Distance(SpotOf(role), spot) < (goesOff - clock.Now) * AiManager.RunSpeed ? spot : null);

        Vector2 Planned(PartyRole role) => (northern.Contains(role) ? north : -north)
            + (role is PartyRole.MainTank or PartyRole.RegenHealer ? West : East) * BesideEachOther;
    }

    private static bool StacksAreInOnePair(IReadOnlyList<PartyRole> stacks, PartyRole[] pair) => stacks.All(pair.Contains) || !stacks.Any(pair.Contains);

    private void ImpurePurgation(float spread, float cones)
    {
        moves.Move(spread, OnTheFourSides);
        clock.Every(0.5f, spread + 1.5f, cones - 0.3f, () => looks.Send(OnTheFourSides()));
        IReadOnlyList<AoeQuery> again = [];
        clock.Add(cones, () => again = world.Party.ActiveMembers().Where(member => member.IsAlive())
            .Select(member => new AoeQuery(AmrGoraiConstants.ActionId.SecondImpureCone, new Placement(Himself.OnTheFloor(), 0f).Face(member.Position), size: MathF.PI / 8f)).ToList());
        moves.Move(cones + 0.1f, () => BetweenTheCones(again), jitter: 0.2f);
        moves.Move(cones + 3.8f, AroundHim);
    }

    private IAiMove BetweenTheCones(IReadOnlyList<AoeQuery> cones)
    {
        var gaps = new ClearFloor(cones, AmrZone.GoraisRoom.Arena, around: Himself, reach: 10f, step: 0.5f, margin: ConeMargin);
        return AiMove.BySeat(role => world.Party.IsBotDriven(role) && world.Party.Living(role) is { } bot ? gaps.Nearest(bot.Position.Flat()) : (Vector2?)null);
    }

    private IAiMove OnTheFourSides()
    {
        var sides = new Dictionary<PartyRole, Vector2>
        {
            [PartyRole.MainTank] = North, [PartyRole.MeleeDpsA] = East, [PartyRole.RegenHealer] = South, [PartyRole.PhysRangedDps] = West,
        };
        if (world.Party.FirstHuman is { } human && HumansSpot is { } at)
        {
            var theirs = AwayFrom(Himself, at, otherwise: sides[human]);
            var taken = Sides.MinBy(side => Apart(side, theirs));
            var whose = sides.First(one => one.Value == taken).Key;
            (sides[human], sides[whose]) = (sides[whose], sides[human]);
        }
        return AiMove.BySeat(role => sides.TryGetValue(role, out var side) ? Himself + side * ConeSidesStandOut : (Vector2?)null);
    }

    private void Thundercall()
    {
        moves.Move(70.0f, () => ByTheLoneBall(tank: null, healer: new(14f, 14f)));
        moves.Move(74.6f, () => AiMove.Single(PartyRole.MainTank, InFrontOf()));
        moves.Move(HammerIsDown, () => AiMove.Single(PartyRole.RegenHealer, Toward(new Vector2(9.3f, 8.4f))));
        clock.Every(0.5f, 76f, 83.6f, () => looks.Send(AiMove.Single(PartyRole.MainTank, InFrontOf()), worthMaking: 0.2f));
    }

    private Vector2 Toward(Vector2 spot) => spot * AmrGoraiState.Way(state.LoneBall);

    private IAiMove ByTheLoneBall(Vector2? tank, Vector2 healer) =>
        AiMove.Light(tank: tank, healer: Toward(healer), melee: Toward(new(18f, 4f)), ranged: Toward(new(4f, 18f)));

    private Vector2 InFrontOf()
    {
        var usual = Toward(new(8.3f, 8.2f));
        if (!world.Party.IsHuman(PartyRole.RegenHealer) || clock.Now < HammerIsDown || HumansSpot is not { } healer) return usual;
        var inward = AwayFrom(healer, Himself, otherwise: -Vector2.Normalize(usual));
        return AheadOfTheHealer.Select(ahead => healer + inward * ahead).Where(ClearOfTheShocks).Append(usual).First();
    }

    private bool ClearOfTheShocks(Vector2 spot) => state.BallsOfLevin.All(ball =>
        Vector2.Distance(ball, spot) > ShockMargin + (Vector2.Dot(ball, Toward(Vector2.One)) > 20f ? AmrGoraiActions.SmallShockReaches : AmrGoraiActions.LargeShockReaches));

    private void TorchingTorment(float from, float hit)
    {
        moves.Move(from, AroundHim);
        clock.Every(0.5f, hit - 5f, hit - 0.3f, () => looks.Send(AcrossFromTheTank()));
    }

    private IAiMove AcrossFromTheTank()
    {
        if (world.Party.Living(PartyRole.MainTank) is not { } tank) return AroundHim();
        var turn = Bearing(AwayFrom(Himself, tank.Position.Flat(), otherwise: North)) - MathF.PI;
        var around = AroundHim();
        return AiMove.BySeat(role => around[(int)role] is { } spot && role != PartyRole.MainTank ? Himself + Turned(spot, turn) : (Vector2?)null);
    }

    private static Vector2 Turned(Vector2 way, float by) => new(way.X * MathF.Cos(by) + way.Y * MathF.Sin(by), way.Y * MathF.Cos(by) - way.X * MathF.Sin(by));

    private void CloudToGround()
    {
        moves.Move(145.2f, AroundHim);
        if (state.SpreadsGoOffFirst) SpreadThenStack(inner: new(7.4f, -7.3f), outer: new(18.7f, -7.4f), together: new(8.5f, 2.2f));
        else StackThenSpread(inner: new(7.2f, -7.4f), outer: new(8.9f, -7.2f), innerThen: new(8.5f, 2.2f), outerThen: new(18f, -15.8f));
        moves.Move(186.6f, AroundHim);
    }

    private void SpreadThenStack(Vector2 inner, Vector2 outer, Vector2 together)
    {
        moves.Move(172.6f, () => AmongTheLanes(inner, outer));
        moves.Move(ThirdBoltsAreDown, () => AmongTheLanes(together, together), jitter: 0.1f);
        var humanWas = Vector2.Zero;
        clock.Add(181.7f, () => humanWas = HumansSpot ?? Vector2.Zero);
        clock.Every(0.3f, 182.0f, 185.3f, GoWhereTheHumanWaits);
        clock.Add(LastBoltsAreDown, GoWhereTheHumanWaits);
        clock.Add(185.6f, GoWhereTheHumanWaits);

        void GoWhereTheHumanWaits()
        {
            if (HumansPartner(NorthernAmongTheLanes) is not { } partner || HumansSpot is not { } human) return;
            var planned = Among(partner, together, together);
            var isComing = !IsLeftAloneAt(planned) || Vector2.Distance(human, planned) < Vector2.Distance(humanWas, planned) - IsOnItsWay;
            humanWas = human;
            SendThroughTheLanes(partner, isComing ? planned : BesideTheHuman(partner, StillToBurn(LastBoltsAreDown)), until: LastBoltsAreDown);
        }
    }

    private void StackThenSpread(Vector2 inner, Vector2 outer, Vector2 innerThen, Vector2 outerThen)
    {
        moves.Move(172.6f, () => AmongTheLanes(inner, outer));
        clock.Every(0.4f, 176.5f, 180.6f, () =>
        {
            if (HumansPartner(NorthernAmongTheLanes) is not { } partner) return;
            var planned = Among(partner, inner, outer);
            SendThroughTheLanes(partner, IsLeftAloneAt(planned) ? BesideTheHuman(partner, StillToBurn(HasPartedBy)) : planned, until: HasPartedBy);
        });

        PartyRole? strayed = null;
        var humanStood = Vector2.Zero;
        clock.Add(ThirdBoltsAreDown - 0.1f, () =>
        {
            strayed = HumansPartner(NorthernAmongTheLanes) is { } partner && IsLeftAloneAt(Among(partner, inner, outer)) ? partner : null;
            humanStood = HumansSpot ?? Vector2.Zero;
        });
        moves.Move(ThirdBoltsAreDown, () =>
        {
            var spots = AmongTheLanes(innerThen, outerThen);
            return AiMove.BySeat(role => role == strayed ? null : spots[(int)role]);
        }, jitter: 0.1f);
        clock.Every(0.2f, ThirdBoltsAreDown + 0.2f, HasPartedBy - 0.1f, () => PartFromTheHuman(isLast: false));
        clock.Add(HasPartedBy, () => PartFromTheHuman(isLast: true));

        void PartFromTheHuman(bool isLast)
        {
            if (strayed is not { } partner || HumansSpot is not { } human) return;
            if (!isLast && Vector2.Distance(human, humanStood) < HasSetOff) return;
            strayed = null;
            var (own, others) = (Among(partner, innerThen, outerThen), Among(partner, outerThen, innerThen));
            looks.Send(AiMove.Single(partner, Gained(own) > MathF.Max(0f, Gained(others)) ? others : own));

            float Gained(Vector2 spot) => Vector2.Distance(humanStood, spot) - Vector2.Distance(human, spot);
        }
    }

    private void SendThroughTheLanes(PartyRole role, Vector2? to, float until)
    {
        if (to is { } spot && GetsThroughTheLanes(role, spot, until)) looks.Send(AiMove.Single(role, spot));
    }

    private IReadOnlyList<AoeQuery> StillToBurn(float until) => StillToFall(until).Select(bolt => bolt.Area).ToList();

    private IEnumerable<(float At, AoeQuery Area)> StillToFall(float until) => state.Bolts.Falls
        .Select(bolt => (At: FirstBoltsFall + bolt.After, Area: new AoeQuery(AmrGoraiConstants.ActionId.NextBolt, new Placement(bolt.Spot.OnTheFloor(), 0f))))
        .Where(bolt => bolt.At > clock.Now && bolt.At < until);

    private bool GetsThroughTheLanes(PartyRole role, Vector2 to, float until)
    {
        var from = SpotOf(role);
        var walk = MathF.Max(0.01f, Vector2.Distance(from, to) / AiManager.RunSpeed);
        return StillToFall(until).All(bolt => new[] { -EitherSideOfABolt, EitherSideOfABolt }
            .All(off => IsClear(Vector2.Lerp(from, to, Math.Clamp((bolt.At + off - clock.Now) / walk, 0f, 1f)), [bolt.Area])));
    }

    private PartyRole[] NorthernAmongTheLanes => [PartyRole.RegenHealer, StacksAreInOnePair(state.LaterStacks, TankAndHealer) ? PartyRole.MeleeDpsA : PartyRole.MainTank];

    private IAiMove AmongTheLanes(Vector2 inner, Vector2 outer) => AiMove.BySeat(role => Among(role, inner, outer));

    private Vector2 Among(PartyRole role, Vector2 inner, Vector2 outer)
    {
        var spot = role is PartyRole.MainTank or PartyRole.MeleeDpsA ? inner : outer;
        return state.Bolts.Turned(NorthernAmongTheLanes.Contains(role) ? spot : -spot);
    }

    private void FightingSpirits()
    {
        moves.Move(197.0f, () => AiMove.BySeat(role => state.Numbers.TryGetValue(role, out var number) ? BeforeTheThrow(number) : (Vector2?)null));
        moves.Kbi(199.8f, state.Numbers.Where(held => KeepTheirFooting.Contains(held.Value)).Select(held => held.Key).ToList());
        foreach (var (at, number, spot) in OnceTheirNumbersAreUp)
            moves.Move(at, () => AiMove.Single(state.Numbers.Single(held => held.Value == number).Key, spot), jitter: 0.2f);
        moves.Move(218.5f, AroundHim);
    }
}
