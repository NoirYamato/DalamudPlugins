using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amr.Moko.AmrMokoConstants;

namespace AnoMech.Scenarios.Amr.Moko;

public abstract partial class AmrMokoPartyFinderAi : IScenarioAi<AmrMokoState>
{
    public string Name => "Party finder";
    public abstract string? Group { get; }

    protected static readonly IReadOnlyList<PartyRole> Supports = AmrMokoState.Halves[0], Dps = AmrMokoState.Halves[1];

    private const float InsideTheWall = 19.6f;
    private const float ClearOfHisFeet = 7.3f;
    private const float UnderHim = 3.5f;
    private const float InHisReach = 6.4f;
    private const float BetweenTheLines = 11.5f;
    private const float AJumperHasLandedAfter = 0.65f;

    private AmrMokoState state = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;
    private AiLooks looks = null!;

    protected SimWorld World { get; private set; } = null!;

    public void Run(AmrMokoState s, SimWorld w)
    {
        state = s;
        World = w;
        clock = new PhaseClock(World.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(World), clock);
        looks = new AiLooks(World);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 7f), healer: new(-1.5f, 11f), melee: new(2f, 9f), ranged: new(1.5f, 12f)));
        World.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(World));

        moves.Move(0.3f, () => AiMove.Light(tank: new(0f, 6.5f), healer: new(-2f, 10f), melee: new(3f, 6f), ranged: new(3f, 10f)));
        moves.Move(5.0f, AroundHim);
        TripleKasumiGiri(state.Triples[0], 24.8f, 35.75f, 38.85f);
        TripleKasumiGiri(state.Triples[1], 45.2f, 56.1f, 59.15f);
        moves.Move(62.3f, TankAheadOfHim);
        moves.Move(72.0f, AroundHim);

        moves.Move(78.2f, EitherSideBetweenTheLines);
        InvocationOfVengeance();
        moves.Move(121.6f, AroundHim);

        moves.Move(136.3f, AroundHim);
        ShadowTwin(state.Twins[0], clawsShow: 147.22f, edgeShows: 149.38f, jump: 155.57f, lastSweep: 160.17f);
        moves.Move(161.4f, AroundHim);
        ShadowTwin(state.Twins[1], clawsShow: 167.88f, edgeShows: 170.02f, jump: 176.40f, lastSweep: 180.80f);
        moves.Move(182.2f, AroundHim);

        moves.Move(198.4f, () => Gathered(role => Vector2.Normalize(Quarter(role)) * UnderHim));
        moves.Move(204.1f, EitherSideBetweenTheLines);
        Upwell();
        TripleKasumiGiri(state.Triples[2], 236.2f, 240.75f, 243.83f);
        moves.Move(247.3f, AroundHim);

        SoldiersOfDeath();
        TripleKasumiGiri(state.Triples[3], 297.4f, 308.2f, 311.3f);
        moves.Move(314.6f, TankAheadOfHim);
    }

    private Placement His => state.Moko?.Placement() ?? new Placement(Vector3.Zero, AmrMokoPlaces.North);

    private Vector2 Him => His.Position.Flat();

    private Vector2 Spot(PartyRole role) => World.Party.Get(role)?.Position.Flat() ?? Vector2.Zero;

    private static Vector2 Quarter(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(-1f, -1f),
        PartyRole.MeleeDpsA => new(1f, -1f),
        PartyRole.RegenHealer => new(-1f, 1f),
        _ => new(1f, 1f),
    };

    private IAiMove Gathered(Func<PartyRole, Vector2?> spot) => AiMove.BySeat(role => World.Party.Seats.Contains(role) ? spot(role) : null);

    private IAiMove Together(Vector2 there) => Gathered(role => there + Quarter(role) * 0.4f);

    private IAiMove AroundHim() => AiMove.Light(tank: new(0f, -InHisReach), healer: new(-3.5f, 8f), melee: new(1f, 6.5f), ranged: new(3.5f, 8f));

    private IAiMove TankAheadOfHim() => Gathered(role => Him + role switch
    {
        PartyRole.MainTank => new(0f, -InHisReach),
        PartyRole.RegenHealer => new(-3.5f, 8f),
        PartyRole.MeleeDpsA => new(1f, 6.5f),
        _ => new(3.5f, 8f),
    });

    private static IAiMove EitherSideBetweenTheLines() => AiMove.Light(tank: new(-BetweenTheLines, -0.7f), healer: new(-BetweenTheLines, 0.7f),
        melee: new(BetweenTheLines, -0.7f), ranged: new(BetweenTheLines, 0.7f));

    private void TripleKasumiGiri(IReadOnlyList<AmrCut> cuts, float first, float second, float third)
    {
        moves.Move(first, () => OppositeTheBlade(cuts[0], His.Rotation));
        moves.Move(second, () => OppositeTheBlade(cuts[1], His.Rotation + cuts[0].Blade.Turn()), jitter: 0.05f);
        moves.Move(third, () => OppositeTheBlade(cuts[2], His.Rotation + cuts[1].Blade.Turn()), jitter: 0.05f);
    }

    private IAiMove OppositeTheBlade(AmrCut cut, float faces)
        => Together(Him + BehindTheBlade(faces, cut.Blade) * (cut.Form == AmrForm.Orange ? ClearOfHisFeet : UnderHim));

    private static Vector2 BehindTheBlade(float faces, AmrBlade blade) => -Way(faces + blade.Turn());

    private static Vector2 Way(float rotation) => new(MathF.Sin(rotation), MathF.Cos(rotation));

    private static float Facing(Vector2 way) => MathF.Atan2(way.X, way.Y);

    private static float RoomBehindTheBlade(Vector2 spot, Placement cutter, AmrBlade blade)
    {
        var behind = BehindTheBlade(cutter.Rotation, blade);
        var from = spot - cutter.Position.Flat();
        return (Vector2.Dot(from, behind) - MathF.Abs(from.X * behind.Y - from.Y * behind.X)) / MathF.Sqrt(2f);
    }

    private static float RoomToTheWall(Vector2 spot) => InsideTheWall - MathF.Max(MathF.Abs(spot.X), MathF.Abs(spot.Y));

    private static Vector2 Roomiest(Vector2 around, float reach, float step, float enough, Func<Vector2, float> room)
    {
        var steps = (int)(reach / step);
        return Enumerable.Range(-steps, 2 * steps + 1)
            .SelectMany(x => Enumerable.Range(-steps, 2 * steps + 1).Select(z => around + new Vector2(x, z) * step))
            .MaxBy(spot => MathF.Min(room(spot), enough) - Vector2.Distance(spot, around) * 0.02f);
    }

    private void Look(float from, float until, Func<IAiMove> spots) => clock.Every(0.25f, from, until, () => looks.Send(spots()));

    private void OnceTheFirstCutLands(float jump, Action then) => clock.Add(jump + AJumperHasLandedAfter, () => clock.Add(state.FirstCutLandsAt + 0.08f, then));

    private void TurnBots(float at, Func<PartyRole, float?> facing) => clock.Add(at, () =>
    {
        foreach (var role in World.Party.Seats.Roles)
            if (World.Party.IsBotDriven(role) && facing(role) is { } turned) World.Party.Living(role)?.TurnTo(turned);
    });
}
