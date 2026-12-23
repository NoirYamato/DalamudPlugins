using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P6WrothFlames;

public sealed class DsrP6WrothFlamesAi : IScenarioAi<DsrP6WrothFlamesState>
{
    public string Name => "Automarker: Attack spreads, Bind/Ignore pairs";

    private const float StackSpread = 0.3f;
    private const float Jitter = 0.05f;
    internal const float FireClearance = 7f;
    private const float MiddleClearRadius = 7f;

    // As for a stack on the south edge: away from its fires, so mirrored when it went north.
    private static readonly Dictionary<Sign, Vector2> HotTailSpots = new()
    {
        [Sign.Attack1] = new(-20f, -13f),
        [Sign.Attack2] = new(-13f, -19.5f),
        [Sign.Attack3] = new(-5f, -19.5f),
        [Sign.Attack4] = new(-3f, -11f),
        [Sign.Bind1] = new(17f, -11f),
        [Sign.Bind2] = new(17f, -11f),
        [Sign.Ignore1] = new(6f, -12f),
        [Sign.Ignore2] = new(6f, -12f),
    };

    private static readonly Dictionary<Sign, Vector2> HotWingSpots = new()
    {
        [Sign.Attack1] = new(-18f, 2.5f),
        [Sign.Attack2] = new(-12f, -2.5f),
        [Sign.Attack3] = new(-6f, 2.5f),
        [Sign.Attack4] = new(0f, 0f),
        [Sign.Bind1] = new(15f, 0f),
        [Sign.Bind2] = new(15f, 0f),
        [Sign.Ignore1] = new(8f, 1f),
        [Sign.Ignore2] = new(8f, 1f),
    };

    private DsrP6WrothFlamesState state = null!;
    private SimWorld world = null!;
    private Dictionary<PartyRole, Sign> signs = new();

    public void Run(DsrP6WrothFlamesState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        signs = MarkFlames();
        var ai = new AiManager(world);

        ai.Move(0.5f, () => AiMove.Stack(Vector2.Zero, StackSpread), jitter: Jitter);
        ai.Automarker(7.0f, () => signs);
        ai.Move(8.0f, () => AiMove.Stack(AkhMornSpot(-20.5f, 15f), StackSpread), jitter: Jitter, arrivalTime: 14.7f);
        ai.Move(16.45f, () => AiMove.Stack(ClearOfFires(world, AkhMornSpot(-13f, 15f)), StackSpread), jitter: Jitter);
        ai.Move(18.08f, () => AiMove.Stack(ClearOfFires(world, AkhMornSpot(-5.6f, 13.6f)), StackSpread), jitter: Jitter);
        ai.Move(19.65f, () => AiMove.Stack(ClearOfFires(world, AkhMornSpot(0.4f, 9.1f)), StackSpread), jitter: Jitter, sprint: true);
        ai.Move(21.18f, () => AiMove.Stack(ClearOfFires(world, AkhMornSpot(0.4f, 1.6f)), StackSpread), jitter: Jitter);
        ai.Move(23.4f, FlameSpots, jitter: Jitter, arrivalTime: 27.4f);
        ai.Automarker(29.1f, () => []);
        ai.Move(29.3f, TanksPassMortalVowInTheMiddle, jitter: Jitter, arrivalTime: 32.6f);
    }

    private Vector2 OnThirdOrbsSide(float east, float towardThirdOrbs) =>
        new(east, DsrP6WrothFlamesState.CornerSign(state.ThirdWave).Y * towardThirdOrbs);

    // Akh Morn starts against the west wall, or the east one when Cauterize takes the west lane. The
    // stack holds until each hit's fire drops under it, then steps 7.5y, past the fire's edge.
    private Vector2 AkhMornSpot(float east, float towardThirdOrbs) =>
        OnThirdOrbsSide(state.CauterizeLane < 0 ? -east : east, towardThirdOrbs);

    private Dictionary<PartyRole, Sign> MarkFlames()
    {
        var marks = new Dictionary<PartyRole, Sign>();
        foreach (var (role, sign) in state.Holding(WrothFlame.Spreading).Zip([Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4]))
            marks[role] = sign;
        foreach (var (role, sign) in state.Holding(WrothFlame.Entangled).Zip([Sign.Bind1, Sign.Ignore1]))
            marks[role] = sign;
        foreach (var (role, sign) in state.Holding(WrothFlame.None).Zip([Sign.Bind2, Sign.Ignore2]))
            marks[role] = sign;
        return marks;
    }

    internal static IEnumerable<Vector2> Fires(SimWorld world)
        => world.Children.OfType<SimEventObject>().Where(o => o.IsAlive && o.EObjRowId == DsrConstants.EObjId.AkhMornFire).Select(fire => fire.Position.Flat());

    // A fire drops under whoever Akh Morn targeted, the player included, wherever they stand.
    internal static Vector2 ClearOfFires(SimWorld world, Vector2 spot)
    {
        foreach (var fire in Fires(world))
        {
            var away = spot - fire;
            if (away.Length() < FireClearance)
                spot += (away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : Vector2.UnitX) * (FireClearance - away.Length());
        }
        return spot;
    }

    private IAiMove FlameSpots()
    {
        if (state.HotWing) return AiMove.BySeat(role => HotWingSpots[signs[role]]);
        return AiMove.BySeat(role => OnThirdOrbsSide(HotTailSpots[signs[role]].X, HotTailSpots[signs[role]].Y));
    }

    private IAiMove TanksPassMortalVowInTheMiddle() =>
        AiMove.BySeat(role => role.IsTank() ? Vector2.Zero : ClearOfTheMiddle(role));

    // West, away from the last fires.
    private Vector2? ClearOfTheMiddle(PartyRole role)
    {
        if (world.Party.Get(role) is not { } member) return null;
        var at = member.Position.Flat();
        return at.Length() >= MiddleClearRadius ? null : new Vector2(-(MiddleClearRadius + 0.5f), at.Y);
    }
}
