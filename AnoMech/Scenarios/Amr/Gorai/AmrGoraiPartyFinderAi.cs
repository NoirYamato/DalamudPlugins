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
        moves.Move(ballad + 0.5f, () => InTheOpenCorners(seal, humanStood));
        clock.Every(0.5f, ballad + 1.5f, goesOff - 0.4f, () => looks.Send(InTheOpenCorners(seal, humanStood)));
    }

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

    private IAiMove InTheOpenCorners(AmrSeal seal, Vector2 humanStood)
    {
        var north = NorthernOpenCorner(seal);
        PartyRole[] northern = StacksAreInOnePair(seal.Stacks, [PartyRole.MainTank, PartyRole.MeleeDpsA])
            ? [PartyRole.MainTank, PartyRole.PhysRangedDps]
            : [PartyRole.MainTank, PartyRole.MeleeDpsA];
        if (world.Party.FirstHuman is { } human && HumanGoesTo(northern.Contains(human) ? -north : north, ratherThan: northern.Contains(human) ? north : -north, humanStood))
            north = -north;
        return AiMove.BySeat(role => (northern.Contains(role) ? north : -north)
            + (role is PartyRole.MainTank or PartyRole.RegenHealer ? West : East) * BesideEachOther);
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
        clock.Every(0.5f, 76f, 83.6f, () => looks.Send(AiMove.Single(PartyRole.MainTank, InFrontOf())));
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
        if (state.SpreadsGoOffFirst)
        {
            AmongTheLanes(172.6f, inner: new(7.4f, -7.3f), outer: new(18.7f, -7.4f), jitter: 0.3f);
            AmongTheLanes(180.9f, inner: new(8.5f, 2.2f), outer: null);
            AmongTheLanes(181.15f, inner: null, outer: new(8.5f, 2.2f));
        }
        else
        {
            AmongTheLanes(172.6f, inner: new(7.2f, -7.4f), outer: new(8.9f, -7.2f), jitter: 0.3f);
            AmongTheLanes(180.95f, inner: new(8.5f, 2.2f), outer: null);
            AmongTheLanes(181.15f, inner: null, outer: new(18f, -15.8f));
        }
        moves.Move(186.6f, AroundHim);
    }

    private void AmongTheLanes(float at, Vector2? inner, Vector2? outer, float jitter = 0.1f) => moves.Move(at, () =>
    {
        var bothInOne = StacksAreInOnePair(state.LaterStacks, TankAndHealer);
        return AiMove.Light(tank: At(inner, south: bothInOne), healer: At(outer, south: false), melee: At(inner, south: !bothInOne), ranged: At(outer, south: true));
    }, jitter);

    private Vector2? At(Vector2? northern, bool south) => northern is { } spot ? state.Bolts.Turned(south ? -spot : spot) : null;

    private void FightingSpirits()
    {
        moves.Move(197.0f, () => AiMove.BySeat(role => state.Numbers.TryGetValue(role, out var number) ? BeforeTheThrow(number) : (Vector2?)null));
        moves.Kbi(199.8f, state.Numbers.Where(held => KeepTheirFooting.Contains(held.Value)).Select(held => held.Key).ToList());
        foreach (var (at, number, spot) in OnceTheirNumbersAreUp)
            moves.Move(at, () => AiMove.Single(state.Numbers.Single(held => held.Value == number).Key, spot), jitter: 0.2f);
        moves.Move(218.5f, AroundHim);
    }
}
