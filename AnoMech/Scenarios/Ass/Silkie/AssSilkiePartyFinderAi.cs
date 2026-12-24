using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Ass.Silkie;

public sealed class AssSilkiePartyFinderAi : IScenarioAi<AssSilkieState>
{
    public string Name => "Party finder";
    public string? Group => "EU/NA";

    private const float Margin = 1.3f;
    private const float ThrownByDustBluster = 16f;
    private const float StaysOnTheFloor = 18.3f;
    private const float RightByHer = 1.2f;
    private const float BesideThePuff = 4.5f;
    private const float SpreadsOut = 7f;
    private const float InsideTheWall = 19.3f;
    private const float MarkedSquaresAt = 6.6f;
    private const float EndsOfTheRows = 17.3f;
    private const float AwayFromHer = 3f;
    private const float StepsSideways = 1f;

    private static readonly Vector2 North = new(0f, -1f), South = new(0f, 1f), East = new(1f, 0f), West = new(-1f, 0f);
    private static readonly Vector2 PullsHerSouth = new(0f, 5f);
    private static readonly float[] ShareOfTheLine = [0.3f, 0.5f, 0.7f];

    private AssSilkieState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;
    private AiLooks looks = null!;

    public void Run(AssSilkieState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);
        looks = new AiLooks(world);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 7f), healer: new(-1.5f, 12f), melee: new(2f, 9f), ranged: new(1.5f, 13f)));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));

        moves.Move(0.3f, () => AiMove.Light(tank: PullsHerSouth, healer: new(-2f, 8.5f), melee: new(3f, 5f), ranged: new(3f, 9f)));
        moves.Move(5.0f, AroundHer);
        moves.Move(14.9f, AheadAndBehindHer);
        moves.Move(19.7f, AroundHer);
        moves.Move(24.9f, CloseToHer, jitter: 0f);
        moves.Move(32.0f, AroundHer);
        moves.Move(43.9f, () => GatheredAt(Bearing(state.FirstSweep == AssSide.East ? 247.5f : 112.5f) * 6f));
        moves.Move(52.8f, AroundHer);
        FirstSoapAndSpree();
        moves.Move(87.4f, AroundHer);
        FirstTethers();
        SecondSoap();
        moves.Move(144.5f, AroundHer);
        Ewers();
        ThirdSoap();
        NorthCorner();
        LastTethers();
        moves.Move(274.6f, () => GatheredAt(new Vector2(0f, -8f)));
    }

    private Vector2 Her => state.Silkie?.Position.Flat() ?? Vector2.Zero;

    private Placement HerPlace => new(Her.OnTheFloor(), state.Silkie?.Rotation ?? MathF.PI);

    private static Vector2 Bearing(float degrees) => new(MathF.Sin(degrees * MathF.PI / 180f), -MathF.Cos(degrees * MathF.PI / 180f));

    private static Vector2 Quarter(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(-1f, -1f),
        PartyRole.MeleeDpsA => new(1f, -1f),
        PartyRole.RegenHealer => new(-1f, 1f),
        _ => new(1f, 1f),
    };

    private IAiMove Spots(Func<PartyRole, Vector2?> spot) => AiMove.BySeat(role => world.Party.Seats.Contains(role) ? spot(role) : null);

    private IAiMove GatheredAt(Vector2 there) => Spots(role => there + Quarter(role) * 0.5f);

    private static IAiMove AroundHer() => AiMove.Light(tank: new(0f, -6.3f), healer: new(-3.5f, 8f), melee: new(1f, 5.5f), ranged: new(3.5f, 8f));

    private IAiMove AheadAndBehindHer()
    {
        var ahead = Ahead();
        return Spots(role => role switch
        {
            PartyRole.MainTank => Her + ahead * 6.5f,
            PartyRole.MeleeDpsA => Her - ahead * 5.5f,
            PartyRole.RegenHealer => Her - ahead * 8f,
            _ => Her - ahead * 9.5f,
        });
    }

    private Vector2 Ahead() => new(MathF.Sin(HerPlace.Rotation), MathF.Cos(HerPlace.Rotation));

    private IAiMove CloseToHer() => Spots(role => Her + ThrownOntoTheFloor(Vector2.Normalize(Quarter(role))) * RightByHer);

    private Vector2 ThrownOntoTheFloor(Vector2 wish)
    {
        for (var turn = 0; turn <= 18; turn++)
            foreach (var side in new[] { 1f, -1f })
            {
                var way = Vector2.Transform(wish, Matrix3x2.CreateRotation(side * turn * MathF.PI / 18f));
                var lands = Her + way * (ThrownByDustBluster + RightByHer);
                if (MathF.Max(MathF.Abs(lands.X), MathF.Abs(lands.Y)) <= StaysOnTheFloor) return way;
            }
        return wish;
    }

    private void Look(float from, float until, Func<IAiMove> spots) => clock.Every(0.5f, from, until, () => looks.Send(spots()));

    private void FirstSoapAndSpree()
    {
        var north = state.FirstPuffs[0].Stands;
        var washed = state.FirstPuffs[state.FirstSweep == AssSide.East ? 2 : 1].Stands;
        var kept = state.FirstPuffs[state.FirstSweep == AssSide.East ? 1 : 2];
        var through = kept.Colour == AssSuds.Blue ? washed : north;
        var hides = kept.Colour == AssSuds.Blue ? north : washed;
        var end = Vector2.Normalize(through) * MathF.Max(through.Length() + 1f, 14f);
        moves.Move(62.2f, () => InLine(soap: 0, end));
        Look(63.5f, 66.0f, () => InLine(soap: 0, end));
        KeepMovingInLine(soap: 0, () => end, 66.2f);
        moves.Move(66.9f, () => Spots(role => role == state.SoapsOn[0] ? null : hides + Quarter(role) * 0.5f), jitter: 0.1f);
        Look(68.4f, 69.9f, () => ClearOf(SoapGoesOffAs(AssSuds.Blue), Vector2.Zero, reach: 19f, step: 1f,
            wish: role => role == state.SoapsOn[0] ? Spot(role) : hides + Quarter(role) * 0.5f));
        Look(70.8f, 85.5f, () => ClearOf(SpreeGoesOffAs(), hides, reach: 10f));
    }

    private IAiMove InLine(int soap, Vector2 end)
    {
        var marked = state.SoapsOn[soap];
        var before = world.Party.Seats.Roles.Where(role => role != marked).ToList();
        var far = world.Party.IsHuman(marked) && Vector2.Distance(HumansSpot(), Her) > AwayFromHer ? HumansSpot() : end;
        return Spots(role => role == marked ? end : Vector2.Lerp(Her, far, ShareOfTheLine[before.IndexOf(role)]));
    }

    private void KeepMovingInLine(int soap, Func<Vector2> end, float from)
    {
        for (var step = 0; step < 9; step++)
        {
            var sideways = step % 2 == 0 ? StepsSideways : -StepsSideways;
            var theOthersAreOff = step >= 5;
            clock.Add(from + step * 0.15f, () =>
            {
                var line = InLine(soap, end());
                var across = Vector2.Normalize(end() - Her);
                looks.Send(Spots(role => theOthersAreOff && role != state.SoapsOn[soap] ? null : line[(int)role] + new Vector2(-across.Y, across.X) * sideways));
            });
        }
    }

    private Vector2 HumansSpot() => world.Party.FirstHuman is { } role ? world.Party.Get(role)!.Position.Flat() : Vector2.Zero;

    private List<AoeQuery> SoapGoesOffAs(AssSuds colour) => Areas(AssSilkieActions.Soaped, colour, HerPlace).ToList();

    private List<AoeQuery> SpreeGoesOffAs()
    {
        var areas = state.Puffs.Where(puff => puff.Colour is not null).SelectMany(puff => Areas(AssSilkieActions.Spree, puff.Colour!.Value, puff.Stands)).ToList();
        if (state.Tail is { } tail) areas.AddRange(Areas(AssSilkieActions.Spree, tail, HerPlace));
        return areas;
    }

    private static IEnumerable<AoeQuery> Areas(IReadOnlyDictionary<AssSuds, EnemyAction> dusters, AssSuds colour, Placement there)
        => AssSilkieActions.Places(colour, there).Select(place => new AoeQuery(dusters[colour].ActionId, place, size: dusters[colour].Area.Size));

    private IAiMove ClearOf(IReadOnlyList<AoeQuery> areas, Vector2 around, float reach, float step = 0.5f, Func<PartyRole, Vector2>? wish = null)
    {
        var floor = new ClearFloor(areas, AssZone.SilkiesRoom.Arena, around, reach, step, Margin);
        return Spots(role => floor.Nearest(wish?.Invoke(role) ?? around + Quarter(role) * 0.5f));
    }

    private void FirstTethers()
    {
        moves.Move(106.5f, () => GatheredAt(Vector2.Zero));
        moves.Move(113.3f, () => Spots(BesideTheirPuff));
        moves.Move(121.0f, OutOfTheSecondSpree);
        Look(121.8f, 125.5f, OutOfTheSecondSpree);
        moves.Move(127.4f, AroundHer);
    }

    private Vector2? BesideTheirPuff(PartyRole role)
    {
        var puff = state.TetheredPuffs.Single(one => one.TetheredTo == role);
        return puff.Stands + JumpsToward(puff) * BesideThePuff;
    }

    private Vector2 JumpsToward(AssPuffComes puff)
    {
        var outward = Vector2.Normalize(puff.Stands);
        var clockwise = new Vector2(-outward.Y, outward.X);
        var inACorner = puff.Stands is { X: not 0f, Y: not 0f };
        if (state.TethersTail == AssSuds.Blue) return inACorner || puff.Colour == AssSuds.Blue ? outward : clockwise;
        if (puff.Colour == AssSuds.Yellow) return outward;
        return inACorner ? new Vector2(MathF.Sign(puff.Stands.X), 0f) : clockwise;
    }

    private IAiMove OutOfTheSecondSpree() => ClearOf(SpreeGoesOffAs(), Vector2.Zero, reach: 19f, step: 1f,
        wish: role => (state.TethersTail == AssSuds.Green ? Vector2.Zero : TheMarkedSquareNearest(BesideTheirPuff(role)!.Value)) + Quarter(role) * 0.5f);

    private Vector2 TheMarkedSquareNearest(Vector2 spot) => state.TetheredPuffs.Where(puff => puff.Colour == AssSuds.Yellow)
        .Select(TheMarkedSquare).MinBy(square => Vector2.Distance(square, spot));

    private Vector2 TheMarkedSquare(AssPuffComes yellow)
    {
        var way = JumpsToward(yellow);
        var toward = yellow.Stands is { X: not 0f, Y: not 0f } ? way : Vector2.Normalize(yellow.Stands) - way;
        return new Vector2(MathF.Sign(toward.X), MathF.Sign(toward.Y)) * MarkedSquaresAt;
    }

    private void SecondSoap()
    {
        var yellow = state.SecondSoap == AssSuds.Yellow;
        var end = yellow ? South * 7f : Bearing(135f) * 6f;
        moves.Move(134.8f, () => InLine(soap: 1, end));
        Look(135.8f, 138.9f, () => InLine(soap: 1, end));
        Look(141.15f, 142.65f, yellow ? SpreadRoundHer : UnderHer);
    }

    private IAiMove UnderHer() => GatheredAt(Her);

    private IAiMove SpreadRoundHer()
    {
        var ahead = Ahead();
        var left = new Vector2(ahead.Y, -ahead.X);
        var sides = new Dictionary<PartyRole, Vector2>
        {
            [PartyRole.MainTank] = -ahead,
            [PartyRole.RegenHealer] = ahead,
            [PartyRole.MeleeDpsA] = left,
            [PartyRole.PhysRangedDps] = -left,
        };
        if (world.Party.FirstHuman is { } human && HumansSpot() - Her is var stands && stands.Length() > AwayFromHer)
        {
            var taken = sides.MaxBy(side => Vector2.Dot(side.Value, stands)).Key;
            (sides[human], sides[taken]) = (sides[taken], sides[human]);
        }
        return Spots(role => Her + sides[role] * MathF.Min(SpreadsOut, Her.ToTheWall(sides[role], InsideTheWall, InsideTheWall)));
    }

    private float DryColumn => AssSilkieState.ColumnsAt[(int)state.DryColumn];

    private void Ewers()
    {
        moves.Move(171.2f, () => AiMove.Light(tank: new(DryColumn, -6.3f), healer: new(DryColumn, 9f), melee: new(DryColumn, 3f), ranged: new(DryColumn, 6f)));
        Look(181.7f, 184.6f, () => ClearOf(SpreeGoesOffAs(), new Vector2(DryColumn, 0f), reach: 9f, wish: role => new Vector2(DryColumn, 0f) + Quarter(role) * 0.5f));
    }

    private float HealersEnd => world.Party.FirstHuman is { } human && MathF.Abs(HumansSpot().X) > 6f && human is PartyRole.MainTank or PartyRole.RegenHealer
        ? MathF.Sign(HumansSpot().X) * (human == PartyRole.MainTank ? -1f : 1f)
        : state.DryColumn == AssColumn.Fourth ? 1f : -1f;

    private void ThirdSoap()
    {
        moves.Move(187.3f, AtBothEnds);
        Look(188.5f, 200.0f, AtBothEnds);
        Look(201.6f, 206.6f, () => InLine(soap: 2, AcrossTheRows()));
        KeepMovingInLine(soap: 2, AcrossTheRows, 207.2f);
        moves.Move(207.85f, () => Spots(role => role == state.SoapsOn[2] ? null : BesideTheRows(role)), jitter: 0.15f);
        Look(209.4f, 210.9f, () => ClearOf(SoapGoesOffAs(AssSuds.Blue), Her, reach: 14f, step: 1f, wish: BesideTheRows));
    }

    private Vector2 AcrossTheRows() => East * EndsOfTheRows * -Side(Her.X);

    private IAiMove AtBothEnds() => Spots(role => East * HealersEnd * (role switch
    {
        PartyRole.MainTank => -EndsOfTheRows,
        PartyRole.RegenHealer => EndsOfTheRows,
        PartyRole.MeleeDpsA => -4f,
        _ => 4f,
    }));

    private static float Side(float x) => x < 0f ? -1f : 1f;

    private Vector2 Spot(PartyRole role) => world.Party.Get(role)?.Position.Flat() ?? Vector2.Zero;

    private Vector2 BesideTheRows(PartyRole role) => new(Math.Clamp(Spot(role).X, -10.5f, 10.5f), -6.7f);

    private void NorthCorner()
    {
        moves.Move(211.9f, () => Spots(role => role == PartyRole.MainTank
            ? new Vector2(Side(Her.X) * 18.3f, -16.7f)
            : new Vector2(Side(Her.X) * 18.3f, -11f) + Quarter(role) * 0.4f));
        Look(215.5f, 226.2f, () => world.Party.IsHuman(PartyRole.MainTank) ? BesideHerInTheNorth() : Spots(_ => null));
        Look(226.5f, 229.6f, BesideHerInTheNorth);
        moves.Move(237.7f, CloseToHer, jitter: 0f);
    }

    private IAiMove BesideHerInTheNorth()
        => ClearOf(SpreeGoesOffAs(), world.Party.IsHuman(PartyRole.MainTank) ? Her : new Vector2(Side(Her.X) * 18.3f, -12f), reach: 7f);

    private void LastTethers()
    {
        var away = state.LastSweep == AssSide.East ? -1f : 1f;
        moves.Before(243.2f, () => GatheredAt(new Vector2(0f, -8f)));
        moves.Move(245.5f, () => GatheredAt(new Vector2(0f, -8f)));
        moves.Move(256.7f, () => GatheredAt(new Vector2(away * 4.7f, -9.5f)));
        moves.Move(263.7f, () => GatheredAt(new Vector2(away * 6f, -15f)), jitter: 0.1f);
        Look(265.7f, 272.6f, () => ClearOf(SpreeGoesOffAs(), new Vector2(away * 0.5f, -17f), reach: 6f, step: 0.25f));
    }
}
