using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aai.Statice.AaiStaticeConstants;

namespace AnoMech.Scenarios.Aai.Statice;

public abstract partial class AaiStaticePartyFinderAi : IScenarioAi<AaiStaticeState>
{
    public string Name => "Party finder";
    public abstract string? Group { get; }

    protected abstract Vector2 StartsTheStacksMarchAt(PartyRole role);
    protected abstract Vector2 EndsTheStacksMarchAt { get; }
    protected abstract IReadOnlyList<PartyRole> GoClockwiseOfTheArm { get; }

    private const float BesideEachOther = 0.35f;
    private const float LooksEvery = 0.5f;
    private const float WatchesEvery = 0.25f;
    private const float StandsStillWithin = 0.4f;
    private const float ShufflesWithin = 1f;
    private const float InTheSlice = 6f;

    protected static readonly IReadOnlyDictionary<PartyRole, float> Cardinals = new Dictionary<PartyRole, float>
    {
        [PartyRole.MainTank] = 0f, [PartyRole.RegenHealer] = 90f, [PartyRole.MeleeDpsA] = 180f, [PartyRole.PhysRangedDps] = 270f,
    };

    private AaiStaticeState state = null!;
    private SimWorld world = null!;
    private PhaseClock clock = null!;
    private PhaseMoves moves = null!;
    private AiLooks looks = null!;
    private Vector2? humanWas;
    private Vector2? humanCameTo;
    private int seenThere;
    private Vector2? humanStandsAt;

    public void Run(AaiStaticeState s, SimWorld w)
    {
        state = s;
        world = w;
        looks = new AiLooks(world);
        clock = new PhaseClock(world.Events, state.StartsAt);
        moves = new PhaseMoves(new AiManager(world), clock);

        moves.Before(-1f, () => AiMove.Light(tank: new(0f, 4f), healer: new(-1.5f, 11f), melee: new(2f, 6f), ranged: new(1.5f, 12f)));
        world.Events.Add(0f, () => moves.PutEveryoneOnTheirStartSpots(world));
        clock.Every(WatchesEvery, state.StartsAt + 0.05f, AaiStaticeParts.FightEnds, WatchTheHuman);

        moves.Move(0.3f, DrawHerToTheMiddle);
        TheFirstGun();
        TheFirstDartboard();
        TheBalloons();
        TheFirstPresents();
        TheLastDartboard();
        TheLastPresents();
    }

    private void TheFirstGun()
    {
        TakeTheTrap(0, from: 34.8f, hit: 42.27f);
        moves.Move(45.0f, () => InTheBlankSlice(state.Guns[0]));
        moves.Move(50.0f, AroundHer);
        TakeTheTrapAmongBombs(1, () => state.FirstBombs.LitSpots(), from: 60.5f, hit: 74.67f);
        moves.Move(75.6f, AroundHer);
    }

    private void TheBalloons()
    {
        moves.Move(148.1f, () => InTheBlankSlice(state.Guns[1]));
        moves.Kbi(149.5f);
        MarchIntoTheTrap(3, from: 155.75f, setsOff: 161.14f);
        moves.Move(164.8f, AroundHer);
    }

    private static IAiMove DrawHerToTheMiddle() => AiMove.Light(tank: new(0f, 6f), healer: new(-3.5f, 9f), melee: new(2f, -4f), ranged: new(3.5f, 9f));

    private static IAiMove AroundHer() => AiMove.Light(tank: new(0f, -6f), healer: new(-3.5f, 7f), melee: new(2f, 5f), ranged: new(3.5f, 7f));

    private static IAiMove Each(Func<PartyRole, Vector2?> spot) => AiMove.BySeat(role => Cardinals.ContainsKey(role) ? spot(role) : null);

    private static IAiMove Together(Vector2 at) => AiMove.Stack(at, BesideEachOther);

    private static IAiMove InTheBlankSlice(AaiGun gun) => Together(Geometry.At(AaiGun.Bearing(gun.Blank), InTheSlice));

    private void WatchTheHuman()
    {
        var at = HumansSpot;
        if (AreWithin(ShufflesWithin, at, humanCameTo)) seenThere++;
        else (humanCameTo, seenThere) = (at, 0);
        humanStandsAt = seenThere >= 2 || AreWithin(StandsStillWithin, at, humanWas) ? at : null;
        humanWas = at;
    }

    private static bool AreWithin(float reach, Vector2? one, Vector2? other) => one is { } a && other is { } b && Vector2.Distance(a, b) < reach;

    private Vector2? HumansSpot => world.Party.FirstHuman is { } role ? world.Party.Get(role)!.Position.Flat() : null;

    private void TakeTheTrap(int which, float from, float hit)
    {
        moves.Move(from, Spots);
        clock.Every(LooksEvery, from + 2f, hit - 1f, () => looks.Send(Spots()));

        IAiMove Spots() => state.Trap(which) == AaiTrap.Stack ? Together(WithTheHuman(new Vector2(0f, 6f), [])) : Spread([]);
    }

    private void TakeTheTrapAmongBombs(int which, Func<IReadOnlyList<Vector2>> lit, float from, float hit)
    {
        moves.Move(from, Spots);
        clock.Every(LooksEvery, from + 4f, hit - 1.2f, () => looks.Send(Spots()));

        IAiMove Spots() => state.Trap(which) == AaiTrap.Stack ? Together(WithTheHuman(ClearOfTheBombs(lit()), lit())) : Spread(lit());
    }

    private static Vector2 ClearOfTheBombs(IReadOnlyList<Vector2> lit)
    {
        if (!lit.Contains(AaiBombs.Spot(AaiBombs.Middle))) return Vector2.Zero;
        var way = -lit.Aggregate((sum, bomb) => sum + bomb);
        return Vector2.Normalize(way) * ByTheWall;
    }

    private Vector2 WithTheHuman(Vector2 plan, IReadOnlyList<Vector2> lit)
    {
        if (humanStandsAt is not { } stands || Vector2.Distance(stands, plan) <= StandsWithThem || !IsClear(stands, lit, Geometry.BombReaches)) return plan;
        return IsClear(stands, lit, RoomForAll) ? stands : TheFloor.Where(spot => IsClear(spot, lit, RoomForAll)).MinBy(spot => Vector2.DistanceSquared(spot, stands));
    }

    private void MarchIntoTheTrap(int which, float from, float setsOff)
    {
        moves.Move(from, () => Each(role => Way(role).From));
        clock.Add(setsOff - TurnsBefore, () =>
        {
            foreach (var role in world.Party.Seats.Roles) TurnToMarch(role, Way(role).To, state.FirstMarches[role]);
        });

        (Vector2 From, Vector2 To) Way(PartyRole role) => state.Trap(which) == AaiTrap.Stack
            ? (StartsTheStacksMarchAt(role) + Geometry.At(Cardinals[role], BesideEachOther), EndsTheStacksMarchAt + Geometry.At(Cardinals[role], BesideEachOther))
            : (Geometry.At(Cardinals[role], 2f), Geometry.At(Cardinals[role], 2f + Geometry.MarchIsLong));
    }

    private const float TurnsBefore = 0.25f;

    private void TurnToMarch(PartyRole role, Vector2 to, AaiMarch march)
    {
        if (!world.Party.IsBotDriven(role) || world.Party.Living(role) is not { } bot) return;
        var way = to - bot.Position.Flat();
        bot.TurnTo(MathF.Atan2(way.X, way.Y) - AaiStaticeScenario.TurnOf(march));
    }
}
