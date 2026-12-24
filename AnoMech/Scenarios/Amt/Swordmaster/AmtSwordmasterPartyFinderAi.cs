using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Amt.Swordmaster.AmtSwordmasterConstants;

namespace AnoMech.Scenarios.Amt.Swordmaster;

public sealed partial class AmtSwordmasterPartyFinderAi : IScenarioAi<AmtSwordmasterState>
{
    public string Name => "Party finder";
    public string? Group => "EU/NA";

    private const float LooksEvery = 0.15f;
    private const float LastLook = 326.5f;
    private const float WorthAStep = 0.3f;
    private const float Sway = 0.22f;
    private const float Shoulder = 0.4f;
    private const float InHisReach = 5.5f;

    private readonly record struct Order(float From, Func<PartyRole, Vector2?> Spot, IReadOnlyDictionary<PartyRole, Vector2> Sways);

    private AmtSwordmasterState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private AiLooks looks = null!;
    private Rng sways = null!;
    private readonly List<Order> orders = [];

    public void Run(AmtSwordmasterState s, SimWorld w)
    {
        state = s;
        world = w;
        clock = new PhaseClock(world.Events, state.StartsAt);
        looks = new AiLooks(world);
        sways = world.Stream("ai-jitter");
        orders.Clear();
        ForgetTheHuman();
        ForgetTheFloor();

        From(-1f, role => new Vector2(0f, 2f) + Quarter(role) * new Vector2(2f, 3f));
        From(0.3f, AroundTheMiddle);
        FromHeaven(state.Heavens[0], marked: 23.2f, over: 29.35f);
        TheFirstQuartering();
        TheFirstEchoes();
        WaitingWounds();
        FromHeaven(state.Heavens[1], marked: 77.7f, over: 84.2f);
        SilentEight();
        Behind(97.1f);
        ShareTheFangs(100.5f, over: 111.5f);
        TheSecondQuartering();
        FromHeaven(state.Heavens[2], marked: 152.6f, over: 159.45f);
        TheThirdQuartering();
        ShareTheFangs(205.9f, over: 215.2f);
        Plummets();
        Bonds();
        TheLastEchoes();
        TheLastQuartering();
        ShareTheFangs(303.0f, over: 312.0f);

        world.Events.Add(0f, () => LastSpots.Put(world, StartsOn));
        clock.Every(LooksEvery, state.StartsAt + LooksEvery, LastLook, Look);
    }

    private void From(float at, Func<PartyRole, Vector2?> spot) =>
        orders.Add(new Order(at, spot, world.Party.Seats.Roles.ToDictionary(role => role, _ => Sideways(sways.NextSingle() * MathF.Tau) * (sways.NextSingle() * Sway))));

    private Vector2? StartsOn(PartyRole role) => world.Party.Seats.Contains(role) ? Now(clock.StartsAt - 0.01f, role) : null;

    private Vector2? Now(float time, PartyRole role)
    {
        var order = orders.Last(order => order.From <= time);
        return order.Spot(role) + order.Sways[role];
    }

    private void Look()
    {
        WatchTheHuman();
        var ways = WaysOverTheFloor();
        looks.Send(AiMove.BySeat(role => world.Party.Seats.Contains(role) && world.Party.Living(role) is { } bot && Now(clock.Now, role) is { } spot
            ? ways.Next(bot.Position.Flat(), spot)
            : (Vector2?)null), WorthAStep);
    }

    private Vector2 Him => state.Boss?.Position.Flat() ?? Vector2.Zero;

    private Vector2 Spot(PartyRole role) => world.Party.Get(role)?.Position.Flat() ?? Vector2.Zero;

    private static Vector2 Sideways(float turn) => new(MathF.Sin(turn), MathF.Cos(turn));

    private static Vector2 Quarter(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(-1f, -1f),
        PartyRole.MeleeDpsA => new(1f, -1f),
        PartyRole.RegenHealer => new(-1f, 1f),
        _ => new(1f, 1f),
    };

    private static Vector2? AroundTheMiddle(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(0f, -InHisReach),
        PartyRole.MeleeDpsA => new(1.5f, 5f),
        PartyRole.RegenHealer => new(-3.5f, 6f),
        _ => new(4f, 5.5f),
    };

    private static Vector2 Together(PartyRole role, Vector2 there) => there + Quarter(role) * Shoulder;

    private const float ThePreyStandsOff = 6.9f, HeRunsOverWithin = 2.4f;

    private void FromHeaven(AmtHeaven heaven, float marked, float over)
    {
        From(marked, role => WithTheHumansLayout(role, WhereItStands, heaven.Holder(AmtMark.Prey), heaven.HasTheCircle));
        From(over, AroundTheMiddle);

        Vector2 WhereItStands(PartyRole role)
        {
            var prey = new Vector2(0f, -ThePreyStandsOff);
            if (role == heaven.HasTheCircle) return -prey;
            if (role == heaven.HasTheRing) return Vector2.Zero;
            if (heaven.Marks[role] == AmtMark.Prey) return prey;
            return (heaven.IsShared ? prey : Vector2.Zero) + new Vector2(2f * Shoulder, 0f);
        }
    }

    private void Behind(float at) => From(at, role => Together(role, Him - Sideways(state.BitesToward ?? 0f) * 4f));

    private void ShareTheFangs(float at, float over)
    {
        From(at, role => Together(role, Him + (TowardTheHuman ?? BehindHim) * InHisReach));
        From(over, AroundTheMiddle);
    }

    private Vector2 BehindHim => clock.Now < 120f && state.BitesToward is { } way ? -Sideways(way) : new(0f, 1f);
}
