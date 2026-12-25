using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Amt.Pari.AmtPariConstants;

namespace AnoMech.Scenarios.Amt.Pari;

public abstract partial class AmtPariPartyFinderAi : IScenarioAi<AmtPariState>
{
    public abstract string Name { get; }
    public string? Group => "EU/NA";

    private const float InsideTheWalls = 18.8f;
    private const float InHerReach = 6.4f;
    private const float BehindHer = 7.5f;
    private const float ClearlyNearer = 3f;
    private const float OnTheSpot = 1.5f;
    private const float BesideTheSpot = 4f;
    private const float ShoulderToShoulder = 0.35f;

    private static readonly IReadOnlyList<IReadOnlyList<PartyRole>> EveryOrder = Orders(PartySeats.Light.Roles).ToList();

    private AmtPariState state = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;
    private AiLooks looks = null!;

    private Vector2 humanSetOffFrom;

    protected SimWorld World { get; private set; } = null!;
    protected AmtPariState State => state;

    protected abstract IReadOnlyList<Walk> WalksPastTheStains { get; }
    protected abstract IAiMove ApartWithTheChains();

    protected readonly record struct Walk(float At, Func<PartyRole, Vector2> To);

    public void Run(AmtPariState s, SimWorld w)
    {
        state = s;
        World = w;
        clock = new PhaseClock(World.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(World), clock);
        looks = new AiLooks(World);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 7f), healer: new(-2.5f, 11f), melee: new(1.5f, 9f), ranged: new(2.5f, 11.5f)));
        World.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(World));

        moves.Move(1.0f, () => AiMove.Light(tank: new(2f, -17.3f), healer: null, melee: null, ranged: null));
        moves.Move(2.6f, () => AiMove.Light(tank: null, healer: new(-3.5f, -3.5f), melee: new(1.5f, -5f), ranged: new(3.5f, -3.5f)));
        Fireflight();

        moves.Move(45.95f, AroundTheMiddle);
        Look(48.3f, 56.9f, AroundHer);
        Wheel();
        moves.Move(66.95f, AroundHer);
        Look(68.5f, 81.5f, AroundHer);

        moves.Move(82.2f, AroundTheMiddle);
        Look(83.5f, 95.2f, AroundHer);
        FourLongNights();
        moves.Move(112.1f, AroundHer);
        Look(113.5f, 151.2f, AroundHer);
        ParisCurse();
        moves.Move(158.9f, AroundHer);

        moves.Move(164.0f, () => Together(new(0f, -3f)));
        SpurningFlames();
        moves.Move(224.2f, AroundHer);
        Look(225.5f, 230.5f, AroundHer);

        Doubling();
        moves.Move(255.2f, AroundTheMiddle);
        KindledFlame();
        moves.Move(267.2f, AroundHer);
        Look(268.5f, 284.0f, AroundHer);
        CharmedFlight();
        moves.Move(303.3f, AroundHer);
        Look(304.5f, 330f, AroundHer);
    }

    private Vector2 Her => state.Pari?.Position.Flat() ?? Vector2.Zero;

    protected Vector2 Spot(PartyRole role) => World.Party.Get(role)?.Position.Flat() ?? Vector2.Zero;

    private Vector2? Human => World.Party.FirstHuman is { } human ? Spot(human) : null;

    private static Vector2 Quarter(PartyRole role) => role switch
    {
        MainTank => new(-1f, -1f),
        MeleeDpsA => new(1f, -1f),
        RegenHealer => new(-1f, 1f),
        _ => new(1f, 1f),
    };

    protected IAiMove Gathered(Func<PartyRole, Vector2?> spot) => AiMove.BySeat(role => World.Party.Seats.Contains(role) ? spot(role) : null);

    private IAiMove Together(Vector2 there) => Gathered(role => there + Quarter(role) * ShoulderToShoulder);

    private void Look(float from, float until, Func<IAiMove> spots, float every = 0.25f, float worthMaking = 0.6f)
        => clock.Every(every, from, until, () => looks.Send(spots(), worthMaking));

    private IAiMove AroundHer() => Around(Her);

    private IAiMove AroundTheMiddle() => Around(Vector2.Zero);

    private IAiMove Around(Vector2 her, Vector2? botTank = null)
    {
        var tank = World.Party.IsHuman(MainTank) ? Spot(MainTank) : botTank ?? new Vector2(0f, -InHerReach);
        var way = her - tank;
        way = way.Length() < 1f ? new Vector2(0f, 1f) : Vector2.Normalize(way);
        return Gathered(role => role switch
        {
            MainTank => tank,
            RegenHealer => Inside(her + way * BehindHer + way.RightOf() * 3.5f),
            MeleeDpsA => Inside(her + way * InHerReach - way.RightOf()),
            _ => Inside(her + way * BehindHer - way.RightOf() * 4f),
        });
    }

    private static Vector2 Inside(Vector2 spot, float walls = InsideTheWalls) => Vector2.Clamp(spot, new Vector2(-walls), new Vector2(walls));

    protected IAiMove AroundTheHuman(Func<PartyRole, Vector2> spots, Func<Func<PartyRole, Vector2>, bool>? works = null)
    {
        var order = BesideTheHuman(spots, works);
        return Gathered(role => order(role));
    }

    protected Func<PartyRole, Vector2> BesideTheHuman(Func<PartyRole, Vector2> spots, Func<Func<PartyRole, Vector2>, bool>? works = null)
    {
        if (World.Party.FirstHuman is not { } human || SpotItGoesTo(human, spots) is not { } taken) return spots;
        var seats = PartySeats.Light.Roles.ToList();
        var best = EveryOrder
            .Select(order => (Func<PartyRole, Vector2>)(role => spots(order[seats.IndexOf(role)])))
            .Where(order => order(human) == spots(taken) && (works is null || works(order)))
            .OrderBy(order => seats.Count(role => order(role) != spots(role)))
            .ThenBy(order => seats.Sum(role => Vector2.Distance(order(role), Spot(role))))
            .FirstOrDefault();
        return best ?? spots;
    }

    private void SetOff(float at, Func<IAiMove> spots, float jitter = 0.3f)
    {
        clock.Add(at, () => humanSetOffFrom = Human ?? Vector2.Zero);
        moves.Move(at, spots, jitter);
    }

    private PartyRole? SpotItGoesTo(PartyRole human, Func<PartyRole, Vector2> spots)
    {
        var stands = Spot(human);
        var nearest = PartySeats.Light.Roles.MinBy(Off);
        if (Off(human) < Off(nearest) + ClearlyNearer) return null;
        if (Off(nearest) < OnTheSpot) return nearest;
        if (Vector2.Distance(stands, humanSetOffFrom) < OnTheSpot) return Off(nearest) < BesideTheSpot ? nearest : null;
        var ahead = PartySeats.Light.Roles.MinBy(StillToGo);
        return StillToGo(human) < StillToGo(ahead) + ClearlyNearer ? null : ahead;

        float Off(PartyRole role) => Vector2.Distance(spots(role), stands);
        float StillToGo(PartyRole role) => Off(role) - Vector2.Distance(spots(role), humanSetOffFrom);
    }

    private IAiMove InPairs(Func<PartyRole, bool> near, Vector2 nearSpot, Vector2 farSpot)
    {
        var swapped = World.Party.FirstHuman is { } human && Vector2.Distance(Spot(human), Of(!near(human))) + ClearlyNearer < Vector2.Distance(Spot(human), Of(near(human)));
        return Gathered(role => Of(near(role) != swapped) + Quarter(role) * ShoulderToShoulder);

        Vector2 Of(bool isNear) => isNear ? nearSpot : farSpot;
    }

    private static IEnumerable<IReadOnlyList<PartyRole>> Orders(IReadOnlyList<PartyRole> seats)
        => seats.Count == 0 ? [[]] : seats.SelectMany(first => Orders(seats.Where(seat => seat != first).ToList()).Select(rest => (IReadOnlyList<PartyRole>)[first, .. rest]));
}
