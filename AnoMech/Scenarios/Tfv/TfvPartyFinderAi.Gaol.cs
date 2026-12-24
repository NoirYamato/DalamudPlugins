using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Tfv.TfvConstants;

namespace AnoMech.Scenarios.Tfv;

public sealed partial class TfvPartyFinderAi
{
    private const float FontsSettledAt = 119f;
    private static readonly Vector2 TakesTheTether = new(-18f, 13.4f), WaitsBehind = new(19.1f, -13.6f), WaitsSouth = new(0f, 13.6f);
    private static readonly IReadOnlyList<Vector2> BaitsOfTheMelee = [new(14f, -4.4f), new(17.6f, -10.4f), new(10.6f, -10.4f)];
    private static readonly IReadOnlyList<Vector2> BaitsOfTheRanged = [new(18.8f, -5.4f), new(18.8f, -12.6f), new(12.4f, -9.1f)];
    private static readonly IReadOnlyList<Vector2> BaitsOfTheHealer = [new(3.9f, 13.6f), new(-3.4f, 13.6f), new(0.2f, 7.1f)];

    private bool sidesAreSwapped;

    private void Gaol()
    {
        EveryoneTakes(role => role switch
        {
            T => TfvPuddle.DarkSouth,
            H => TfvPuddle.LightSouth,
            M => sidesAreSwapped ? TfvPuddle.LightWest : TfvPuddle.LightNorth,
            _ => sidesAreSwapped ? TfvPuddle.DarkEast : TfvPuddle.DarkWest,
        }, 107f, 113.6f);
        foreach (var (role, colour) in new[] { (T, TfvColour.Dark), (H, TfvColour.Light), (M, TfvColour.Light), (R, TfvColour.Dark) }) walker.Keeps(role, 106f, () => colour);

        walker.Go(107f, role => role switch
        {
            T => TakesTheTether,
            H => WaitsSouth with { Y = NearerThanTheTank() },
            _ => OnItsSide(role, WaitsBehind),
        });
        walker.Go(120.4f, role => role switch
        {
            T => InTheGaol(Geometry.Gaol) ?? new(0f, 3f),
            _ => BaitsOf(role)?[0],
        });
        Baits(124.44f, BaitsOf);
        walker.Go(131.6f, Fights);
        Lashes(0, bar: 123.38f);
        Lashes(1, bar: 148.49f);

        EveryoneTakes(role => role switch
        {
            T => fight.Gaol.IsShut ? null : TfvPuddle.DarkNorth,
            H => TfvPuddle.LightSouth,
            M => sidesAreSwapped ? TfvPuddle.LightWest : TfvPuddle.LightNorth,
            _ => sidesAreSwapped ? TfvPuddle.DarkEast : TfvPuddle.DarkWest,
        }, 160f, 168.5f);
        walker.Go(168.6f, role => role == T && !fight.Gaol.IsShut ? new(0f, -2.6f) : null);
        Baits(172.60f, BaitsOf);
    }

    private float NearerThanTheTank()
    {
        if (Human != T || WhereTheHumanIs is not { } at) return WaitsSouth.Y;
        return Math.Clamp(Vector2.Distance(at, Geometry.Grief) + Geometry.Grief.Y - 2.5f, -3f, WaitsSouth.Y);
    }

    private Vector2 OnItsSide(PartyRole role, Vector2 east)
    {
        if (fight.Now < FontsSettledAt)
            sidesAreSwapped = Human is M or R && WhereTheHumanIs is { } at && MathF.Abs(at.X) > 5f && at.X > 0f != (Human == M);
        return role == M != sidesAreSwapped ? east : east with { X = -east.X };
    }

    private IReadOnlyList<Vector2>? BaitsOf(PartyRole role) => role switch
    {
        T => null,
        H => BaitsOfTheHealer,
        _ => [.. (role == M ? BaitsOfTheMelee : BaitsOfTheRanged).Select(spot => OnItsSide(role, spot))],
    };

    private Vector2? InTheGaol(Vector2 spot) => fight.World.Party.Living(T) is { } tank && fight.Gaol.Taken == tank ? spot : null;

    private Vector2? Fights(PartyRole role)
    {
        if (role == H) return new(-1.6f, 12.4f);
        if (role != M) return role == R ? OnItsSide(R, new(16.4f, -11.6f)) : null;
        var east = OnItsSide(M, Vector2.UnitX).X;
        var font = fight.Gaol.FontsUp.Where(at => at.X * east > 0f).OrderBy(at => at.Y).Concat(fight.Gaol.FontsUp.OrderBy(at => Vector2.Distance(at, At(M)))).Select(at => (Vector2?)at).FirstOrDefault();
        return font is { } up ? up + (MathF.Abs(up.X) < 1f ? new Vector2(3.4f * east, 1.4f) : new Vector2(3.4f * east, 1f)) : OnItsSide(M, new(16.4f, -4.5f));
    }

    private void Lashes(int time, float bar)
    {
        var holds = time < 2 ? (Func<Vector2, Vector2?>)InTheGaol : spot => spot;
        walker.Go(bar + 0.8f, role => role == T ? holds(Geometry.Gaol) : null);
        walker.Go(bar + TfvLashings.TowerIsOverAfter + 0.1f, role => role == T ? holds(TfvLashings.Dodge(state.Tails[time])) : null);
        walker.Go(bar + TfvLashings.TailGoesOffAfter + 0.2f, role => role == T ? holds(new(0f, -9.8f)) : null);
    }
}
